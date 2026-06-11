using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using H.NotifyIcon;

namespace Docky.App.Tray;

/// <summary>Owns the notification-area icon and its menu for the lifetime of the app (FR-28).</summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly TaskbarIcon _icon;
    private readonly ImageSource _normalIcon;
    private readonly ImageSource _editIcon;
    private MenuItem? _editModeItem;

    public TrayIconHost(Action<bool> onEditModeChanged, Action<bool> onPauseChanged)
    {
        _normalIcon = BitmapFrame.Create(new Uri("pack://application:,,,/assets/docky.ico"));
        _editIcon = RenderEditIcon();

        _icon = new TaskbarIcon
        {
            ToolTipText = "Docky",
            IconSource = _normalIcon,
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
        editMode.Checked += (_, _) =>
        {
            SetEditVisual(true);
            onEditModeChanged(true);
        };
        editMode.Unchecked += (_, _) =>
        {
            SetEditVisual(false);
            onEditModeChanged(false);
        };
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

    private void SetEditVisual(bool editMode)
    {
        _icon.IconSource = editMode ? _editIcon : _normalIcon;
        _icon.ToolTipText = editMode ? "Docky — edit mode" : "Docky";
    }

    /// <summary>The normal icon with colors inverted: accent-filled bar, dark dots. Clearly "armed".</summary>
    private static ImageSource RenderEditIcon()
    {
        var accent = Application.Current.Resources["AccentBrush"] as SolidColorBrush
                     ?? new SolidColorBrush(Color.FromRgb(0x4F, 0xE3, 0xC1));
        var dark = new SolidColorBrush(Color.FromRgb(0x16, 0x18, 0x1D));

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRoundedRectangle(accent, null, new Rect(1, 8, 30, 16), 4, 4);
            foreach (var x in new[] { 8.5, 16.0, 23.5 })
            {
                dc.DrawEllipse(dark, null, new Point(x, 16), 3.5, 3.5);
            }
        }

        var bitmap = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        // H.NotifyIcon can't convert RenderTargetBitmap (NotImplementedException);
        // round-trip through PNG into a BitmapFrame, the same type the .ico resource yields.
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var stream = new MemoryStream(); // stays alive for the frame's lazy decoder
        encoder.Save(stream);
        stream.Position = 0;
        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        frame.Freeze();
        return frame;
    }

    // Disabled until each command's task wires it up (New dock: T1.7, Settings: T2.4).
    private static MenuItem Stub(string header) => new() { Header = header, IsEnabled = false };
}
