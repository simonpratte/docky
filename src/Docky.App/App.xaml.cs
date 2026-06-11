using System.Windows;
using Docky.App.Docks;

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

        _dockWindow = new DockWindow();
        _dockWindow.Show();

        _trayIcon = new Tray.TrayIconHost(SetPaused);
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

    private void SetPaused(bool paused)
    {
        if (_dockWindow is not null)
        {
            _dockWindow.Visibility = paused ? Visibility.Hidden : Visibility.Visible;
        }
    }
}
