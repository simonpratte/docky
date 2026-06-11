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

    public static async Task<ImageSource?> GetAsync(DockItem item, int sizePx)
    {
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
                : await Task.Run(() => LoadShellIcon(path, sizePx));
        Cache[key] = icon;
        return icon;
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
