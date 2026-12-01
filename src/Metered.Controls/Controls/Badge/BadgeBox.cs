using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.Layout;

namespace Metered.Controls;

/// <summary>
/// The <c>Badge</c> part of a badge: Base Web's <c>StyledBadge</c>, <c>StyledNotificationCircle</c> or
/// <c>StyledHintDot</c>, by the control. A box with its fill, its radius, its padding or its border, and its content (a
/// hint dot has none) laid out as its CSS flex row lays it out: down the middle, at the start or in the middle across.
/// Its colours and font are its theme's, which the text it makes for its content takes.
/// </summary>
public class BadgeBox : ContentPresenter
{
    public BadgeBox()
    {
        DataTemplates.Add(new OwnText(this));
    }

    /// <summary>
    /// React's rendering of a child: a boolean renders nothing (<c>{false}</c>, <c>{true}</c>); anything else is itself.
    /// The templates give it the anchor and the content.
    /// </summary>
    public static IValueConverter Rendered { get; } = new FuncValueConverter<object?, object?>(Render);

    internal static object? Render(object? value) => value is bool ? null : value;

    /// <summary>
    /// The content measured at its own size, whatever room the box has (a flex item's), so that one larger than the box is
    /// centred over it, overflowing both ways; the box as large as its content and its padding and border, which its own
    /// width and height then fix (a notification circle's, a hint dot's, a badge's height).
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize);
        if (Child is not { } child) return size;
        child.Measure(Size.Infinity);
        var edge = Padding + BorderThickness;
        return new Size(child.DesiredSize.Width + edge.Left + edge.Right, child.DesiredSize.Height + edge.Top + edge.Bottom);
    }

    /// <summary>
    /// The content as a CSS flex row lays out its one item: at its own size (a flex item doesn't stretch across, and with
    /// align-items: center not down either), inside the padding and border, at the start across or in the middle
    /// (<see cref="ContentPresenter.HorizontalContentAlignment"/>: justify-content), in the middle down
    /// (<see cref="ContentPresenter.VerticalContentAlignment"/>: align-items), overflowing both ways where it is larger.
    /// Avalonia's content presenter would stretch an item narrower than a box of a fixed width to the box's.
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not { } child) return finalSize;
        var edge = Padding + BorderThickness;
        var inner = finalSize.Deflate(edge);
        var size = child.DesiredSize;
        var x = HorizontalContentAlignment switch
        {
            HorizontalAlignment.Center => (inner.Width - size.Width) / 2,
            HorizontalAlignment.Right => inner.Width - size.Width,
            _ => 0,
        };
        var y = VerticalContentAlignment switch
        {
            VerticalAlignment.Center => (inner.Height - size.Height) / 2,
            VerticalAlignment.Bottom => inner.Height - size.Height,
            _ => 0,
        };
        child.Arrange(new Rect(edge.Left + x, edge.Top + y, size.Width, size.Height));
        return finalSize;
    }

    /// <summary>
    /// The template for content React renders as text, a string or a number (as JavaScript's <c>String(n)</c> writes it,
    /// whatever the culture): one line as tall as its line height, centred down the box, as the flex row
    /// (<c>alignItems: center</c>) centres its text; drawn whole where it is taller than the box. A control is laid out
    /// as itself, and any other content is left to the app's data templates. The box takes it for its own content only, not
    /// for that of a presenter inside it (<see cref="OwnText"/>).
    /// </summary>
    public static IDataTemplate TextTemplate { get; } = new FuncDataTemplate<object>(IsText, (content, _) =>
    {
        var line = new TextBlock { Text = TextOf(content), VerticalAlignment = VerticalAlignment.Center };
        line.Bind(HeightProperty, line.GetObservable(TextBlock.LineHeightProperty));
        return line;
    });

    internal static bool IsText(object? content) =>
        content is string or sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;

    internal static string TextOf(object? content) => content switch
    {
        string s => s,
        double d => Slider.JsNumber(d),
        // A float's own shortest digits (0.1f is 0.1), and a decimal's value without its trailing zeros (1.50m is 1.5), each
        // as the number JavaScript would hold.
        float f => Slider.JsNumber(double.Parse(f.ToString("R", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture)),
        decimal m => Slider.JsNumber((double)m),
        IFormattable n => n.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => "",
    };

    /// <summary>
    /// <see cref="TextTemplate"/> for the box's own content alone: a data template in its <c>DataTemplates</c> is found by
    /// any presenter inside it too, which keeps its own (a button's text in the badge's content). Avalonia's content
    /// presenter would apply a <c>ContentTemplate</c> to a control as well, which is laid out as itself here.
    /// </summary>
    private sealed class OwnText(BadgeBox box) : IDataTemplate
    {
        public bool Match(object? data) => ReferenceEquals(data, box.Content) && TextTemplate.Match(data);

        public Control? Build(object? param) => TextTemplate.Build(param);
    }
}
