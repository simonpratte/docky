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
    /// When another process holds the foreground, the foreground lock refuses a plain
    /// SetForegroundWindow (symptom: the first right-click on a covered dock raises it
    /// but its menu instantly dismisses). Briefly attaching to the foreground thread's
    /// input queue shares its foreground permission, making the first attempt stick.
    /// </summary>
    public static bool ActivateWindow(nint hwnd)
    {
        if (SetForegroundWindow(hwnd))
        {
            return true;
        }

        var foreground = GetForegroundWindow();
        if (foreground == 0)
        {
            return false;
        }

        var foregroundThread = GetWindowThreadProcessId(foreground, 0);
        var currentThread = GetCurrentThreadId();
        if (foregroundThread == 0 || foregroundThread == currentThread
            || !AttachThreadInput(currentThread, foregroundThread, true))
        {
            return false;
        }
        try
        {
            return SetForegroundWindow(hwnd);
        }
        finally
        {
            _ = AttachThreadInput(currentThread, foregroundThread, false);
        }
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint hWnd, nint lpdwProcessId);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachThreadInput(uint idAttach, uint idAttachTo, [MarshalAs(UnmanagedType.Bool)] bool fAttach);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindowLongPtrW(nint hWnd, int nIndex);

    [LibraryImport("user32.dll")]
    private static partial nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);
}
