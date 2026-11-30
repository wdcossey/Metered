using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Controls;

/// <summary>
/// Each colour of a tag, light and dark, for every supported kind by hierarchy, disabled, clickable and closeable, and for the
/// custom kind with colours of its own (and none): against Base Web's own Root style function evaluated with the props
/// tag.js gave it (TagOracle's colours and custom). The states are reached as a user reaches them: a mouse over it, a press,
/// the keyboard's focus. And customOnRamp itself, against Base Web's.
/// </summary>
public class TagColourTests
{
    /// <summary>The colour a case's tag inherits, where Base Web's root declares none (CSS's inherit).</summary>
    private static readonly Color Inherited = Color.Parse("#FF123456");

    public static TheoryData<string, string> Kinds => new(TagOracle.Data.Colours.Select(c => (c.Theme, c.Kind!)).Distinct());

    public static TheoryData<string, string?> CustomColours => new(TagOracle.Data.Custom.Select(c => (c.Theme, c.Color)).Distinct());

    internal static ThemeVariant Variant(string theme) => theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    internal static TagRoot Root(MeteredTag tag) => (TagRoot)tag.Part(MeteredTag.RootPart)!;

    private static string Colour(IBrush? brush) => RadioColourTests.Colour(brush);

    [AvaloniaTheory]
    [MemberData(nameof(Kinds))]
    public void A_kinds_colours_are_Base_Webs_in_every_state(string theme, string kind)
    {
        Check(theme, TagOracle.Data.Colours.Where(c => c.Theme == theme && c.Kind == kind).ToArray());
    }

    [AvaloniaTheory]
    [MemberData(nameof(CustomColours))]
    public void The_custom_kinds_colours_are_customOnRamps_of_its_colour(string theme, string? color)
    {
        Check(theme, TagOracle.Data.Custom.Where(c => c.Theme == theme && c.Color == color).ToArray());
    }

    /// <summary>Every case on one page; each one's colours, then under a mouse, pressed, and focused by the keys.</summary>
    private static void Check(string theme, TagColourCase[] cases)
    {
        Assert.NotEmpty(cases);
        var tags = cases.Select(c => new MeteredTag
        {
            Content = "Label",
            Kind = c.Kind is null ? TagKind.Custom : TagOracle.Kind(c.Kind),
            Color = c.Color is null ? null : Color.Parse(c.Color),
            Hierarchy = TagOracle.Hierarchy(c.Hierarchy),
            IsEnabled = !c.Disabled,
            Clickable = c.Clickable,
            Closeable = c.Closeable,
        }).ToArray();
        var before = new Avalonia.Controls.Button { Content = "Before" };
        var page = new WrapPanel { Margin = new Thickness(10), Children = { before } };
        page.Children.AddRange(tags);
        page.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(Inherited));
        using var scene = new Scene(page, Variant(theme));

