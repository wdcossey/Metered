using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// What each component renders (BadgeOracle's rendered cases: Base Web's own components with every part recorded): the
/// parts over each kind of anchor, inline with none, the part's text (a notification circle's <c>9+</c>), the Positioner's
/// sides; and its behaviour: overrides by part (a Root's and a Positioner's only over an anchor, as Base Web renders
/// neither inline), props changed while shown, a hint dot right to left, content that is a control, and CSS's lengths.
/// </summary>
public class BadgeTests
{
    public static TheoryData<int> Rendered => new(Enumerable.Range(0, BadgeOracle.Value.Rendered.Length));

    private static object? Anchor(string kind) => kind switch
    {
        "box" => new Border { Width = 100, Height = 60 },
        "text" => "This is some text",
        "empty" => "",
        "zero" => 0,
        "true" => true,
        _ => null,
    };

    /// <summary>A JavaScript value as .NET's: a number whole or not, or text.</summary>
    private static object? Value(BadgeContent? c) => c switch
    {
        null => null,
        { Kind: "boolean" } => bool.Parse(c.Value),
        { Kind: "number" } when int.TryParse(c.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) => n,
        { Kind: "number" } => double.Parse(c.Value, CultureInfo.InvariantCulture),
        _ => c.Value,
    };

    private static BadgeBase Make(string component, object? content, object? anchor) => component switch
    {
        "Badge" => new Badge { Content = content, Anchor = anchor },
        "NotificationCircle" => new NotificationCircle { Content = content, Anchor = anchor },
        _ => new HintDot { Anchor = anchor },
    };

    /// <summary>The states the props set, in order.</summary>
    private static IEnumerable<string> States(StyledElement e) =>
        e.Classes.Where(x => new[] { ":color-", ":placement-", ":hierarchy-", ":shape-", ":hidden", ":has-" }.Any(x.StartsWith)).Order();

    private static BadgeRoot Root(BadgeBase b) => (BadgeRoot)b.Part(BadgeBase.RootPart)!;

    private static BadgePositioner Positioner(BadgeBase b) => (BadgePositioner)b.Part(BadgeBase.PositionerPart)!;

    private static BadgeBox Part(BadgeBase b) => (BadgeBox)b.Part(BadgeBase.BadgePart)!;

    private static ContentPresenter AnchorPresenter(BadgeBase b) => Root(b).Children.OfType<ContentPresenter>().First(c => c is not BadgeBox);

