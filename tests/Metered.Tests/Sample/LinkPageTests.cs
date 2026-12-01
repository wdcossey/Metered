using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's Link page: its place in the catalogue (its issue's number, 179, after Tabs and before the theme), Metered's
/// links throughout, each within a phone's width, and its examples as Base Web's documentation and scenario set them.
/// </summary>
public class LinkPageTests
{
    [AvaloniaFact]
    public void The_Link_Page_Takes_Its_Issues_Number_Before_The_Theme()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(LinkPage));
        Assert.Equal("Link", entry.Title);
        Assert.Equal(179, typeof(LinkPage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        Assert.True(titles.IndexOf("Tabs") < titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("Theme"));
    }

    [AvaloniaFact]
    public void Every_Link_On_The_Page_Is_Metereds_And_Fits_A_Phones_Width()
    {
        var page = new LinkPage();
        using var scene = new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var links = page.GetVisualDescendants().OfType<Link>().ToList();
        Assert.Equal(6, links.Count);
        Assert.All(links, link =>
        {
            Assert.IsType<LinkPresenter>(link.Part(Link.LinkPart));
            Assert.True(link.Bounds.Width > 0);
            Assert.True(link.TranslatePoint(new Point(link.Bounds.Width, 0), scene.Window)!.Value.X <= Scene.Width);
        });
    }

    [AvaloniaFact]
    public void The_Examples_Are_As_Base_Webs_Documentation_And_Scenario_Set_Them()
    {
        var page = new LinkPage();
        using var scene = new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        Link Named(string name) => page.FindControl<Link>(name)!;

        // The yard's default: "Link to Base Web", https://baseweb.design.
        Assert.Equal("Link to Base Web", Named("Default").Content);
        Assert.Equal(new Uri("https://baseweb.design"), Named("Default").NavigateUri);
        // link.scenario.tsx: font450's size and line height, inherited; the second animated.
        var font450 = (Size: (double)page.FindResource("typography.font450.fontSize")!, LineHeight: (double)page.FindResource("typography.font450.lineHeight")!);
        foreach (var name in new[] { "Plain", "Animated" })
        {
            var text = (TextBlock)((Avalonia.Controls.Presenters.ContentPresenter)((LinkPresenter)Named(name).Part(Link.LinkPart)!).Child!).Child!;
            Assert.Equal(font450, (text.FontSize, text.LineHeight));
        }

        Assert.Equal(("I am a Link!", false), (Named("Plain").Content, Named("Plain").AnimateUnderline));
        Assert.Equal(("animate underline", true), (Named("Animated").Content, Named("Animated").AnimateUnderline));
        Assert.Contains(":visited", Named("Visited").Part(Link.LinkPart)!.Classes);
        // Wrapped at a phone's width: a fragment a line.
        Assert.True(((LinkPresenter)Named("Wrapped").Part(Link.LinkPart)!).Fragments().Count >= 2);
        Assert.True(((LinkPresenter)Named("WrappedAnimated").Part(Link.LinkPart)!).Fragments().Count >= 2);
    }
}
