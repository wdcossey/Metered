using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Metered.Controls;

/// <summary>
/// A <see cref="TextBlock"/> whose text sits in its <see cref="TextBlock.LineHeight"/> as a browser sets it, whatever the line
/// height, and in particular where it is less than the font's own height (#245). CSS splits the difference between a fixed <c>line-height</c> and the
/// primary font's ascent and descent into half-leading above and below, negative where the line is shorter (CSS 2.2 §10.8.1),
/// so the glyphs stay centred on the line and overflow it on both sides. Avalonia 12.1.4 centres them only where the line is
/// taller; a shorter line is clamped at the top (<c>TextLineImpl.CreateLineMetrics</c>: the baseline at the ascent), so the
/// glyphs hang below their line and, as a <see cref="TextBlock"/> clips to its bounds, are cut at the foot. This one draws
/// its lines where Chromium puts them, and draws past its bounds as CSS's inline content does: its box is a TextBlock's.
/// </summary>
/// <remarks>
/// <para>The baseline is Chromium 141's: the primary font's ascent and descent at the font size, each rounded to a whole pixel
/// (<c>FontMetrics::AscentDescentWithHacks</c>, <c>platform/fonts/font_metrics.cc</c>: <c>SkScalarRoundToScalar</c>), and the
/// ascent's half-leading floored (<c>CalculateLeadingSpace</c>, <c>core/layout/inline/line_utils.cc</c>):
/// <c>baseline = ascent + floor((line-height − (ascent + descent)) / 2)</c>. The primary font is the typeface of the
/// TextBlock's own font family, style, weight and stretch, as Avalonia resolves it for the line's default run, whatever font
/// a fallback draws the glyphs in (a flag emoji's), as CSS's strut is the first available font's. Chromium on Linux and
/// Android borrows a pixel from the ascent where the descent rounds down, under subpixel positioning only; headless
/// Chromium 141 on Linux didn't (Instrument Sans at 21, 25, 29 and 33 px on a 16 px line: no borrow), and it isn't done
/// here. The rounding is in CSS pixels, as headless Chromium at a device scale of 4 rounds it (its baselines whole CSS
/// pixels, and the flag's inked rows the same as Metered's at a render scaling of 4). Where a typeface can't be resolved,
/// the text draws as a TextBlock's (a TextBlock's own layout needs the same typeface).</para>
/// <para>Only the drawing moves: the box, its layout, hit testing and <see cref="TextLayout"/>'s positions are a
/// TextBlock's, as CSS's line box is the line height's whatever its glyphs overflow; the shift is at most half the
/// difference between the font's height and the line's.</para>
/// <para>Every line is moved by the first line's difference, so it is for one line of text, a flag emoji's
/// (<see cref="PhoneInputFlagContainer"/>). With no line height set (CSS's <c>normal</c>) it draws as a TextBlock.</para>
/// </remarks>
internal class CssLineTextBlock : TextBlock
{
    static CssLineTextBlock()
    {
        // CSS's inline content overflows its line box unclipped; the box round it clips (overflow: hidden), if any.
        ClipToBoundsProperty.OverrideDefaultValue<CssLineTextBlock>(false);
    }

    // The shift for the layout it was worked out for: a TextBlock makes a new layout whenever its text, font, size or
    // line height changes, so a layout of its own is the key.
    private TextLayout? _shiftLayout;
    private double _shift;

    /// <summary>How far down Chromium's baseline is from Avalonia's on the first line: what the drawing is moved by.</summary>
    internal double LeadingShift
    {
        get
        {
            var layout = TextLayout;
            if (!ReferenceEquals(layout, _shiftLayout))
            {
                _shift = Shift(layout);
                _shiftLayout = layout;
            }

            return _shift;
        }
    }

    private double Shift(TextLayout layout)
    {
        var lineHeight = LineHeight;
        if (double.IsNaN(lineHeight) || lineHeight <= 0) return 0;
        var lines = layout.TextLines;
        if (lines.Count == 0) return 0;
        if (!FontManager.Current.TryGetGlyphTypeface(new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), out var glyphs)) return 0;
        var metrics = glyphs.Metrics;
        var scale = FontSize / metrics.DesignEmHeight;
        // SkScalarRoundToScalar: floor(x + 0.5). Avalonia's ascent is negative, as Skia's fAscent.
        var ascent = Math.Floor(-metrics.Ascent * scale + 0.5);
        var descent = Math.Floor(metrics.Descent * scale + 0.5);
        var baseline = ascent + Math.Floor((lineHeight - (ascent + descent)) / 2);
        return baseline - lines[0].Baseline;
    }

    protected override void RenderTextLayout(DrawingContext context, Point origin) =>
        base.RenderTextLayout(context, origin + new Vector(0, LeadingShift));
}
