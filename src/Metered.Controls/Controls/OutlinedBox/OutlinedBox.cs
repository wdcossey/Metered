using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Metered.Controls;

/// <summary>
/// A box drawn as CSS draws one, the element of the parts that are a box with a border, corners or an outline: a
/// <see cref="Radio"/>'s <c>RadioMarkOuter</c> and <c>RadioMarkInner</c>, the Checkbox's checkmark, the Switch's track
/// and knob, the Tag's root, the roots of Input and Textarea and Select's control container, Input's icons (subclasses
/// draw more). Like a <see cref="Border"/>
/// (<see cref="Background"/>, <see cref="BorderBrush"/>, <see cref="BorderThickness"/>,
/// <see cref="CornerRadius"/>), it also draws two things Base Web's marks have and a border can't take from a theme by
/// token. <see cref="Overlay"/> is the inner mark's hover and press tint, Base Web's
/// <c>box-shadow: inset 999px 999px 0px</c>, which fills the box inside the border over its background.
/// <see cref="OutlineBrush"/>, <see cref="OutlineThickness"/> and <see cref="OutlineOffset"/> are CSS's
/// <c>outline</c> and <c>outline-offset</c>, the outer mark's focus ring: a line that follows the box's corners outside
/// it, beyond a gap, taking no room in layout.
/// </summary>
/// <remarks>Radii that add up to more than a side are scaled down together, as CSS draws them.</remarks>
public class OutlinedBox : Decorator
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        Border.BackgroundProperty.AddOwner<OutlinedBox>();

    public static readonly StyledProperty<IBrush?> BorderBrushProperty =
        Border.BorderBrushProperty.AddOwner<OutlinedBox>();

    public static readonly StyledProperty<Thickness> BorderThicknessProperty =
        Border.BorderThicknessProperty.AddOwner<OutlinedBox>();

    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        Border.CornerRadiusProperty.AddOwner<OutlinedBox>();

    public static readonly StyledProperty<IBrush?> OverlayProperty =
        AvaloniaProperty.Register<OutlinedBox, IBrush?>(nameof(Overlay));

    public static readonly StyledProperty<IBrush?> OutlineBrushProperty =
        AvaloniaProperty.Register<OutlinedBox, IBrush?>(nameof(OutlineBrush));

    public static readonly StyledProperty<double> OutlineThicknessProperty =
        AvaloniaProperty.Register<OutlinedBox, double>(nameof(OutlineThickness));

    public static readonly StyledProperty<double> OutlineOffsetProperty =
        AvaloniaProperty.Register<OutlinedBox, double>(nameof(OutlineOffset));

    static OutlinedBox()
    {
        AffectsRender<OutlinedBox>(BackgroundProperty, BorderBrushProperty, BorderThicknessProperty, CornerRadiusProperty,
            OverlayProperty, OutlineBrushProperty, OutlineThicknessProperty, OutlineOffsetProperty);
        AffectsMeasure<OutlinedBox>(BorderThicknessProperty);
    }

    private ImmutablePen? _borderPen;
    private ImmutablePen? _outlinePen;

    /// <summary>The fill, under the border as CSS's is.</summary>
    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>The border's colour.</summary>
    public IBrush? BorderBrush { get => GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }

    /// <summary>The border's width, inside the box.</summary>
    public Thickness BorderThickness { get => GetValue(BorderThicknessProperty); set => SetValue(BorderThicknessProperty, value); }

    /// <summary>The box's corners.</summary>
    public CornerRadius CornerRadius { get => GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }

    /// <summary>A tint over the background, inside the border; none when null.</summary>
    public IBrush? Overlay { get => GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

    /// <summary>The outline's colour; none when null.</summary>
    public IBrush? OutlineBrush { get => GetValue(OutlineBrushProperty); set => SetValue(OutlineBrushProperty, value); }

    /// <summary>The outline's width; none when 0.</summary>
    public double OutlineThickness { get => GetValue(OutlineThicknessProperty); set => SetValue(OutlineThicknessProperty, value); }

    /// <summary>The gap between the box and its outline.</summary>
    public double OutlineOffset { get => GetValue(OutlineOffsetProperty); set => SetValue(OutlineOffsetProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BorderBrushProperty || change.Property == BorderThicknessProperty) _borderPen = null;
        else if (change.Property == OutlineBrushProperty || change.Property == OutlineThicknessProperty) _outlinePen = null;
    }

    /// <summary>
    /// The border's widths as laid out and drawn: when the layout is rounded, snapped as a browser snaps a border's
    /// width (CSS Values 4, "snap as a border width"): a whole number of device pixels already is one; under one device
    /// pixel, one; past it, rounded down.
    /// </summary>
    internal Thickness LayoutThickness =>
        UseLayoutRounding ? Snap(BorderThickness, LayoutHelper.GetLayoutScale(this)) : BorderThickness;

    /// <summary>CSS's "snap as a border width" of each side, at <paramref name="scale"/> device pixels to one.</summary>
    internal static Thickness Snap(Thickness t, double scale)
    {
        double Side(double w)
        {
            if (w <= 0 || scale <= 0) return Math.Max(0, w);
            var device = w * scale;
            var whole = Math.Round(device);
            if (Math.Abs(device - whole) < 1e-6) return whole / scale;
            return device < 1 ? 1 / scale : Math.Floor(device) / scale;
        }

        return new Thickness(Side(t.Left), Side(t.Top), Side(t.Right), Side(t.Bottom));
    }

    private Thickness _arranged;

    protected override Size MeasureOverride(Size availableSize) =>
        LayoutHelper.MeasureChild(Child, availableSize, Padding, LayoutThickness);

    protected override Size ArrangeOverride(Size finalSize)
    {
        // A new scale can snap the border to another width with the box's size unchanged: drawn again.
        var b = LayoutThickness;
        if (b != _arranged)
        {
            _arranged = b;
            InvalidateVisual();
        }

        return LayoutHelper.ArrangeChild(Child, finalSize, Padding, b);
    }

    public override void Render(DrawingContext context)
    {
        var box = new Rect(Bounds.Size);
        // CSS's radii: scaled down together where two on one side add up to more than it.
        var outer = PaddingBoxClip.Scaled(CornerRadius, box.Size);
        var b = LayoutThickness;
        var inside = box.Deflate(b);

        if (Background is { } background) context.DrawRectangle(background, null, new RoundedRect(box, outer));
        RenderImage(context, new RoundedRect(box, outer), inside);

        if (BorderBrush is { } border && b != default)
        {
            if (b.IsUniform)
            {
                // A uniform border: a line along the middle of the border's width.
                var half = b.Left / 2;
                var r = new CornerRadius(Math.Max(0, outer.TopLeft - half), Math.Max(0, outer.TopRight - half),
                    Math.Max(0, outer.BottomRight - half), Math.Max(0, outer.BottomLeft - half));
                if (_borderPen is null || _borderPen.Thickness != b.Left) _borderPen = new ImmutablePen(border.ToImmutable(), b.Left);
                context.DrawRectangle(null, _borderPen, new RoundedRect(box.Deflate(half), r));
            }
            else
            {
                // Sides of different widths: the box less its padding box, its corners elliptical where the widths beside
                // them differ (CSS's corner shaping, as PaddingBoxClip clips the content).
                context.DrawGeometry(border, null, new CombinedGeometry(GeometryCombineMode.Exclude, Box(box, outer), PaddingBoxClip.Geometry(box.Size, b, outer)));
            }
        }

        if (OverlayInside && Overlay is { } overlay && inside.Width > 0 && inside.Height > 0)
        {
            // The padding box, its corners the border box's less the border on each axis (CSS's corner shaping).
            context.DrawGeometry(overlay, null, PaddingBoxClip.Geometry(box.Size, b, outer));
        }

        if (OutlineBrush is { } brush && OutlineThickness > 0)
        {
            // The line's centre: past the offset and half the line's width, its corners grown as much.
            var grow = OutlineOffset + OutlineThickness / 2;
            // An outline inside the box (a negative offset, a tab's) has its corners shrunk as much, to no less than square.
            var radii = new CornerRadius(Math.Max(0, outer.TopLeft + grow), Math.Max(0, outer.TopRight + grow),
                Math.Max(0, outer.BottomRight + grow), Math.Max(0, outer.BottomLeft + grow));
            _outlinePen ??= new ImmutablePen(brush.ToImmutable(), OutlineThickness);
            context.DrawRectangle(null, _outlinePen, new RoundedRect(box.Inflate(grow), radii));
        }
    }

    /// <summary>
    /// Whether <see cref="Overlay"/> is drawn here, inside the border under the content (the marks' inset box-shadow); a
    /// subclass that draws it elsewhere says no (<see cref="TagRoot"/>, over its border and content).
    /// </summary>
    protected virtual bool OverlayInside => true;

    /// <summary>
    /// CSS's <c>background-image</c>: drawn over the fill, under the border and the overlay (Switch's knob draws its
    /// checkmark here), given the border box with its corners (where CSS clips a background) and the padding box (where
    /// it places one). Nothing by default.
    /// </summary>
    protected virtual void RenderImage(DrawingContext context, RoundedRect border, Rect padding)
    {
    }

    /// <summary>A box with rounded corners, as a geometry.</summary>
    private static StreamGeometry Box(Rect r, CornerRadius c)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        void Corner(Point to, double radius)
        {
            if (radius > 0) g.ArcTo(to, new Size(radius, radius), 0, false, SweepDirection.Clockwise);
            else g.LineTo(to);
        }

        g.BeginFigure(new Point(r.Left + c.TopLeft, r.Top), true);
        g.LineTo(new Point(r.Right - c.TopRight, r.Top));
        Corner(new Point(r.Right, r.Top + c.TopRight), c.TopRight);
        g.LineTo(new Point(r.Right, r.Bottom - c.BottomRight));
        Corner(new Point(r.Right - c.BottomRight, r.Bottom), c.BottomRight);
        g.LineTo(new Point(r.Left + c.BottomLeft, r.Bottom));
        Corner(new Point(r.Left, r.Bottom - c.BottomLeft), c.BottomLeft);
        g.LineTo(new Point(r.Left, r.Top + c.TopLeft));
        Corner(new Point(r.Left + c.TopLeft, r.Top), c.TopLeft);
        g.EndFigure(true);
        return geometry;
    }

    /// <summary>A radius no larger than half the box, as CSS draws a larger one.</summary>
    internal static CornerRadius Clamp(CornerRadius r, Size size)
    {
        var most = Math.Max(0, Math.Min(size.Width, size.Height) / 2);
        return new CornerRadius(Math.Min(r.TopLeft, most), Math.Min(r.TopRight, most), Math.Min(r.BottomRight, most), Math.Min(r.BottomLeft, most));
    }
}
