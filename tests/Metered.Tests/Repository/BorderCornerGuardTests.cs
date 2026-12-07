using System.Text;

namespace Metered.Tests.Repository;

/// <summary>
/// No part with a border and a radius is drawn as an Avalonia Border draws one (#234). The last test scans the real
/// repository; the others prove each check on files made in memory.
/// </summary>
public class BorderCornerGuardTests
{
    private const string Path = "src/Metered.Themes/Controls/Example.Parts.g.axaml";

    private static IReadOnlyList<string> Check(string body, string path = Path) =>
        BorderCornerGuard.Check([(path, () => new MemoryStream(Encoding.UTF8.GetBytes(Xaml(body))))]);

    private static string Xaml(string body) =>
        $"""<ResourceDictionary xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:b="https://github.com/wdcossey/Metered">{body}</ResourceDictionary>""";

    private static string Theme(string key, string target, string setters) =>
        $"""<ControlTheme x:Key="{key}" TargetType="{target}">{setters}</ControlTheme>""";

    [Theory]
    // A Border with both.
    [InlineData("Border", """<Setter Property="BorderThickness" Value="1" /><Setter Property="CornerRadius" Value="4" />""")]
    // In different states, and a radius by resource.
    [InlineData("Border", """<Setter Property="CornerRadius" Value="{DynamicResource borders.radius200}" /><Style Selector="^:error"><Setter Property="BorderThickness" Value="0,0,2,0" /></Style>""")]
    // A content presenter draws its border as a Border does, and so does Metered's own (a badge's box).
    [InlineData("ContentPresenter", """<Setter Property="BorderThickness" Value="2" /><Setter Property="CornerRadius" Value="8" />""")]
    [InlineData("b:BadgeBox", """<Setter Property="BorderThickness" Value="2" /><Setter Property="CornerRadius" Value="8" />""")]
    public void A_border_and_a_radius_drawn_as_a_Border_fails(string target, string setters) =>
        Assert.Contains("OutlinedBox", Assert.Single(Check(Theme("Example.StyledRoot", target, setters))));

    [Theory]
    // OutlinedBox draws CSS's corners.
    [InlineData("b:OutlinedBox", """<Setter Property="BorderThickness" Value="2" /><Setter Property="CornerRadius" Value="8" />""")]
    [InlineData("b:TagRoot", """<Setter Property="BorderThickness" Value="2" /><Setter Property="CornerRadius" Value="8" />""")]
    // A radius alone, a border alone, or one of them zero.
    [InlineData("Border", """<Setter Property="CornerRadius" Value="8" />""")]
    [InlineData("Border", """<Setter Property="BorderThickness" Value="0,0,0,1" />""")]
    [InlineData("Border", """<Setter Property="BorderThickness" Value="0" /><Setter Property="CornerRadius" Value="8" />""")]
    [InlineData("Border", """<Setter Property="BorderThickness" Value="2" /><Setter Property="CornerRadius" Value="0,0,0,0" />""")]
    // Not a box that draws a border.
    [InlineData("TextBlock", """<Setter Property="Margin" Value="2" />""")]
    public void Anything_else_passes(string target, string setters) =>
        Assert.Empty(Check(Theme("Example.StyledRoot", target, setters)));

    [Fact]
    public void An_allowed_theme_passes() =>
        Assert.Empty(Check(Theme("HintDot.StyledBadge", "b:BadgeBox", """<Setter Property="BorderThickness" Value="4" /><Setter Property="CornerRadius" Value="8" />""")));

    [Fact]
    public void A_Border_in_a_template_with_both_fails()
    {
        Assert.Single(Check("""<ControlTheme x:Key="{x:Type b:Tag}" TargetType="b:Tag"><Setter Property="Template"><ControlTemplate><Border BorderThickness="1" CornerRadius="4" /></ControlTemplate></Setter></ControlTheme>"""));
        Assert.Empty(Check("""<ControlTheme x:Key="{x:Type b:Tag}" TargetType="b:Tag"><Setter Property="Template"><ControlTemplate><b:OutlinedBox BorderThickness="1" CornerRadius="4" /></ControlTemplate></Setter></ControlTheme>"""));
    }

