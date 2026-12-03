using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Metered.Themes;

namespace Metered.Tests.Performance;

/// <summary>
/// The style budget. Avalonia checks every global rule against every element, in any app, even one
/// that uses none of these controls: per element, about 8 ns for each alternative between commas that
/// the element's type stops, and about 200 ns and 150 bytes for each that gets past it (measured in
/// Release by <c>GlobalRuleCostSpike</c>, #223; docs/performance/README.md). Rules inside a <c>ControlTheme</c> cost
/// only the controls that use it, and all of Metered's styling is there (ADR 0001), so the limits are
/// low, far below the checkpoint of 100 alternatives. Going over means adding fewer rules, or raising a
/// limit here on purpose and saying so in the commit.
/// What a control's own theme costs isn't counted here: that is the cost spike's. See
/// docs/performance/README.md.
/// </summary>
public class StyleBudgetTests
{
    /// <summary>All the alternatives in the theme's global rules.</summary>
    private const int MaxAlternatives = 10;

    /// <summary>Don't raise the limit past this without measuring on a real phone. See the README.</summary>
    private const int Checkpoint = 100;

    /// <summary>Alternatives that get past a <c>TextBlock</c>'s type, the most common element in an app.</summary>
    private const int MaxAlternativesReachingTextBlock = 5;

    /// <summary>Alternatives that get past the type of any other common element, the most of any of them.</summary>
    private const int MaxAlternativesReachingAnother = 5;

    private static string Report(IEnumerable<StyleTrace.Check> checks) =>
        string.Join(Environment.NewLine, checks.OrderByDescending(c => c.Alternatives.Count).Take(15).Select(c => $"{c.Alternatives.Count,3}  {c.Selector}"));

    [AvaloniaFact]
    public void The_Theme_Stays_Within_The_Budget_For_Alternatives()
    {
        var checks = StyleTrace.ChecksFor(new TextBlock(), new BaseTheme());
        var total = checks.Sum(c => c.Alternatives.Count);

        Assert.True(total <= MaxAlternatives, $"{total} alternatives, over the budget of {MaxAlternatives}. The largest:{Environment.NewLine}{Report(checks)}");
    }

    [Fact]
    public void The_Limit_Stays_At_Or_Under_The_Checkpoint()
    {
        var limit = MaxAlternatives;

        Assert.True(limit <= Checkpoint, "Stop here, and measure on a real phone before going on. See docs/performance/README.md.");
    }

    [AvaloniaFact]
    public void The_Theme_Stays_Within_The_Budget_For_A_TextBlock()
    {
        var reached = StyleTrace.ChecksFor(new TextBlock(), new BaseTheme()).Where(c => c.ReachedElement).ToList();
        var total = reached.Sum(c => c.Alternatives.Count(a => StyleTrace.Reaches(a, typeof(TextBlock))));

        Assert.True(total <= MaxAlternativesReachingTextBlock, $"{total} alternatives reach a TextBlock, over the budget of {MaxAlternativesReachingTextBlock}.{Environment.NewLine}{Report(reached)}");
    }

    [AvaloniaTheory]
    [MemberData(nameof(CommonElements))]
    public void The_Theme_Stays_Within_The_Budget_For_Another_Element(string name)
    {
        if (name == nameof(TextBlock))
        {
            return;
        }

        var element = Make(name);
        var reached = StyleTrace.ChecksFor(element, new BaseTheme()).Where(c => c.ReachedElement).ToList();
        var total = reached.Sum(c => c.Alternatives.Count(a => StyleTrace.Reaches(a, element.GetType())));

        Assert.True(total <= MaxAlternativesReachingAnother, $"{total} alternatives reach a {name}, over the budget of {MaxAlternativesReachingAnother}.{Environment.NewLine}{Report(reached)}");
    }

    public static TheoryData<string> CommonElements() =>
        ["TextBlock", "Border", "Panel", "StackPanel", "Grid", "DockPanel", "Image", "Button", "ScrollViewer", "ContentPresenter"];

