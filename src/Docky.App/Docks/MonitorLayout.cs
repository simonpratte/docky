using System.Windows;
using Docky.Interop;

namespace Docky.App.Docks;

/// <summary>A display monitor in WPF DIPs (system-DPI scale; per-monitor DPI is T1.8).</summary>
internal sealed record DipMonitor(string Device, Rect Bounds, Rect WorkArea, bool IsPrimary);

internal static class MonitorLayout
{
    public static IReadOnlyList<DipMonitor> GetAll(double dpiScale) =>
        Monitors.GetAll()
            .Select(m => new DipMonitor(
                m.DeviceName, ToDip(m.Bounds, dpiScale), ToDip(m.WorkArea, dpiScale), m.IsPrimary))
            .ToList();

    public static DipMonitor Primary(IReadOnlyList<DipMonitor> monitors) =>
        monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];

    public static DipMonitor? ByDevice(IReadOnlyList<DipMonitor> monitors, string device) =>
        monitors.FirstOrDefault(m => string.Equals(m.Device, device, StringComparison.OrdinalIgnoreCase));

    /// <summary>The monitor whose bounds contain the point, else the one nearest to it.</summary>
    public static DipMonitor Containing(IReadOnlyList<DipMonitor> monitors, Point point) =>
        monitors.FirstOrDefault(m => m.Bounds.Contains(point))
        ?? monitors.OrderBy(m => DistanceSquared(m.Bounds, point)).First();

    private static double DistanceSquared(Rect rect, Point p)
    {
        var dx = Math.Max(Math.Max(rect.Left - p.X, p.X - rect.Right), 0);
        var dy = Math.Max(Math.Max(rect.Top - p.Y, p.Y - rect.Bottom), 0);
        return dx * dx + dy * dy;
    }

    private static Rect ToDip(Monitors.PxRect r, double scale) =>
        new(r.Left / scale, r.Top / scale, r.Width / scale, r.Height / scale);
}