    [Fact]
    public void A_template_style_for_a_Border_with_both_fails()
    {
        Assert.Single(Check(Theme("Example.StyledRoot", "b:Tag", """<Style Selector="^ /template/ Border#Root:pointerover"><Setter Property="BorderThickness" Value="1" /><Setter Property="CornerRadius" Value="4" /></Style>""")));
        Assert.Empty(Check(Theme("Example.StyledRoot", "b:Tag", """<Style Selector="^ /template/ b:OutlinedBox#Root"><Setter Property="BorderThickness" Value="1" /><Setter Property="CornerRadius" Value="4" /></Style>""")));
        // Not the theme's own: a Border's theme whose template style sets a border on another element passes.
        Assert.Empty(Check(Theme("Example.StyledRoot", "Border", """<Setter Property="CornerRadius" Value="4" /><Style Selector="^ /template/ b:OutlinedBox#Root"><Setter Property="BorderThickness" Value="1" /></Style>""")));
    }

    [Fact]
    public void A_template_Border_with_one_of_them_and_the_other_in_its_theme_fails()
    {
        var theme = Theme("Example.StyledRoot", "Border", """<Setter Property="CornerRadius" Value="4" />""");
        Assert.Single(Check(theme + """<ControlTheme x:Key="{x:Type b:Tag}" TargetType="b:Tag"><Setter Property="Template"><ControlTemplate><Border BorderThickness="1" Theme="{DynamicResource Example.StyledRoot}" /></ControlTemplate></Setter></ControlTheme>"""));
        Assert.Empty(Check(theme + """<ControlTheme x:Key="{x:Type b:Tag}" TargetType="b:Tag"><Setter Property="Template"><ControlTemplate><Border BorderThickness="0" Theme="{DynamicResource Example.StyledRoot}" /></ControlTemplate></Setter></ControlTheme>"""));
    }

    private static string Templated(string template, string styles = "") =>
        $$"""<ControlTheme x:Key="{x:Type b:Tag}" TargetType="b:Tag"><Setter Property="Template"><ControlTemplate>{{template}}</ControlTemplate></Setter>{{styles}}</ControlTheme>""";

    [Fact]
    public void A_template_Border_with_one_of_them_and_the_other_in_a_state_style_fails()
    {
        // The radius on the element, the border in an error style: by its name, by its type, or by a name in a list.
        const string element = """<Border Name="Root" CornerRadius="8" />""";
        Assert.Single(Check(Templated(element, """<Style Selector="^:error /template/ Border#Root"><Setter Property="BorderThickness" Value="2" /></Style>""")));
        Assert.Single(Check(Templated(element, """<Style Selector="^:error /template/ #Root"><Setter Property="BorderThickness" Value="2" /></Style>""")));
        Assert.Single(Check(Templated(element, """<Style Selector="^:error /template/ Border, ^:focus /template/ TextBlock"><Setter Property="BorderThickness" Value="2" /></Style>""")));
        // A style for another element doesn't reach it.
        Assert.Empty(Check(Templated(element, """<Style Selector="^:error /template/ Border#Other"><Setter Property="BorderThickness" Value="2" /></Style>""")));
    }

    [Fact]
    public void A_template_element_with_its_types_default_theme_or_a_based_on_theme_fails()
    {
        // No Theme of its own: its type's default theme sets the border.
        Assert.Single(Check(Theme("{x:Type b:BadgeBox}", "b:BadgeBox", """<Setter Property="BorderThickness" Value="2" />""") +
            Templated("""<b:BadgeBox CornerRadius="8" />""")));
        // Its theme is based on one that sets the border.
        Assert.Single(Check(Theme("Example.Base", "Border", """<Setter Property="BorderThickness" Value="2" />""") +
            """<ControlTheme x:Key="Example.StyledRoot" TargetType="Border" BasedOn="{StaticResource Example.Base}"><Setter Property="CornerRadius" Value="8" /></ControlTheme>"""));
    }

    [Fact]
    public void Only_the_themes_controls_are_checked() =>
        Assert.Empty(Check(Theme("Example.StyledRoot", "Border", """<Setter Property="BorderThickness" Value="1" /><Setter Property="CornerRadius" Value="4" />"""),
            "samples/Metered.Sample/Pages/ExamplePage.axaml"));

    [Fact]
    public void An_unknown_type_is_an_error_not_a_pass() =>
        Assert.Throws<InvalidOperationException>(() => Check(Theme("Example.StyledRoot", "b:NoSuchPart", "")));

    [Fact]
    public void The_scan_sees_the_themes() =>
        Assert.Contains(RepositoryFiles.All(), file => file.Path == "src/Metered.Themes/Controls/Input.Parts.g.axaml");

    [Fact]
    public void No_part_draws_a_border_and_a_radius_as_a_Border_does() =>
        Assert.Empty(BorderCornerGuard.Check(RepositoryFiles.All()));
}
