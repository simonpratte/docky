using System.Windows;
using System.Windows.Controls;
using Docky.Core.Layout;

namespace Docky.App.Docks;

/// <summary>
/// Horizontal items panel honoring <see cref="RowAlignment"/>. Children that don't fully
/// fit are arranged beyond the host's clip — whole-item clipping per the FR-4 overflow
/// decision; the window shows the "»" indicator from <see cref="HiddenCount"/>.
/// </summary>
public sealed class AlignedRowPanel : Panel
{
    public static readonly DependencyProperty AlignmentProperty = DependencyProperty.Register(
        nameof(Alignment), typeof(RowAlignment), typeof(AlignedRowPanel),
        new FrameworkPropertyMetadata(RowAlignment.Start, FrameworkPropertyMetadataOptions.AffectsArrange));

    public RowAlignment Alignment
    {
        get => (RowAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    public int HiddenCount { get; private set; }

    public event EventHandler? HiddenCountChanged;

    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = new Size();
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            desired.Width += child.DesiredSize.Width;
            desired.Height = Math.Max(desired.Height, child.DesiredSize.Height);
        }
        return desired;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var widths = new double[InternalChildren.Count];
        for (var i = 0; i < widths.Length; i++)
        {
            widths[i] = InternalChildren[i].DesiredSize.Width;
        }

        var placement = RowLayout.Solve(widths, finalSize.Width, Alignment);
        for (var i = 0; i < widths.Length; i++)
        {
            var rect = i < placement.VisibleCount
                ? new Rect(placement.Offsets[i], 0, widths[i], finalSize.Height)
                : new Rect(finalSize.Width + widths[i], 0, widths[i], finalSize.Height);
            InternalChildren[i].Arrange(rect);
        }

        var hidden = widths.Length - placement.VisibleCount;
        if (hidden != HiddenCount)
        {
            HiddenCount = hidden;
            HiddenCountChanged?.Invoke(this, EventArgs.Empty);
        }
        return finalSize;
    }
}
