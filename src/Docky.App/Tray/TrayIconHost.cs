using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Docky.Interop;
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
    private readonly ContextMenu _menu;
    private readonly DrawingIcon _normalIcon;
    private readonly DrawingIcon _editIcon;
    private MenuItem? _editModeItem;

    public TrayIconHost(
        Action onNewDock,
        Action<bool> onEditModeChanged,
        Action<bool> onPauseChanged,
        bool snapToEdges,
        Action<bool> onSnapChanged)
    {
        // Render at the size the tray actually displays; letting the shell rescale a
        // 32px icon blurs away exactly the rim/glow the edit state relies on.
        var size = SystemMetrics.SmallIconSize();
        _normalIcon = LoadAppIcon(size);
        _editIcon = RenderEditIcon(size);

        // The menu is deliberately NOT assigned to TaskbarIcon.ContextMenu: H.NotifyIcon's
        // own ShowContextMenu activates a window AFTER opening, and on the menu's first-ever
        // open (not loaded yet) it targets the tray's message window instead of the menu —
        // the popup treats that as an outside activation and instantly dismisses.
        _menu = BuildMenu(onNewDock, onEditModeChanged, onPauseChanged, snapToEdges, onSnapChanged);

        _icon = new TaskbarIcon
        {
            ToolTipText = "Docky",
            Icon = (DrawingIcon)_normalIcon.Clone(),
        };

        // Left-clicking the tray icon toggles edit mode (drives the menu checkbox, which fires the callback).
        _icon.TrayLeftMouseUp += (_, _) =>
        {
            if (_editModeItem is not null)
            {
                _editModeItem.IsChecked = !_editModeItem.IsChecked;
            }
        };
        // Let the shell draw the tooltip. H.NotifyIcon's custom tooltip is a WPF popup that
        // Windows requests ~1s into a hover (NIN_POPUPOPEN) — opening it steals capture from
        // an open context menu and dismisses it.
        _icon.TrayIcon.UseStandardTooltip = true;
        _icon.TrayRightMouseUp += (_, _) => OpenMenu();
        _icon.ForceCreate();
    }

    private void OpenMenu()
    {
        // Foreground BEFORE opening (tray-menu rule). SetForegroundWindow fails for
        // hidden windows, so anchor on a visible window of ours (the dock — the same
        // owner pattern its own menus use), falling back to the tray's message window.
        var anchor = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsVisible);
        _ = WindowStyling.ActivateWindow(anchor is not null
            ? new WindowInteropHelper(anchor).Handle
            : _icon.TrayIcon.WindowHandle);

        _menu.Placement = PlacementMode.MousePoint;
        _menu.IsOpen = true;
    }

    public void Dispose()
    {
        _icon.Dispose();
        _normalIcon.Dispose();
        _editIcon.Dispose();
    }

    private ContextMenu BuildMenu(
        Action onNewDock,
        Action<bool> onEditModeChanged,
        Action<bool> onPauseChanged,
        bool snapToEdges,
        Action<bool> onSnapChanged)
    {
        var menu = new ContextMenu();
        var newDock = new MenuItem { Header = "New dock" };
        newDock.Click += (_, _) =>
        {
            // A fresh dock is for arranging: flip the global edit toggle on first
            // (SPEC §5 "spawns in edit mode"), then spawn so it inherits the mode.
            if (_editModeItem is not null)
            {
                _editModeItem.IsChecked = true;
            }
            onNewDock();
        };
        menu.Items.Add(newDock);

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

        var snap = new MenuItem { Header = "Snap to edges", IsCheckable = true, IsChecked = snapToEdges };
        snap.Checked += (_, _) => onSnapChanged(true);
        snap.Unchecked += (_, _) => onSnapChanged(false);
        menu.Items.Add(snap);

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

    private static DrawingIcon LoadAppIcon(int sizePx)
    {
        using var stream = Application.GetResourceStream(new Uri(AppIconUri))!.Stream;
        return new DrawingIcon(stream, sizePx, sizePx);
    }

    /// <summary>The app icon washed and ringed in the accent color. Clearly "armed".</summary>
    private static DrawingIcon RenderEditIcon(int sizePx)
    {
        var accent = (Application.Current.Resources["AccentBrush"] as SolidColorBrush)?.Color
                     ?? Color.FromRgb(0x4F, 0xE3, 0xC1);
        // Accents are often dark (this machine's is #AD0000); push to full brightness
        // or the glow disappears against a dark taskbar.
        var glow = Brighten(accent);

        var scale = sizePx / 16.0;
        var inset = 2 * scale;
        var plate = sizePx - 2 * inset;
        // Same corner ratio as the artwork (radius 246 on the 1240px plate).
        var radius = plate * 246.0 / 1240.0;
        var plateRect = new Rect(inset, inset, plate, plate);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(LoadAppIconFrame(sizePx), plateRect);

            // Wash the plate so the whole icon reads "armed", not just its border.
            dc.PushClip(new RectangleGeometry(plateRect, radius, radius));
            dc.DrawRectangle(Solid(glow, 0x4D), null, plateRect);
            dc.Pop();

            // Layered strokes fake a glow that survives 16px rendering, where a real
            // blur effect washes out to nothing.
            dc.DrawRoundedRectangle(null, new Pen(Solid(glow, 0x32), 4.0 * scale), plateRect, radius, radius);
            dc.DrawRoundedRectangle(null, new Pen(Solid(glow, 0x6E), 2.5 * scale), plateRect, radius, radius);
            dc.DrawRoundedRectangle(null, new Pen(Solid(glow, 0xFF), 1.2 * scale), plateRect, radius, radius);
        }

        var bitmap = new RenderTargetBitmap(sizePx, sizePx, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return ToIcon(bitmap);
    }

    private static SolidColorBrush Solid(Color color, byte alpha) =>
        new(Color.FromArgb(alpha, color.R, color.G, color.B));

    /// <summary>Scales a color to full brightness, preserving hue and saturation.</summary>
    private static Color Brighten(Color color)
    {
        var max = Math.Max(color.R, Math.Max(color.G, color.B));
        if (max == 0)
        {
            return Color.FromRgb(0xFF, 0xFF, 0xFF);
        }
        var factor = 255.0 / max;
        return Color.FromRgb(
            (byte)Math.Min(255, color.R * factor),
            (byte)Math.Min(255, color.G * factor),
            (byte)Math.Min(255, color.B * factor));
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
