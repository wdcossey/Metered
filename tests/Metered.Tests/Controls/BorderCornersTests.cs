using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// Every part that has both a border and a radius in Base Web draws CSS's corners (#234): the border box's curve the
/// radius, the padding box's the radius less the border (<see cref="CssCorners"/>), light and dark, from the oracle's
/// radius, border and colours. An Avalonia Border would draw both curves half the border's width rounder. Input's and
/// Textarea's Root and Select's ControlContainer, which also clip their content, are <see cref="PaddingBoxClipTests"/>'.
/// The rest: Radio's RadioMarkOuter, Checkbox's Checkmark, Switch's ToggleTrack, Tag's Root and a Select tag's Root, each a
/// <see cref="OutlinedBox"/>; and HintDot's Badge, a <see cref="BadgeBox"/> (a content presenter, which strokes its border
/// as a Border does) left as it is because it is a circle, which that stroke draws as CSS does.
/// </summary>
public class BorderCornersTests
{
    public static TheoryData<string> Themes => new() { "Light", "Dark" };

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_radios_outer_mark_is_CSSs_ring(string theme)
    {
        // radio-v2/styled-components.js, RadioMarkOuter: borderRadius 50% of its 17 px box, so 8.5; at rest unchecked, the
        // inner mark fills its padding box (13 px, InnerSize) inside a border of the outer's own colour.
        var c = RadioOracle.Data.Colours.Single(x => x.Theme == theme && !x.Checked && !x.Error && !x.Disabled && x.State == "rest");
        var layout = RadioOracle.Data.Layout[0];
        Assert.Equal(layout.OuterSize - 2 * layout.OuterBorder, c.InnerSize);
        var radio = new Radio { Content = "Radio" };
        using var scene = Show(radio, theme);
        var outer = (OutlinedBox)radio.Part(Radio.RadioMarkOuterPart)!;
        Assert.Equal(layout.OuterSize, outer.Bounds.Width);
        Assert.Equal(c.OuterBackground, c.OuterBorder);
        CssCorners.AssertDrawn(scene, outer, layout.OuterSize / 2, layout.OuterBorder, Color.Parse(c.OuterBorder), Color.Parse(c.InnerBackground), ring: true,
            page: Page(scene));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_checkboxs_checkmark_has_CSSs_corners(string theme)
    {
        // Unchecked at rest: no fill, so the page shows inside its border.
        var c = CheckboxOracle.Value.Colours.Single(x => x.Theme == theme && !x.Checked && !x.Indeterminate && !x.Error && !x.Disabled && x.State == "rest");
        var layout = CheckboxOracle.Value.Layout[0];
        Assert.Equal(0, Color.Parse(c.Background).A);
        var checkbox = new Checkbox { Content = "Checkbox" };
        using var scene = Show(checkbox, theme);
        var mark = (OutlinedBox)checkbox.Part(Checkbox.CheckmarkPart)!;
        Assert.Equal(new CornerRadius(layout.MarkRadius), mark.CornerRadius);
        CssCorners.AssertDrawn(scene, mark, layout.MarkRadius, layout.MarkBorder, Color.Parse(c.Border), Page(scene), page: Page(scene));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_switchs_track_is_CSSs_stadium(string theme)
    {
        // Off at rest, the track has its 2 px border; its radius of 999 on a 52 × 32 box is scaled to half its height, 16
        // (CSS Backgrounds and Borders 3, §5.5). The knob, inside its padding, is left out (ring).
        var c = SwitchOracle.Data.Colours.Single(x => x.Theme == theme && !x.Checked && !x.Disabled && !x.ShowIcon && x.State == "rest");
        var layout = SwitchOracle.Data.Layout.First(x => x.Size == "default" && !x.Checked && !x.Disabled && !x.Coarse);
        var radius = Math.Min(layout.TrackRadius, Math.Min(layout.Track[0], layout.Track[1]) / 2);
        var toggle = new Switch { Content = "Switch" };
        using var scene = Show(toggle, theme);
        var track = (OutlinedBox)toggle.Part(Switch.ToggleTrackPart)!;
        Assert.Equal(new Size(layout.Track[0], layout.Track[1]), track.Bounds.Size);
        Assert.Equal(c.TrackBorderWidth, track.BorderThickness.Left);
        CssCorners.AssertDrawn(scene, track, radius, c.TrackBorderWidth, Color.Parse(c.TrackBorder), Color.Parse(c.TrackBackground), ring: true,
            tolerance: CssCorners.PillTolerance, page: Page(scene));
    }

    [AvaloniaTheory]
    [InlineData("Light", "yellow", "primary")]
    [InlineData("Dark", "blue", "secondary")]
    public void A_tags_root_has_CSSs_corners(string theme, string kind, string hierarchy)
    {
        // A large closeable tag: a 2 px border and radius300 (8), its widest; the kinds whose border and fill differ most.
        var c = TagOracle.Data.Colours.Single(x => x.Theme == theme && x.Kind == kind && x.Hierarchy == hierarchy && !x.Disabled && !x.Clickable && x.Closeable);
        var layout = TagOracle.Data.Layout.First(x => x.Size == "large" && x.Closeable && !x.Enhancer && !x.NoMargin);
        Assert.True(c.BorderWidth > 0);
        var tag = new Tag
        {
            Content = "Tag", Size = TagSize.Large, Closeable = true,
            Kind = Enum.Parse<TagKind>(kind, true), Hierarchy = Enum.Parse<TagHierarchy>(hierarchy, true),
        };
        using var scene = Show(tag, theme);
        var root = (OutlinedBox)tag.Part(Tag.RootPart)!;
        Assert.Equal(new Thickness(layout.Border), root.BorderThickness);
        CssCorners.AssertDrawn(scene, root, layout.Radius, layout.Border, Color.Parse(c.Border), Color.Parse(c.Background!), ring: true, page: Page(scene));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_select_tags_root_has_CSSs_corners(string theme)
    {
        // On the select's control at rest: its fill round the tag.
        var s = SelectOracle.Data.Surfaces.Single(x => x.Theme == theme);
        var layout = SelectOracle.Data.Layout.First(x => x.Size == "default" && x.Tag is not null).Tag!;
        var options = SelectOracle.Options("OPTIONS");
        var select = new Select { Options = options, Multi = true, Value = SelectOracle.Value(options, ["Aqua"]) };
        using var scene = Show(select, theme);
        var root = (OutlinedBox)select.Tags[0].Part(SelectTag.RootPart)!;
        Assert.Equal(new CornerRadius(layout.Radius), root.CornerRadius);
        CssCorners.AssertDrawn(scene, root, layout.Radius, layout.Border, Color.Parse(s.Tag.Border!), Color.Parse(s.Tag.Background), ring: true,
            page: Color.Parse(SelectOracle.Data.Colours.Single(x => x.Theme == theme && x.State == "rest").Background));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Themes))]
    public void A_hint_dot_is_CSSs_ring(string theme)
    {
        // badge/styled-components.js, StyledHintDot: 8 × 8 content-box, a 4 px border, borderRadius 50%: a circle of 8 round
        // one of 4. A content presenter strokes its border round its radius as a Border does, but on a circle that stroke,
        // clamped to the box, is CSS's ring, so the part stays a BadgeBox.
        var look = BadgeOracle.Value.Looks.Single(x => x.Component == "HintDot" && x.Theme == theme && x.Color == "accent");
        var dot = new HintDot { Anchor = new Border { Width = 40, Height = 40 } };
        using var scene = Show(dot, theme);
        var part = (BadgeBox)dot.Part(BadgeBase.BadgePart)!;
        Assert.Equal(look.Height, part.Bounds.Height);
        Assert.Equal(look.Radius * 2, part.Bounds.Width);
        CssCorners.AssertDrawn(scene, part, look.Radius, look.Border!.Width, Color.Parse(look.Border.Colour), Color.Parse(look.Background));
    }

    // ---- Why: Avalonia's own boxes ----

    public static TheoryData<string> Boxes => new() { "Border", "ContentPresenter", "OutlinedBox" };

    [AvaloniaTheory]
    [MemberData(nameof(Boxes))]
    public void A_Border_and_a_content_presenter_draw_rounder_corners_than_CSS_but_not_on_a_circle(string type)
    {
        // The reason the parts are OutlinedBoxes (BorderCornerGuard): an input's root (input.oracle.json, the default size: an
        // 8 px radius under 2 px) is drawn half the border rounder by Avalonia's Border and content presenter (their border
        // along its middle), and as CSS's by OutlinedBox. The hint dot's ring (badge.oracle.json: 16 px round, under 4) is
        // CSS's in all three. The boxes' own size, fill and border colours are the scene's.
        var input = InputOracle.Value.Layout.First(x => x.Size == "default" && x.Enhancers == "none" && x.Trailing == "none");
        var dot = BadgeOracle.Value.Looks.First(x => x.Component == "HintDot");
        foreach (var (size, radius, border) in new[]
                 {
                     (new Size(60, input.Height), input.RootRadius, input.RootBorder[0]),
                     (new Size(dot.Height, dot.Height), dot.Radius, dot.Border!.Width),
                 })
        {
            IBrush fill = Brushes.White, stroke = Brushes.Black;
            Control box = type switch
            {
                "Border" => new Border { Background = fill, BorderBrush = stroke, BorderThickness = new Thickness(border), CornerRadius = new CornerRadius(radius) },
                "ContentPresenter" => new Avalonia.Controls.Presenters.ContentPresenter
                    { Background = fill, BorderBrush = stroke, BorderThickness = new Thickness(border), CornerRadius = new CornerRadius(radius) },
                _ => new OutlinedBox { Background = fill, BorderBrush = stroke, BorderThickness = new Thickness(border), CornerRadius = new CornerRadius(radius) },
            };
            box.Width = size.Width;
            box.Height = size.Height;
            box.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { box } });
            void Check() => CssCorners.AssertDrawn(scene, box, radius, border, Colors.Black, Colors.White);
            // Only a pixel off CSS's share counts, not any other failure of the check.
            if (type != "OutlinedBox" && radius < size.Height / 2) Assert.Contains(CssCorners.Mismatch, Assert.ThrowsAny<Xunit.Sdk.XunitException>(Check).Message);
            else Check();
        }
    }

    // ---- Helpers ----

    // The control on a page of the theme's backgroundPrimary, as Base Web's page is.
    private static Scene Show(Control control, string theme)
    {
        var page = new Border { Padding = new Thickness(20, 40, 20, 20), Child = new StackPanel { Children = { control } } };
        page.Bind(Border.BackgroundProperty, page.GetResourceObservable("colors.backgroundPrimary"));
        return new Scene(page, theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
    }

    private static Color Page(Scene scene) => ((ISolidColorBrush)((Border)scene.Window.Content!).Background!).Color;
}
