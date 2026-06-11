using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using H.NotifyIcon;

namespace Docky.App.Tray;

/// <summary>Owns the notification-area icon and its menu for the lifetime of the app (FR-28).</summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly TaskbarIcon _icon;

    private MenuItem? _editModeItem;

    public TrayIconHost(Action<bool> onEditModeChanged, Action<bool> onPauseChanged)
    {
        _icon = new TaskbarIcon
        {
            ToolTipText = "Docky",
            IconSource = BitmapFrame.Create(new Uri("pack://application:,,,/assets/docky.ico")),
            ContextMenu = BuildMenu(onEditModeChanged, onPauseChanged),
        };

        // Left-clicking the tray icon toggles edit mode (drives the menu checkbox, which fires the callback).
        _icon.TrayLeftMouseUp += (_, _) =>
        {
            if (_editModeItem is not null)
            {
                _editModeItem.IsChecked = !_editModeItem.IsChecked;
            }
        };
        _icon.ForceCreate();
    }

    public void Dispose() => _icon.Dispose();

    private ContextMenu BuildMenu(Action<bool> onEditModeChanged, Action<bool> onPauseChanged)
    {
        var menu = new ContextMenu();
        menu.Items.Add(Stub("New dock"));

        var editMode = new MenuItem { Header = "Edit mode", IsCheckable = true };
        editMode.Checked += (_, _) => onEditModeChanged(true);
        editMode.Unchecked += (_, _) => onEditModeChanged(false);
        menu.Items.Add(editMode);
        _editModeItem = editMode;

        menu.Items.Add(Stub("Settings"));

        var pause = new MenuItem { Header = "Pause Docky", IsCheckable = true };
        pause.Checked += (_, _) => onPauseChanged(true);
        pause.Unchecked += (_, _) => onPauseChanged(false);
        menu.Items.Add(pause);

        menu.Items.Add(new Separator());

        var exit = new MenuItem { Header = "Exit" };
        exit.Click += static (_, _) => Application.Current.Shutdown();
        menu.Items.Add(exit);
        return menu;
    }

    // Disabled until each command's task wires it up (New dock: T1.7, Edit mode: T1.4, Settings: T2.4).
    private static MenuItem Stub(string header) => new() { Header = header, IsEnabled = false };
}
