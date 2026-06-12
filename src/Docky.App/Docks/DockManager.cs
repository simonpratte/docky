using System.Windows;
using System.Windows.Media;
using Docky.Core.Configuration;
using Docky.Interop;

namespace Docky.App.Docks;

/// <summary>
/// Owns every dock window and the dock lifecycle: load on startup, create, duplicate,
/// delete (FR-1). Global state (edit mode, pause) fans out from here so windows created
/// later inherit it.
/// </summary>
public sealed class DockManager
{
    private readonly ConfigStore _store;
    private readonly Func<bool> _snapEnabled;
    private readonly List<DockWindow> _windows = [];

    private bool _editMode;
    private bool _paused;

    public DockManager(ConfigStore store, Func<bool> snapEnabled)
    {
        _store = store;
        _snapEnabled = snapEnabled;
    }

    /// <summary>Opens a window per stored dock; a fresh profile gets one default dock.</summary>
    public void LoadAll()
    {
        var docks = _store.LoadDocks();
        if (docks.Count == 0)
        {
            var dock = CreateDefaultDockConfig();
            _store.SaveDock(dock);
            docks = [dock];
        }

        foreach (var dock in docks)
        {
            OpenWindow(dock);
        }
    }

    public bool SnapEnabled => _snapEnabled();

    /// <summary>Every other visible dock's rect in screen pixels, as snap targets (FR-2).</summary>
    public IReadOnlyList<Core.Layout.RectD> OtherDockRects(DockWindow exclude, double dpiScale) =>
        _windows
            .Where(window => window != exclude && window.IsVisible)
            .Select(window => new Core.Layout.RectD(
                window.Left * dpiScale, window.Top * dpiScale,
                window.Width * dpiScale, window.Height * dpiScale))
            .ToList();

    public void SaveDock(DockConfig dock) => _store.SaveDock(dock);

    /// <summary>Clones a dock (items + style), offset so the copy is visibly its own window.</summary>
    public void Duplicate(DockConfig source)
    {
        var clone = _store.DuplicateDock(source);
        clone.Name = source.Name + " copy";
        // Offset vertically toward the monitor's center: a plain +24/+24 gets clamped
        // straight back onto an edge-snapped source, hiding the copy behind it
        // (user report, 2026-06-11). Top is relative to the work area when Monitor is set.
        var monitors = MonitorLayout.GetAll(SystemDpiScale());
        if (monitors.Count == 0)
        {
            clone.Top += 24; // headless transition (RDP, sleep): any offset will do
        }
        else
        {
            var area = ((clone.Monitor is { } device ? MonitorLayout.ByDevice(monitors, device) : null)
                        ?? MonitorLayout.Primary(monitors)).WorkArea;
            var relativeTop = clone.Monitor is null ? clone.Top - area.Y : clone.Top;
            clone.Top += relativeTop < area.Height / 2 ? 100 : -100;
        }
        clone.Left += 24;
        _store.SaveDock(clone);
        OpenWindow(clone);
    }

    /// <summary>Archives the dock's file to docks/trash/ and closes its window.</summary>
    public void Delete(DockWindow window, DockConfig config)
    {
        _store.DeleteDock(config);
        window.Close();
    }

    /// <summary>Creates a new empty dock near the cursor (FR-1; caller enables edit mode).</summary>
    public void CreateDock()
    {
        var (cursorX, cursorY) = NativeCursor.GetPosition();
        var scale = SystemDpiScale();
        var dock = new DockConfig
        {
            // Monitor stays null (absolute DIPs): the window adopts the monitor under
            // the cursor on first load, the same path legacy configs take. Off-screen
            // coordinates get clamped into the work area there too.
            Left = cursorX / scale - 80,
            Top = cursorY / scale + 16,
        };
        _store.SaveDock(dock);
        OpenWindow(dock);
    }

    public void SetEditMode(bool enabled)
    {
        _editMode = enabled;
        foreach (var window in _windows)
        {
            window.SetEditMode(enabled);
        }
    }

    public void SetPaused(bool paused)
    {
        _paused = paused;
        foreach (var window in _windows)
        {
            window.Visibility = paused ? Visibility.Hidden : Visibility.Visible;
        }
    }

    private void OpenWindow(DockConfig config)
    {
        var window = new DockWindow(config, this);
        _windows.Add(window);
        window.Closed += (_, _) => _windows.Remove(window);
        window.Show();
        if (_editMode)
        {
            window.SetEditMode(true);
        }
        if (_paused)
        {
            window.Visibility = Visibility.Hidden;
        }
    }

    /// <summary>Until per-monitor DPI lands (T1.8), every window shares the system DPI.</summary>
    private double SystemDpiScale() =>
        _windows.FirstOrDefault() is { } window ? VisualTreeHelper.GetDpi(window).DpiScaleX : 1.0;

    private static DockConfig CreateDefaultDockConfig()
    {
        var workArea = SystemParameters.WorkArea;
        return new DockConfig
        {
            // Rough empty-dock footprint, bottom-center of the primary work area.
            Left = workArea.Left + (workArea.Width - 160) / 2,
            Top = workArea.Bottom - 74 - 16,
        };
    }
}
