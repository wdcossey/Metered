using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;
using Button = Metered.Controls.Button;
using Menu = Metered.Controls.Menu;
using ProgressBar = Metered.Controls.ProgressBar;

namespace Metered.Tests.Typography;

/// <summary>
/// Text on its line where a browser puts it (#259), against headless Chromium with Metered's fonts
/// (<c>tools/reference/text-line-chromium.js</c>, <c>text-line.oracle.json</c>). CSS centres a line's glyphs on it with a
/// half-leading, negative where the line is shorter than the font (CSS 2.2 §10.8.1), and Chromium rounds the font's ascent
/// and descent and floors the half-leading; Avalonia 12.1.4 clamps a shorter line at the top, so text in Base Web's
/// <c>LabelSmall</c> and <c>font250</c> (14 px on 16, Instrument Sans 1.22 em tall) hangs below it and is cut at its foot
/// (<see cref="CentredLineTextBlock"/>). Each of Base Web's type tokens on a line of its own: the baseline, and the rows the
/// text inks. Each part of a control whose text Base Web sets in <c>LabelSmall</c> or <c>font250</c>, at each size where its
/// size changes the token: the rows its text inks, relative to the part's top, as drawn. Drawn at a render scaling of 4, as
/// the browser was measured at a device scale of 4, so a row is a quarter of a pixel; the rows are the ones that change when
/// the text alone is made transparent, as the tool reads Chromium's.
/// </summary>
public class TextLineTests
{
    private const double Scale = 4;

    // A row's anti-aliased edge can fall either side of the threshold in two renderers: a device pixel.
    private const double Row = 1 / Scale;

    // The glyphs' own top and foot: Avalonia's Skia and Chromium rasterise and hint the same outlines to within a CSS pixel
    // of each other at Base Web's tokens (measured: Instrument Sans's capital at 18 px is 12.25 px tall in Avalonia, 13.25
    // in Chromium, on the same baseline), so the place of the line is read from the baseline as drawn, and the ink's
    // extent within a pixel.
    private const double Glyph = 1;

    private static readonly JsonDocument Document = Load();

    private static JsonElement Root => Document.RootElement;

    private static string Sample => Root.GetProperty("sample").GetString()!;

