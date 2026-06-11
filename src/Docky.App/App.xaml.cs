using System.IO;
using System.Windows;
using Docky.App.Docks;
using Docky.Core.Configuration;

namespace Docky.App;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Docky.SingleInstance";

    private Mutex? _instanceMutex;
    private Tray.TrayIconHost? _trayIcon;
    private DockWindow? _dockWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            // Another Docky is running; FR-31 "focus Settings" lands with the settings window (T2.4).
            Shutdown();
            return;
        }

        base.OnStartup(e);

        var store = new ConfigStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Docky"));

        // Single dock until T1.7; extra dock files are preserved but not shown yet.
        var docks = store.LoadDocks();
        var dockConfig = docks.Count > 0 ? docks[0] : CreateDefaultDock(store);

        _dockWindow = new DockWindow(dockConfig, store.SaveDock);
        _dockWindow.Show();

        _trayIcon = new Tray.TrayIconHost(
            onEditModeChanged: enabled => _dockWindow?.SetEditMode(enabled),
            onPauseChanged: SetPaused);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        if (_instanceMutex is not null)
        {
            _instanceMutex.ReleaseMutex();
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }

    private static DockConfig CreateDefaultDock(ConfigStore store)
    {
        var workArea = SystemParameters.WorkArea;
        var dock = new DockConfig
        {
            // Rough empty-dock footprint; real auto-fit centering lands with sizing modes (T1.6).
            Left = workArea.Left + (workArea.Width - 160) / 2,
            Top = workArea.Bottom - 74 - 16,
        };
        store.SaveDock(dock);
        return dock;
    }

    private void SetPaused(bool paused)
    {
        if (_dockWindow is not null)
        {
            _dockWindow.Visibility = paused ? Visibility.Hidden : Visibility.Visible;
        }
    }
}