    private static Control Make(string name) => name switch
    {
        "TextBlock" => new TextBlock(),
        "Border" => new Border(),
        "Panel" => new Panel(),
        "StackPanel" => new StackPanel(),
        "Grid" => new Grid(),
        "DockPanel" => new DockPanel(),
        "Image" => new Image(),
        "Button" => new Button(),
        "ScrollViewer" => new ScrollViewer(),
        "ContentPresenter" => new ContentPresenter(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    // Each ancestor is looked at: about 9 ns an ancestor when the selector's ancestor is a type, and 125 ns and
    // 140 bytes when it is a class: at a depth of 20, about 0.25 µs for a type and 2.9 µs for a class
    // (GlobalRuleCostSpike, #223; docs/performance/README.md).
    [AvaloniaTheory]
    [MemberData(nameof(CommonElements))]
    public void No_Rule_Walks_The_Ancestors_Of_A_Common_Element(string name)
    {
        var element = Make(name);
        var walkers = StyleTrace.ChecksFor(element, new BaseTheme())
            .Where(c => c.ReachedElement)
            .SelectMany(c => c.Alternatives)
            .Where(a => StyleTrace.WalksAncestors(a) && StyleTrace.Reaches(a, element.GetType()))
            .ToList();

        Assert.True(walkers.Count == 0, $"These look at every ancestor of a {name}:{Environment.NewLine}{string.Join(Environment.NewLine, walkers)}");
    }

    // If Avalonia ever caches by type, this goes red, and the budget above needs rethinking. That would be good news.
    [AvaloniaFact]
    public void Every_Rule_Is_Checked_Against_Every_Element()
    {
        // A Styles has one owner, so each window gets its own.
        Styles Rules() => [Rule(x => x.OfType<Image>()), Rule(x => Selectors.Or(x.OfType<Grid>(), x.OfType<Panel>().Child().OfType<TextBlock>()))];
        var (count, alternatives) = StyleCensus.Count(Rules());

        foreach (var element in new Control[] { new TextBlock(), new Border(), new Grid() })
        {
            var checks = StyleTrace.ChecksFor(element, new BaseTheme(), Rules());
            Assert.Equal(count, checks.Count);
            Assert.Equal(alternatives, checks.Sum(c => c.Alternatives.Count));
        }
    }

    // Why the limits can be this low: a control's own styling goes in its ControlTheme, which isn't global.
    [AvaloniaFact]
    public void A_ControlThemes_Rules_Are_Not_Checked_Against_Other_Elements()
    {
        var pointerOver = new Style(x => x!.Nesting().Class(":pointerover"));
        pointerOver.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        var buttonTheme = new ControlTheme(typeof(Button)) { Children = { pointerOver } };
        buttonTheme.Setters.Add(new Setter(Visual.OpacityProperty, 0.9));
        var theme = new Styles();
        theme.Resources[typeof(Button)] = buttonTheme;

        Assert.Empty(StyleTrace.ChecksFor(new TextBlock(), theme));
        Assert.Equal((0, 0), StyleCensus.Count(theme));
    }

    // ── The trace itself, as the budget means nothing if it can't see a rule ─────────────────

    private static Style Rule(Func<Selector?, Selector> selector)
    {
        var rule = new Style(selector);
        rule.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        return rule;
    }

    // A Button's own checks, not its template's parts', and not its ControlTheme's, which aren't global.
    [AvaloniaFact]
    public void Only_The_Elements_Own_Checks_Against_Global_Rules_Count()
    {
        var pointerOver = new Style(x => x!.Nesting().Class(":pointerover"));
        pointerOver.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        var buttonTheme = new ControlTheme(typeof(Button)) { Children = { pointerOver } };
        buttonTheme.Setters.Add(new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<Button>((_, _) =>
            new Border { Child = new Panel { Children = { new ContentPresenter { Name = "PART_ContentPresenter" } } } })));
        var theme = new Styles { Rule(x => x.Class("foo")) };
        theme.Resources[typeof(Button)] = buttonTheme;

        var checks = StyleTrace.ChecksFor(new Button(), theme);

        Assert.Equal([".foo"], checks.Select(c => c.Selector));
    }

    // METERED_BENCH leaves the diagnostics off, and then the trace sees nothing: every budget would pass.
    [AvaloniaFact]
    public void The_Trace_Refuses_To_Run_With_Avalonias_Diagnostics_Off() =>
        WithSwitch(StyleTrace.DiagnosticsSwitch, false, () =>
        {
            var refused = Assert.Throws<InvalidOperationException>(() => StyleTrace.ChecksFor(new TextBlock(), new BaseTheme()));
            Assert.Contains(StyleTrace.BenchVariable, refused.Message, StringComparison.Ordinal);
        });

    // It once put the switch back on whatever it had been (#19). It starts off as under METERED_BENCH, and on as in any other run.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Refusal_Test_Puts_The_Diagnostics_Switch_Back_As_It_Was(bool before) =>
        WithSwitch(StyleTrace.DiagnosticsSwitch, before, () =>
        {
            The_Trace_Refuses_To_Run_With_Avalonias_Diagnostics_Off();

            AppContext.TryGetSwitch(StyleTrace.DiagnosticsSwitch, out var after);
            Assert.True(after == before, $"The refusal test found Avalonia's diagnostics switch {(before ? "on" : "off")} and left it {(after ? "on" : "off")}.");
        });

    /// <summary>
    /// Sets a switch while <paramref name="body"/> runs, then puts back its value. A switch never set
    /// reads as off, here and in <see cref="StyleTrace"/>, and can't be unset, so it goes back set to
    /// off, which reads the same.
    /// </summary>
    private static void WithSwitch(string name, bool value, Action body)
    {
        AppContext.TryGetSwitch(name, out var was);
        AppContext.SetSwitch(name, value);
        try
        {
            body();
        }
        finally
        {
            AppContext.SetSwitch(name, was);
        }
    }

    [AvaloniaFact]
    public void A_Rule_That_Cannot_Match_Is_Still_Counted()
    {
        var checks = StyleTrace.ChecksFor(new TextBlock(), new Styles { Rule(x => x.OfType<Image>()) });

        Assert.Equal(1, checks.Sum(c => c.Alternatives.Count));
        Assert.Contains(checks, c => c.Selector == "Image" && !c.ReachedElement);
    }

    [AvaloniaFact]
    public void A_Comma_Counts_As_Many_Alternatives()
    {
        var checks = StyleTrace.ChecksFor(new TextBlock(), new Styles { Rule(x => Selectors.Or(x.OfType<Image>(), x.OfType<Grid>(), x.OfType<Panel>())) });

        Assert.Equal(3, checks.Sum(c => c.Alternatives.Count));
    }

    [AvaloniaFact]
    public void A_Rule_For_The_Elements_Own_Type_Reaches_It()
    {
        Styles Rules() => [Rule(x => x.OfType<StackPanel>().Child().OfType<TextBlock>())];

        Assert.Contains(StyleTrace.ChecksFor(new TextBlock(), Rules()), c => c.Selector == "StackPanel > TextBlock" && c.ReachedElement);
        Assert.Contains(StyleTrace.ChecksFor(new Border(), Rules()), c => c.Selector == "StackPanel > TextBlock" && !c.ReachedElement);
    }

    [AvaloniaFact]
    public void A_Rule_Without_Setters_Costs_Nothing_And_Is_Not_Counted() =>
        Assert.Empty(StyleTrace.ChecksFor(new TextBlock(), new Styles { new Style(x => x.OfType<Image>()) }));

    [AvaloniaFact]
    public void The_Census_Counts_What_Avalonia_Checks()
    {
        var withSetter = new Style(x => Selectors.Or(x.OfType<Image>(), x.OfType<Grid>()));
        withSetter.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        var nested = new Style(x => x!.Nesting().Class(":a"));
        nested.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        var empty = new Style(x => x.OfType<Border>());
        empty.Children.Add(nested);
        var styles = new Styles { withSetter, empty };

        Assert.Equal((2, 3), StyleCensus.Count(styles));
    }

    [AvaloniaFact]
    public void A_Rule_With_Only_Animations_Is_Counted()
    {
        var rule = new Style(x => x.OfType<Image>());
        rule.Animations.Add(new Avalonia.Animation.Animation());

        Assert.Equal((1, 1), StyleCensus.Count(new Styles { rule }));
    }

    [AvaloniaFact]
    public void The_Census_Counts_The_Commas_Of_A_Nested_Rules_Parent()
    {
        var parent = new Style(x => Selectors.Or(x.OfType<Image>(), x.OfType<Grid>()));
        var nested = new Style(x => x!.Nesting().Class(":a"));
        nested.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        parent.Children.Add(nested);

        Assert.Equal((1, 2), StyleCensus.Count(new Styles { parent }));
    }

    [Theory]
    [InlineData("A", 1)]
    [InlineData("A, B", 2)]
    [InlineData("A > B, C /template/ D, E F", 3)]
    [InlineData("A:not(B, C)", 1)]
    [InlineData("A:is(B, C), D:not(E, F)", 2)]
    [InlineData("A[Margin=1,2,3,4]", 1)]
    [InlineData("A[Tag=(], B", 2)]
    public void Alternatives_Split_At_Commas_Outside_Brackets(string selector, int count)
    {
        Assert.Equal(count, StyleCensus.SplitAlternatives(selector).Count);
    }

    [Theory]
    [InlineData("A", false)]
    [InlineData("A TextBlock", true)]
    [InlineData("A TextBlock.h1", true)]
    [InlineData("A > TextBlock", false)]
    [InlineData("A B > TextBlock", true)]
    [InlineData("A > B TextBlock", true)]
    [InlineData("Pivot:a TextBlock", true)]
    [InlineData("Pivot:a :is(Panel) > TextBlock", true)]
    [InlineData("Button:a ContentPresenter > TextBlock", true)]
    [InlineData("A /template/ Border", false)]
    [InlineData("A B /template/ Border", true)]
    [InlineData("A Border#PART_Native", false)]
    [InlineData("A:not(B C)", false)]
    [InlineData("A:not(B C) D", true)]
    [InlineData("A TextBlock:not(B > C)", true)]
    [InlineData("A > TextBlock:not(B C)", false)]
    [InlineData("A[Tag=x y]", false)]
    [InlineData("A TextBlock[Tag=x > y]", true)]
    [InlineData("A TextBlock[Tag=#x]", true)]
    public void A_Descendant_Combinator_At_The_End_Walks_Ancestors(string alternative, bool walks)
    {
        Assert.Equal(walks, StyleTrace.WalksAncestors(alternative));
    }

    [Theory]
    [InlineData("TextBlock", true)]
    [InlineData("TextBlock.h1", true)]
    [InlineData("A > TextBlock.h1", true)]
    [InlineData("A /template/ TextBlock:foo", true)]
    [InlineData("A > :is(Control)", true)]
    [InlineData("A > :is(Control):not(B)", true)]
    [InlineData("A > :is(Panel)", false)]
    [InlineData("A > B", false)]
    [InlineData("TextBlock > A", false)]
    [InlineData("TextBox", false)]
    [InlineData("A > .foo", true)]
    public void An_Alternative_Is_Judged_By_Its_Last_Part(string alternative, bool reaches)
    {
        Assert.Equal(reaches, StyleTrace.Reaches(alternative, typeof(TextBlock)));
    }

    // One alternative for a TextBlock and another that walks a TextBox's ancestors, which isn't a walk for a TextBlock.
    [AvaloniaFact]
    public void A_Rule_Is_Judged_By_Each_Of_Its_Alternatives()
    {
        var rule = Rule(x => Selectors.Or(x.OfType<StackPanel>().Child().OfType<TextBlock>(), x.OfType<Panel>().Descendant().OfType<TextBox>()));

        var check = StyleTrace.ChecksFor(new TextBlock(), new Styles { rule }).Single(c => c.Selector.Contains("TextBox", StringComparison.Ordinal));
        Assert.True(check.ReachedElement);
        Assert.Single(check.Alternatives, a => StyleTrace.Reaches(a, typeof(TextBlock)));
        Assert.DoesNotContain(check.Alternatives, a => StyleTrace.WalksAncestors(a) && StyleTrace.Reaches(a, typeof(TextBlock)));
    }
}
