using Docky.Interop;

namespace Docky.App.Docks;

/// <summary>
/// A display monitor with its own DPI scale (FR-5). DipWorkArea is the work-area SIZE
/// in that monitor's DIP space — valid for within-monitor math (offsets, percentages)
/// only. Cross-monitor geometry (which monitor is the window on, distances) must use
/// the pixel rects: DIPs of different-scale monitors are not one coordinate space.
/// </summary>
internal sealed record DipMonitor(
    string Device,
    Monitors.PxRect PxBounds,
    Monitors.PxRect PxWorkArea,
    bool IsPrimary,
    double Scale)
{
    public double DipWorkAreaWidth => PxWorkArea.Width / Scale;
    public double DipWorkAreaHeight => PxWorkArea.Height / Scale;
}

internal static class MonitorLayout
{
    public static IReadOnlyList<DipMonitor> GetAll() =>
        Monitors.GetAll()
            .Select(m => new DipMonitor(m.DeviceName, m.Bounds, m.WorkArea, m.IsPrimary, m.Scale))
            .ToList();

    public static DipMonitor Primary(IReadOnlyList<DipMonitor> monitors) =>
        monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];

    public static DipMonitor? ByDevice(IReadOnlyList<DipMonitor> monitors, string device) =>
        monitors.FirstOrDefault(m => string.Equals(m.Device, device, StringComparison.OrdinalIgnoreCase));

    /// <summary>The monitor whose pixel bounds contain the point, else the nearest one.</summary>
    public static DipMonitor ContainingPx(IReadOnlyList<DipMonitor> monitors, double x, double y) =>
        monitors.FirstOrDefault(m =>
            x >= m.PxBounds.Left && x < m.PxBounds.Right && y >= m.PxBounds.Top && y < m.PxBounds.Bottom)
        ?? monitors.OrderBy(m => DistanceSquared(m.PxBounds, x, y)).First();

    private static double DistanceSquared(Monitors.PxRect rect, double x, double y)
    {
        var dx = Math.Max(Math.Max(rect.Left - x, x - rect.Right), 0);
        var dy = Math.Max(Math.Max(rect.Top - y, y - rect.Bottom), 0);
        return dx * dx + dy * dy;
    }
}
