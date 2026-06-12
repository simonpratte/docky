using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Docky.Interop;

/// <summary>Display-monitor enumeration (EnumDisplayMonitors + GetMonitorInfoW). Pixels, not DIPs.</summary>
public static partial class Monitors
{
    private const uint MonitorInfoFPrimary = 0x1;

    public readonly record struct PxRect(int Left, int Top, int Right, int Bottom)
    {
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    /// <param name="Dpi">Effective DPI of the monitor (user scale included); 96 = 100%.</param>
    public sealed record MonitorInfo(string DeviceName, PxRect Bounds, PxRect WorkArea, bool IsPrimary, uint Dpi)
    {
        public double Scale => Dpi / 96.0;
    }

    public static unsafe IReadOnlyList<MonitorInfo> GetAll()
    {
        var results = new List<MonitorInfo>();
        var handle = GCHandle.Alloc(results);
        try
        {
            _ = EnumDisplayMonitors(0, 0, &EnumCallback, GCHandle.ToIntPtr(handle));
        }
        finally
        {
            handle.Free();
        }
        return results;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int EnumCallback(nint hMonitor, nint hdc, nint lprcMonitor, nint dwData)
    {
        var info = new MONITORINFOEXW { cbSize = (uint)sizeof(MONITORINFOEXW) };
        if (GetMonitorInfoW(hMonitor, &info))
        {
            var device = new string(info.szDevice); // stops at the buffer's null terminator

            // MDT_EFFECTIVE_DPI (0): the scale factor the user set for this display (FR-5).
            uint dpiX, dpiY;
            if (GetDpiForMonitor(hMonitor, 0, &dpiX, &dpiY) != 0)
            {
                dpiX = 96;
            }

            var results = (List<MonitorInfo>)GCHandle.FromIntPtr(dwData).Target!;
            results.Add(new MonitorInfo(
                device,
                ToPxRect(info.rcMonitor),
                ToPxRect(info.rcWork),
                (info.dwFlags & MonitorInfoFPrimary) != 0,
                dpiX));
        }
        return 1; // continue enumeration
    }

    private static PxRect ToPxRect(RECT r) => new(r.Left, r.Top, r.Right, r.Bottom);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct MONITORINFOEXW
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        public fixed char szDevice[32]; // CCHDEVICENAME
    }

    [LibraryImport("user32.dll")]
    private static unsafe partial int EnumDisplayMonitors(
        nint hdc, nint lprcClip, delegate* unmanaged[Stdcall]<nint, nint, nint, nint, int> lpfnEnum, nint dwData);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool GetMonitorInfoW(nint hMonitor, MONITORINFOEXW* lpmi);

    // Returns an HRESULT; S_OK = 0. Win 8.1+ (we target Win10 1809+, SPEC §2).
    [LibraryImport("shcore.dll")]
    private static unsafe partial int GetDpiForMonitor(nint hmonitor, int dpiType, uint* dpiX, uint* dpiY);
}
