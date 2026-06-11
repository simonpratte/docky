using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Docky.App.Icons;

internal static class IconDecoding
{
    /// <summary>Decodes .ico/.png bytes and returns the frame best matching the wanted size, frozen.</summary>
    public static ImageSource? DecodeBestFrame(byte[] bytes, int sizePx)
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
