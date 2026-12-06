using Avalonia;
using Avalonia.Controls;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="ProgressBarRounded"/>'s <c>Svg</c> part, Base Web's <c>&lt;svg&gt;</c>: a panel whose
/// children, the tracks, draw in the coordinates of its <see cref="ViewBox"/>, which is scaled into its box as SVG's
/// default <c>preserveAspectRatio</c>, <c>xMidYMid meet</c>, scales it: by the smaller of the two ratios, centred.
/// </summary>
/// <remarks>
/// Each child is arranged over the whole box and maps the view box itself (<see cref="ViewBoxTransform"/>), so a stroke
/// scales with the drawing, as in SVG. An empty view box maps nothing: its children draw in the box's own units.
/// </remarks>
public class ProgressBarRoundedSvg : Panel
{
    public static readonly StyledProperty<Rect> ViewBoxProperty =
        AvaloniaProperty.Register<ProgressBarRoundedSvg, Rect>(nameof(ViewBox));

    static ProgressBarRoundedSvg()
    {
        AffectsMeasure<ProgressBarRoundedSvg>(ViewBoxProperty);
        ViewBoxProperty.Changed.AddClassHandler<ProgressBarRoundedSvg>((svg, _) =>
        {
            foreach (var child in svg.Children) child.InvalidateVisual();
        });
    }

    /// <summary>SVG's <c>viewBox</c>: the drawing's own coordinates, Base Web's <c>0 0 width height</c> for the size.</summary>
    public Rect ViewBox { get => GetValue(ViewBoxProperty); set => SetValue(ViewBoxProperty, value); }

    /// <summary>
    /// The view box mapped into a box of this size: <c>xMidYMid meet</c>, the smaller scale of the two axes, the drawing
    /// centred on the other (SVG 2, §8.2, the equivalent transform of a viewBox). The identity for an empty view box.
    /// </summary>
    public Matrix ViewBoxTransform(Size size)
    {
        var box = ViewBox;
        if (box.Width <= 0 || box.Height <= 0) return Matrix.Identity;
        var scale = Math.Min(size.Width / box.Width, size.Height / box.Height);
        var x = (size.Width - box.Width * scale) / 2 - box.X * scale;
        var y = (size.Height - box.Height * scale) / 2 - box.Y * scale;
        return Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y);
    }

    /// <summary>The view box's size, as an <c>&lt;svg&gt;</c> with no size of its own takes it; the children take none.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) child.Measure(availableSize);
        return ViewBox.Size;
    }

    /// <summary>Each child over the whole box, where it draws in the view box's coordinates.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children) child.Arrange(new Rect(finalSize));
        return finalSize;
    }
}
