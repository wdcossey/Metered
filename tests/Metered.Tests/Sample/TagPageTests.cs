using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's Tag page: its place in the catalogue (its issue's number, 180, after Tabs and before the theme), Metered's
/// tags throughout, each within a phone's width, its examples' props as Base Web's docs give them, and the start enhancer
/// sized as tag.js sizes it.
/// </summary>
public class TagPageTests
{
    [AvaloniaFact]
    public void The_Tag_Page_Takes_Its_Issues_Number_Before_The_Theme()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(TagPage));

        Assert.Equal("Tag", entry.Title);
        Assert.Equal(180, typeof(TagPage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        Assert.True(titles.IndexOf("Tabs") < titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("Theme"));
    }

    [AvaloniaFact]
    public void Every_Tag_On_The_Page_Is_Metereds_And_Fits_A_Phones_Width()
    {
        var page = new TagPage();
        using var scene = new Scene(page);
        var tags = page.GetVisualDescendants().OfType<MeteredTag>().ToList();
        Assert.Equal(86, tags.Count);
        Assert.All(tags, tag =>
        {
            Assert.NotNull(tag.Part(MeteredTag.RootPart));
            Assert.True(tag.Bounds.Width > 0);
            Assert.True(tag.TranslatePoint(new Point(tag.Bounds.Width, 0), scene.Window)!.Value.X <= Scene.Width);
        });
    }

    [AvaloniaFact]
    public void Its_Examples_Are_The_Docs()
    {
        var page = new TagPage();
        using var scene = new Scene(page);
        IEnumerable<MeteredTag> In(string name) => page.FindControl<Control>(name)!.GetVisualDescendants().OfType<MeteredTag>();

        // kinds.tsx: each supported kind but custom, clickable, secondary and primary.
        var kinds = In("Kinds").ToList();
        Assert.Equal(Enum.GetValues<TagKind>().Where(k => k != TagKind.Custom).Order(), kinds.Select(t => t.Kind).Distinct().Order());
        Assert.All(kinds, t => Assert.True(t.Clickable && t.Closeable));
        Assert.Equal(kinds.Count / 2, kinds.Count(t => t.Hierarchy == TagHierarchy.Primary));
        Assert.Equal([TagSize.XSmall, TagSize.Small, TagSize.Medium, TagSize.Large], In("Sizes").Select(t => t.Size));
        Assert.All(In("Disabled"), t => Assert.False(t.IsEffectivelyEnabled));
        Assert.All(In("Plain"), t => Assert.False(t.Closeable || t.Clickable));
        Assert.All(In("ClickableOnly"), t => Assert.True(t.Clickable && !t.Closeable));
        Assert.All(In("NoMargin"), t => Assert.True(t.NoMargin));
        Assert.All(In("Custom"), t => Assert.Equal(Avalonia.Media.Color.Parse("#4327F1"), t.Color));

        // The start enhancer: an icon at the size tag.js gives it.
        foreach (var size in new[] { TagSize.Small, TagSize.Medium, TagSize.Large })
        {
            var tag = page.FindControl<MeteredTag>("Enhancer" + size)!;
            var icon = (Control)tag.StartEnhancer!;
            Assert.Equal(tag.ActionSize, icon.Bounds.Width);
            Assert.Equal(tag.ActionSize, icon.Bounds.Height);
        }
    }
}
