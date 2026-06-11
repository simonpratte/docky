namespace Docky.Core.Layout;

/// <summary>Item alignment along a dock's main axis when it is longer than its content (FR-4).</summary>
public enum RowAlignment
{
    Start,
    Center,
    End,
    SpaceBetween,
}

public readonly record struct RowPlacement(IReadOnlyList<double> Offsets, int VisibleCount, double ContentWidth);

/// <summary>Pure main-axis layout for dock rows (FR-4). The panel layer feeds it DIPs.</summary>
public static class RowLayout
{
    private const double FitTolerance = 0.5;

    /// <summary>
    /// Places items of the given widths inside <paramref name="available"/>. Items stay
    /// whole: the first one that doesn't fully fit, and everything after it, is hidden
    /// (the overflow decision: clip whole items, indicator shown by the caller).
    /// Alignment distributes whatever space is left over.
    /// </summary>
    public static RowPlacement Solve(IReadOnlyList<double> widths, double available, RowAlignment alignment)
    {
        var visible = 0;
        double content = 0;
        foreach (var width in widths)
        {
            if (content + width > available + FitTolerance)
            {
                break;
            }
            content += width;
            visible++;
        }

        // Infinite available = measuring an auto-fit dock: everything fits, nothing to distribute.
        var free = double.IsInfinity(available) ? 0 : Math.Max(0, available - content);
        var gap = alignment == RowAlignment.SpaceBetween && visible > 1 ? free / (visible - 1) : 0;
        var x = alignment switch
        {
            RowAlignment.Center => free / 2,
            RowAlignment.End => free,
            _ => 0.0,
        };

        var offsets = new double[visible];
        for (var i = 0; i < visible; i++)
        {
            offsets[i] = x;
            x += widths[i] + gap;
        }
        return new RowPlacement(offsets, visible, content);
    }
}
