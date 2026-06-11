using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>Window-message constants and lParam marshalling for WndProc hooks.</summary>
public static class WindowMessages
{
    /// <summary>Sent during a modal move loop; lParam points to the proposed RECT in screen pixels.</summary>
    public const int WmMoving = 0x0216;

    public static (int Left, int Top, int Right, int Bottom) ReadRect(nint lParam)
    {
        var rect = Marshal.PtrToStructure<RECT>(lParam);
        return (rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    public static void WriteRect(nint lParam, int left, int top, int right, int bottom)
    {
        Marshal.StructureToPtr(new RECT { Left = left, Top = top, Right = right, Bottom = bottom }, lParam, fDeleteOld: false);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
