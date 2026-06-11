using System.IO;
using System.Windows;
using System.Windows.Media;
using Docky.App.Docks;
using Docky.Core.Configuration;
using Docky.Interop;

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

        // A tray utility must not die over a UI exception: log it and keep running.
        // Rethrowing only for OutOfMemory/StackOverflow-class failures isn't possible here,
        // so this is a blanket net; logs land in %APPDATA%\Docky\logs.
        DispatcherUnhandledException += (_, args) =>
        {
            LogException(args.Exception);
            args.Handled = true;
        };
        // Exceptions thrown inside raw window-message callbacks (e.g. the tray icon's
        // message pump) never reach the dispatcher hook and kill the process — this
        // can't stop them, but it gets them into errors.log instead of only the Event Log.
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogException(args.ExceptionObject);

        // Use the user's Windows accent color wherever the theme references AccentBrush
        // (edit-mode outline, tray edit icon). Falls back to the theme teal if DWM says no.
        if (DwmColors.GetColorizationColor() is { } argb)
        {
            var accent = Color.FromRgb((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
            var brush = new SolidColorBrush(accent);
            brush.Freeze();
            Resources["AccentBrush"] = brush;
        }

        var store = new ConfigStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Docky"));
        var appConfig = store.LoadAppConfig();

        // Single dock until T1.7; extra dock files are preserved but not shown yet.
        var docks = store.LoadDocks();
        var dockConfig = docks.Count > 0 ? docks[0] : CreateDefaultDock(store);

        _dockWindow = new DockWindow(dockConfig, store.SaveDock, () => appConfig.SnapToEdges);
        _dockWindow.Show();

        _trayIcon = new Tray.TrayIconHost(
            onEditModeChanged: enabled => _dockWindow?.SetEditMode(enabled),
            onPauseChanged: SetPaused,
            snapToEdges: appConfig.SnapToEdges,
            onSnapChanged: enabled =>
            {
                appConfig.SnapToEdges = enabled;
                store.SaveAppConfig(appConfig);
            });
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

    private static void LogException(object exception)
    {
        try
        {
            var logDir = Path.Combine(AppPaths.ConfigRoot, "logs");
            Directory.CreateDirectory(logDir);
            File.AppendAllText(
                Path.Combine(logDir, "errors.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}\n\n");
        }
        catch (IOException)
        {
            // Logging must never make things worse.
        }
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
