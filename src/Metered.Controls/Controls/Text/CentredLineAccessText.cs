using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace Metered.Controls;

/// <summary>
/// <see cref="CentredLineTextBlock"/> as an <see cref="AccessText"/>, for a presenter that recognises access keys (Button's
/// and Radio's), so a string's <c>_</c> still marks its access key as Avalonia's own template makes it. Its access key's
/// underline is drawn where Avalonia's text would be, as <c>AccessText</c> draws it after the text from the layout's own
/// positions.
/// </summary>
internal class CentredLineAccessText : AccessText
{
    static CentredLineAccessText()
    {
        ClipToBoundsProperty.OverrideDefaultValue<CentredLineAccessText>(false);
    }

    /// <summary>
    /// A presenter's template for content that is a string, where it recognises access keys: one of these, as Avalonia's
    /// <c>FuncDataTemplate.Access</c> makes an AccessText of it. Any other content is left to the app's data templates and
    /// Avalonia's default.
    /// </summary>
    public static IDataTemplate TextTemplate { get; } = new FuncDataTemplate<string>((text, _) => new CentredLineAccessText { Text = text });

    private CentredLine _line;

    protected override Type StyleKeyOverride => typeof(AccessText);

    /// <summary>How far down Chromium's baseline is from Avalonia's on the first line: what the drawing is moved by.</summary>
    internal double LeadingShift => _line.Shift(this, TextLayout);

    protected override void RenderTextLayout(DrawingContext context, Point origin) =>
        base.RenderTextLayout(context, origin + new Vector(0, LeadingShift));
}
