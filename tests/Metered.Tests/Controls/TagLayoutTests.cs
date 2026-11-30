using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Metered.Controls;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Controls;

/// <summary>
/// A tag's boxes by size, closeable or not, with a start enhancer or not, with its margin or not, against Base Web's own
/// style functions evaluated with the props tag.js gave them (TagOracle's layout): the root's height, margin, padding,
/// border, radius and type; the text's widest; the action's margin and icon; the enhancer's padding and the size tag.js
/// gives it; and where each lands in the root's centred row. And contentMaxWidth.
/// </summary>
public class TagLayoutTests
{
    public static TheoryData<string, bool, bool, bool> Cases =>
        new(TagOracle.Data.Layout.Select(c => (c.Size, c.Closeable, c.Enhancer, c.NoMargin)));

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void A_tags_boxes_are_Base_Webs(string size, bool closeable, bool enhancer, bool noMargin)
    {
        var c = TagOracle.Data.Layout.Single(x => x.Size == size && x.Closeable == closeable && x.Enhancer == enhancer && x.NoMargin == noMargin);
        var icon = new Border { Background = Brushes.Transparent };
        var tag = new MeteredTag { Content = "Label", Size = TagOracle.Size(size), Closeable = closeable, NoMargin = noMargin, StartEnhancer = enhancer ? icon : null };
        // The enhancer an app gives, sized as tag.js sizes Base Web's (its size prop).
        icon.Bind(Layoutable.WidthProperty, tag.GetObservable(MeteredTag.ActionSizeProperty));
        icon.Bind(Layoutable.HeightProperty, tag.GetObservable(MeteredTag.ActionSizeProperty));
        var page = new StackPanel { Children = { tag } };
        using var scene = new Scene(page);
        var root = TagColourTests.Root(tag);

        Assert.Equal(c.Height, root.Bounds.Height);
        Assert.Equal(new Thickness(c.Margin[0], c.Margin[1], c.Margin[2], c.Margin[3]), root.Margin);
        Assert.Equal(new Thickness(c.Padding[0], c.Padding[1], c.Padding[2], c.Padding[3]), root.Padding);
        Assert.Equal(new Thickness(c.Border), root.BorderThickness);
        Assert.Equal(new CornerRadius(c.Radius), root.CornerRadius);
        // The overlay's shape: the border box, its corners the root's grown by the border's width (tag.js's ::before, its
        // radius the root's, and its box-shadow's spread, the border's width).
        var shape = root.OverlayShape();
        Assert.Equal(new Rect(root.Bounds.Size), shape.Rect);
        Assert.Equal(new Vector(c.Radius + c.Border, c.Radius + c.Border), shape.RadiiTopLeft);
        Assert.Equal(new Vector(c.Radius + c.Border, c.Radius + c.Border), shape.RadiiBottomRight);
        Assert.Equal(c.Font.FontSize, root.GetValue(TextElement.FontSizeProperty));
        Assert.Equal(Enum.Parse<FontWeight>(c.Font.FontWeight), root.GetValue(TextElement.FontWeightProperty));
        Assert.Equal(c.Font.LineHeight, root.GetValue(TextBlock.LineHeightProperty));
        // An inline flex box: as wide as its content, at its margin's start.
        Assert.Equal(new Point(c.Margin[0], c.Margin[1]), root.TranslatePoint(default, page));
        Assert.Equal(HorizontalAlignment.Left, root.HorizontalAlignment);

        var text = (ContentPresenter)tag.Part(MeteredTag.TextPart)!;
        Assert.Equal(c.TextMaxWidth, text.MaxWidth);
        // The row's items centred in the root's inside.
        var inside = root.Bounds.Height - c.Padding[1] - c.Padding[3] - 2 * c.Border;
        Assert.Equal(c.Padding[1] + c.Border + (inside - text.Bounds.Height) / 2, text.TranslatePoint(default, root)!.Value.Y, 3);

        var x = c.Border + c.Padding[0];
        var container = (ContentPresenter)tag.Part(MeteredTag.StartEnhancerContainerPart)!;
        Assert.Equal(c.EnhancerContainer is not null, container.IsVisible);
        if (c.EnhancerContainer is { } e)
        {
            Assert.Equal(e.Size, tag.ActionSize);
            Assert.Equal(new Thickness(0, 0, e.PaddingRight, 0), container.Padding);
            Assert.Equal(x, container.TranslatePoint(default, root)!.Value.X, 3);
            Assert.Equal(e.Size, icon.Bounds.Width);
            x += e.Size + e.PaddingRight;
        }

        Assert.Equal(x, text.TranslatePoint(default, root)!.Value.X, 3);
        x += text.Bounds.Width;
        var action = (Border)tag.Part(MeteredTag.ActionPart)!;
        Assert.Equal(c.Action is not null, action.IsVisible);
        if (c.Action is { } a)
        {
            Assert.Equal(new Thickness(a.MarginLeft, 0, 0, 0), action.Margin);
            Assert.Equal(x + a.MarginLeft, action.TranslatePoint(default, root)!.Value.X, 3);
            var actionIcon = (InputIcon)tag.Part(MeteredTag.ActionIconPart)!;
            Assert.Equal(a.IconSize, actionIcon.Bounds.Width);
            Assert.Equal(a.IconSize, actionIcon.Bounds.Height);
            Assert.Equal(a.IconSize, tag.ActionSize);
            Assert.Equal(Rect.Parse(TagOracle.Data.ActionIconViewBox.Replace(' ', ',')), actionIcon.ViewBox);
            // Centred in the row (tag.js's flex Action, its items centred).
            Assert.Equal(c.Padding[1] + c.Border + (inside - a.IconSize) / 2, actionIcon.TranslatePoint(default, root)!.Value.Y, 3);
            x += a.MarginLeft + a.IconSize;
        }

        Assert.Equal(x + c.Padding[2] + c.Border, root.Bounds.Width, 3);
    }

