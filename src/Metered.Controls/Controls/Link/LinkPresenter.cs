using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Link"/>'s <c>Link</c> part, Base Web's <c>&lt;a&gt;</c> (<c>StyledLink</c>): a
/// <see cref="Decorator"/> round the link's content presenter, whose text takes its <see cref="Foreground"/>,
/// <see cref="FontFamily"/>, <see cref="FontWeight"/> and <see cref="TextWrapping"/> (Avalonia's text properties
/// inherit), and that draws what CSS draws for an <c>&lt;a&gt;</c> and a text block can't:
/// <see cref="IsUnderlined"/>, its text's <c>text-decoration: underline</c> at <c>text-underline-position: under</c>;
/// <see cref="LineBrush"/>, <see cref="SweepBrush"/> and <see cref="Sweep"/>, the animated link's two background lines
/// at the foot of its box; and <see cref="OutlineBrush"/>, <see cref="OutlineThickness"/> and
/// <see cref="OutlineOffset"/>, CSS's <c>outline</c>, its focus ring.
/// </summary>
/// <remarks>
/// <para>An <c>&lt;a&gt;</c> is an inline box: each line of its text is a fragment, whose box (its content area) is
/// the font's ascent above the line's baseline and its descent below it, each rounded to a whole pixel as Chromium
/// rounds them (<c>platform/fonts/font_metrics.cc</c>, <c>AscentDescentWithHacks</c>), whatever the line's height. The
/// underline, the background lines and the outline follow those boxes: <see cref="Fragments"/>. Content that isn't
/// text is one fragment, the presenter's box, with no underline.</para>
/// <para>Everything is drawn under the content, as CSS paints a background and an underline before the text; the
/// outline lies outside the box. Its child is the link's <see cref="ContentPresenter"/>.</para>
/// </remarks>
public class LinkPresenter : Decorator
{
    public static readonly StyledProperty<IBrush?> BackgroundProperty =
        Border.BackgroundProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<TextWrapping> TextWrappingProperty =
        TextBlock.TextWrappingProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<bool> IsUnderlinedProperty =
        AvaloniaProperty.Register<LinkPresenter, bool>(nameof(IsUnderlined));

    public static readonly StyledProperty<IBrush?> LineBrushProperty =
        AvaloniaProperty.Register<LinkPresenter, IBrush?>(nameof(LineBrush));

    public static readonly StyledProperty<IBrush?> SweepBrushProperty =
        AvaloniaProperty.Register<LinkPresenter, IBrush?>(nameof(SweepBrush));

    public static readonly StyledProperty<double> SweepProperty =
        AvaloniaProperty.Register<LinkPresenter, double>(nameof(Sweep));

    public static readonly StyledProperty<IBrush?> OutlineBrushProperty =
        OutlinedBox.OutlineBrushProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<double> OutlineThicknessProperty =
        OutlinedBox.OutlineThicknessProperty.AddOwner<LinkPresenter>();

    public static readonly StyledProperty<double> OutlineOffsetProperty =
        OutlinedBox.OutlineOffsetProperty.AddOwner<LinkPresenter>();

    static LinkPresenter()
    {
        AffectsRender<LinkPresenter>(IsUnderlinedProperty, LineBrushProperty, SweepBrushProperty, SweepProperty, OutlineBrushProperty,
            OutlineThicknessProperty, OutlineOffsetProperty, ForegroundProperty, BackgroundProperty, FlowDirectionProperty);
    }

