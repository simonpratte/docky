using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>Shell verbs that plain Process.Start cannot invoke.</summary>
public static class ShellOperations
{
    private const int SeeMaskInvokeIdList = 0x0000000C;
    private const int SwShow = 5;

    /// <summary>
    /// Opens the Explorer "Properties" dialog for a file or folder. Must be called from
    /// a thread that pumps messages (the WPF UI thread qualifies) or the dialog dies.
    /// </summary>
    public static bool ShowProperties(string path)
    {
        var info = new ShellExecuteInfo
        {
            Size = Marshal.SizeOf<ShellExecuteInfo>(),
            Mask = SeeMaskInvokeIdList,
            Verb = "properties",
            File = path,
            Show = SwShow,
        };
        return ShellExecuteExW(ref info);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellExecuteInfo
    {
        public int Size;
        public uint Mask;
        public nint Hwnd;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Verb;
        [MarshalAs(UnmanagedType.LPWStr)] public string? File;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Parameters;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Directory;
        public int Show;
        public nint InstApp;
        public nint IdList;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Class;
        public nint KeyClass;
        public uint HotKey;
        public nint IconOrMonitor;
        public nint Process;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ShellExecuteExW(ref ShellExecuteInfo info);
}
