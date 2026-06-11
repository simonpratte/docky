using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>Win32 extended-style tweaks for dock windows.</summary>
public static partial class WindowStyling
{
    private const int GwlExStyle = -20;
    private const nint WsExToolWindow = 0x00000080;   // excluded from Alt-Tab
    private const nint WsExNoActivate = 0x08000000;   // never takes foreground focus on click

    /// <summary>
    /// Makes a dock window invisible to Alt-Tab and incapable of stealing focus (FR-27).
    /// Call after the HWND exists (WPF: OnSourceInitialized).
    /// </summary>
    public static void MakeUnfocusableToolWindow(nint hwnd)
    {
        var exStyle = GetWindowLongPtrW(hwnd, GwlExStyle);
        _ = SetWindowLongPtrW(hwnd, GwlExStyle, exStyle | WsExToolWindow | WsExNoActivate);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetWindowLongPtrW(nint hWnd, int nIndex);

    [LibraryImport("user32.dll")]
    private static partial nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);
}
