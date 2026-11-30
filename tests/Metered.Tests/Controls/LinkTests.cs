using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// The link's behaviour and what it draws. Its colours by state are LinkColourTests'. The underline's place and
/// thickness, which Base Web leaves to the browser (<c>text-decoration: underline</c>, <c>text-underline-position: under</c>),
/// come from Chromium 141.0.7390.37's own source, named at each test; the font's metrics from Instrument Sans, the
/// substitute for Base Web's UberMoveText (ADR 0003). Everything else from link/styled-components.js and link/index.js.
/// </summary>
public class LinkTests
{
    private static readonly IBrush Red = new ImmutableSolidColorBrush(Colors.Red);

    /// <summary>link.scenario.tsx's block: <c>font450</c>, 18 px on a 24 px line, which the link inherits.</summary>
    internal static Scene Show(Control content, double fontSize = 18, double lineHeight = 24, ThemeVariant? variant = null, double width = Scene.Width)
    {
        var block = new StackPanel { Margin = new Thickness(20), Children = { content } };
        block.SetValue(TextElement.FontSizeProperty, fontSize);
        TextBlock.SetLineHeight(block, lineHeight);
        return new Scene(block, variant, width: width);
    }

    private static LinkPresenter PartOf(Link link) => (LinkPresenter)link.Part(Link.LinkPart)!;

    private static TextBlock TextOf(Link link) => (TextBlock)((ContentPresenter)PartOf(link).Child!).Child!;

    /// <summary>The window's y of a line's baseline, from the text block's own layout and where TextBlock draws it.</summary>
    private static double Baseline(Scene scene, Link link, int line = 0)
    {
        var text = TextOf(link);
        var y = text.Padding.Top + text.TextLayout.TextLines.Take(line).Sum(l => l.Height) + text.TextLayout.TextLines[line].Baseline;
        return text.TranslatePoint(new Point(0, y), scene.Window)!.Value.Y;
    }

    /// <summary>The rows of a column, from y0 up to y1, whose pixel is that colour.</summary>
    private static int[] Rows(Avalonia.Media.Imaging.WriteableBitmap frame, int x, int y0, int y1, Color colour) =>
        Enumerable.Range(y0, y1 - y0).Where(y => Frames.PixelAt(frame, x, y) == colour).ToArray();

    private static Color Colour(Control control, string key) =>
        control.TryFindResource(key, control.ActualThemeVariant, out var brush) ? ((ISolidColorBrush)brush!).Color : throw new KeyNotFoundException(key);

    // ---- What it is ----

    // link/index.js: StyledLink renders Base Web's one styled component, Link, an <a>; here the part Link, whose theme
    // is Link.StyledLink, round the content presenter.
    [AvaloniaFact]
    public void Its_one_part_is_the_link_round_its_content()
    {
        var link = new Link { Content = "Link to Base Web" };
        using var scene = Show(link);
        var part = Assert.IsType<LinkPresenter>(link.Part(Link.LinkPart));
        Assert.Same(scene.Window.FindResource("Link.StyledLink"), part.Theme);
        var presenter = Assert.IsType<ContentPresenter>(part.Child);
        Assert.Equal("Link to Base Web", Assert.IsType<TextBlock>(presenter.Child).Text);
        Assert.All(LinkOracle.Value.Rendered, r => Assert.Equal(("a", "link"), (r.Element, r.DataBaseweb)));
    }

