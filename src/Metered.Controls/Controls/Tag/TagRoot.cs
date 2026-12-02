using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>Root</c> part: radio-v2's mark (<see cref="RadioMark"/>: its fill, border,
/// corners and CSS's outline, the focus ring) whose <see cref="RadioMark.Overlay"/> is Base Web's tag overlay. tag.js's
/// root draws its hover and press tint in a <c>::before</c> positioned over the padding box, with the root's corners and a
/// <c>box-shadow</c> spread as wide as the border: so the tint covers the border box, its corners the root's grown by the
/// border's width, and it is drawn over the content (a positioned box paints after the flow inside it). Here it is drawn
/// so, over the child.
/// </summary>
public class TagRoot : RadioMark, ICustomHitTest
{
    private readonly OverlayLayer _layer;

    static TagRoot()
    {
        OverlayProperty.Changed.AddClassHandler<TagRoot>((r, _) => r._layer.InvalidateVisual());
        CornerRadiusProperty.Changed.AddClassHandler<TagRoot>((r, _) => r._layer.InvalidateVisual());
        BorderThicknessProperty.Changed.AddClassHandler<TagRoot>((r, _) => r._layer.InvalidateVisual());
    }

    public TagRoot()
    {
        _layer = new OverlayLayer(this) { IsHitTestVisible = false, ZIndex = int.MaxValue };
        VisualChildren.Add(_layer);
    }

    protected override bool OverlayInside => false;

    /// <summary>The whole box takes the pointer, as the span's box does, filled or not (a custom tag has no fill).</summary>
    public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

    protected override Size MeasureOverride(Size availableSize)
    {
        _layer.Measure(availableSize);
        return base.MeasureOverride(availableSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        _layer.Arrange(new Rect(finalSize));
        return size;
    }

    /// <summary>The overlay's shape: the border box, its corners the root's grown by the border's width (the spread's).</summary>
    internal RoundedRect OverlayShape()
    {
        var box = new Rect(Bounds.Size);
        var b = LayoutThickness;
        var c = Clamp(CornerRadius, new Size(Math.Max(0, box.Width - b.Left - b.Right), Math.Max(0, box.Height - b.Top - b.Bottom)));
        // A corner with no radius stays square: CSS grows a box-shadow's corner only where it is rounded.
        static double Grow(double r, double by) => r > 0 ? r + by : 0;
        var grown = new CornerRadius(Grow(c.TopLeft, Math.Max(b.Left, b.Top)), Grow(c.TopRight, Math.Max(b.Right, b.Top)),
            Grow(c.BottomRight, Math.Max(b.Right, b.Bottom)), Grow(c.BottomLeft, Math.Max(b.Left, b.Bottom)));
        return new RoundedRect(box, Clamp(grown, box.Size));
    }

    /// <summary>The overlay, drawn over the root's child.</summary>
    private sealed class OverlayLayer(TagRoot owner) : Control
    {
        public override void Render(DrawingContext context)
        {
            if (owner.Overlay is not { } overlay || owner.Bounds.Width <= 0 || owner.Bounds.Height <= 0) return;
            context.DrawRectangle(overlay, null, owner.OverlayShape());
        }
    }
}
