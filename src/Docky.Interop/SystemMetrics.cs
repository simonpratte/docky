using System.Runtime.InteropServices;

namespace Docky.Interop;

public static partial class SystemMetrics
{
    private const int SmCxSmIcon = 49;

    /// <summary>The system small-icon width in pixels (what the tray renders), DPI-scaled.</summary>
    public static int SmallIconSize()
    {
        var size = GetSystemMetrics(SmCxSmIcon);
        return size > 0 ? size : 16;
    }

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetrics(int nIndex);
}