    // The cascade: styletron writes the plain declarations, then :hover, :focus, :visited, :active in the style object's
    // order (LinkOracle.Rendered, read from the CSS it writes), all of one specificity, so the later wins. The theme's
    // styles are in that order, as Avalonia's later style wins too.
    [AvaloniaFact]
    public void Its_theme_holds_Base_Webs_rules_in_their_order()
    {
        var link = new Link { Content = "Link" };
        using var scene = Show(link);
        var theme = (ControlTheme)scene.Window.FindResource("Link.StyledLink")!;
        var selectors = theme.Children.OfType<Style>().Select(s => s.Selector!.ToString()).ToList();
        var rules = LinkOracle.Value.Rendered[0].Rules.Where(r => r.Length > 0).ToList();
        Assert.Equal(rules, LinkOracle.Value.Rendered[1].Rules.Where(r => r.Length > 0));
        var order = rules.Select(r => selectors.FindIndex(s => s.EndsWith(r, StringComparison.Ordinal))).ToList();
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.Order(), order);
    }

    // The browser's own a:-webkit-any-link { cursor: pointer } (Chromium's html.css).
    [AvaloniaFact]
    public void Its_cursor_is_the_hand()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        Assert.Equal(new Cursor(StandardCursorType.Hand).ToString(), PartOf(link).Cursor?.ToString());
    }

    // A browser hit-tests an inline box by its fragments: a wrapped link takes the pointer on its lines' boxes, between
    // its words too, not in the room after its shorter last line.
    [AvaloniaFact]
    public void It_takes_the_pointer_on_its_fragments_only()
    {
        var link = new Link { Content = "Your account settings, payment methods and saved places." };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        using var scene = Show(link, width: 260);
        var fragments = PartOf(link).Fragments();
        var last = fragments[^1].Box;
        Assert.True(last.Right < link.Bounds.Width - 20);
        var after = link.TranslatePoint(new Point(last.Right + 10, last.Center.Y), scene.Window)!.Value;
        var on = link.TranslatePoint(new Point(last.Right - 4, last.Center.Y), scene.Window)!.Value;

        scene.Window.MouseMove(after);
        scene.Window.MouseDown(after, MouseButton.Left);
        scene.Window.MouseUp(after, MouseButton.Left);
        scene.Pump();
        Assert.Equal(0, clicks);
        Assert.DoesNotContain(":hover", link.Classes);

        scene.Window.MouseMove(on);
        scene.Pump();
        Assert.Contains(":hover", link.Classes);
        Assert.True(link.IsVisualAncestorOf((Visual)scene.Window.InputHitTest(on)!));
        scene.Window.MouseDown(on, MouseButton.Left);
        scene.Window.MouseUp(on, MouseButton.Left);
        scene.Pump();
        Assert.Equal(1, clicks);

        // Pressed, then moved off its text into that room, holding the press: active, not hovered.
        scene.Window.MouseDown(on, MouseButton.Left);
        scene.Window.MouseMove(after);
        scene.Pump();
        Assert.Contains(":active", link.Classes);
        Assert.DoesNotContain(":hover", link.Classes);
        scene.Window.MouseUp(after, MouseButton.Left);
        scene.Pump();
        Assert.Equal(1, clicks);
    }

    // Out of the tree under the mouse and the press (a popup closing over it): shown again, it is at rest (Avalonia ends
    // the pointer's over and its capture as it leaves; kept as a guard).
    [AvaloniaFact]
    public void Shown_again_it_is_at_rest()
    {
        var link = new Link { Content = "I am a Link!" };
        var holder = new ContentControl { Content = link };
        using var scene = Show(holder);
        scene.Press(link);
        Assert.Contains(":hover", link.Classes);
        Assert.Contains(":active", link.Classes);
        holder.Content = null;
        scene.Pump();
        holder.Content = link;
        scene.Pump();
        Assert.DoesNotContain(":hover", link.Classes);
        Assert.DoesNotContain(":active", link.Classes);
    }

    // typography.font350's family and weight; its size and line height 'inherit', so the block's (link.scenario.tsx's
    // font450: 18 and 24).
    [AvaloniaFact]
    public void Its_font_is_font350s_at_the_size_and_line_height_round_it()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        var text = TextOf(link);
        Assert.Equal(scene.Window.FindResource("typography.font350.fontFamily"), text.FontFamily);
        Assert.Equal(FontWeight.Medium, text.FontWeight);
        Assert.Equal(18, text.FontSize);
        Assert.Equal(24, text.LineHeight);
    }

    // ---- The underline, where Chromium puts it ----

    /// <summary>
    /// Instrument Sans (Medium, the weight 500 font350 asks for): ascent 970 and descent 250 in its hhea and OS/2 typo
    /// fields, of an em of 1000. Read from the font, so a different font fails here first.
    /// </summary>
    private static Typeface Font(Link link) => new(PartOf(link).FontFamily, FontStyle.Normal, PartOf(link).FontWeight);

    // Chromium, at a size s, for Instrument Sans:
    // - ascent and descent: SkScalarRoundToScalar of 0.97 s and 0.25 s (platform/fonts/font_metrics.cc,
    //   AscentDescentWithHacks);
    // - the underline's offset below the baseline: floor(NormalizedTypoDescent) + 1 (core/layout/text_decoration_offset.cc,
    //   ComputeUnderlineOffsetForUnder, BottomOfEmHeight), where NormalizedTypoDescent is the size less the typo ascent's
    //   share of it, 970 / 1220, each rounded to 1/64 px (platform/fonts/simple_font_data.cc,
    //   TrySetNormalizedTypoAscentAndDescent);
    // - the thickness: text-decoration-thickness auto, s / 10, at least 1 (core/paint/text_decoration_info.cc,
    //   ComputeDecorationThickness), painted at floor(thickness), at least 1 (core/paint/decoration_line_painter.cc).
    // 14: 13.58 → 14, 3.5 → 4; 14 − 712/64 (11.125) = 2.875 → 3; 1.4.
    // 16: 15.52 → 16, 4 → 4; 16 − 814/64 (12.71875) = 3.28125 → 4; 1.6.
    // 18: 17.46 → 17, 4.5 → 5; 18 − 916/64 (14.3125) = 3.6875 → 4; 1.8.
    // 19.5: 18.915 → 19, 4.875 → 5; 19.5 − 992/64 (15.5) = 4 → 5; 1.95. Unrounded, 19.5 − 15.504… = 3.9959 would be 4:
    // the 1/64 px matters here.
    // 24: 23.28 → 23, 6 → 6; 24 − 1221/64 (19.078125) = 4.921875 → 5; 2.4.
    [AvaloniaTheory]
    [InlineData(14, 14, 4, 3, 1.4)]
    [InlineData(16, 16, 4, 4, 1.6)]
    [InlineData(18, 17, 5, 4, 1.8)]
    [InlineData(19.5, 19, 5, 5, 1.95)]
    [InlineData(24, 23, 6, 5, 2.4)]
    public void Its_metrics_are_Chromiums(double size, double ascent, double descent, double offset, double thickness)
    {
        var link = new Link { Content = "Link" };
        using var scene = Show(link);
        var metrics = Font(link).GlyphTypeface.Metrics;
        Assert.Equal((-970, 250, 1000), (metrics.Ascent, metrics.Descent, (int)metrics.DesignEmHeight));
        var m = LinkPresenter.Metrics.Of(Font(link), size);
        Assert.Equal((ascent, descent, offset), (m.Ascent, m.Descent, m.UnderlineOffset));
        Assert.Equal(thickness, m.UnderlineThickness, 9);
    }

    // The line itself, drawn: under the text from the baseline by the offset (its top snapped to the nearest pixel),
    // floor(thickness) rows, the text's own colour; nothing else under the glyphs' foot (no descender in the text).
    [AvaloniaTheory]
    [InlineData(16, 20, 4, 1)]
    [InlineData(18, 24, 4, 1)]
    [InlineData(24, 32, 5, 2)]
    public void The_underline_is_drawn_where_Chromium_puts_it(double size, double lineHeight, int offset, int rows)
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link, size, lineHeight);
        var frame = scene.Capture();
        var baseline = Baseline(scene, link);
        var top = (int)Math.Floor(baseline + offset + 0.5);
        var box = PartOf(link).Fragments().Single().Box;
        var x0 = (int)link.TranslatePoint(box.TopLeft, scene.Window)!.Value.X;
        var ink = Colour(link, "colors.linkText");
        foreach (var x in new[] { x0 + 1, x0 + (int)(box.Width / 2), x0 + (int)box.Width - 2 })
        {
            Assert.Equal(Enumerable.Range(top, rows), Rows(frame, x, (int)Math.Ceiling(baseline) + 1, top + rows + 4, ink));
        }

        // Its whole width: from the box's start to its end.
        Assert.Equal(ink, Frames.PixelAt(frame, x0, top));
        Assert.Equal(ink, Frames.PixelAt(frame, x0 + (int)Math.Round(box.Width) - 1, top));
        Assert.NotEqual(ink, Frames.PixelAt(frame, x0 + (int)Math.Round(box.Width) + 1, top));
    }

    // The text round it takes another size: its box and underline are worked out again for it.
    [AvaloniaFact]
    public void Its_lines_follow_a_new_font_size()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        Assert.Equal(17 + 5, PartOf(link).Fragments().Single().Box.Height);
        ((Control)link.Parent!).SetValue(TextElement.FontSizeProperty, 24.0);
        scene.Pump();
        var f = PartOf(link).Fragments().Single();
        Assert.Equal(23 + 6, f.Box.Height);
        Assert.Equal(f.Baseline + 5, f.UnderlineTop, 6);
    }

    // The box: the content area, the ascent above the baseline and the descent below it, as wide as the text, whatever the
    // line's height (an inline box's background and outline area).
    [AvaloniaFact]
    public void Its_box_is_the_texts_content_area()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        var f = PartOf(link).Fragments().Single();
        var text = TextOf(link);
        var baseline = Baseline(scene, link) - link.TranslatePoint(default, scene.Window)!.Value.Y;
        Assert.Equal(baseline - 17, f.Box.Top, 6);
        Assert.Equal(baseline + 5, f.Box.Bottom, 6);
        Assert.Equal(text.TextLayout.TextLines[0].Width, f.Box.Width, 6);
        Assert.True(f.IsText);
    }

    // :focus { textDecoration: 'none' }: any focus, a pointer's too, takes the underline away; it comes back on blur.
    [AvaloniaFact]
    public void Focus_takes_the_underline_away_until_it_leaves()
    {
        var link = new Link { Content = "I am a Link!" };
        var other = new Link { Content = "other" };
        using var scene = Show(new StackPanel { Children = { link, other } });
        var ink = Colour(link, "colors.linkText");
        var baseline = Baseline(scene, link);
        int Underline() => Rows(scene.Capture(), (int)scene.CentreOf(link).X, (int)Math.Ceiling(baseline) + 1, (int)baseline + 9, ink).Length;

        Assert.Equal(1, Underline());
        scene.Click(link);
        Assert.True(link.IsFocused);
        Assert.Equal(0, Underline());
        Assert.DoesNotContain(":focus-visible", link.Classes);
        // The mouse off it, so its text and underline are linkText again, not linkHover.
        scene.Window.MouseMove(new Point(380, 800));
        other.Focus();
        scene.Pump();
        Assert.True(other.IsFocused);
        Assert.Equal(1, Underline());
    }

    // :focus with $isFocusVisible: outline 3px solid borderAccent, outline-offset 1px: a ring 3 px wide, 1 px outside
    // the content area, only for the keyboard's focus.
    [AvaloniaFact]
    public void The_keyboards_focus_draws_the_ring_outside_its_box()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        var box = PartOf(link).Fragments().Single().Box;
        var at = link.TranslatePoint(box.TopLeft, scene.Window)!.Value;
        var (left, top) = ((int)Math.Round(at.X), (int)Math.Round(at.Y));
        var bottom = (int)Math.Round(at.Y + box.Height);
        var ring = Colour(link, "colors.borderAccent");
        var mid = (int)scene.CentreOf(link).X;

        Assert.DoesNotContain(Enumerable.Range(top - 5, 5), y => Frames.PixelAt(scene.Capture(), mid, y) == ring);
        link.Focus(NavigationMethod.Tab);
        var frame = scene.Capture();
        // Above: rows top-4 to top-2; the row top-1 is the offset's gap; the same below and at the sides.
        Assert.Equal([top - 4, top - 3, top - 2], Rows(frame, mid, top - 6, top, ring));
        Assert.Equal([bottom + 1, bottom + 2, bottom + 3], Rows(frame, mid, bottom, bottom + 6, ring));
        var y = (top + bottom) / 2;
        Assert.Equal([left - 4, left - 3, left - 2], Enumerable.Range(left - 6, 6).Where(x => Frames.PixelAt(frame, x, y) == ring));
        // A square corner, as CSS's outline with no radius.
        Assert.Equal(ring, Frames.PixelAt(frame, left - 4, top - 4));
    }

    // Base Web's ring is the part's outline, and only it: an app theme's focus adorner (Simple's, the sample's) isn't drawn
    // round the link too.
    [AvaloniaFact]
    public void An_app_themes_focus_adorner_isnt_drawn_round_it()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { link } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        link.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.Contains(":focus-visible", PartOf(link).Classes);
        // Avalonia draws the adorner layer's default adorner for a control whose FocusAdorner isn't set (Control.cs, 12.1.4):
        // the theme sets it, to none.
        Assert.True(link.IsSet(Control.FocusAdornerProperty));
        var layer = Avalonia.Controls.Primitives.AdornerLayer.GetAdornerLayer(link)!;
        Assert.DoesNotContain(layer.Children, c => Avalonia.Controls.Primitives.AdornerLayer.GetAdornedElement(c) == link);
    }

    // CSS's :focus is the <a>'s own: a control inside it that takes the focus leaves its underline and draws no ring.
    [AvaloniaFact]
    public void A_control_inside_it_taking_the_focus_doesnt_focus_it()
    {
        var inner = new Border { Focusable = true, Width = 40, Height = 20, Background = Brushes.Transparent };
        var link = new Link { Content = inner };
        using var scene = Show(link);
        inner.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.True(inner.IsFocused);
        Assert.DoesNotContain(":focus", PartOf(link).Classes);
        Assert.DoesNotContain(":focus-visible", PartOf(link).Classes);
        Assert.Null(PartOf(link).OutlineBrush);
    }

    // Its text laid out again at the same size, its lines swapped: the underline follows the new lines, though nothing
    // round the text is arranged again.
    [AvaloniaFact]
    public void Its_lines_follow_its_text_laid_out_again_at_the_same_size()
    {
        var link = new Link { Content = "aaaa\nbbbbbbbbbbbb" };
        using var scene = Show(link);
        var part = PartOf(link);
        var before = part.Fragments();
        Assert.Equal(2, before.Count);
        Assert.True(before[0].Box.Width < before[1].Box.Width);
        var ink = Colour(link, "colors.linkText");
        // Past the short first line's end, on its underline's row.
        var probe = link.TranslatePoint(new Point(before[0].Box.Right + 10, before[0].UnderlineTop), scene.Window)!.Value;
        var (x, y) = ((int)probe.X, (int)Math.Floor(probe.Y + 0.5));
        Assert.NotEqual(ink, Frames.PixelAt(scene.Capture(), x, y));

        var size = TextOf(link).DesiredSize;
        link.Content = "bbbbbbbbbbbb\naaaa";
        scene.Pump();
        Assert.Equal(size, TextOf(link).DesiredSize);
        Assert.True(part.Fragments()[0].Box.Width > part.Fragments()[1].Box.Width);
        Assert.Equal(ink, Frames.PixelAt(scene.Capture(), x, y));
    }

    // ---- The animated underline ----

    // $isAnimateUnderline: text-decoration none; the two background lines, the bottom 1 px of the box
    // (linear-gradient(transparent calc(100% - 1px), colour 1px)), linkText's the whole width under linkHover's at 0%.
    [AvaloniaFact]
    public void The_animated_link_draws_its_line_at_its_boxs_foot()
    {
        var link = new Link { Content = "animate underline", AnimateUnderline = true };
        using var scene = Show(link);
        var frame = scene.Capture();
        var box = PartOf(link).Fragments().Single().Box;
        var at = link.TranslatePoint(box.BottomLeft, scene.Window)!.Value;
        var foot = (int)Math.Round(at.Y) - 1;
        var ink = Colour(link, "colors.linkText");
        var x0 = (int)Math.Round(at.X);
        var mid = x0 + (int)(box.Width / 2);
        Assert.Equal([foot], Rows(frame, mid, (int)Math.Ceiling(Baseline(scene, link)) + 1, foot + 4, ink));
        Assert.Equal(ink, Frames.PixelAt(frame, x0, foot));
        Assert.Equal(ink, Frames.PixelAt(frame, x0 + (int)Math.Round(box.Width) - 1, foot));
        Assert.False(PartOf(link).IsUnderlined);
    }

    // :hover { backgroundSize: '100% 100%, 100% 100%', color: linkHover }, moved by transition-property '' (dropped:
    // all) over timing500 by easeOutQuinticCurve: the hover colour's line grows from the left, the text's colour turns.
    [AvaloniaFact]
    public void Hover_sweeps_the_hover_colour_across_in_half_a_second()
    {
        var link = new Link { Content = "animate underline", AnimateUnderline = true };
        using var scene = Show(link);
        var part = PartOf(link);
        var hover = Colour(link, "colors.linkHover");
        var text = Colour(link, "colors.linkText");
        var box = part.Fragments().Single().Box;
        var at = link.TranslatePoint(box.BottomLeft, scene.Window)!.Value;
        var (x0, foot, width) = ((int)Math.Round(at.X), (int)Math.Round(at.Y) - 1, (int)Math.Round(box.Width));
        var t = LinkOracle.Value.Cases.First(c => c.AnimateUnderline).Transition;
        var curve = new SplineEasing(t.Easing[0], t.Easing[1], t.Easing[2], t.Easing[3]);

        scene.Hover(link);
        Assert.Equal(0, part.Sweep, 3);
        scene.Advance(100);
        var expected = curve.Ease(100 / (t.Seconds * 1000));
        Assert.Equal(expected, part.Sweep, 1);
        Assert.InRange(part.Sweep, 0.05, 0.95);
        var frame = scene.Capture();
        Assert.Equal(hover, Frames.PixelAt(frame, x0 + 1, foot));
        Assert.Equal(text, Frames.PixelAt(frame, x0 + width - 2, foot));
        Assert.NotEqual(hover, ((ISolidColorBrush)part.Foreground!).Color);

        scene.Advance(450);
        Assert.Equal(1, part.Sweep, 6);
        Assert.Equal(hover, ((ISolidColorBrush)part.Foreground!).Color);
        frame = scene.Capture();
        Assert.Equal(hover, Frames.PixelAt(frame, x0 + width - 2, foot));
    }

    // transition-property: backgroundSize names no property: the plain link's colour turns at once.
    [AvaloniaFact]
    public void The_plain_link_turns_at_once()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        scene.Hover(link);
        Assert.Equal(Colour(link, "colors.linkHover"), ((ISolidColorBrush)PartOf(link).Foreground!).Color);
    }

    // CSS doesn't transition a first paint: an animated link shown already visited is the visited colour at once.
    [AvaloniaFact]
    public void A_first_paint_has_no_transition()
    {
        var link = new Link { Content = "animate underline", AnimateUnderline = true, IsVisited = true };
        using var scene = Show(link);
        Assert.Equal(Colour(link, "colors.linkVisited"), ((ISolidColorBrush)PartOf(link).Foreground!).Color);
    }

    // direction: 'rtl' swaps the layers and their sizes (LinkOracle.Rtl): the text's colour over the hover colour, the
    // whole width at rest and none on hover, from the box's left; so the hover colour grows from the right.
    [AvaloniaFact]
    public void Right_to_left_the_sweep_starts_at_the_right()
    {
        var rest = LinkOracle.Value.Rtl.Single(c => c.AnimateUnderline && !c.Hover).Lines!;
        var hovered = LinkOracle.Value.Rtl.Single(c => c.AnimateUnderline && c.Hover).Lines!;
        Assert.Equal((1d, 0d), (rest.UpperShare, hovered.UpperShare));

        var link = new Link { Content = "animate underline", AnimateUnderline = true, FlowDirection = FlowDirection.RightToLeft };
        using var scene = Show(link);
        var part = PartOf(link);
        // The oracle's layers right to left: the text's colour over the hover colour.
        var hover = Colour(link, "colors.linkHover");
        var text = Colour(link, "colors.linkText");
        Assert.Equal((LinkColourTests.Hex(new SolidColorBrush(text)), LinkColourTests.Hex(new SolidColorBrush(hover))), (rest.Upper, rest.Lower));
        var box = part.Fragments().Single().Box;
        var a = link.TranslatePoint(box.BottomLeft, scene.Window)!.Value;
        var b = link.TranslatePoint(box.BottomRight, scene.Window)!.Value;
        var (left, right, foot) = ((int)Math.Round(Math.Min(a.X, b.X)), (int)Math.Round(Math.Max(a.X, b.X)), (int)Math.Round(a.Y) - 1);

        var frame = scene.Capture();
        Assert.Equal(text, Frames.PixelAt(frame, left + 1, foot));
        Assert.Equal(text, Frames.PixelAt(frame, right - 2, foot));
        scene.Hover(link);
        scene.Advance(100);
        frame = scene.Capture();
        Assert.Equal(hover, Frames.PixelAt(frame, right - 2, foot));
        Assert.Equal(text, Frames.PixelAt(frame, left + 1, foot));
    }

    // An app's own transform (here a half turn) turns the sweep with its text: it starts at the text's start, wherever
    // that is on the screen; only Avalonia's mirror for a flow direction is told apart.
    [AvaloniaFact]
    public void An_apps_transform_turns_the_sweep_with_the_text()
    {
        var link = new Link { Content = "animate underline", AnimateUnderline = true };
        var turned = new Border { RenderTransform = new RotateTransform(180), Child = link, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left };
        using var scene = Show(turned);
        var part = PartOf(link);
        var box = part.Fragments().Single().Box;
        Point At(double x) => link.TranslatePoint(new Point(x, box.Bottom - 0.5), scene.Window)!.Value;
        scene.Hover(link);
        scene.Advance(100);
        var frame = scene.Capture();
        var start = At(box.Left + 1);
        var end = At(box.Right - 2);
        Assert.Equal(Colour(link, "colors.linkHover"), Frames.PixelAt(frame, (int)start.X, (int)start.Y));
        Assert.Equal(Colour(link, "colors.linkText"), Frames.PixelAt(frame, (int)end.X, (int)end.Y));
    }

    // ---- Lines and content ----

    // An inline box broken across lines: a fragment for each, each underlined; the background is laid over them as one
    // strip (box-decoration-break: slice), so the sweep crosses the first line before the second.
    [AvaloniaFact]
    public void A_wrapped_link_is_a_fragment_a_line()
    {
        var link = new Link { Content = "Your account settings, payment methods and saved places." };
        using var scene = Show(link, width: 260);
        var fragments = PartOf(link).Fragments();
        Assert.True(fragments.Count >= 2);
        Assert.All(fragments.Zip(fragments.Skip(1)), p => Assert.True(p.Second.Box.Top > p.First.Box.Bottom - 1));
        var frame = scene.Capture();
        var ink = Colour(link, "colors.linkText");
        foreach (var f in fragments)
        {
            var at = link.TranslatePoint(new Point(f.Box.X + f.Box.Width / 2, f.UnderlineTop), scene.Window)!.Value;
            Assert.Equal(ink, Frames.PixelAt(frame, (int)at.X, (int)Math.Floor(at.Y + 0.5)));
        }

        link.AnimateUnderline = true;
        var part = PartOf(link);
        part.Sweep = fragments[0].Box.Width / fragments.Sum(f => f.Box.Width);
        // The sweep's own transition, as the animated link's.
        scene.Advance(600);
        frame = scene.Capture();
        var hover = Colour(link, "colors.linkHover");
        Point Foot(LinkFragment f, double x) => link.TranslatePoint(new Point(x, f.Box.Bottom - 0.5), scene.Window)!.Value;
        var first = Foot(fragments[0], fragments[0].Box.Right - 2);
        var second = Foot(fragments[1], fragments[1].Box.X + 2);
        Assert.Equal(hover, Frames.PixelAt(frame, (int)first.X, (int)first.Y));
        Assert.Equal(ink, Frames.PixelAt(frame, (int)second.X, (int)second.Y));
    }

    // Content that isn't text: its box is the fragment; text-decoration draws under text only.
    [AvaloniaFact]
    public void Content_that_isnt_text_is_one_box_with_no_underline()
    {
        var link = new Link { Content = new Border { Width = 40, Height = 30 } };
        using var scene = Show(link);
        var f = Assert.Single(PartOf(link).Fragments());
        Assert.Equal(new Rect(0, 0, 40, 30), f.Box);
        Assert.False(f.IsText);
    }

    // ---- Input ----

    // :hover: a mouse over it; a finger never hovers (Metered's, as its other controls: known difference 1).
    [AvaloniaFact]
    public void A_mouse_hovers_it_and_a_finger_doesnt()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        var at = scene.CentreOf(link);
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        // A finger moving on it, within the tap size, still on it: no hover either.
        scene.Window.TouchMove(touch, at + new Point(2, 0), RawInputModifiers.None);
        scene.Pump();
        Assert.DoesNotContain(":hover", link.Classes);
        scene.Window.TouchEnd(touch, at + new Point(2, 0), RawInputModifiers.None);
        scene.Pump();
        Assert.DoesNotContain(":hover", link.Classes);
        scene.Hover(link);
        Assert.Contains(":hover", link.Classes);
        Assert.Contains(":hover", PartOf(link).Classes);
        scene.Window.MouseMove(new Point(380, 800));
        scene.Pump();
        Assert.DoesNotContain(":hover", link.Classes);
    }

    // :active: while the primary button is down on it, even moved off (no longer :hover), until it lifts; not for
    // another button.
    [AvaloniaFact]
    public void It_is_active_while_the_primary_button_is_down()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        var at = scene.CentreOf(link);
        scene.Window.MouseMove(at);
        scene.Window.MouseDown(at, MouseButton.Right);
        scene.Pump();
        Assert.DoesNotContain(":active", link.Classes);
        scene.Window.MouseUp(at, MouseButton.Right);
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Pump();
        Assert.Contains(":active", PartOf(link).Classes);
        Assert.Equal(Colour(link, "colors.linkActive"), ((ISolidColorBrush)PartOf(link).Foreground!).Color);
        scene.Window.MouseMove(new Point(380, 800));
        scene.Pump();
        Assert.Contains(":active", link.Classes);
        Assert.DoesNotContain(":hover", link.Classes);
        scene.Window.MouseUp(new Point(380, 800), MouseButton.Left);
        scene.Pump();
        Assert.DoesNotContain(":active", link.Classes);
    }

    // A click, a mouse's: it clicks, and focuses it as Chromium focuses a link on mousedown, with no ring.
    [AvaloniaFact]
    public void A_click_clicks_it_and_focuses_it_with_no_ring()
    {
        var link = new Link { Content = "I am a Link!" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        using var scene = Show(link);
        scene.Click(link);
        Assert.Equal(1, clicks);
        Assert.True(link.IsFocused);
        Assert.Contains(":focus", PartOf(link).Classes);
        Assert.Null(PartOf(link).OutlineBrush);
    }

    // An <a>'s keys: Enter activates it; Space doesn't (a browser scrolls the page), and goes on to the page unhandled.
    [AvaloniaFact]
    public void Enter_clicks_it_and_Space_goes_on_to_the_page()
    {
        var link = new Link { Content = "I am a Link!" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        var page = new StackPanel { Children = { link } };
        var spaces = 0;
        page.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key == Key.Space) spaces++; });
        using var scene = Show(page);
        link.Focus(NavigationMethod.Tab);
        scene.Key(Key.Space);
        Assert.Equal(0, clicks);
        Assert.Equal(1, spaces);
        Assert.DoesNotContain(":active", link.Classes);
        scene.Key(Key.Enter);
        Assert.Equal(1, clicks);
    }

    // A finger's tap clicks it; a finger that moves past the tap size before it lifts doesn't, as a browser gives no click
    // for a drag; in a page that scrolls, the drag scrolls it.
    [AvaloniaFact]
    public void A_tap_clicks_it_and_a_drag_doesnt()
    {
        var link = new Link { Content = "I am a Link!" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        // Avalonia's own scroller, its template Simple's (a phone's page).
        var viewer = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 300 }, link, new Border { Height = 1500 } } } };
        using var scene = new Scene(viewer, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var at = scene.CentreOf(link);
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
        Assert.Equal(1, clicks);

        touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        for (var i = 1; i <= 15; i++)
        {
            scene.Window.TouchMove(touch, at - new Point(0, 4 * i), RawInputModifiers.None);
            scene.Pump();
        }

        scene.Window.TouchEnd(touch, at - new Point(0, 60), RawInputModifiers.None);
        scene.Pump();
        Assert.Equal(1, clicks);
        Assert.True(viewer.Offset.Y > 0);
        Assert.DoesNotContain(":active", link.Classes);
    }

    // Two fingers: each one's tap is measured from where it came down, so one that lifts where it landed still clicks.
    [AvaloniaFact]
    public void A_fingers_tap_is_measured_from_its_own_start()
    {
        var link = new Link { Content = "A long link, for two fingers on it" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        using var scene = Show(link);
        var left = link.TranslatePoint(new Point(10, link.Bounds.Height / 2), scene.Window)!.Value;
        var right = link.TranslatePoint(new Point(link.Bounds.Width - 10, link.Bounds.Height / 2), scene.Window)!.Value;
        var a = scene.Window.TouchBegin(left, RawInputModifiers.None);
        scene.Pump();
        var b = scene.Window.TouchBegin(right, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(a, left, RawInputModifiers.None);
        scene.Pump();
        Assert.Equal(1, clicks);
        scene.Window.TouchEnd(b, right, RawInputModifiers.None);
        scene.Pump();
    }

    // CSS's :active holds while any finger is on it: one lifting leaves it active while another is down.
    [AvaloniaFact]
    public void It_is_active_while_any_finger_is_on_it()
    {
        var link = new Link { Content = "A long link, for two fingers on it" };
        using var scene = Show(link);
        var left = link.TranslatePoint(new Point(10, link.Bounds.Height / 2), scene.Window)!.Value;
        var right = link.TranslatePoint(new Point(link.Bounds.Width - 10, link.Bounds.Height / 2), scene.Window)!.Value;
        var a = scene.Window.TouchBegin(left, RawInputModifiers.None);
        var b = scene.Window.TouchBegin(right, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(a, left, RawInputModifiers.None);
        scene.Pump();
        Assert.Contains(":active", link.Classes);
        scene.Window.TouchEnd(b, right, RawInputModifiers.None);
        scene.Pump();
        Assert.DoesNotContain(":active", link.Classes);
    }

    // A drag where nothing scrolls doesn't click it either.
    [AvaloniaFact]
    public void A_drag_with_no_scroller_doesnt_click_it()
    {
        var link = new Link { Content = "I am a Link!" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        using var scene = Show(link);
        var at = scene.CentreOf(link);
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchMove(touch, at + new Point(30, 0), RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at + new Point(30, 0), RawInputModifiers.None);
        scene.Pump();
        Assert.Equal(0, clicks);
    }

    // The browser's :visited is IsVisited (set by a launch of NavigateUri, or the app): the part's :visited.
    [AvaloniaFact]
    public void Visited_is_IsVisited()
    {
        var link = new Link { Content = "I am a Link!", NavigateUri = new Uri("https://example.com") };
        using var scene = Show(link);
        Assert.DoesNotContain(":visited", PartOf(link).Classes);
        link.IsVisited = true;
        scene.Pump();
        Assert.Contains(":visited", PartOf(link).Classes);
        Assert.Equal(Colour(link, "colors.linkVisited"), ((ISolidColorBrush)PartOf(link).Foreground!).Color);
    }

    // Disabled, it takes no pointer: a hover and a press it had end.
    [AvaloniaFact]
    public void Disabled_its_hover_and_press_end()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        scene.Press(link);
        Assert.Contains(":hover", link.Classes);
        Assert.Contains(":active", link.Classes);
        link.IsEnabled = false;
        scene.Pump();
        Assert.DoesNotContain(":hover", link.Classes);
        Assert.DoesNotContain(":active", link.Classes);
    }

    // :animate-underline follows the prop.
    [AvaloniaFact]
    public void AnimateUnderline_is_its_state()
    {
        var link = new Link { Content = "I am a Link!" };
        using var scene = Show(link);
        Assert.True(PartOf(link).IsUnderlined);
        link.AnimateUnderline = true;
        scene.Pump();
        Assert.Contains(":animate-underline", PartOf(link).Classes);
        Assert.False(PartOf(link).IsUnderlined);
        Assert.NotNull(PartOf(link).LineBrush);
    }

    // ---- UI Automation, overrides ----

    // An <a href>'s role: a link, named by its text, invoked by its click; an app's own name wins.
    [AvaloniaFact]
    public void It_is_a_hyperlink_named_by_its_text()
    {
        var link = new Link { Content = "Link to Base Web" };
        var clicks = 0;
        link.Click += (_, _) => clicks++;
        using var scene = Show(link);
        var peer = ControlAutomationPeer.CreatePeerForElement(link);
        Assert.Equal(AutomationControlType.Hyperlink, peer.GetAutomationControlType());
        Assert.Equal("Link to Base Web", peer.GetName());
        ((IInvokeProvider)peer).Invoke();
        Assert.Equal(1, clicks);

        link.Content = new TextBlock { Text = "In a text block" };
        scene.Pump();
        Assert.Equal("In a text block", peer.GetName());
        AutomationProperties.SetName(link, "Its own");
        Assert.Equal("Its own", peer.GetName());
    }

    // ADR 0001: an override's setters win over the part theme's, as Base Web's withStyle merges over the style function's;
    // what it doesn't set is still the theme's, its states too.
    [AvaloniaFact]
    public void An_override_wins_over_the_theme()
    {
        var style = new ControlTheme(typeof(LinkPresenter));
        style.Setters.Add(new Setter(LinkPresenter.ForegroundProperty, Red));
        style.Setters.Add(new Setter(LinkPresenter.IsUnderlinedProperty, false));
        var link = new Link { Content = "I am a Link!", Overrides = [new Override { Part = Link.LinkPart, Style = style }] };
        using var scene = Show(link);
        var part = PartOf(link);
        Assert.Same(Red, part.Foreground);
        Assert.False(part.IsUnderlined);
        link.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.Equal(Colour(link, "colors.borderAccent"), ((ISolidColorBrush)part.OutlineBrush!).Color);
    }
}
