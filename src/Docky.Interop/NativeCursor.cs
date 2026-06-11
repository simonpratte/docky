using System.Runtime.InteropServices;

namespace Docky.Interop;

public static partial class NativeCursor
{
    /// <summary>The cursor position in screen pixels, or (0,0) if unavailable.</summary>
    public static (int X, int Y) GetPosition() =>
        GetCursorPos(out var point) ? (point.X, point.Y) : (0, 0);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
