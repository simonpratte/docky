using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>
/// Window placement in raw screen pixels. Under per-monitor DPI (FR-5), WPF's
/// Left/Top are only meaningful within one monitor's DPI space — cross-monitor
/// positioning has to happen in pixels.
/// </summary>
public static partial class WindowGeometry
{
    public readonly record struct PxBounds(int Left, int Top, int Width, int Height);

    public static PxBounds? GetBounds(nint hwnd) =>
        GetWindowRect(hwnd, out var r)
            ? new PxBounds(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top)
            : null;

    /// <summary>Moves without resizing; the size is re-asserted from the current rect.</summary>
    public static void SetPosition(nint hwnd, int x, int y)
    {
        if (GetWindowRect(hwnd, out var r))
        {
            _ = MoveWindow(hwnd, x, y, r.Right - r.Left, r.Bottom - r.Top, bRepaint: true);
        }
    }

    /// <summary>Moves and resizes in one call (e.g. applying WM_DPICHANGED's suggested rect).</summary>
    public static void SetBounds(nint hwnd, int x, int y, int width, int height) =>
        _ = MoveWindow(hwnd, x, y, width, height, bRepaint: true);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint hWnd, out RECT lpRect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool MoveWindow(
        nint hWnd, int x, int y, int nWidth, int nHeight, [MarshalAs(UnmanagedType.Bool)] bool bRepaint);
}
