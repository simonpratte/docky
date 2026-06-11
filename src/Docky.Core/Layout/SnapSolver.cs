namespace Docky.Core.Layout;

/// <summary>Axis-aligned rectangle in DIPs. Core-side stand-in for WPF's Rect (SPEC §13).</summary>
public readonly record struct RectD(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
    public double CenterX => Left + Width / 2;
}

/// <summary>Pure geometry for drag snapping (FR-2). The window layer feeds it DIP rects.</summary>
public static class SnapSolver
{
    /// <summary>
    /// Snaps each axis independently to the nearest candidate within <paramref name="threshold"/>:
    /// work-area edges, the work-area's horizontal center (the canonical dock position),
    /// and other docks' edges (abutting or aligned). Axes without a candidate pass through.
    /// </summary>
    public static (double Left, double Top) Snap(
        RectD window, RectD workArea, IReadOnlyList<RectD> otherDocks, double threshold)
    {
        var bestX = (Distance: double.PositiveInfinity, Left: window.Left);
        var bestY = (Distance: double.PositiveInfinity, Top: window.Top);

        void X(double currentEdge, double targetEdge)
        {
            var distance = Math.Abs(currentEdge - targetEdge);
            if (distance < bestX.Distance)
            {
                bestX = (distance, window.Left + (targetEdge - currentEdge));
            }
        }

        void Y(double currentEdge, double targetEdge)
        {
            var distance = Math.Abs(currentEdge - targetEdge);
            if (distance < bestY.Distance)
            {
                bestY = (distance, window.Top + (targetEdge - currentEdge));
            }
        }

        X(window.Left, workArea.Left);
        X(window.Right, workArea.Right);
        X(window.CenterX, workArea.CenterX);
        Y(window.Top, workArea.Top);
        Y(window.Bottom, workArea.Bottom);

        foreach (var other in otherDocks)
        {
            X(window.Left, other.Right);
            X(window.Right, other.Left);
            X(window.Left, other.Left);
            X(window.Right, other.Right);
            Y(window.Top, other.Bottom);
            Y(window.Bottom, other.Top);
            Y(window.Top, other.Top);
            Y(window.Bottom, other.Bottom);
        }

        return (bestX.Distance <= threshold ? bestX.Left : window.Left,
                bestY.Distance <= threshold ? bestY.Top : window.Top);
    }
}