    /// <summary>Its box's fill, under everything; none by default, so only its text takes the pointer.</summary>
    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Its text's colour, and its underline's (CSS's <c>currentColor</c>).</summary>
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <summary>Its text's font.</summary>
    public FontFamily FontFamily { get => GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

    /// <summary>Its text's weight.</summary>
    public FontWeight FontWeight { get => GetValue(FontWeightProperty); set => SetValue(FontWeightProperty, value); }

    /// <summary>Whether its text wraps.</summary>
    public TextWrapping TextWrapping { get => GetValue(TextWrappingProperty); set => SetValue(TextWrappingProperty, value); }

    /// <summary>
    /// CSS's <c>text-decoration: underline</c>: a line under each line of its text, in its <see cref="Foreground"/>
    /// (CSS's <c>currentColor</c>), where Chromium puts one at <c>text-underline-position: under</c>.
    /// </summary>
    public bool IsUnderlined { get => GetValue(IsUnderlinedProperty); set => SetValue(IsUnderlinedProperty, value); }

    /// <summary>
    /// The lower background line: 1 px at the foot of each fragment's box, its whole width (the animated link's
    /// <c>linkText</c>); none when null.
    /// </summary>
    public IBrush? LineBrush { get => GetValue(LineBrushProperty); set => SetValue(LineBrushProperty, value); }

    /// <summary>The upper background line, over the lower one at <see cref="Sweep"/> of its width; none when null.</summary>
    public IBrush? SweepBrush { get => GetValue(SweepBrushProperty); set => SetValue(SweepBrushProperty, value); }

    /// <summary>
    /// The upper line's share of the width, 0 to 1 (CSS's <c>background-size</c>), from the start of the first
    /// fragment across them all in order, as CSS's <c>box-decoration-break: slice</c> lays a background over an inline
    /// box's fragments: from the left, or from the right when <see cref="Visual.FlowDirection"/> is right to left.
    /// </summary>
    public double Sweep { get => GetValue(SweepProperty); set => SetValue(SweepProperty, value); }

    /// <summary>The outline's colour; none when null.</summary>
    public IBrush? OutlineBrush { get => GetValue(OutlineBrushProperty); set => SetValue(OutlineBrushProperty, value); }

    /// <summary>The outline's width; none when 0.</summary>
    public double OutlineThickness { get => GetValue(OutlineThicknessProperty); set => SetValue(OutlineThicknessProperty, value); }

    /// <summary>The gap between each fragment's box and its outline.</summary>
    public double OutlineOffset { get => GetValue(OutlineOffsetProperty); set => SetValue(OutlineOffsetProperty, value); }

    private ContentPresenter? _presenter;
    private TextBlock? _text;
    private (Typeface Typeface, double Size, double Scale, Metrics Metrics)? _metrics;

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        // The fragments are its text's lines, which a new layout of the text moves.
        InvalidateVisual();
        return size;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty) Watch(Child as ContentPresenter);
    }

    /// <summary>
    /// The content presenter and the text block it makes: a new layout of the text can move its lines without changing
    /// its size, which arranges nothing round it, so a change of the text block's draws it again.
    /// </summary>
    private void Watch(ContentPresenter? presenter)
    {
        if (_presenter is not null) _presenter.PropertyChanged -= PresenterChanged;
        _presenter = presenter;
        if (_presenter is not null) _presenter.PropertyChanged += PresenterChanged;
        WatchText(_presenter?.Child as TextBlock);
    }

