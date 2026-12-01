using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// The link's part in each state against Base Web's style function (LinkOracle, link/styled-components.js): plain and
/// animated, light and dark, every combination of a mouse over it, focus (none, a pointer's, the keyboard's), visited and
/// a finger held on it, by real input: the text's colour and font, the underline, the outline, the two background lines
/// and the sweep, and the transition.
/// </summary>
public class LinkColourTests
{
    public static TheoryData<int> Cases => new(Enumerable.Range(0, LinkOracle.Value.Cases.Length));

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void The_part_is_Base_Webs_in_each_state(int index)
    {
        var c = LinkOracle.Value.Cases[index];
        var link = new Link { Content = "Link to Base Web", AnimateUnderline = c.AnimateUnderline, IsVisited = c.Visited };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { link } },
            c.Theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);

        // A finger held on it for :active, which neither hovers nor focuses it until it lifts; a mouse over it for :hover.
        if (c.Focus != "none")
        {
            link.Focus(c.Focus == "keyboard" ? NavigationMethod.Tab : NavigationMethod.Pointer);
            scene.Pump();
        }

        if (c.Active)
        {
            scene.Window.TouchBegin(scene.CentreOf(link), RawInputModifiers.None);
            scene.Pump();
        }

        if (c.Hover) scene.Hover(link);

        var part = (LinkPresenter)link.Part(Link.LinkPart)!;
        Assert.Equal(c.Hover, link.Classes.Contains(":hover"));
        Assert.Equal(c.Active, link.Classes.Contains(":active"));
        Assert.Equal(c.Foreground, Hex(part.GetBaseValue(LinkPresenter.ForegroundProperty).GetValueOrDefault()));
        Assert.Equal(FontFamily.Parse(c.Font.Family), part.FontFamily);
        Assert.Equal(Enum.Parse<FontWeight>(c.Font.Weight), part.FontWeight);
        Assert.Equal(c.Underlined, part.IsUnderlined);
        if (c.Outline is { } outline)
        {
            Assert.Equal(outline.Colour, Hex(part.OutlineBrush));
            Assert.Equal(outline.Thickness, part.OutlineThickness);
            Assert.Equal(outline.Offset, part.OutlineOffset);
        }
        else
        {
            Assert.True(part.OutlineBrush is null || part.OutlineThickness == 0, "an outline where Base Web has none");
        }

        if (c.Lines is { } lines)
        {
            Assert.Equal(lines.Upper, Hex(part.SweepBrush));
            Assert.Equal(lines.Lower, Hex(part.LineBrush));
            Assert.Equal(lines.UpperShare, part.GetBaseValue(LinkPresenter.SweepProperty).GetValueOrDefault());
        }
        else
        {
            Assert.Null(part.SweepBrush);
            Assert.Null(part.LineBrush);
        }

        AssertTransitions(c.Transition, part);
    }

    /// <summary>
    /// None where Base Web's names no property; where it is all, every property of the part's that Base Web's could move:
    /// the colour (BrushTransition) and the sweep (DoubleTransition), at its duration and curve.
    /// </summary>
    internal static void AssertTransitions(LinkTransition t, LinkPresenter part)
    {
        if (t.Properties.Length == 0)
        {
            Assert.True(part.Transitions is null || part.Transitions.Count == 0);
            return;
        }

        Assert.Equal(["all"], t.Properties);
        var list = part.Transitions!.Cast<TransitionBase>().ToList();
        Assert.Equal([LinkPresenter.ForegroundProperty, LinkPresenter.SweepProperty], list.Select(x => x.Property));
        foreach (var transition in list)
        {
            Assert.Equal(TimeSpan.FromSeconds(t.Seconds), transition.Duration);
            var easing = Assert.IsType<SplineEasing>(transition.Easing);
            Assert.Equal(t.Easing, new[] { easing.X1, easing.Y1, easing.X2, easing.Y2 });
        }
    }

    internal static string Hex(IBrush? brush) =>
        brush is ISolidColorBrush solid ? "#" + solid.Color.ToUInt32().ToString("X8") : $"not a solid brush: {brush}";
}
