using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace Metered.Controls;

/// <summary>
/// A <see cref="TextBlock"/> whose text sits in its <see cref="TextBlock.LineHeight"/> where a browser puts it, whatever the
/// line height, and in particular where it is less than the font's own height (#245, #259). CSS splits the difference between
/// a fixed <c>line-height</c> and the primary font's ascent and descent into half-leading above and below, negative where the
/// line is shorter (CSS 2.2 §10.8.1), so the glyphs stay centred on the line and overflow it on both sides. Avalonia 12.1.4
/// centres them only where the line is taller; a shorter line is clamped at the top (<c>TextLineImpl.CreateLineMetrics</c>:
/// the baseline at the ascent), so the glyphs hang below their line and, as a <see cref="TextBlock"/> clips to its bounds,
/// are cut at the foot. This one draws its lines where Chromium puts them, and draws past its bounds as CSS's inline content
/// does: its box is a TextBlock's.
/// </summary>
/// <remarks>
/// <para>The baseline is Chromium's (<see cref="CentredLine"/>), measured in headless Chromium 141 with Metered's fonts
/// (<c>tools/reference/text-line-chromium.js</c>, <c>tools/reference/phone-input-flag.js</c>). Only the drawing moves: the
/// box, its layout, hit testing and <see cref="TextLayout"/>'s positions are a TextBlock's, as CSS's line box is the line
/// height's whatever its glyphs overflow.</para>
/// <para>Its style key is <see cref="TextBlock"/>'s, so an app's <c>TextBlock</c> styles reach it as they reach the text block
/// Avalonia makes for text content. Where the text of Base Web's controls is a string, their parts make one of these
/// (<see cref="TextTemplate"/>; <see cref="CentredLineAccessText"/> where a presenter recognises access keys): PhoneInput's
/// flag (<see cref="PhoneInputFlagContainer"/>), FormControl's label, Badge's text, the Button's, a tab's title, Radio's
/// label, ProgressBar's label, Menu's group headers and Tag's text.</para>
/// </remarks>
internal class CentredLineTextBlock : TextBlock
{
    static CentredLineTextBlock()
    {
        // CSS's inline content overflows its line box unclipped; the box round it clips (overflow: hidden), if any.
        ClipToBoundsProperty.OverrideDefaultValue<CentredLineTextBlock>(false);
    }

    /// <summary>
    /// A presenter's template for content that is a string: one of these, its text the content's, as Avalonia's default
    /// template makes a TextBlock of it. Any other content is left to the app's data templates and Avalonia's default.
    /// </summary>
    public static IDataTemplate TextTemplate { get; } = new FuncDataTemplate<string>((text, _) => new CentredLineTextBlock { Text = text });

    private CentredLine _line;

    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <summary>How far down Chromium's baseline is from Avalonia's on the first line: what the drawing is moved by.</summary>
    internal double LeadingShift => _line.Shift(this, TextLayout);

    protected override void RenderTextLayout(DrawingContext context, Point origin) =>
        base.RenderTextLayout(context, origin + new Vector(0, LeadingShift));
}
