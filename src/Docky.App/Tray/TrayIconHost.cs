using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;

namespace Docky.App.Tray;

/// <summary>Owns the notification-area icon and its menu for the lifetime of the app (FR-28).</summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly TaskbarIcon _icon;

    public TrayIconHost()
    {
        _icon = new TaskbarIcon
        {
            ToolTipText = "Docky",
            IconSource = BitmapFrame.Create(new Uri("pack://application:,,,/assets/docky.ico")),
            ContextMenu = BuildMenu(),
        };
        _icon.ForceCreate();
    }

    public void Dispose() => _icon.Dispose();

    private static ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        menu.Items.Add(Stub("New dock"));
        menu.Items.Add(Stub("Edit mode"));
        menu.Items.Add(Stub("Settings"));
        menu.Items.Add(Stub("Pause Docky"));
        menu.Items.Add(new Separator());

        var exit = new MenuItem { Header = "Exit" };
        exit.Click += static (_, _) => Application.Current.Shutdown();
        menu.Items.Add(exit);
        return menu;
    }

    // Disabled until each command's task wires it up (New dock: T1.7, Edit mode: T1.4, Settings: T2.4, Pause: T0.3).
    private static MenuItem Stub(string header) => new() { Header = header, IsEnabled = false };
}