    public static TheoryData<int> MaxWidthCases => new(Enumerable.Range(0, TagOracle.Data.ContentMaxWidth.Length));

    [AvaloniaTheory]
    [MemberData(nameof(MaxWidthCases))]
    public void contentMaxWidth_cuts_the_text_where_Base_Webs_does(int i)
    {
        var c = TagOracle.Data.ContentMaxWidth[i];
        var tag = new MeteredTag { Content = "A long label, longer than any of the widths here, cut with an ellipsis where it ends" };
        // Base Web's unset is Metered's null; its null (CSS's auto) is infinity; a length its pixels.
        if (c.Given.ValueKind == System.Text.Json.JsonValueKind.Null) tag.ContentMaxWidth = double.PositiveInfinity;
        else if (c.Given.ValueKind == System.Text.Json.JsonValueKind.Number) tag.ContentMaxWidth = c.Given.GetDouble();
        else if (c.Given.GetString() != "unset") tag.ContentMaxWidth = double.Parse(c.Given.GetString()!.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture);
        using var scene = new Scene(new StackPanel { Children = { tag } }, width: 2000);
        var text = (ContentPresenter)tag.Part(MeteredTag.TextPart)!;
        Assert.Equal(c.MaxWidth ?? double.PositiveInfinity, text.MaxWidth);
        if (c.MaxWidth is { } most) Assert.Equal(most, text.Bounds.Width);
        else Assert.True(text.Bounds.Width > 400, $"{text.Bounds.Width}");
        Assert.Equal(TextTrimming.CharacterEllipsis, text.GetValue(TextBlock.TextTrimmingProperty));
        Assert.Equal(TextWrapping.NoWrap, text.GetValue(TextBlock.TextWrappingProperty));

        // Unset again: the theme's.
        tag.ContentMaxWidth = null;
        scene.Pump();
        Assert.Equal(TagOracle.Data.ContentMaxWidth.Single(x => x.Given.ValueKind == System.Text.Json.JsonValueKind.String && x.Given.GetString() == "unset").MaxWidth, text.MaxWidth);
    }

    [AvaloniaFact]
    public void A_contentMaxWidth_a_browser_drops_or_reads_as_unset_is_so()
    {
        var unset = TagOracle.Data.ContentMaxWidth.Single(x => x.Given.ValueKind == System.Text.Json.JsonValueKind.String && x.Given.GetString() == "unset").MaxWidth;
        var tag = new MeteredTag { Content = "A long label, longer than any of the widths here, cut with an ellipsis where it ends", ContentMaxWidth = double.NaN };
        using var scene = new Scene(new StackPanel { Children = { tag } }, width: 2000);
        var text = (ContentPresenter)tag.Part(MeteredTag.TextPart)!;
        // NaN is falsy to `$contentMaxWidth || scale3200`, as 0 is: the theme's.
        Assert.Equal(unset, text.MaxWidth);
        // A negative length is one a browser drops: no maximum.
        tag.ContentMaxWidth = -5;
        scene.Pump();
        Assert.Equal(double.PositiveInfinity, text.MaxWidth);
        Assert.True(text.Bounds.Width > 400, $"{text.Bounds.Width}");
    }
}
