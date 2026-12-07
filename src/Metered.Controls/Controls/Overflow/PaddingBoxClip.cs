using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Metered.Controls;

/// <summary>
/// CSS's <c>overflow: hidden</c> on a box with a border: its content clipped to its <b>padding box</b>, the box less its
/// border, whose corners are the border box's radii less the border's widths (CSS Backgrounds and Borders 3, §5.3 "Corner
/// Shaping": an inner radius is the outer radius less the adjacent border's width, never below 0). Avalonia's
/// <see cref="Visual.ClipToBounds"/> clips a <see cref="Border"/>'s child to the border's outer rounded rect instead, so a
/// child's square fill, the border's width in, is drawn over the border's inner curve (#220).
/// </summary>
/// <remarks>
/// <para>Set on a <see cref="Decorator"/> with a border, a <see cref="Border"/> or an <see cref="OutlinedBox"/>: its
/// <see cref="Decorator.Child"/> is given a <see cref="Visual.Clip"/> of the padding box in the child's own coordinates,
/// kept as the box, its border, its corners and the child's place change, and taken away when this is turned off or the
/// child leaves. The radii are <see cref="Border.CornerRadiusProperty"/> as CSS's <c>border-radius</c>, scaled down
/// together where two on one side add up to more than its length, as CSS scales them (§5.5 "Overlapping Curves"); the
/// border's widths are <see cref="Border.BorderThicknessProperty"/>, rounded to device pixels as a <see cref="Border"/>
/// (to the nearest) or an <see cref="OutlinedBox"/> (as a browser snaps a border's width) draws them. A child whose <see cref="Visual.Clip"/> is someone else's keeps it.</para>
/// <para>An <see cref="OutlinedBox"/> draws its corners as CSS does, its radius the border box's; a <see cref="Border"/>
/// strokes its border round its radius, so its own corners are half the border's width rounder outside and in, and only
/// its child's are CSS's. Metered's parts that are Base Web's <c>overflow: hidden</c> boxes are OutlinedBoxes.</para>
/// </remarks>
public static class PaddingBoxClip
{
    /// <summary>Whether the decorator's child is clipped to the decorator's padding box. False by default.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Decorator, bool>("IsEnabled", typeof(PaddingBoxClip));

    private static readonly AttachedProperty<Clipper?> ClipperProperty =
        AvaloniaProperty.RegisterAttached<Decorator, Clipper?>("Clipper", typeof(PaddingBoxClip));

    static PaddingBoxClip()
    {
        IsEnabledProperty.Changed.AddClassHandler<Decorator>((box, e) =>
        {
            box.GetValue(ClipperProperty)?.Dispose();
            box.ClearValue(ClipperProperty);
            if (e.GetNewValue<bool>()) box.SetValue(ClipperProperty, new Clipper(box));
        });
    }

