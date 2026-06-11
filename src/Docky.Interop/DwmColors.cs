using System.Runtime.InteropServices;

namespace Docky.Interop;

public static partial class DwmColors
{
    /// <summary>The user's Windows accent (colorization) color as 0xAARRGGBB, or null if unavailable.</summary>
    public static uint? GetColorizationColor()
    {
        return DwmGetColorizationColor(out var color, out _) == 0 ? color : null;
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetColorizationColor(out uint pcrColorization, [MarshalAs(UnmanagedType.Bool)] out bool pfOpaqueBlend);
}
