using System.IO;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Docky.App.Icons;

/// <summary>
/// Fetches site favicons for URL items (FR-9) — Docky's only permitted network call
/// (SPEC §13). Raw bytes are cached on disk per host; decode failures and offline
/// fetches return null so the UI falls back to the themed glyph.
/// </summary>
public static class FaviconCache
{
    // Some hosts (e.g. wikipedia.org) reject requests without a User-Agent.
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Docky/0.1");
        return client;
    }

    public static async Task<ImageSource?> GetAsync(string url, int sizePx)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            return null;
        }

        var cachePath = Path.Combine(AppPaths.IconCacheDir, uri.Host + ".ico");
        byte[] bytes;
        if (File.Exists(cachePath))
        {
            bytes = await File.ReadAllBytesAsync(cachePath);
        }
        else
        {
            try
            {
                bytes = await Http.GetByteArrayAsync(new Uri($"{uri.Scheme}://{uri.Host}/favicon.ico"));
                Directory.CreateDirectory(AppPaths.IconCacheDir);
                await File.WriteAllBytesAsync(cachePath, bytes);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UriFormatException)
            {
                return null;
            }
        }

        return DecodeBestFrame(bytes, sizePx);
    }

    private static ImageSource? DecodeBestFrame(byte[] bytes, int sizePx)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var frame = decoder.Frames
                .OrderBy(f => f.PixelWidth < sizePx ? 1 : 0) // prefer frames we can shrink, not stretch
                .ThenBy(f => Math.Abs(f.PixelWidth - sizePx))
                .First();
            frame.Freeze();
            return frame;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException or ArgumentException)
        {
            return null;
        }
    }
}
