using System.Windows;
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
    public IReadOnlyList<Core.Layout.RectD> OtherDockRects(DockWindow exclude) =>
        _windows
            .Where(window => window != exclude && window.IsVisible)
            .Select(window => window.PxBounds)
            .Where(bounds => bounds.HasValue)
            .Select(bounds => bounds!.Value)
            .ToList();

    public void SaveDock(DockConfig dock) => _store.SaveDock(dock);

    /// <summary>Clones a dock (items + style), offset so the copy is visibly its own window.</summary>
    public void Duplicate(DockConfig source)
    {
        var clone = _store.DuplicateDock(source);
        clone.Name = source.Name + " copy";
        // Offset vertically toward the monitor's center: a plain +24/+24 gets clamped
        // straight back onto an edge-snapped source, hiding the copy behind it
        // (user report, 2026-06-11). Top is home-monitor-relative DIPs when Monitor is set.
        var monitors = MonitorLayout.GetAll();
        var home = clone.Monitor is { } device ? MonitorLayout.ByDevice(monitors, device) : null;
        if (home is null)
        {
            clone.Top += 24; // unhomed (legacy config) or headless: any offset will do
        }
        else
        {
            clone.Top += clone.Top < home.DipWorkAreaHeight / 2 ? 100 : -100;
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
        var monitors = MonitorLayout.GetAll();
        var dock = new DockConfig();
        if (monitors.Count == 0)
        {
            // Headless: store raw values unhomed; adopted on the next display change.
            dock.Left = cursorX - 80;
            dock.Top = cursorY + 16;
        }
        else
        {
            // Home it on the monitor under the cursor, offsets in that monitor's DIPs.
            // A cursor over the taskbar lands outside the work area; placement clamps it in.
            var monitor = MonitorLayout.ContainingPx(monitors, cursorX, cursorY);
            dock.Monitor = monitor.Device;
            dock.Left = (cursorX - monitor.PxWorkArea.Left) / monitor.Scale - 80;
            dock.Top = (cursorY - monitor.PxWorkArea.Top) / monitor.Scale + 16;
        }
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
