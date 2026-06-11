using Docky.Interop;

namespace Docky.Interop.Tests;

// Interop smoke tests: these exercise real display APIs and require a real Windows session.
public sealed class MonitorsTests
{
    [Fact]
    public void GetAll_ReturnsAtLeastOneMonitor_WithPlausibleGeometry()
    {
        var monitors = Monitors.GetAll();

        Assert.NotEmpty(monitors);
        Assert.Single(monitors, m => m.IsPrimary);
        Assert.All(monitors, m =>
        {
            Assert.StartsWith(@"\\.\", m.DeviceName);
            Assert.True(m.Bounds.Width > 0, $"Bounds width was {m.Bounds.Width}");
            Assert.True(m.WorkArea.Height > 0, $"Work-area height was {m.WorkArea.Height}");
        });
    }
}