    private void PresenterChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty) WatchText(_presenter?.Child as TextBlock);
    }

    private void WatchText(TextBlock? text)
    {
        if (_text is not null) _text.PropertyChanged -= TextChanged;
        _text = text;
        if (_text is not null) _text.PropertyChanged += TextChanged;
        InvalidateVisual();
    }

    private void TextChanged(object? sender, AvaloniaPropertyChangedEventArgs e) => InvalidateVisual();

    /// <summary>
    /// Its fragments, in its own coordinates: a box for each line of its text (its content area), with the line's
    /// baseline and its underline's top and thickness; or, for content that isn't text, its own box with no underline.
    /// </summary>
    internal IReadOnlyList<LinkFragment> Fragments()
    {
        if ((Child as ContentPresenter)?.Child is not TextBlock { TextLayout: { } layout } block || block.FontSize <= 0)
        {
            return Bounds.Width > 0 && Bounds.Height > 0 ? [new LinkFragment(new Rect(Bounds.Size), double.NaN, false, double.NaN, 0)] : [];
        }

        // Chromium lays text out in device pixels (its zoom for the device's scale), so its metrics are rounded there.
        var metrics = MetricsOf(new Typeface(block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch), block.FontSize, Scale);
        var origin = TextOrigin(block);
        var list = new List<LinkFragment>();
        var y = origin.Y;
        foreach (var line in layout.TextLines)
        {
            var width = line.Width;
            if (width > 0)
            {
                var baseline = y + line.Baseline;
                var topLeft = block.TranslatePoint(new Point(origin.X + line.Start, baseline - metrics.Ascent), this);
                var bottomRight = block.TranslatePoint(new Point(origin.X + line.Start + width, baseline + metrics.Descent), this);
                if (topLeft is { } a && bottomRight is { } b)
                {
                    var box = new Rect(new Point(Math.Min(a.X, b.X), a.Y), new Point(Math.Max(a.X, b.X), b.Y));
                    var inner = a.Y + metrics.Ascent;
                    list.Add(new LinkFragment(box, inner, true, inner + metrics.UnderlineOffset, metrics.UnderlineThickness));
                }
            }

            y += line.Height;
        }

        return list;
    }

    /// <summary>
    /// Whether a point is over the link, in one of its fragments' boxes, as a browser hit-tests an inline box by its
    /// fragments: the room after a wrapped link's shorter last line isn't the link's. (Avalonia hit-tests its text where
    /// it is drawn, and the part draws no fill of its own.)
    /// </summary>
    internal bool IsOver(Point point) => Fragments().Any(f => f.Box.Contains(point));

    /// <summary>The font's metrics, kept until the font, its size or the scale changes: a transition draws it each frame.</summary>
    private Metrics MetricsOf(Typeface typeface, double size, double scale)
    {
        if (_metrics is { } m && m.Typeface == typeface && m.Size == size && m.Scale == scale) return m.Metrics;
        var metrics = Metrics.Of(typeface, size, scale);
        _metrics = (typeface, size, scale, metrics);
        return metrics;
    }

    /// <summary>Where a text block draws its text: TextBlock.RenderCore's origin (Avalonia 12.1.4).</summary>
    private static Point TextOrigin(TextBlock block)
    {
        var padding = block.Padding;
        if (block.UseLayoutRounding) padding = LayoutHelper.RoundLayoutThickness(padding, LayoutHelper.GetLayoutScale(block));
        var top = padding.Top;
        var height = block.TextLayout.Height;
        if (block.Bounds.Height < height)
        {
            top += block.VerticalAlignment switch
            {
                VerticalAlignment.Center => (block.Bounds.Height - height) / 2,
                VerticalAlignment.Bottom => block.Bounds.Height - height,
                _ => 0,
            };
        }

        return new Point(padding.Left, top);
    }

    /// <summary>Device pixels to a device-independent one: the render scaling.</summary>
    private double Scale => LayoutHelper.GetLayoutScale(this);

    /// <summary>A length to the nearest device pixel, as Chromium snaps a box and a decoration's top to them.</summary>
    private double Snap(double v) => Math.Floor(v * Scale + 0.5) / Scale;

    /// <summary>A box with its edges on device pixels: Blink paints a box's background at its pixel-snapped rect.</summary>
    private Rect Snap(Rect r) => new(new Point(Snap(r.Left), Snap(r.Top)), new Point(Snap(r.Right), Snap(r.Bottom)));

    public override void Render(DrawingContext context)
    {
        if (Background is { } fill) context.FillRectangle(fill, new Rect(Bounds.Size));
        var fragments = Fragments().Select(f => f with { Box = Snap(f.Box) }).ToList();
        if (fragments.Count == 0) return;

        if (LineBrush is { } line || SweepBrush is not null)
        {
            // The background lines: the gradient's last pixel of each fragment's box, the upper one over the lower
            // one, sliced across the fragments in order from the start side.
            var total = fragments.Sum(f => f.Box.Width);
            var sweep = Math.Clamp(Sweep, 0, 1) * total;
            var fromRight = FromRight();
            var done = 0.0;
            foreach (var f in fragments)
            {
                var foot = new Rect(f.Box.X, f.Box.Bottom - 1, f.Box.Width, 1);
                if (LineBrush is { } lower) context.FillRectangle(lower, foot);
                var share = Math.Clamp(sweep - done, 0, f.Box.Width);
                if (SweepBrush is { } upper && share > 0)
                {
                    context.FillRectangle(upper, fromRight
                        ? new Rect(f.Box.Right - share, foot.Y, share, 1)
                        : new Rect(f.Box.X, foot.Y, share, 1));
                }

                done += f.Box.Width;
            }
        }

        if (IsUnderlined && Foreground is { } ink)
        {
            foreach (var f in fragments)
            {
                if (!f.IsText) continue;
                // decoration_line_painter.cc's SnapYAxis: the top to the nearest pixel, the thickness rounded down, at
                // least 1, in device pixels.
                var top = Snap(f.UnderlineTop);
                var thickness = Math.Max(Math.Floor(f.UnderlineThickness * Scale), 1) / Scale;
                context.FillRectangle(ink, new Rect(f.Box.X, top, f.Box.Width, thickness));
            }
        }

        if (OutlineBrush is { } outline && OutlineThickness > 0)
        {
            var pen = new ImmutablePen(outline.ToImmutable(), OutlineThickness, lineJoin: PenLineJoin.Miter);
            var grow = OutlineOffset + OutlineThickness / 2;
            foreach (var f in fragments) context.DrawRectangle(null, pen, f.Box.Inflate(grow));
        }
    }

    /// <summary>
    /// Whether the start side is its own right: right to left, unless Avalonia already mirrors its drawing for its flow
    /// direction (an odd number of mirrors on it and round it), so the sweep starts at the start of its text. A
    /// transform of the app's (a flip, a turn) is the app's, and turns the sweep with the text.
    /// </summary>
    private bool FromRight()
    {
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        var mirrored = this.GetSelfAndVisualAncestors().Count(v => v.HasMirrorTransform) % 2 == 1;
        return rtl != mirrored;
    }

    /// <summary>
    /// The font's vertical metrics as Chromium uses them for an inline box and its underline, at a size: the ascent and
    /// descent rounded to whole pixels (<c>SkScalarRoundToScalar</c>: <c>platform/fonts/font_metrics.cc</c>), and the
    /// underline at <c>text-underline-position: under</c> (<c>core/layout/text_decoration_offset.cc</c>,
    /// <c>ComputeUnderlineOffsetForUnder</c> with <c>BottomOfEmHeight</c>): below the baseline by the font's em-box
    /// descent (<c>NormalizedTypoDescent</c>, <c>platform/fonts/simple_font_data.cc</c>: the OS/2 table's typo ascender
    /// and descender scaled to the size and rounded to Blink's <c>LayoutUnit</c> of 1/64 px), floored, and 1; its
    /// thickness <c>text-decoration-thickness: auto</c>'s, a tenth of the size, at least 1
    /// (<c>core/paint/text_decoration_info.cc</c>, <c>ComputeDecorationThickness</c>). Chromium 141.0.7390.37.
    /// </summary>
    internal readonly record struct Metrics(double Ascent, double Descent, double UnderlineOffset, double UnderlineThickness)
    {
        /// <summary>The metrics at a size in device-independent pixels, worked in device pixels at that scale.</summary>
        public static Metrics Of(Typeface typeface, double size, double scale)
        {
            var m = Of(typeface, size * scale);
            return new Metrics(m.Ascent / scale, m.Descent / scale, m.UnderlineOffset / scale, m.UnderlineThickness / scale);
        }

        /// <summary>The metrics at a size in device pixels.</summary>
        public static Metrics Of(Typeface typeface, double size)
        {
            var glyph = typeface.GlyphTypeface;
            var m = glyph.Metrics;
            var em = (double)m.DesignEmHeight;
            var ascent = Math.Floor(-m.Ascent * size / em + 0.5);
            var descent = Math.Floor(m.Descent * size / em + 0.5);
            var (typoAscent, typoDescent) = Typo(glyph) ?? (0, 0);
            var emDescent = typoAscent > 0 && Normalised(typoAscent, typoDescent, size) is { } d ? d : Normalised(ascent, descent, size) ?? 0;
            return new Metrics(ascent, descent, Math.Floor(emDescent) + 1, Math.Max(1, size / 10));
        }

        /// <summary>
        /// <c>TrySetNormalizedTypoAscentAndDescent</c>: the em height's descent, the size less the ascent's share of it,
        /// each in 1/64 px.
        /// </summary>
        private static double? Normalised(double ascent, double descent, double size)
        {
            var height = ascent + descent;
            if (height <= 0 || ascent < 0 || ascent > height) return null;
            static double Unit(double v) => Math.Round(v * 64, MidpointRounding.AwayFromZero) / 64;
            return Unit(size) - Unit(ascent * size / height);
        }

        /// <summary>The OS/2 table's sTypoAscender and sTypoDescender (the descender made positive), as Chromium reads them.</summary>
        private static (double Ascent, double Descent)? Typo(GlyphTypeface glyph)
        {
            if (!glyph.PlatformTypeface.TryGetTable(OpenTypeTag.Parse("OS/2"), out var table) || table.Length < 72) return null;
            var bytes = table.Span;
            return ((short)((bytes[68] << 8) | bytes[69]), -(short)((bytes[70] << 8) | bytes[71]));
        }
    }
}

/// <summary>
/// One fragment of a link: its box (for text, a line's content area), the line's baseline, whether it is text, and
/// where its underline's top is and how thick, before they are snapped to pixels.
/// </summary>
internal readonly record struct LinkFragment(Rect Box, double Baseline, bool IsText, double UnderlineTop, double UnderlineThickness);
