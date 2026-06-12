using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>Window-message constants and lParam marshalling for WndProc hooks.</summary>
public static class WindowMessages
{
    /// <summary>Sent during a modal move loop; lParam points to the proposed RECT in screen pixels.</summary>
    public const int WmMoving = 0x0216;

    /// <summary>Sent once when a modal move/size loop begins.</summary>
    public const int WmEnterSizeMove = 0x0231;

    /// <summary>Sent once when a modal move/size loop ends.</summary>
    public const int WmExitSizeMove = 0x0232;

    /// <summary>
    /// Sent when the window's effective DPI changes (monitor rescaled, or the window
    /// crossed to a different-DPI monitor); lParam points to the suggested new RECT.
    /// </summary>
    public const int WmDpiChanged = 0x02E0;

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
