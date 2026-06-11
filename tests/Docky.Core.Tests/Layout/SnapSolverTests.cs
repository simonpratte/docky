using Docky.Core.Layout;

namespace Docky.Core.Tests.Layout;

public sealed class SnapSolverTests
{
    // A 2560x1392 work area (1440p with a 48px taskbar) and a 300x80 dock.
    private static readonly RectD Work = new(0, 0, 2560, 1392);
    private const double Threshold = 12;

    private static RectD Dock(double left, double top) => new(left, top, 300, 80);

    [Fact]
    public void Snap_LeftEdgeWithinThreshold_SnapsFlush()
    {
        var (left, top) = SnapSolver.Snap(Dock(8, 500), Work, [], Threshold);

        Assert.Equal(0, left);
        Assert.Equal(500, top); // vertical axis untouched: no candidate in range
    }

    [Fact]
    public void Snap_BeyondThreshold_DoesNotMove()
    {
        var (left, top) = SnapSolver.Snap(Dock(13, 500), Work, [], Threshold);

        Assert.Equal(13, left);
        Assert.Equal(500, top);
    }

    [Fact]
    public void Snap_RightAndBottomEdges_SnapTogether()
    {
        // Right edge at 2553 (7 from work right), bottom at 1385 (7 from work bottom).
        var (left, top) = SnapSolver.Snap(Dock(2253, 1305), Work, [], Threshold);

        Assert.Equal(2260, left); // 2560 - 300
        Assert.Equal(1312, top);  // 1392 - 80
    }

    [Fact]
    public void Snap_NearHorizontalCenter_SnapsToCenter()
    {
        // Work center X = 1280; dock center at 1285.
        var (left, _) = SnapSolver.Snap(Dock(1135, 500), Work, [], Threshold);

        Assert.Equal(1130, left); // centered: 1280 - 150
    }

    [Fact]
    public void Snap_PicksNearestCandidate()
    {
        var other = new RectD(8, 500, 100, 80);

        // Work-left is 5 away, the other dock's left edge is 3 away: nearest wins.
        var (left, _) = SnapSolver.Snap(Dock(5, 575), Work, [other], Threshold);

        Assert.Equal(8, left);
    }

    [Fact]
    public void Snap_AbutsAnotherDock()
    {
        var other = new RectD(1000, 500, 200, 80);

        // Left edge 6 from the other's right (1200); top 5 from the other's bottom (580).
        var (left, top) = SnapSolver.Snap(Dock(1206, 575), Work, [other], Threshold);

        Assert.Equal(1200, left);
        Assert.Equal(580, top);
    }

    [Fact]
    public void Snap_AlignsEdgesWithAnotherDock()
    {
        var other = new RectD(1000, 300, 200, 80);

        // Left edges 5 apart, tops 4 apart: both align.
        var (left, top) = SnapSolver.Snap(Dock(1005, 304), Work, [other], Threshold);

        Assert.Equal(1000, left);
        Assert.Equal(300, top);
    }
}
