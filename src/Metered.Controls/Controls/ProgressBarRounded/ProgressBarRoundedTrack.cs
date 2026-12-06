using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="ProgressBarRounded"/>'s <c>TrackBackground</c> and <c>TrackForeground</c> parts, Base
/// Web's <c>&lt;path&gt;</c>: its <see cref="Data"/> stroked, with no fill (the svg's <c>fill: none</c>), in its
/// <see cref="ProgressBarRoundedSvg"/>'s view box, so its stroke scales with the drawing.
/// </summary>
/// <remarks>
/// <para>CSS's stroke: <c>stroke-linecap: butt</c>, <c>stroke-linejoin: miter</c> and <c>stroke-miterlimit: 4</c>, SVG's
/// initial values. <see cref="StrokeDashArray"/> and <see cref="StrokeDashOffset"/> are CSS's
/// <c>stroke-dasharray</c> of one length and <c>stroke-dashoffset</c>, in the view box's units: a dash of that length,
/// a gap of that length, and so on, the pattern started that far in. NaN, the default, is <c>none</c>, as is a length
/// that isn't positive (a pattern whose lengths add up to zero is drawn solid, SVG 2 §13.5.6).</para>
/// <para>The <see cref="ProgressBarRounded"/> sets the foreground's dash as Base Web's inline style sets it: the path's
/// length, and that length times what is left to draw.</para>
/// </remarks>
public class ProgressBarRoundedTrack : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        Avalonia.Controls.Shapes.Path.DataProperty.AddOwner<ProgressBarRoundedTrack>();

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        Avalonia.Controls.Shapes.Shape.StrokeProperty.AddOwner<ProgressBarRoundedTrack>();

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        Avalonia.Controls.Shapes.Shape.StrokeThicknessProperty.AddOwner<ProgressBarRoundedTrack>();

    public static readonly StyledProperty<double> StrokeDashArrayProperty =
        AvaloniaProperty.Register<ProgressBarRoundedTrack, double>(nameof(StrokeDashArray), double.NaN);

    public static readonly StyledProperty<double> StrokeDashOffsetProperty =
        AvaloniaProperty.Register<ProgressBarRoundedTrack, double>(nameof(StrokeDashOffset));

    /// <summary>SVG's initial <c>stroke-miterlimit</c>.</summary>
    private const double MiterLimit = 4;

    static ProgressBarRoundedTrack()
    {
        AffectsRender<ProgressBarRoundedTrack>(DataProperty, StrokeProperty, StrokeThicknessProperty, StrokeDashArrayProperty, StrokeDashOffsetProperty);
    }

    /// <summary>The path: Base Web's <c>d</c> for the size.</summary>
    public Geometry? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }

    /// <summary>CSS's <c>stroke</c>.</summary>
    public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    /// <summary>CSS's <c>stroke-width</c>, in the view box's units.</summary>
    public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

    /// <summary>CSS's <c>stroke-dasharray</c> of one length, in the view box's units; NaN for <c>none</c>.</summary>
    public double StrokeDashArray { get => GetValue(StrokeDashArrayProperty); set => SetValue(StrokeDashArrayProperty, value); }

    /// <summary>CSS's <c>stroke-dashoffset</c>, in the view box's units: how far into the pattern the path starts.</summary>
    public double StrokeDashOffset { get => GetValue(StrokeDashOffsetProperty); set => SetValue(StrokeDashOffsetProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data || Stroke is not { } stroke || !(StrokeThickness > 0)) return;
        var thickness = StrokeThickness;
        // Avalonia's dashes and offset are in strokes' widths; CSS's in lengths.
        var dash = StrokeDashArray > 0 && double.IsFinite(StrokeDashArray) && double.IsFinite(StrokeDashOffset)
            ? new DashStyle([StrokeDashArray / thickness, StrokeDashArray / thickness], StrokeDashOffset / thickness)
            : null;
        var pen = new Pen(stroke, thickness, dash, PenLineCap.Flat, PenLineJoin.Miter, MiterLimit);
        var transform = (this.GetVisualParent() as ProgressBarRoundedSvg)?.ViewBoxTransform(Bounds.Size) ?? Matrix.Identity;
        using (context.PushTransform(transform)) context.DrawGeometry(null, pen, data);
    }
}
