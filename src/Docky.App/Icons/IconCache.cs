using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Docky.Core.Configuration;
using Docky.Interop;

namespace Docky.App.Icons;

/// <summary>
/// Loads icons for dock items off the UI thread and caches them for the app's lifetime.
/// Returned ImageSources are frozen, so they are safe to share across threads and items.
/// </summary>
public static class IconCache
{
    private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new();

    // Shell icons only exist at standard sizes; asking for an in-between size yields an
    // upscaled (jagged) bitmap. Always fetch the next standard size up and let WPF's
    // HighQuality scaler downsample — downscaling antialiases, upscaling aliases.
    private static readonly int[] StandardSizes = [16, 24, 32, 48, 64, 96, 128, 256];

    public static async Task<ImageSource?> GetAsync(DockItem item, int sizePx)
    {
        sizePx = StandardSizes.FirstOrDefault(s => s >= sizePx, 256);
        var path = string.IsNullOrEmpty(item.CustomIconPath) ? item.Target : item.CustomIconPath;
        var key = $"{sizePx}|{path}";
        if (Cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var icon = !string.IsNullOrEmpty(item.CustomIconPath)
            ? await Task.Run(() => LoadImageFile(path))
            : item.Type == DockItemType.Url
                ? await FaviconCache.GetAsync(item.Target, sizePx)
                : await Task.Run(() => LoadFileIcon(path, sizePx));
        Cache[key] = icon;
        return icon;
    }

    private static ImageSource? LoadFileIcon(string path, int sizePx)
    {
        // .url internet shortcuts (e.g. Steam games) carry their icon as an IconFile= entry
        // that IShellItemImageFactory won't resolve — it returns the generic page icon.
        if (path.EndsWith(".url", StringComparison.OrdinalIgnoreCase)
            && TryGetUrlShortcutIcon(path, sizePx) is { } shortcutIcon)
        {
            return shortcutIcon;
        }
        return LoadShellIcon(path, sizePx);
    }

    private static ImageSource? TryGetUrlShortcutIcon(string path, int sizePx)
    {
        try
        {
            foreach (var line in File.ReadLines(path))
            {
                if (!line.StartsWith("IconFile=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var iconPath = line["IconFile=".Length..].Trim();
                return iconPath.Length > 0 && File.Exists(iconPath)
                    ? IconDecoding.DecodeBestFrame(File.ReadAllBytes(iconPath), sizePx)
                    : null;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return null;
    }

    private static ImageSource? LoadShellIcon(string path, int sizePx)
    {
        if (ShellIcons.GetIcon(path, sizePx) is not { } bitmap)
        {
            return null;
        }

        var source = BitmapSource.Create(
            bitmap.Width, bitmap.Height, 96, 96,
            PixelFormats.Pbgra32, null, bitmap.PixelsBgra, bitmap.Stride);
        source.Freeze();
        return source;
    }

    private static ImageSource? LoadImageFile(string path)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
