using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>A decoded 32-bpp premultiplied-BGRA bitmap, UI-framework agnostic.</summary>
public readonly record struct IconBitmap(int Width, int Height, int Stride, byte[] PixelsBgra);

/// <summary>Shell icon extraction via IShellItemImageFactory (FR-9).</summary>
public static class ShellIcons
{
    private const int SiigbfBiggerSizeOk = 0x1;
    private const int SiigbfIconOnly = 0x4;
    private const uint DibRgbColors = 0;

    /// <summary>
    /// Returns the shell icon for any path (exe, lnk, file, folder) at roughly the requested
    /// pixel size, or null if the shell can't produce one. Safe to call from any thread.
    /// </summary>
    public static IconBitmap? GetIcon(string path, int size)
    {
        var riid = typeof(IShellItemImageFactory).GUID;
        IShellItemImageFactory factory;
        try
        {
            factory = (IShellItemImageFactory)SHCreateItemFromParsingName(path, 0, ref riid);
        }
        catch (Exception ex) when (ex is COMException or FileNotFoundException or DirectoryNotFoundException or ArgumentException)
        {
            return null;
        }

        var hBitmap = nint.Zero;
        try
        {
            factory.GetImage(new NativeSize { Cx = size, Cy = size }, SiigbfIconOnly | SiigbfBiggerSizeOk, out hBitmap);
            return hBitmap == 0 ? null : CopyPixels(hBitmap);
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (hBitmap != 0)
            {
                _ = DeleteObject(hBitmap);
            }
            _ = Marshal.ReleaseComObject(factory);
        }
    }

    private static IconBitmap? CopyPixels(nint hBitmap)
    {
        var hdc = GetDC(0);
        try
        {
            var info = new BitmapInfoHeader { Size = (uint)Marshal.SizeOf<BitmapInfoHeader>() };
            if (GetDIBits(hdc, hBitmap, 0, 0, null, ref info, DibRgbColors) == 0)
            {
                return null;
            }

            var width = info.Width;
            var height = Math.Abs(info.Height);
            if (width <= 0 || height <= 0)
            {
                return null;
            }

            var pixels = new byte[width * height * 4];
            info.Height = -height; // negative = top-down row order, matching WPF expectations
            info.BitCount = 32;
            info.Compression = 0;  // BI_RGB
            info.SizeImage = 0;
            if (GetDIBits(hdc, hBitmap, 0, (uint)height, pixels, ref info, DibRgbColors) == 0)
            {
                return null;
            }

            // The shell hands back STRAIGHT-alpha DIBs (verified: edge pixels carry color
            // channels greater than their alpha). Premultiply for Pbgra32 consumers, or
            // anti-aliased edges render too bright — white dots on rounded icon corners.
            for (var i = 0; i < pixels.Length; i += 4)
            {
                var alpha = pixels[i + 3];
                if (alpha == 255)
                {
                    continue;
                }
                pixels[i] = (byte)(pixels[i] * alpha / 255);
                pixels[i + 1] = (byte)(pixels[i + 1] * alpha / 255);
                pixels[i + 2] = (byte)(pixels[i + 2] * alpha / 255);
            }

            return new IconBitmap(width, height, width * 4, pixels);
        }
        finally
        {
            _ = ReleaseDC(0, hdc);
        }
    }

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        void GetImage(NativeSize size, int flags, out nint phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Cx;
        public int Cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    [return: MarshalAs(UnmanagedType.Interface)]
    private static extern object SHCreateItemFromParsingName(string pszPath, nint pbc, ref Guid riid);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(nint hdc, nint hbm, uint start, uint cLines, byte[]? lpvBits, ref BitmapInfoHeader lpbmi, uint usage);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint ho);

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint hWnd, nint hDC);
}
