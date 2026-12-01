using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using Metered.Tests.Controls;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's Badge page: its place in the catalogue (its issue's number, 181, after Link and before the theme), every
/// badge, circle and dot within a phone's width, and its examples as Base Web's documentation and scenarios set them.
/// </summary>
public class BadgePageTests
{
    [AvaloniaFact]
    public void The_Badge_Page_Takes_Its_Issues_Number_Before_The_Theme()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(BadgePage));
        Assert.Equal("Badge", entry.Title);
        Assert.Equal(181, typeof(BadgePage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        Assert.True(titles.IndexOf("Link") < titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("Theme"));
    }

    [AvaloniaFact]
    public void Every_Badge_On_The_Page_Fits_A_Phones_Width()
    {
        var page = new BadgePage();
        using var scene = new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var badges = page.GetVisualDescendants().OfType<BadgeBase>().ToList();
        Assert.Equal(3 + 15 + 14 + 5 + 5 + 5 + 2 + 5 + 3, badges.Count);
        Assert.All(badges, badge =>
        {
            var part = BadgeLayoutTests.OnPage((Visual)badge.Part(BadgeBase.BadgePart)!, scene.Window);
            Assert.True(part.Width > 0);
            Assert.InRange(part.X, 0, Scene.Width);
            Assert.InRange(part.Right, 0, Scene.Width);
        });
    }

    [AvaloniaFact]
    public void The_Examples_Are_As_Base_Webs_Documentation_And_Scenarios_Set_Them()
    {
        var page = new BadgePage();
        using var scene = new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        T Named<T>(string name) where T : Control => page.FindControl<T>(name)!;

        // primary-inline.tsx: a positive badge, "New", inline.
        var primary = Named<Badge>("PrimaryInline");
        Assert.Equal(("New", BadgeColor.Positive, false), (primary.Content, primary.Color, ((BadgeRoot)primary.Part("Root")!).IsAnchored));
        // secondary-inline.tsx: its Badge override's marginRight of 8px.
        Assert.Equal(new Thickness(0, 0, 8, 0), ((Control)Named<Badge>("SecondaryInline").Part("Badge")!).Margin);
        // badge.scenario.tsx: the fourteen placements, each once, over a box; and its four offsets.
        Assert.Equal(Enum.GetValues<BadgePlacement>().Order(), Named<WrapPanel>("Placements").Children.Cast<Badge>().Select(b => b.Placement).Order());
        Assert.Equal([("0", "0"), ("0", "-10px"), ("10%", "10%"), (null, "30px"), (null, "8px")],
            Named<WrapPanel>("Offsets").Children.Cast<Badge>().Select(b => (b.HorizontalOffset, b.VerticalOffset)));
        // offset.tsx: a positive pill, "Promotion", at the bottom edge, 8px over its box's foot.
        var promotion = Named<Badge>("Promotion");
        Assert.Equal((BadgeShape.Pill, BadgeColor.Positive, BadgePlacement.BottomEdge), (promotion.Shape, promotion.Color, promotion.Placement));
        // inline-badge.scenario.tsx's circles, numbers: 5, 8, 24, 5, 34 (9+ over 9); then the check icon.
        Assert.Equal(["5", "8", "9+", "5", "9+"], Named<WrapPanel>("Circles").Children.Cast<NotificationCircle>()
            .Select(c => ((TextBlock)((BadgeBox)c.Part("Badge")!).Child!).Text));
        foreach (var circle in Named<WrapPanel>("Checks").Children.Cast<NotificationCircle>())
        {
            var icon = Assert.IsType<Viewbox>(((BadgeBox)circle.Part("Badge")!).Child);
            Assert.Equal(16, icon.Bounds.Width);
            var path = icon.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
            Assert.Same(((BadgeBox)circle.Part("Badge")!).Foreground, path.Fill);
        }

        // hint-dot.scenario.tsx: text takes its default offsets; right to left, the top left.
        Assert.Equal((BadgeLength.Pixels(-14), BadgeLength.Pixels(-4)), (((BadgePositioner)Named<HintDot>("TextDot").Part("Positioner")!).Right, ((BadgePositioner)Named<HintDot>("TextDot").Part("Positioner")!).Top));
        Assert.Contains(":placement-top-left", Named<HintDot>("RightToLeftDot").Classes);
        Assert.Equal(FlowDirection.RightToLeft, Named<HintDot>("RightToLeftDot").FlowDirection);
    }
}
