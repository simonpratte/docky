using System.Windows;
using Docky.Core.Configuration;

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
        var window = new DockWindow(config, _store.SaveDock, _snapEnabled);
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