    public static bool GetIsEnabled(Decorator box) => box.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Decorator box, bool value) => box.SetValue(IsEnabledProperty, value);

    /// <summary>
    /// The padding box of a box of <paramref name="size"/> with <paramref name="border"/> and
    /// <paramref name="radius"/>, as a geometry in coordinates <paramref name="offset"/> from the box's: CSS's.
    /// </summary>
    public static Geometry Geometry(Size size, Thickness border, CornerRadius radius, Vector offset = default)
    {
        var inner = new Rect(border.Left, border.Top, Math.Max(0, size.Width - border.Left - border.Right),
            Math.Max(0, size.Height - border.Top - border.Bottom));
        var r = Scaled(radius, size);
        // Each corner's horizontal and vertical radii: the outer's less the border beside it on each axis.
        var tl = new Size(Math.Max(0, r.TopLeft - border.Left), Math.Max(0, r.TopLeft - border.Top));
        var tr = new Size(Math.Max(0, r.TopRight - border.Right), Math.Max(0, r.TopRight - border.Top));
        var br = new Size(Math.Max(0, r.BottomRight - border.Right), Math.Max(0, r.BottomRight - border.Bottom));
        var bl = new Size(Math.Max(0, r.BottomLeft - border.Left), Math.Max(0, r.BottomLeft - border.Bottom));
        inner = inner.Translate(-offset);
        if (IsSquare(tl) && IsSquare(tr) && IsSquare(br) && IsSquare(bl)) return new RectangleGeometry(inner);

        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        void Corner(Point to, Size radii)
        {
            if (IsSquare(radii)) g.LineTo(to);
            else g.ArcTo(to, radii, 0, false, SweepDirection.Clockwise);
        }

        g.BeginFigure(new Point(inner.Left + tl.Width, inner.Top), true);
        g.LineTo(new Point(inner.Right - tr.Width, inner.Top));
        Corner(new Point(inner.Right, inner.Top + tr.Height), tr);
        g.LineTo(new Point(inner.Right, inner.Bottom - br.Height));
        Corner(new Point(inner.Right - br.Width, inner.Bottom), br);
        g.LineTo(new Point(inner.Left + bl.Width, inner.Bottom));
        Corner(new Point(inner.Left, inner.Bottom - bl.Height), bl);
        g.LineTo(new Point(inner.Left, inner.Top + tl.Height));
        Corner(new Point(inner.Left + tl.Width, inner.Top), tl);
        g.EndFigure(true);
        return geometry;
    }

    private static bool IsSquare(Size radii) => radii.Width <= 0 || radii.Height <= 0;

    /// <summary>
    /// The radii as CSS draws them: where two on one side add up to more than the side, all of them scaled by the
    /// smallest ratio of a side to its two radii.
    /// </summary>
    internal static CornerRadius Scaled(CornerRadius r, Size size)
    {
        r = new CornerRadius(Math.Max(0, r.TopLeft), Math.Max(0, r.TopRight), Math.Max(0, r.BottomRight), Math.Max(0, r.BottomLeft));
        var f = 1.0;
        void Side(double length, double a, double b)
        {
            if (a + b > 0) f = Math.Min(f, length / (a + b));
        }

        Side(size.Width, r.TopLeft, r.TopRight);
        Side(size.Width, r.BottomLeft, r.BottomRight);
        Side(size.Height, r.TopLeft, r.BottomLeft);
        Side(size.Height, r.TopRight, r.BottomRight);
        f = Math.Max(0, f);
        return f >= 1 ? r : new CornerRadius(r.TopLeft * f, r.TopRight * f, r.BottomRight * f, r.BottomLeft * f);
    }

    /// <summary>Keeps one decorator's child clipped.</summary>
    private sealed class Clipper : IDisposable
    {
        private readonly Decorator _box;
        private Control? _child;
        private Geometry? _clip;
        private (Size, Thickness, CornerRadius, Point) _shape;

        public Clipper(Decorator box)
        {
            _box = box;
            _box.PropertyChanged += BoxChanged;
            _box.AttachedToVisualTree += BoxAttached;
            Watch(_box.Child);
            Update();
        }

        public void Dispose()
        {
            _box.PropertyChanged -= BoxChanged;
            _box.AttachedToVisualTree -= BoxAttached;
            Watch(null);
        }

        private void BoxAttached(object? sender, VisualTreeAttachmentEventArgs e) => Update();

        private void BoxChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Decorator.ChildProperty)
            {
                Watch(_box.Child);
                Update();
            }
            else if (e.Property == Visual.BoundsProperty || e.Property == Border.BorderThicknessProperty ||
                     e.Property == Border.CornerRadiusProperty || e.Property == Layoutable.UseLayoutRoundingProperty)
            {
                Update();
            }
        }

        private void ChildChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            // A clip of someone else's taken away: ours again.
            if (e.Property == Visual.BoundsProperty || (e.Property == Visual.ClipProperty && e.NewValue is null)) Update();
        }

        private void Watch(Control? child)
        {
            if (ReferenceEquals(child, _child)) return;
            if (_child is { } old)
            {
                old.PropertyChanged -= ChildChanged;
                // Ours only: a clip someone else set since stays.
                if (_clip is not null && ReferenceEquals(old.Clip, _clip)) old.ClearValue(Visual.ClipProperty);
            }

            _child = child;
            _clip = null;
            if (child is not null) child.PropertyChanged += ChildChanged;
        }

        private void Update()
        {
            if (_child is not { } child) return;
            // A clip that isn't ours is left alone.
            if (child.Clip is not null && !ReferenceEquals(child.Clip, _clip)) return;
            var border = _box.GetValue(Border.BorderThicknessProperty);
            // Where the border's inner edge is drawn: an OutlinedBox snaps its width as a browser does, a Border rounds it.
            if (_box is OutlinedBox mark) border = mark.LayoutThickness;
            else if (_box.UseLayoutRounding) border = LayoutHelper.RoundLayoutThickness(border, LayoutHelper.GetLayoutScale(_box));
            var shape = (_box.Bounds.Size, border, _box.GetValue(Border.CornerRadiusProperty), child.Bounds.Position);
            // The same shape where it is: the clip it has.
            if (_clip is not null && ReferenceEquals(child.Clip, _clip) && shape == _shape) return;
            _shape = shape;
            _clip = Geometry(shape.Size, border, shape.Item3, shape.Position);
            child.Clip = _clip;
        }
    }
}