        for (var i = 0; i < cases.Length; i++)
        {
            var c = cases[i];
            var tag = tags[i];
            var root = Root(tag);
            var foreground = c.Foreground ?? "#" + Inherited.ToUInt32().ToString("X8");
            Assert.True(foreground == Colour(root.GetValue(TextElement.ForegroundProperty)), $"{c}: foreground {Colour(root.GetValue(TextElement.ForegroundProperty))}, not {foreground}");
            if (c.Background is null) Assert.True(root.Background is null, $"{c}: a background");
            else Assert.True(c.Background == Colour(root.Background), $"{c}: background {Colour(root.Background)}, not {c.Background}");
            Assert.True(new Thickness(c.BorderWidth) == root.BorderThickness, $"{c}: border {root.BorderThickness}, not {c.BorderWidth}");
            // The border's colour where it is drawn: CSS's currentColor is the content's.
            if (c.BorderWidth > 0)
            {
                var border = c.Border == "currentColor" ? foreground : c.Border;
                Assert.True(border == Colour(root.BorderBrush), $"{c}: border colour {Colour(root.BorderBrush)}, not {border}");
            }

            AssertOverlay(c, root, c.OverlayAtRest, "at rest");
            SelectColourTests.AssertCursor(c.Cursor, root);
            if (c.ActionCursor is not null) SelectColourTests.AssertCursor(c.ActionCursor, (InputElement)tag.Part(MeteredTag.ActionPart)!);
            Assert.True(root.OutlineBrush is null && root.OutlineThickness == 0, $"{c}: a ring at rest");

            // The overlay's spread is the border's width: TagRoot draws it over the border box.
            if (c.HoverSpread is { } hs) Assert.Equal(c.BorderWidth, hs);
            if (c.ActiveSpread is { } a) Assert.Equal(c.BorderWidth, a);
            Assert.Equal(new Rect(root.Bounds.Size), root.OverlayShape().Rect);

            // A mouse over it: the hover's overlay; pressed: the press's; let go and away, none again.
            scene.Hover(root);
            AssertOverlay(c, root, c.Hover ?? c.OverlayAtRest, "under a mouse");
            scene.Press(root);
            AssertOverlay(c, root, c.Active ?? c.OverlayAtRest, "pressed");
            scene.Window.MouseUp(scene.CentreOf(root), MouseButton.Left);
            scene.Window.MouseMove(new Point(1, 1));
            scene.Pump();
            AssertOverlay(c, root, c.OverlayAtRest, "let go");

            // Focused by the keys: its ring while it is a button.
            before.Focus(NavigationMethod.Tab);
            tag.Focus(NavigationMethod.Tab);
            scene.Pump();
            if (c.FocusRing is { } ring)
            {
                Assert.True(ring.Colour == Colour(root.OutlineBrush), $"{c}: ring {Colour(root.OutlineBrush)}, not {ring.Colour}");
                Assert.Equal(ring.Width, root.OutlineThickness);
                Assert.Equal(0, root.OutlineOffset);
            }
            else Assert.True(root.OutlineBrush is null && root.OutlineThickness == 0, $"{c}: a ring");
        }
    }

    private static void AssertOverlay(TagColourCase c, TagRoot root, string? want, string when)
    {
        if (want is null) Assert.True(root.Overlay is null, $"{c}: an overlay {when}: {Colour(root.Overlay)}");
        else Assert.True(want == Colour(root.Overlay), $"{c}: overlay {when} {Colour(root.Overlay)}, not {want}");
    }

    public static TheoryData<string?, string> RampCases => new(TagOracle.Data.Ramp.Values.Select(v => (v.Color, v.Unit)));

    [Theory]
    [MemberData(nameof(RampCases))]
    public void customOnRamp_is_Base_Webs(string? color, string unit)
    {
        var want = TagOracle.Data.Ramp.Values.Single(v => v.Color == color && v.Unit == unit).Value;
        var got = TagRamp.OnRamp(color is null ? null : Color.Parse(color), unit);
        Assert.Equal(want, got is { } g ? "#" + g.ToUInt32().ToString("X8") : null);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_ramp_units_the_tag_reads_are_its_themes(string theme)
    {
        var units = TagOracle.Data.Ramp.Units.Single(u => u["theme"] == theme);
        var tag = new MeteredTag { Content = "Label" };
        using var scene = new Scene(tag, Variant(theme));
        foreach (var (key, value) in units.Where(u => u.Key != "theme"))
        {
            Assert.True(tag.TryFindResource("colors." + key, tag.ActualThemeVariant, out var v), key);
            Assert.Equal(value, v);
        }
    }

    [AvaloniaFact]
    public void A_custom_tag_follows_its_colour_its_state_and_the_theme_variant()
    {
        var light = TagOracle.Data.Custom.Single(c => c is { Theme: "Light", Color: "#FF26C6DA", Hierarchy: "primary", Disabled: false, Clickable: true, Closeable: true });
        var dark = TagOracle.Data.Custom.Single(c => c is { Theme: "Dark", Color: "#FF26C6DA", Hierarchy: "primary", Disabled: false, Clickable: true, Closeable: true });
        var secondary = TagOracle.Data.Custom.Single(c => c is { Theme: "Dark", Color: "#FF26C6DA", Hierarchy: "secondary", Disabled: false, Clickable: true, Closeable: true });
        var other = TagOracle.Data.Custom.Single(c => c is { Theme: "Dark", Color: "#FF4327F1", Hierarchy: "secondary", Disabled: false, Clickable: true, Closeable: true });
        var disabled = TagOracle.Data.Custom.Single(c => c is { Theme: "Dark", Color: "#FF4327F1", Hierarchy: "secondary", Disabled: true, Clickable: true, Closeable: true });
        var tag = new MeteredTag { Content = "Label", Color = Color.Parse("#26C6DA"), Hierarchy = TagHierarchy.Primary, Clickable = true };
        using var scene = new Scene(tag);
        var root = Root(tag);
        // Another kind: none worked out; custom, its colours.
        Assert.Null(tag.CustomBackground);
        tag.Kind = TagKind.Custom;
        scene.Pump();
        Assert.Equal(light.Background, Colour(root.Background));
        // A change that leaves its colour as it was gives the same brush: nothing to bind again or draw.
        var brush = tag.CustomBackground;
        scene.Window.Resources["unrelated"] = 1.0;
        scene.Pump();
        Assert.Same(brush, tag.CustomBackground);

        scene.Window.RequestedThemeVariant = ThemeVariant.Dark;
        scene.Pump();
        Assert.Equal(dark.Background, Colour(root.Background));
        Assert.Equal(dark.Foreground, Colour(root.GetValue(TextElement.ForegroundProperty)));

        tag.Hierarchy = TagHierarchy.Secondary;
        scene.Pump();
        Assert.Equal(secondary.Border, Colour(root.BorderBrush));
        Assert.Equal(secondary.Foreground, Colour(root.GetValue(TextElement.ForegroundProperty)));

        tag.Color = Color.Parse("#4327F1");
        scene.Pump();
        Assert.Equal(other.Border, Colour(root.BorderBrush));

        tag.IsEnabled = false;
        scene.Pump();
        Assert.Equal(disabled.Border, Colour(root.BorderBrush));
        Assert.Equal(disabled.Foreground, Colour(root.GetValue(TextElement.ForegroundProperty)));
        Assert.Equal(new Thickness(disabled.BorderWidth), root.BorderThickness);
    }

    [AvaloniaFact]
    public void A_custom_tag_with_no_colour_inherits_its_content_colour_and_borders_it_as_CSS_does()
    {
        var c = TagOracle.Data.Custom.Single(x => x is { Theme: "Light", Color: null, Hierarchy: "secondary", Disabled: false, Clickable: false, Closeable: true });
        Assert.Null(c.Foreground);
        Assert.Equal("currentColor", c.Border);
        var tag = new MeteredTag { Content = "Label", Kind = TagKind.Custom };
        var holder = new Border { Child = tag };
        holder.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(Inherited));
        using var scene = new Scene(holder);
        var root = Root(tag);
        Assert.Equal(Inherited, ((ISolidColorBrush)root.GetValue(TextElement.ForegroundProperty)!).Color);
        Assert.Equal(Inherited, ((ISolidColorBrush)root.BorderBrush!).Color);

        // The inherited colour changes: so do both.
        var other = Color.Parse("#FF654321");
        holder.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(other));
        scene.Pump();
        Assert.Equal(other, ((ISolidColorBrush)root.GetValue(TextElement.ForegroundProperty)!).Color);
        Assert.Equal(other, ((ISolidColorBrush)root.BorderBrush!).Color);
    }

    [AvaloniaFact]
    public void A_finger_presses_the_overlay_but_never_hovers_it()
    {
        var c = TagOracle.Data.Colours.Single(x => x is { Theme: "Light", Kind: "gray", Hierarchy: "secondary", Disabled: false, Clickable: false, Closeable: true });
        var tag = new MeteredTag { Content = "Label" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { tag } });
        var root = Root(tag);
        RadioColourTests.Touch(scene, root);
        Assert.Equal(c.Active, Colour(root.Overlay));
        Assert.DoesNotContain(":hover", root.Classes);
    }
}
