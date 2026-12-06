using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Metered.Controls;

/// <summary>
/// <see cref="CentredLineTextBlock"/> as an <see cref="AccessText"/>, for a presenter that recognises access keys (Button's
/// and Radio's), so a string's <c>_</c> still marks its access key as Avalonia's own template makes it. Its access key's
/// underline, shown while Alt is held, is drawn where Avalonia's text would be (up to 0.6 px off the shifted glyphs at Base
/// Web's tokens): <c>AccessText</c> draws it after the text from the layout's own positions, in a method only Avalonia
/// can override.
/// </summary>
internal class CentredLineAccessText : AccessText
{
    static CentredLineAccessText()
    {
        ClipToBoundsProperty.OverrideDefaultValue<CentredLineAccessText>(false);
    }

    private CentredLine _line;

    protected override Type StyleKeyOverride => typeof(AccessText);

    /// <summary>How far down Chromium's baseline is from Avalonia's on the first line: what the drawing is moved by.</summary>
    internal double LeadingShift => _line.Shift(this, TextLayout);

    protected override void RenderTextLayout(DrawingContext context, Point origin) =>
        base.RenderTextLayout(context, origin + new Vector(0, LeadingShift));
}