    private static JsonDocument Load()
    {
        using var stream = typeof(TextLineTests).Assembly.GetManifestResourceStream("Metered.Tests.Reference.text-line.oracle.json")
            ?? throw new InvalidOperationException("text-line.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonDocument.Parse(stream);
    }

    public static TheoryData<string> Tokens() => [.. Root.GetProperty("tokens").EnumerateObject().Select(t => t.Name)];

    public static TheoryData<string> Lines() => [.. Root.GetProperty("lines").EnumerateObject().Select(t => t.Name)];

    public static TheoryData<string> Controls() => [.. Root.GetProperty("controls").EnumerateObject().Select(t => t.Name)];

    private static Scene Show(Control control)
    {
        var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { control } });
        scene.Window.SetRenderScaling(Scale);
        scene.Pump();
        return scene;
    }

    /// <summary>
    /// The rows that change when the text's foreground alone is made transparent, over its width, 12 px above and below its
    /// box, and the foot of the first glyph's (the sample's capital, on the baseline), over the columns from the text's first
    /// inked one for its advance less a pixel, relative to the frame's top, as text-line-chromium.js reads Chromium's.
    /// </summary>
    internal static (double Top, double Bottom, double Foot) Inked(Scene scene, TextBlock text, Visual frame)
    {
        // Each capture the whole window drawn afresh: a redraw of the text's region alone draws the antialiased edges of what
        // is round it over themselves (ProgressBarRounded's track), which would read as ink.
        WriteableBitmap Whole()
        {
            var background = scene.Window.Background;
            scene.Window.Background = new SolidColorBrush(background is ISolidColorBrush b ? b.Color : default);
            scene.Pump();
            scene.Window.Background = background;
            return scene.Capture();
        }

        WriteableBitmap drawn = Whole();
        // Over whatever foreground it has, at animation priority, and let go after: its own value kept.
        WriteableBitmap blank;
        using (text.SetValue(TextBlock.ForegroundProperty, Brushes.Transparent, BindingPriority.Animation))
        {
            blank = Whole();
        }

        var at = text.TranslatePoint(default, scene.Window)!.Value;
        var top0 = frame.TranslatePoint(default, scene.Window)!.Value.Y;
        bool Inks(int x, int y)
        {
            Color a = Frames.PixelAt(drawn, x, y), b = Frames.PixelAt(blank, x, y);
            return Math.Abs(a.R - b.R) > 24 || Math.Abs(a.G - b.G) > 24 || Math.Abs(a.B - b.B) > 24;
        }

        int y0 = (int)Math.Floor((at.Y - 12) * Scale), y1 = (int)Math.Ceiling((at.Y + text.Bounds.Height + 12) * Scale);
        int x0 = (int)Math.Floor(at.X * Scale), x1 = (int)Math.Ceiling((at.X + text.Bounds.Width) * Scale);
        double? top = null, bottom = null, foot = null;
        var from = x1;
        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                if (!Inks(x, y)) continue;
                top ??= y / Scale;
                bottom = (y + 1) / Scale;
                from = Math.Min(from, x);
                break;
            }
        }

        var span = (int)Math.Floor((text.TextLayout.HitTestTextPosition(0).Width - 1) * Scale);
        for (var y = y0; y < y1; y++)
        {
            for (var x = from; x < Math.Min(x1, from + span); x++)
            {
                if (!Inks(x, y)) continue;
                foot = (y + 1) / Scale;
                break;
            }
        }

        Assert.True(top.HasValue && foot.HasValue, "no text drawn");
        return (top!.Value - top0, bottom!.Value - top0, foot!.Value - top0);
    }

    /// <summary><see cref="Inked"/> with nothing from the text up to the window clipping it: the whole of its ink.</summary>
    private static (double Top, double Bottom, double Foot) InkedWhole(Scene scene, TextBlock text, Visual frame)
    {
        var clipped = text.GetSelfAndVisualAncestors().Where(v => v.ClipToBounds).ToList();
        foreach (var v in clipped) v.ClipToBounds = false;
        try
        {
            return Inked(scene, text, frame);
        }
        finally
        {
            foreach (var v in clipped)
            {
                v.ClearValue(Visual.ClipToBoundsProperty);
                if (!v.ClipToBounds) v.ClipToBounds = true;
            }
        }
    }

    /// <summary>
    /// The text's baseline as drawn where the browser draws it, to a device pixel; and its ink's top and bottom: cut where
    /// the browser cuts it (its box's edge, to a device pixel), and otherwise drawn whole (as its own ink with nothing
    /// clipping it) and within a pixel of the browser's.
    /// </summary>
    private static void AssertRows(JsonElement browser, (double Top, double Bottom, double Foot) drawn, (double Top, double Bottom, double Foot) whole, string what)
    {
        var visible = browser.GetProperty("visible");
        var ink = browser.GetProperty("ink");
        Assert.True(Math.Abs(visible.GetProperty("foot").GetDouble() - drawn.Foot) <= Row,
            $"{what}: its baseline drawn at {drawn.Foot}, the browser's at {visible.GetProperty("foot").GetDouble()}");
        foreach (var (edge, mine, all) in new[] { ("top", drawn.Top, whole.Top), ("bottom", drawn.Bottom, whole.Bottom) })
        {
            var theirs = visible.GetProperty(edge).GetDouble();
            if (theirs != ink.GetProperty(edge).GetDouble())
            {
                Assert.True(Math.Abs(theirs - mine) <= Row, $"{what}: its ink's {edge} cut at {mine}, the browser's at {theirs}");
            }
            else
            {
                Assert.True(mine == all, $"{what}: its ink's {edge} cut at {mine}, the whole of it at {all}, the browser's drawn whole");
                Assert.True(Math.Abs(theirs - mine) <= Glyph, $"{what}: its ink's {edge} at {mine}, the browser's at {theirs}");
            }
        }
    }

    /// <summary>A text block set in a token's family, size, weight and line height, from the theme's resources.</summary>
    private static T InToken<T>(T text, string token) where T : TextBlock
    {
        text.Text = Sample;
        text.HorizontalAlignment = HorizontalAlignment.Left;
        text.Bind(TextBlock.FontFamilyProperty, text.GetResourceObservable($"typography.{token}.fontFamily"));
        text.Bind(TextBlock.FontSizeProperty, text.GetResourceObservable($"typography.{token}.fontSize"));
        text.Bind(TextBlock.FontWeightProperty, text.GetResourceObservable($"typography.{token}.fontWeight"));
        text.Bind(TextBlock.LineHeightProperty, text.GetResourceObservable($"typography.{token}.lineHeight"));
        return text;
    }

    // Each token on a line of its own: the line's height, the baseline where Chromium puts it, and the glyphs drawn there.
    [AvaloniaTheory]
    [MemberData(nameof(Tokens))]
    public void A_tokens_text_sits_on_its_line_where_a_browser_puts_it(string token)
    {
        var expected = Root.GetProperty("tokens").GetProperty(token);
        var text = InToken(new CentredLineTextBlock(), token);
        using var scene = Show(text);

        Assert.Equal(expected.GetProperty("fontSize").GetDouble(), text.FontSize);
        Assert.Equal(expected.GetProperty("lineHeight").GetDouble(), text.LineHeight);
        Assert.Equal(expected.GetProperty("lineHeight").GetDouble(), text.Bounds.Height, 3);
        Assert.Equal(expected.GetProperty("baseline").GetDouble(), text.TextLayout.TextLines[0].Baseline + text.LeadingShift, 3);
        AssertRows(expected, Inked(scene, text, text), InkedWhole(scene, text, text), token);
    }

    // Lines no token sets, where the rounding of the descent moves the floored half-leading a pixel (25 and 33 px on 16).
    [AvaloniaTheory]
    [MemberData(nameof(Lines))]
    public void A_short_lines_text_sits_where_a_browser_puts_it(string line)
    {
        var expected = Root.GetProperty("lines").GetProperty(line);
        var text = new CentredLineTextBlock
        {
            Text = Sample,
            HorizontalAlignment = HorizontalAlignment.Left,
            FontSize = expected.GetProperty("fontSize").GetDouble(),
            FontWeight = (FontWeight)expected.GetProperty("fontWeight").GetInt32(),
            LineHeight = expected.GetProperty("lineHeight").GetDouble(),
        };
        text.Bind(TextBlock.FontFamilyProperty, text.GetResourceObservable("typography.LabelSmall.fontFamily"));
        using var scene = Show(text);

        Assert.StartsWith("UberMoveText,", expected.GetProperty("fontFamily").GetString());
        Assert.Equal(expected.GetProperty("baseline").GetDouble(), text.TextLayout.TextLines[0].Baseline + text.LeadingShift, 3);
        AssertRows(expected, Inked(scene, text, text), InkedWhole(scene, text, text), line);
    }

    // The tokens whose line is shorter than the font, by the browser's own content area (the rounded ascent and descent):
    // LabelSmall and font250 among them, where Avalonia's own line would put the baseline at the ascent.
    [AvaloniaFact]
    public void LabelSmall_and_font250_are_lines_shorter_than_their_font()
    {
        var shorter = Root.GetProperty("tokens").EnumerateObject()
            .Where(t => t.Value.GetProperty("contentArea").GetDouble() > t.Value.GetProperty("lineHeight").GetDouble())
            .Select(t => t.Name).ToList();
        Assert.Contains("LabelSmall", shorter);
        Assert.Contains("font250", shorter);

        foreach (var token in shorter)
        {
            var text = InToken(new TextBlock(), token);
            using var scene = Show(text);
            // Avalonia's line: clamped at the top, its baseline the ascent, below the browser's.
            Assert.True(text.TextLayout.TextLines[0].Baseline > Root.GetProperty("tokens").GetProperty(token).GetProperty("baseline").GetDouble(), token);
        }
    }

    /// <summary>A control of the case, its part the oracle's frame, and its text block.</summary>
    private static (Control Control, Func<Visual> Frame) Build(string name)
    {
        var size = name.Contains('.') ? name[(name.IndexOf('.') + 1)..] : null;
        static T Named<T>(Control c, string part) where T : Visual =>
            c.GetVisualDescendants().OfType<T>().First(v => v is StyledElement { Name: { } n } && n == part);

        switch (name.Split('.')[0])
        {
            case "formControlLabel":
            {
                var c = new FormControl { Label = Sample, Content = new Input() };
                return (c, () => Named<Control>(c, FormControl.LabelPart));
            }
            case "badge":
            {
                var c = new Badge { Content = Sample, Hierarchy = Enum.Parse<BadgeHierarchy>(size!, ignoreCase: true) };
                return (c, () => Named<Control>(c, BadgeBase.BadgePart));
            }
            case "button":
            {
                var c = new Button { Content = Sample, Size = Enum.Parse<ButtonSize>(size!, ignoreCase: true), HorizontalAlignment = HorizontalAlignment.Left };
                return (c, () => c);
            }
            case "tab":
            {
                var c = new Tabs { Items = { new Tab { Title = Sample, Content = "Content" } } };
                return (c, () => c.GetVisualDescendants().OfType<TabButton>().Single());
            }
            case "radio":
            {
                var c = new Radio { Content = Sample };
                return (c, () => Named<Control>(c, Radio.LabelPart));
            }
            case "progressBar":
            {
                var c = new ProgressBar
                {
                    Value = 50, ShowLabel = true, Size = Enum.Parse<ProgressBarSize>(size!, ignoreCase: true),
                    GetProgressLabel = (_, _, _) => Sample,
                };
                return (c, () => Named<Control>(c, ProgressBar.LabelPart));
            }
            case "progressBarRounded":
            {
                // Its text is the percentage, set as its template is applied; the sample in its place, as the oracle's own
                // styled component is given it.
                var c = new ProgressBarRounded { Progress = 0.5, Animate = false, Size = Enum.Parse<ProgressBarSize>(size!, ignoreCase: true) };
                c.TemplateApplied += (_, _) => ((TextBlock)Named<Control>(c, ProgressBarRounded.TextPart)).Text = Sample;
                return (c, () => Named<Control>(c, ProgressBarRounded.TextPart));
            }
            case "menuOptgroupHeader":
            {
                var c = new Menu { ItemsSource = new List<object> { new MenuGroup { Label = Sample, Items = { new MenuItemData { Label = "Option" } } } } };
                return (c, () => c.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == Sample));
            }
            case "tag":
            {
                var c = new Tag { Content = Sample, Size = Enum.Parse<TagSize>(size!, ignoreCase: true), Closeable = false };
                return (c, () => Named<Control>(c, Tag.RootPart));
            }
            case "selectTag":
            {
                var option = new SelectOption { Id = "a", Label = Sample };
                var c = new Select { Multi = true, Options = new List<object> { option }, Value = [option] };
                return (c, () => Named<Control>(c.GetVisualDescendants().OfType<SelectTag>().Single(), Tag.RootPart));
            }
            default:
                throw new ArgumentException("no such case: " + name);
        }
    }

    private static TextBlock TextOf(Control control) =>
        control.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == Sample || (t is AccessText && t.Text == Sample));

    // Each part's text where Base Web's own component puts it in a browser: the part as tall as the browser's, and the rows
    // its text inks, as drawn (a cut included), from the part's top.
    [AvaloniaTheory]
    [MemberData(nameof(Controls))]
    public void A_controls_text_is_drawn_where_a_browser_draws_it(string name)
    {
        var expected = Root.GetProperty("controls").GetProperty(name);
        var (control, frameOf) = Build(name);
        using var scene = Show(control);
        var frame = frameOf();
        var text = TextOf(control);

        Assert.Equal(expected.GetProperty("frame").GetProperty("height").GetDouble(), frame.Bounds.Height, 3);
        Assert.Equal(expected.GetProperty("fontSize").GetDouble(), text.FontSize);
        Assert.Equal(expected.GetProperty("lineHeight").GetDouble(), text.LineHeight);
        AssertRows(expected, Inked(scene, text, frame), InkedWhole(scene, text, frame), name);
    }

    // What draws each part's text: a centred line, an access text where the presenter recognises access keys; whether it is cut.
    [AvaloniaTheory]
    [MemberData(nameof(Controls))]
    public void A_controls_text_is_a_centred_line(string name)
    {
        var (control, _) = Build(name);
        using var scene = Show(control);
        var text = TextOf(control);
        Assert.True(text is CentredLineTextBlock or CentredLineAccessText, $"{name}: its text is a {text.GetType().Name}");
        Assert.Equal(name.StartsWith("button", StringComparison.Ordinal) || name == "radio", text is CentredLineAccessText);
        // Cut at its box only where Base Web's box is overflow: hidden (tag.js's Text span); elsewhere drawn whole, as CSS's
        // inline content overflows its line.
        Assert.Equal(name.StartsWith("tag", StringComparison.Ordinal) || name == "selectTag", text.ClipToBounds);
    }

    // An app's TextBlock styles reach the centred line as they reach the text block Avalonia makes for text content: its style
    // key is TextBlock's (AccessText's).
    [AvaloniaFact]
    public void An_apps_TextBlock_and_AccessText_styles_reach_it()
    {
        var label = new FormControl { Label = Sample, Content = new Input() };
        var button = new Button { Content = Sample };
        using var scene = Show(new StackPanel { Children = { label, button } });
        var textStyle = new Style(x => x.OfType<TextBlock>()) { Setters = { new Setter(TextBlock.TextDecorationsProperty, TextDecorations.Underline) } };
        var accessStyle = new Style(x => x.OfType<AccessText>()) { Setters = { new Setter(TextBlock.TextDecorationsProperty, TextDecorations.Strikethrough) } };
        scene.Window.Styles.Add(textStyle);
        scene.Window.Styles.Add(accessStyle);
        scene.Pump();

        Assert.Equal(TextDecorations.Underline, TextOf(label).TextDecorations);
        Assert.Equal(TextDecorations.Strikethrough, TextOf(button).TextDecorations);
    }

    // Text as a Button's enhancer is set in the button's type, on its line as the label beside it.
    [AvaloniaFact]
    public void A_buttons_text_enhancers_are_centred_lines()
    {
        var button = new Button { Content = Sample, Size = ButtonSize.Small, StartEnhancer = "+", EndEnhancer = "x" };
        using var scene = Show(button);
        var texts = button.GetVisualDescendants().OfType<TextBlock>().ToList();
        Assert.IsType<CentredLineTextBlock>(texts.Single(t => t.Text == "+"));
        Assert.IsType<CentredLineTextBlock>(texts.Single(t => t.Text == "x"));
        Assert.Equal(TextOf(button).LeadingShiftOf(), texts.Single(t => t.Text == "+").LeadingShiftOf(), 3);
    }

    // The Button's and Radio's text still marks its access key, as Avalonia's AccessText does.
    [AvaloniaFact]
    public void A_buttons_and_a_radios_text_keeps_its_access_key()
    {
        var button = new Button { Content = "_Save" };
        var radio = new Radio { Content = "_Keep" };
        using var scene = Show(new StackPanel { Children = { button, radio } });
        var b = button.GetVisualDescendants().OfType<CentredLineAccessText>().Single();
        var r = radio.GetVisualDescendants().OfType<CentredLineAccessText>().Single();
        Assert.Equal("s", b.AccessKey?.ToString().ToLowerInvariant());
        Assert.Equal("k", r.AccessKey?.ToString().ToLowerInvariant());
    }

    // Only what Avalonia's default template would take: a control is laid out as itself, and content an app's template
    // matches (its ContentTemplate, or a DataTemplates entry above the presenter) is the app's; other text content, a
    // number among it, is a centred line, its text the content's ToString, as Avalonia's.
    [AvaloniaFact]
    public void Only_what_Avalonias_default_template_takes_is_a_centred_line()
    {
        var own = new TextBlock { Text = "own" };
        var templated = new Button
        {
            Content = Sample,
            ContentTemplate = new FuncDataTemplate<string>((s, _) => new TextBlock { Text = s, Name = "app" }),
        };
        var labelled = new FormControl { Label = own, Content = new Input() };
        var number = new Button { Content = 42 };
        var inner = new ContentPresenter { Content = "inner" };
        var nested = new FormControl { Label = inner, Content = new Input() };
        // A presenter of its own, the logical parent of its content (the controls' own keep their content's), round another.
        var innerOwned = new ContentPresenter { Content = "inner owned" };
        var owner = new ContentPresenter { Content = innerOwned };
        CentredLineText.SetKind(owner, CentredLineTextKind.Text);
        var host = new StackPanel { Children = { new Radio { Content = Sample } } };
        host.DataTemplates.Add(new FuncDataTemplate<string>((s, _) => new TextBlock { Text = s, Name = "host" }));
        using var scene = Show(new StackPanel { Children = { templated, labelled, number, host, nested, owner } });

        var appText = templated.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == Sample);
        Assert.Equal("app", appText.Name);
        Assert.IsNotType<CentredLineAccessText>(appText);
        Assert.Same(own, labelled.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "own"));
        Assert.Equal("42", Assert.IsType<CentredLineAccessText>(number.GetVisualDescendants().OfType<TextBlock>().Single()).Text);
        var hosted = host.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == Sample);
        Assert.Equal("host", hosted.Name);
        Assert.IsNotType<CentredLineAccessText>(hosted);
        // A presenter inside the label's content keeps Avalonia's own.
        Assert.Equal(typeof(TextBlock), inner.GetVisualDescendants().OfType<TextBlock>().Single().GetType());
        // And where the presenter is its content's logical parent, so the inner one finds its template: only the presenter's own
        // content is its.
        Assert.Contains(owner, innerOwned.GetLogicalAncestors());
        Assert.Equal(typeof(TextBlock), innerOwned.GetVisualDescendants().OfType<TextBlock>().Single().GetType());
    }

    // The shift follows a change of size: the Button made small then large draws its text where the browser draws each.
    [AvaloniaFact]
    public void The_text_follows_a_size_changed_while_shown()
    {
        var button = new Button { Content = Sample, Size = ButtonSize.Large, HorizontalAlignment = HorizontalAlignment.Left };
        using var scene = Show(button);
        Inked(scene, TextOf(button), button);
        button.Size = ButtonSize.Small;
        scene.Pump();
        AssertRows(Root.GetProperty("controls").GetProperty("button.small"), Inked(scene, TextOf(button), button), InkedWhole(scene, TextOf(button), button), "the button made small");
    }
}

internal static class LeadingShifts
{
    /// <summary>The shift a centred line draws its text by.</summary>
    public static double LeadingShiftOf(this TextBlock text) => text switch
    {
        CentredLineTextBlock t => t.LeadingShift,
        CentredLineAccessText t => t.LeadingShift,
        _ => throw new ArgumentException("not a centred line: " + text.GetType().Name),
    };
}
