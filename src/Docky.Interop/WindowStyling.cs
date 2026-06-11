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

    /// <summary>
    /// Brings a window to the foreground. Popups (context menus) opened by no-activate
    /// dock windows need this, or outside clicks on other apps never dismiss them.
    /// The robust foreground workaround for click-to-focus arrives with T3.4.
    /// </summary>
    public static void ActivateWindow(nint hwnd) => SetForegroundWindow(hwnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindowLongPtrW(nint hWnd, int nIndex);

    [LibraryImport("user32.dll")]
    private static partial nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);
}