    [AvaloniaTheory]
    [MemberData(nameof(Rendered))]
    public void It_renders_what_Base_Web_renders(int index)
    {
        var c = BadgeOracle.Value.Rendered[index];
        var control = Make(c.Component, Value(c.Content), Anchor(c.Anchor));
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { control } });
        var part = Part(control);

        if (c.Parts.SequenceEqual(["Badge"]))
        {
            // Inline: the part alone, its own size; no anchor shown.
            Assert.False(Root(control).IsAnchored);
            Assert.False(AnchorPresenter(control).IsVisible);
            Assert.Equal(part.Bounds.Size, control.Bounds.Size);
            Assert.Equal(new Point(), part.TranslatePoint(default, control));
        }
        else
        {
            Assert.Equal(["Root", "Positioner", "Badge"], c.Parts);
            Assert.True(Root(control).IsAnchored);
            Assert.True(AnchorPresenter(control).IsVisible);
            var sides = c.Offsets!;
            var p = Positioner(control);
            Assert.Equal(
                (BadgeLength.Parse(sides.Top), BadgeLength.Parse(sides.Right), BadgeLength.Parse(sides.Bottom), BadgeLength.Parse(sides.Left)),
                (p.Top, p.Right, p.Bottom, p.Left));
        }

        // A hint dot renders its part empty.
        if (string.IsNullOrEmpty(c.Text)) Assert.Null(part.Child);
        else Assert.Equal(c.Text, Assert.IsType<CentredLineTextBlock>(part.Child).Text);
    }

    [AvaloniaFact]
    public void Its_parts_are_Base_Webs_with_their_themes()
    {
        foreach (var (control, component) in new (BadgeBase, string)[] { (new Badge(), "Badge"), (new NotificationCircle(), "NotificationCircle"), (new HintDot(), "HintDot") })
        {
            using var scene = new Scene(control);
            foreach (var (name, type) in new[] { ("Root", typeof(BadgeRoot)), ("Positioner", typeof(BadgePositioner)), ("Badge", typeof(BadgeBox)) })
            {
                var part = control.Part(name)!;
                Assert.IsType(type, part);
                Assert.Same(scene.Window.FindResource($"{component}.Styled{name}"), part.Theme);
            }
        }
    }

    [AvaloniaFact]
    public void Its_defaults_are_Base_Webs()
    {
        // badge.js: shape rectangle, placement topRight; the style function: hierarchy primary, colour accent.
        var badge = new Badge();
        Assert.Equal((BadgeHierarchy.Primary, BadgeShape.Rectangle, BadgeColor.Accent, BadgePlacement.TopRight, false),
            (badge.Hierarchy, badge.Shape, badge.Color, badge.Placement, badge.IsHidden));
        Assert.Equal([":color-accent", ":hierarchy-primary", ":placement-top-right", ":shape-rectangle"], States(badge));
        var circle = new NotificationCircle();
        Assert.Equal((BadgeColor.Accent, BadgePlacement.TopRight), (circle.Color, circle.Placement));
        Assert.Equal([":color-accent", ":placement-top-right"], States(new HintDot()));
    }

    [AvaloniaFact]
    public void Each_prop_is_a_state_on_every_part()
    {
        var badge = new Badge
        {
            Anchor = new Border { Width = 100, Height = 60 }, Hierarchy = BadgeHierarchy.Secondary, Shape = BadgeShape.Pill, Color = BadgeColor.Negative,
            Placement = BadgePlacement.LeftBottomEdge, HorizontalOffset = "2px", VerticalOffset = "", IsHidden = true,
        };
        using var scene = new Scene(badge);
        string[] expected = [":color-negative", ":has-horizontal-offset", ":hidden", ":hierarchy-secondary", ":placement-left-bottom-edge", ":shape-pill"];
        foreach (var part in new[] { "Root", "Positioner", "Badge" })
            Assert.Equal(expected, States(badge.Part(part)!));
        badge.Placement = BadgePlacement.TopEdge;
        badge.VerticalOffset = "3px";
        Assert.Contains(":placement-top-edge", badge.Part("Badge")!.Classes);
        Assert.DoesNotContain(":placement-left-bottom-edge", badge.Part("Badge")!.Classes);
        Assert.Contains(":has-vertical-offset", badge.Part("Positioner")!.Classes);
    }

    [AvaloniaFact]
    public void Props_changed_while_shown_move_it()
    {
        var badge = new Badge { Content = new Border { Width = 40, Height = 10 }, Anchor = new Border { Width = 220, Height = 140 } };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { badge } });
        Point At() => Part(badge).TranslatePoint(default, Root(badge))!.Value;
        // badge/styled-components.js's POSITION_STYLES: topRight is top 16px, right 16px; bottomEdge bottom -8px, left 50%,
        // translateX(-50%). StyledBadge: 20 tall (scale700), its padding 4 (scale100) or a pill's 8 (scale300): 48 or 56 wide.
        // topRight: top 16px, right 16px; the part 48 wide.
        Assert.Equal(new Point(220 - 16 - 48, 16), At());
        badge.HorizontalOffset = "0";
        badge.VerticalOffset = "-10px";
        scene.Pump();
        Assert.Equal(new Point(220 - 48, -10), At());
        badge.Placement = BadgePlacement.BottomEdge;
        scene.Pump();
        // bottomEdge: bottom -10px (the offset), left 0 (the offset) and translateX(-50%).
        Assert.Equal(new Point(-24, 140 + 10 - 20), At());
        badge.HorizontalOffset = null;
        badge.VerticalOffset = null;
        scene.Pump();
        Assert.Equal(new Point(110 - 24, 140 + 8 - 20), At());
        badge.Shape = BadgeShape.Pill;
        scene.Pump();
        Assert.Equal(new Point(110 - 28, 140 + 8 - 20), At());
    }

    [AvaloniaFact]
    public void An_anchor_given_or_taken_away_while_shown_places_it_or_leaves_it_inline()
    {
        var badge = new Badge { Content = new Border { Width = 40, Height = 10 } };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { badge } });
        Assert.False(Root(badge).IsAnchored);
        Assert.Equal(new Size(48, 20), badge.Bounds.Size);
        badge.Anchor = new Border { Width = 220, Height = 140 };
        scene.Pump();
        Assert.True(Root(badge).IsAnchored);
        Assert.Equal(new Size(220, 140), badge.Bounds.Size);
        Assert.Equal(new Point(156, 16), Part(badge).TranslatePoint(default, Root(badge)));
        badge.Anchor = 0;
        scene.Pump();
        Assert.False(Root(badge).IsAnchored);
        Assert.False(AnchorPresenter(badge).IsVisible);
        Assert.Equal(new Size(48, 20), badge.Bounds.Size);
    }

    private static Override StyleOf(string part, Type type, AvaloniaProperty property, object value) =>
        new() { Part = part, Style = new ControlTheme(type) { Setters = { new Setter(property, value) } } };

    [AvaloniaTheory]
    [InlineData("Badge")]
    [InlineData("NotificationCircle")]
    public void Root_and_Positioner_overrides_apply_over_an_anchor_and_not_inline(string component)
    {
        var control = Make(component, 1, new Border { Width = 100, Height = 60 });
        control.Overrides =
        [
            StyleOf("Root", typeof(BadgeRoot), Visual.OpacityProperty, 0.5),
            StyleOf("Positioner", typeof(BadgePositioner), BadgePositioner.TopProperty, BadgeLength.Pixels(30)),
            StyleOf("Badge", typeof(BadgeBox), Layoutable.MarginProperty, new Thickness(1)),
        ];
        using var scene = new Scene(control);
        Assert.Equal(0.5, Root(control).Opacity);
        Assert.Equal(BadgeLength.Pixels(30), Positioner(control).Top);
        Assert.Equal(new Thickness(1), Part(control).Margin);

        control.Anchor = null;
        scene.Pump();
        Assert.Equal(1, Root(control).Opacity);
        Assert.NotEqual(BadgeLength.Pixels(30), Positioner(control).Top);
        Assert.Equal(new Thickness(1), Part(control).Margin);

        // An entry added inline waits for an anchor.
        control.Overrides.Add(StyleOf("Root", typeof(BadgeRoot), Layoutable.MarginProperty, new Thickness(3)));
        scene.Pump();
        Assert.Equal(default, Root(control).Margin);
        control.Anchor = new Border { Width = 100, Height = 60 };
        scene.Pump();
        Assert.Equal(0.5, Root(control).Opacity);
        Assert.Equal(BadgeLength.Pixels(30), Positioner(control).Top);
    }

    [AvaloniaFact]
    public void An_override_set_before_the_anchor_follows_it()
    {
        var badge = new Badge { Content = "New" };
        badge.Overrides = [StyleOf("Root", typeof(BadgeRoot), Visual.OpacityProperty, 0.5)];
        badge.Anchor = new Border { Width = 100, Height = 60 };
        using var scene = new Scene(badge);
        Assert.Equal(0.5, Root(badge).Opacity);
    }

    [AvaloniaFact]
    public void A_hint_dot_is_placed_top_left_right_to_left()
    {
        var dot = new HintDot { Anchor = new Border { Width = 120, Height = 48 } };
        var host = new StackPanel { Margin = new Thickness(40), Children = { dot } };
        using var scene = new Scene(host);
        Assert.Contains(":placement-top-right", dot.Classes);
        Rect OnPage() => BadgeLayoutTests.OnPage(Part(dot), scene.Window);
        var root = BadgeLayoutTests.OnPage(Root(dot), scene.Window);
        Assert.Equal(new Point(120 + 4 - 16, -4), OnPage().Position - root.Position);
        host.FlowDirection = FlowDirection.RightToLeft;
        scene.Pump();
        Assert.Contains(":placement-top-left", dot.Classes);
        Assert.DoesNotContain(":placement-top-right", dot.Classes);
        root = BadgeLayoutTests.OnPage(Root(dot), scene.Window);
        Assert.Equal(new Point(-4, -4), OnPage().Position - root.Position);
    }

    [AvaloniaFact]
    public void A_hint_dot_over_text_takes_hint_dots_default_offsets_unless_given_its_own()
    {
        var dot = new HintDot { Anchor = "This is some text" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { dot } });
        Assert.Equal((BadgeLength.Pixels(-4), BadgeLength.Pixels(-14)), (Positioner(dot).Top, Positioner(dot).Right));
        dot.HorizontalOffset = "2px";
        Assert.Equal((BadgeLength.Pixels(-4), BadgeLength.Pixels(2)), (Positioner(dot).Top, Positioner(dot).Right));
        dot.Anchor = new Border { Width = 10, Height = 10 };
        dot.HorizontalOffset = null;
        Assert.Equal((BadgeLength.Pixels(-4), BadgeLength.Pixels(-4)), (Positioner(dot).Top, Positioner(dot).Right));
    }

    [AvaloniaFact]
    public void A_click_on_the_part_over_its_anchor_is_the_parts_not_the_anchors()
    {
        // The Positioner is the anchor's sibling in the Root (hint-dot.js), so a click on the dot doesn't reach the button.
        var clicks = 0;
        var button = new Metered.Controls.Button { Content = "Button" };
        button.Click += (_, _) => clicks++;
        var dot = new HintDot { Anchor = button };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { dot } });
        var part = BadgeLayoutTests.OnPage(Part(dot), scene.Window);
        var inside = BadgeLayoutTests.OnPage(button, scene.Window);
        Assert.True(inside.Contains(part.Center));
        scene.Window.MouseDown(part.Center, Avalonia.Input.MouseButton.Left);
        scene.Window.MouseUp(part.Center, Avalonia.Input.MouseButton.Left);
        scene.Pump();
        Assert.Equal(0, clicks);
        scene.Click(button);
        Assert.Equal(1, clicks);
    }

    [AvaloniaFact]
    public void Content_larger_than_the_part_is_centred_over_it_both_ways()
    {
        // A notification circle's flex box centres its item both ways (justify-content, align-items: center); one larger
        // than the box overflows it evenly.
        var look = BadgeOracle.Value.Looks.First(l => l.Component == "NotificationCircle" && l.Theme == "Light");
        var circle = new NotificationCircle { Content = "NEW" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { circle } });
        var line = Assert.IsType<CentredLineTextBlock>(Part(circle).Child);
        Assert.True(line.Bounds.Width > look.Width);
        Assert.Equal(look.Width!.Value / 2, line.Bounds.Center.X, 0.5);
        Assert.Equal((look.Width.Value, look.Height), (Part(circle).Bounds.Width, Part(circle).Bounds.Height));
        var tall = new Border { Width = 8, Height = 40 };
        circle.Content = tall;
        scene.Pump();
        Assert.Equal(new Rect((look.Width.Value - 8) / 2, (look.Height - 40) / 2, 8, 40), tall.Bounds);
    }

    [AvaloniaFact]
    public void A_part_wider_than_its_anchor_and_its_room_keeps_its_own_width()
    {
        // CSS's shrink-to-fit: a word doesn't break, whatever room the Positioner has.
        var alone = new Badge { Content = "Promotion" };
        var badge = new Badge { Content = "Promotion", Anchor = new Border { Width = 20, Height = 20 } };
        var host = new StackPanel { Width = 30, Children = { alone, badge } };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { host } });
        var width = Part(alone).Bounds.Width;
        Assert.True(width > 30);
        Assert.Equal(width, Part(badge).Bounds.Width);
        // At the top right (right 16px, badge/styled-components.js): its own width from the anchor's right edge, however
        // narrow the room the Root is given.
        Assert.Equal(20 - 16 - width, Part(badge).TranslatePoint(default, Root(badge))!.Value.X);
    }

    [AvaloniaFact]
    public void The_Root_and_the_Positioner_give_their_line_CSSs_normal_height()
    {
        // StyledRoot and StyledPositioner: lineHeight: 'initial', a text anchor's own line height, not the page's.
        var badge = new Badge { Content = "New", Anchor = "Some text" };
        var page = new StackPanel { Children = { badge } };
        TextBlock.SetLineHeight(page, 40);
        using var scene = new Scene(page);
        var anchor = AnchorPresenter(badge).GetVisualDescendants().OfType<TextBlock>().Single();
        Assert.True(double.IsNaN(anchor.LineHeight));
        Assert.True(double.IsNaN(Positioner(badge).GetValue(TextBlock.LineHeightProperty)));
        Assert.True(anchor.Bounds.Height < 40);
    }

    [AvaloniaFact]
    public void Its_text_template_is_its_own_contents_not_a_presenters_inside_it()
    {
        var inner = new ContentControl { Content = "OK" };
        var badge = new Badge { Content = new StackPanel { Children = { inner } } };
        using var scene = new Scene(badge);
        var text = inner.GetVisualDescendants().OfType<TextBlock>().Single();
        // The badge's template binds its line's height to its line height; the inner presenter's own text has none.
        Assert.True(double.IsNaN(text.Height));
        // Its own text has it.
        badge.Content = "New";
        scene.Pump();
        Assert.Equal(Part(badge).LineHeight, Assert.IsType<CentredLineTextBlock>(Part(badge).Child).Height);
    }

    [AvaloniaFact]
    public void A_boolean_renders_nothing_as_React_renders_it()
    {
        var badge = new Badge { Content = true, Anchor = false };
        using var scene = new Scene(badge);
        Assert.Null(Part(badge).Child);
        Assert.False(Root(badge).IsAnchored);
        Assert.Null(AnchorPresenter(badge).Child);
        var dot = new HintDot { Anchor = true };
        scene.Window.Content = dot;
        scene.Pump();
        Assert.Null(AnchorPresenter(dot).Child);
        Assert.Equal(BadgeLength.Pixels(-4), Positioner(dot).Right);
    }

    [AvaloniaFact]
    public void An_override_added_while_anchored_applies()
    {
        var badge = new Badge { Content = "New", Anchor = new Border { Width = 100, Height = 60 }, Overrides = [] };
        using var scene = new Scene(badge);
        var part = Part(badge);
        badge.Overrides.Add(StyleOf("Badge", typeof(BadgeBox), Layoutable.MarginProperty, new Thickness(2)));
        scene.Pump();
        Assert.Equal(new Thickness(2), part.Margin);
    }

    [AvaloniaFact]
    public void A_badges_place_stays_Base_Webs_as_the_direction_changes_while_shown()
    {
        // badge.js's sides are the page's own: a topRight badge stays at the top right right to left.
        var badge = new Badge { Content = new Border { Width = 40, Height = 10 }, Anchor = new Border { Width = 220, Height = 140 } };
        var host = new StackPanel { Margin = new Thickness(40), Children = { badge } };
        using var scene = new Scene(host);
        Point At() => BadgeLayoutTests.OnPage(Part(badge), scene.Window).Position - BadgeLayoutTests.OnPage(Root(badge), scene.Window).Position;
        Assert.Equal(new Point(220 - 16 - 48, 16), At());
        host.FlowDirection = FlowDirection.RightToLeft;
        scene.Pump();
        Assert.Equal(new Point(220 - 16 - 48, 16), At());
        host.FlowDirection = FlowDirection.LeftToRight;
        scene.Pump();
        Assert.Equal(new Point(220 - 16 - 48, 16), At());
    }

    [AvaloniaFact]
    public void Every_number_type_is_a_number()
    {
        // JavaScript has one number: each of .NET's is one, 0 false, over 9 a circle's 9+, written as JavaScript writes it.
        foreach (var zero in new object[] { (nint)0, (nuint)0, Half.Zero, Int128.Zero, UInt128.Zero, System.Numerics.BigInteger.Zero, 0m, 0f, double.NaN })
            Assert.False(BadgeBase.Truthy(zero));
        foreach (var ten in new object[] { (nint)10, (nuint)10, (Half)10, (Int128)10, (UInt128)10, new System.Numerics.BigInteger(10) })
        {
            Assert.True(BadgeBase.Truthy(ten));
            Assert.Equal("9+", NotificationCircle.Shown(ten));
            Assert.Equal("10", BadgeBox.TextOf(ten));
        }

        var badge = new Badge { Content = "New", Anchor = (nint)0 };
        using var scene = new Scene(badge);
        Assert.False(Root(badge).IsAnchored);
    }

    [AvaloniaFact]
    public void Content_stretched_by_an_override_fills_the_part()
    {
        var fill = new Border();
        var badge = new Badge
        {
            Content = fill,
            Overrides =
            [
                new Override
                {
                    Part = "Badge",
                    Style = new ControlTheme(typeof(BadgeBox))
                    {
                        Setters =
                        {
                            new Setter(ContentPresenter.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
                            new Setter(Layoutable.WidthProperty, 60.0),
                        },
                    },
                },
            ],
        };
        using var scene = new Scene(badge);
        var c = BadgeOracle.Value.Looks.First(l => l.Component == "Badge" && l.Shape == "rectangle");
        Assert.Equal(60 - c.Padding.Left - c.Padding.Right, fill.Bounds.Width);
    }

    [AvaloniaFact]
    public void A_shared_overrides_collection_is_followed_only_while_shown()
    {
        OverrideCollection shared = [];
        var host = new StackPanel();
        using var scene = new Scene(host);
        var badge = new Badge { Content = "New", Overrides = shared };
        host.Children.Add(badge);
        scene.Pump();
        shared.Add(StyleOf("Badge", typeof(BadgeBox), Layoutable.MarginProperty, new Thickness(2)));
        scene.Pump();
        Assert.Equal(new Thickness(2), Part(badge).Margin);

        // Gone from the page, the shared collection doesn't keep it.
        var gone = Gone(host, shared);
        scene.Pump();
        for (var i = 0; i < 3 && gone.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(gone.IsAlive);

        // Shown again, a badge reads the collection afresh.
        host.Children.Remove(badge);
        scene.Pump();
        shared.Clear();
        shared.Add(StyleOf("Badge", typeof(BadgeBox), Layoutable.MarginProperty, new Thickness(3)));
        host.Children.Add(badge);
        scene.Pump();
        Assert.Equal(new Thickness(3), Part(badge).Margin);
    }

    /// <summary>A badge shown with the shared collection, then removed; only a weak reference to it is kept.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference Gone(Panel host, OverrideCollection shared)
    {
        var other = new Badge { Content = "Other", Overrides = shared };
        host.Children.Add(other);
        host.Measure(Size.Infinity);
        host.Children.Remove(other);
        return new WeakReference(other);
    }

    [AvaloniaFact]
    public void Content_that_is_a_control_is_laid_out_as_itself_down_the_middle()
    {
        var icon = new Border { Width = 12, Height = 12 };
        var badge = new Badge { Content = icon };
        using var scene = new Scene(badge);
        Assert.Same(icon, Part(badge).Child);
        Assert.Equal(new Point(4, 4), icon.TranslatePoint(default, Part(badge)));
        var circle = new NotificationCircle { Content = new Border { Width = 12, Height = 12 } };
        scene.Window.Content = circle;
        scene.Pump();
        Assert.Equal(new Point(4, 4), ((Control)Part(circle).Child!).TranslatePoint(default, Part(circle)));
    }

    [AvaloniaFact]
    public void A_notification_circle_shows_a_number_over_9_as_9_plus_of_any_number_type()
    {
        foreach (var n in new object[] { 10, 10L, (byte)10, (short)10, 10u, 10UL, (sbyte)10, (ushort)10, 9.5, 9.5f, 10m })
            Assert.Equal("9+", NotificationCircle.Shown(n));
        Assert.Null(NotificationCircle.Shown(true));
        foreach (var n in new object[] { 9, 9.0, -100, 0, "24", "10" })
            Assert.Same(n, NotificationCircle.Shown(n));
        Assert.Null(NotificationCircle.Shown(null));
        Assert.Equal(double.NaN, NotificationCircle.Shown(double.NaN));
    }

    [AvaloniaFact]
    public void A_number_is_written_as_JavaScript_writes_it_whatever_the_culture()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            var circle = new NotificationCircle { Content = 2.5 };
            using var scene = new Scene(circle);
            Assert.Equal("2.5", Assert.IsType<CentredLineTextBlock>(Part(circle).Child).Text);
            // JavaScript's numbers: a float's own shortest digits, a decimal without its trailing zeros.
            foreach (var (n, text) in new (object, string)[] { (0.1f, "0.1"), (1.50m, "1.5"), (-3, "-3"), (2.5f, "2.5") })
            {
                circle.Content = n;
                scene.Pump();
                Assert.Equal(text, Assert.IsType<CentredLineTextBlock>(Part(circle).Child).Text);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    /// <summary>
    /// CSS's lengths for an offset (CSS Values and Units 4, §5 and §6): absolute units in any case, a percentage, a zero
    /// with no unit, white space round them; a number with no unit, a space before the unit, or no number is a declaration
    /// a browser drops, <c>auto</c>.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("16px", "16px")]
    [InlineData("16PX", "16px")]
    [InlineData("-10px", "-10px")]
    [InlineData("+2.5px", "2.5px")]
    [InlineData(".5px", "0.5px")]
    [InlineData("1e1px", "10px")]
    [InlineData("10%", "10%")]
    [InlineData("-50%", "-50%")]
    [InlineData("0", "0px")]
    [InlineData("-0.0", "0px")]
    [InlineData(" 4px ", "4px")]
    [InlineData("0.5in", "48px")]
    [InlineData("6pt", "8px")]
    [InlineData("1pc", "16px")]
    [InlineData("2.54cm", "96px")]
    [InlineData("25.4mm", "96px")]
    [InlineData("auto", "auto")]
    [InlineData("10", "auto")]
    [InlineData("4 px", "auto")]
    [InlineData("abc", "auto")]
    [InlineData("5.", "auto")]
    [InlineData("5.px", "auto")]
    [InlineData("", "auto")]
    [InlineData(null, "auto")]
    public void An_offset_is_read_as_CSS_reads_a_length(string? text, string expected)
    {
        Assert.Equal(expected, BadgeLength.Parse(text).ToString());
    }

    [AvaloniaFact]
    public void Lengths_Metered_doesnt_read_are_auto()
    {
        // A relative unit and calc() are lengths a browser reads; Metered doesn't (docs/controls/Badge, known differences).
        foreach (var text in new[] { "1em", "2rem", "10vw", "calc(10px + 2px)" }) Assert.True(BadgeLength.Parse(text).IsAuto);
    }

    [AvaloniaFact]
    public void Its_text_is_one_line_centred_down_the_part()
    {
        var badge = new Badge { Content = "Closest stop", Hierarchy = BadgeHierarchy.Secondary };
        using var scene = new Scene(badge);
        var text = Assert.IsType<CentredLineTextBlock>(Part(badge).Child);
        foreach (var hierarchy in new[] { "secondary", "primary" })
        {
            badge.Hierarchy = Enum.Parse<BadgeHierarchy>(hierarchy, ignoreCase: true);
            scene.Pump();
            var c = BadgeOracle.Value.Looks.First(l => l.Component == "Badge" && l.Theme == "Light" && l.Hierarchy == hierarchy && l.Shape == "rectangle");
            // A line as tall as the typography's line height, in the middle of the part (align-items: center).
            Assert.Equal((c.Font!.LineHeight, (c.Height - c.Font.LineHeight) / 2, TextWrapping.NoWrap), (text.Bounds.Height, text.Bounds.Y, text.TextWrapping));
            // justify-content: flex-start, after the padding.
            Assert.Equal(c.Padding.Left, text.Bounds.X);
        }

        // A notification circle's justify-content: center, its line in the middle both ways, a number's or 9+.
        var look = BadgeOracle.Value.Looks.First(l => l.Component == "NotificationCircle" && l.Theme == "Light");
        Assert.Equal("center", look.Justify);
        foreach (var n in new[] { 5, 24 })
        {
            var circle = new NotificationCircle { Content = n };
            scene.Window.Content = circle;
            scene.Pump();
            var line = Assert.IsType<CentredLineTextBlock>(Part(circle).Child);
            Assert.Equal(look.Width!.Value / 2, line.Bounds.Center.X, 0.5);
            Assert.Equal((look.Height - look.Font!.LineHeight) / 2, line.Bounds.Y);
        }
    }
}
