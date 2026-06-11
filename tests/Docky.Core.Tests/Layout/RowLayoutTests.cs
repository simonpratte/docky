using Docky.Core.Layout;

namespace Docky.Core.Tests.Layout;

public sealed class RowLayoutTests
{
    private static readonly double[] ThreeItems = [40, 40, 40];

    [Fact]
    public void Start_PacksFromLeft()
    {
        var placement = RowLayout.Solve(ThreeItems, 200, RowAlignment.Start);

        Assert.Equal([0, 40, 80], placement.Offsets);
        Assert.Equal(3, placement.VisibleCount);
        Assert.Equal(120, placement.ContentWidth);
    }

    [Fact]
    public void Center_SplitsFreeSpaceEvenly()
    {
        var placement = RowLayout.Solve(ThreeItems, 200, RowAlignment.Center);

        Assert.Equal([40, 80, 120], placement.Offsets); // (200-120)/2 = 40 lead-in
    }

    [Fact]
    public void End_PacksAgainstTheRightEdge()
    {
        var placement = RowLayout.Solve(ThreeItems, 200, RowAlignment.End);

        Assert.Equal([80, 120, 160], placement.Offsets);
    }

    [Fact]
    public void SpaceBetween_DistributesGapsBetweenItems()
    {
        var placement = RowLayout.Solve(ThreeItems, 200, RowAlignment.SpaceBetween);

        Assert.Equal([0, 80, 160], placement.Offsets); // 80 free / 2 gaps = 40 each
    }

    [Fact]
    public void SpaceBetween_SingleItem_BehavesLikeStart()
    {
        var placement = RowLayout.Solve([40.0], 200, RowAlignment.SpaceBetween);

        Assert.Equal([0.0], placement.Offsets);
    }

    [Fact]
    public void Overflow_HidesWholeItems_NeverPartials()
    {
        // 40+40+40 = 120 > 100; only two fit entirely.
        var placement = RowLayout.Solve(ThreeItems, 100, RowAlignment.Start);

        Assert.Equal(2, placement.VisibleCount);
        Assert.Equal(80, placement.ContentWidth);
    }

    [Fact]
    public void Overflow_AlignmentAppliesToVisibleSubset()
    {
        var placement = RowLayout.Solve(ThreeItems, 100, RowAlignment.Center);

        Assert.Equal([10, 50], placement.Offsets); // (100-80)/2 = 10 lead-in
    }

    [Fact]
    public void ExactFit_ShowsEverything()
    {
        var placement = RowLayout.Solve(ThreeItems, 120, RowAlignment.SpaceBetween);

        Assert.Equal(3, placement.VisibleCount);
        Assert.Equal([0, 40, 80], placement.Offsets); // no free space, no gaps
    }

    [Fact]
    public void InfiniteAvailable_AutoFitMeasure_ShowsAllAtStart()
    {
        var placement = RowLayout.Solve(ThreeItems, double.PositiveInfinity, RowAlignment.Center);

        Assert.Equal(3, placement.VisibleCount);
        Assert.Equal([0, 40, 80], placement.Offsets);
    }
}
