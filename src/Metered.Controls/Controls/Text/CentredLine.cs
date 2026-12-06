using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Metered.Controls;

/// <summary>
/// Where Chromium puts a text block's first baseline on its line, against where Avalonia 12.1.4's line puts it: the shift
/// <see cref="CentredLineTextBlock"/> and <see cref="CentredLineAccessText"/> draw their text by, kept for the layout it was
/// worked out for (a TextBlock makes a new layout whenever its text, font, size or line height changes).
/// </summary>
/// <remarks>
/// <para>Chromium 141's baseline: the primary font's ascent and descent at the font size, each rounded to a whole pixel
/// (<c>FontMetrics::AscentDescentWithHacks</c>, <c>platform/fonts/font_metrics.cc</c>: <c>SkScalarRoundToScalar</c>), and the
/// ascent's half-leading floored (<c>CalculateLeadingSpace</c>, <c>core/layout/inline/line_utils.cc</c>):
/// <c>baseline = ascent + floor((line-height − (ascent + descent)) / 2)</c>. Measured for each of Base Web's type tokens with
/// Metered's fonts (<c>tools/reference/text-line-chromium.js</c>). The primary font is the typeface of the text block's own
/// font family, style, weight and stretch, as Avalonia resolves it for the line's default run, whatever font a fallback
/// draws the glyphs in (a flag emoji's), as CSS's strut is the first available font's. Chromium on Linux and Android borrows
/// a pixel from the ascent where the descent rounds down, under subpixel positioning only; headless Chromium 141 on Linux
/// didn't (Instrument Sans at 21, 25, 29 and 33 px on a 16 px line: no borrow), and it isn't done here. The rounding is in
/// CSS pixels, as headless Chromium at a device scale of 4 rounds it (its baselines whole CSS pixels). Where a typeface can't
/// be resolved, the text draws as a TextBlock's (a TextBlock's own layout needs the same typeface). With no line height set
/// (CSS's <c>normal</c>) it draws as a TextBlock.</para>
/// <para>Avalonia's line puts its baseline at the largest ascent of its runs where the line is no taller than their height,
/// and centres them unrounded where it is taller; Chromium's rounding moves text on a taller line by under a pixel too, and
/// this follows it there as well. Every line is moved by the first line's difference: right where each line holds the
/// same fonts (one line, or a label's wrapped text in its own font), and a line whose fallback is taller than the first's is
/// moved as the first.</para>
/// </remarks>
internal struct CentredLine
{
    private TextLayout? _layout;
    private double _shift;

    public double Shift(TextBlock text, TextLayout layout)
    {
        if (!ReferenceEquals(layout, _layout))
        {
            _shift = Compute(text, layout);
            _layout = layout;
        }

        return _shift;
    }

    private static double Compute(TextBlock text, TextLayout layout)
    {
        var lineHeight = text.LineHeight;
        if (double.IsNaN(lineHeight) || lineHeight <= 0) return 0;
        var lines = layout.TextLines;
        if (lines.Count == 0) return 0;
        if (!FontManager.Current.TryGetGlyphTypeface(new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), out var glyphs)) return 0;
        var metrics = glyphs.Metrics;
        var scale = text.FontSize / metrics.DesignEmHeight;
        // SkScalarRoundToScalar: floor(x + 0.5). Avalonia's ascent is negative, as Skia's fAscent.
        var ascent = Math.Floor(-metrics.Ascent * scale + 0.5);
        var descent = Math.Floor(metrics.Descent * scale + 0.5);
        var baseline = ascent + Math.Floor((lineHeight - (ascent + descent)) / 2);
        return baseline - lines[0].Baseline;
    }
}
