using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using H.NotifyIcon;
using DrawingIcon = System.Drawing.Icon;

namespace Docky.App.Tray;

/// <summary>Owns the notification-area icon and its menu for the lifetime of the app (FR-28).</summary>
public sealed class TrayIconHost : IDisposable
{
    private const string AppIconUri = "pack://application:,,,/assets/docky.ico";

    // H.NotifyIcon's IconSource only converts URI-backed images (anything else throws
    // inside its ToStreamAsync), so both icons are fed to the Win32 layer as
    // System.Drawing.Icon via the Icon property instead. The Icon setter DISPOSES the
    // previously assigned icon, so it only ever receives throwaway clones of these masters.
    private readonly TaskbarIcon _icon;
    private readonly DrawingIcon _normalIcon;
    private readonly DrawingIcon _editIcon;
    private MenuItem? _editModeItem;

    public TrayIconHost(Action<bool> onEditModeChanged, Action<bool> onPauseChanged)
    {
        _normalIcon = LoadAppIcon();
        _editIcon = RenderEditIcon();

        _icon = new TaskbarIcon
        {
            ToolTipText = "Docky",
            Icon = (DrawingIcon)_normalIcon.Clone(),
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

    public void Dispose()
    {
        _icon.Dispose();
        _normalIcon.Dispose();
        _editIcon.Dispose();
    }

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
        _icon.Icon = (DrawingIcon)(editMode ? _editIcon : _normalIcon).Clone();
        _icon.ToolTipText = editMode ? "Docky — edit mode" : "Docky";
    }

    private static DrawingIcon LoadAppIcon()
    {
        using var stream = Application.GetResourceStream(new Uri(AppIconUri))!.Stream;
        return new DrawingIcon(stream);
    }

    /// <summary>The app icon wrapped in an accent-colored glow and rim. Clearly "armed".</summary>
    private static DrawingIcon RenderEditIcon()
    {
        var accent = (Application.Current.Resources["AccentBrush"] as SolidColorBrush)?.Color
                     ?? Color.FromRgb(0x4F, 0xE3, 0xC1);

        const int canvas = 32;
        const double inset = 3;
        const double plate = canvas - 2 * inset;
        // Same corner ratio as the artwork (radius 246 on the 1240px plate).
        const double radius = plate * 246.0 / 1240.0;

        var image = new Image
        {
            Source = LoadAppIconFrame(canvas),
            Width = plate,
            Height = plate,
            Effect = new DropShadowEffect { Color = accent, BlurRadius = 7, ShadowDepth = 0, Opacity = 1 },
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);

        var rim = new System.Windows.Shapes.Rectangle
        {
            Width = plate,
            Height = plate,
            RadiusX = radius,
            RadiusY = radius,
            Stroke = new SolidColorBrush(accent),
            StrokeThickness = 1.5,
        };

        var root = new Canvas { Width = canvas, Height = canvas };
        Canvas.SetLeft(image, inset);
        Canvas.SetTop(image, inset);
        Canvas.SetLeft(rim, inset);
        Canvas.SetTop(rim, inset);
        root.Children.Add(image);
        root.Children.Add(rim);
        root.Measure(new Size(canvas, canvas));
        root.Arrange(new Rect(0, 0, canvas, canvas));
        root.UpdateLayout();

        var bitmap = new RenderTargetBitmap(canvas, canvas, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        return ToIcon(bitmap);
    }

    private static BitmapSource LoadAppIconFrame(int sizePx)
    {
        using var stream = Application.GetResourceStream(new Uri(AppIconUri))!.Stream;
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return decoder.Frames.OrderBy(f => f.PixelWidth).FirstOrDefault(f => f.PixelWidth >= sizePx)
               ?? decoder.Frames[^1];
    }

    /// <summary>Wraps a rendered bitmap in a single-entry ICO container (PNG payload, Vista+ format).</summary>
    private static DrawingIcon ToIcon(BitmapSource source)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var png = new MemoryStream();
        encoder.Save(png);

        using var ico = new MemoryStream();
        using (var writer = new BinaryWriter(ico, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write((ushort)0); writer.Write((ushort)1); writer.Write((ushort)1);
            writer.Write((byte)source.PixelWidth); writer.Write((byte)source.PixelHeight);
            writer.Write((byte)0); writer.Write((byte)0);
            writer.Write((ushort)1); writer.Write((ushort)32);
            writer.Write((uint)png.Length); writer.Write((uint)22);
            png.Position = 0;
            png.CopyTo(ico);
        }
        ico.Position = 0;
        return new DrawingIcon(ico);
    }

    // Disabled until each command's task wires it up (New dock: T1.7, Settings: T2.4).
    private static MenuItem Stub(string header) => new() { Header = header, IsEnabled = false };
}
