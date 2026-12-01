using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// Where a badge, a notification circle and a hint dot go over their anchor (BadgeOracle's placements): every placement
/// with the scenarios' offsets, empty ones, ones a browser drops and absolute units, over a box or text, left to right and
/// right to left. The Positioner's sides are Base Web's StyledPositioner's for the props its component gives it, as CSS
/// reads them; over a box, the Positioner and the part are where CSS 2.2 places an absolutely positioned box
/// (§10.3.7, §10.6.4), on the page, whatever Avalonia's mirror does right to left.
/// </summary>
public class BadgeLayoutTests
{
    public static TheoryData<int> Cases => new(Enumerable.Range(0, BadgeOracle.Value.Placements.Length));

    /// <summary>The control of a case: its props, its anchor (a box of the case's size, or text), a Badge's content 40 wide.</summary>
    internal static BadgeBase Make(BadgePlacementCase c)
    {
        object? anchor = c.Anchor == "box" ? new Border { Width = c.AnchorSize!.Width, Height = c.AnchorSize.Height } : "This is some text";
        BadgeBase control = c.Component switch
        {
            "Badge" => new Badge
            {
                Content = new Border { Width = 40, Height = 10 },
                Placement = Enum.Parse<BadgePlacement>(c.Placement!, ignoreCase: true),
                Shape = c.Shape is null ? BadgeShape.Rectangle : Enum.Parse<BadgeShape>(c.Shape, ignoreCase: true),
            },
            "NotificationCircle" => new NotificationCircle { Content = 1, Placement = Enum.Parse<BadgePlacement>(c.Placement!, ignoreCase: true) },
            _ => new HintDot(),
        };
        control.Anchor = anchor;
        control.HorizontalOffset = c.HorizontalOffset;
        control.VerticalOffset = c.VerticalOffset;
        if (c.Rtl) control.FlowDirection = FlowDirection.RightToLeft;
        return control;
    }

    /// <summary>A visual's box in the window's coordinates, on the page: its corners wherever a mirror takes them.</summary>
    internal static Rect OnPage(Visual visual, Visual window)
    {
        var a = visual.TranslatePoint(default, window)!.Value;
        var b = visual.TranslatePoint(new Point(visual.Bounds.Width, visual.Bounds.Height), window)!.Value;
        return new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void The_part_is_placed_as_Base_Webs_Positioner_places_it(int index)
    {
        var c = BadgeOracle.Value.Placements[index];
        var control = Make(c);
        using var scene = new Scene(new StackPanel { Margin = new Thickness(80, 60), Children = { control } });
        var root = (BadgeRoot)control.Part(BadgeBase.RootPart)!;
        var positioner = (BadgePositioner)control.Part(BadgeBase.PositionerPart)!;
        var part = (BadgeBox)control.Part(BadgeBase.BadgePart)!;

        Assert.True(root.IsAnchored);
        Assert.Equal((c.Top, c.Right, c.Bottom, c.Left, c.TranslateX),
            (positioner.Top.ToString(), positioner.Right.ToString(), positioner.Bottom.ToString(), positioner.Left.ToString(), positioner.TranslateX.ToString()));
        Assert.Equal((c.PartSize.Width, c.PartSize.Height), (part.Bounds.Width, part.Bounds.Height));
        if (c.Positioner is null) return;

        var origin = OnPage(root, scene.Window);
        Assert.Equal((c.AnchorSize!.Width, c.AnchorSize.Height), (origin.Width, origin.Height));
        Assert.Equal(c.AnchorSize.Width, control.Bounds.Width);
        var p = OnPage(positioner, scene.Window);
        var b = OnPage(part, scene.Window);
        Assert.Equal(Pixels(c.Positioner.X, c.Positioner.Y, c.Positioner.Width, c.Positioner.Height), (p.X - origin.X, p.Y - origin.Y, p.Width, p.Height));
        Assert.Equal(Pixels(c.Part!.X, c.Part.Y, c.Part.Width, c.Part.Height), (b.X - origin.X, b.Y - origin.Y, b.Width, b.Height));
    }

    /// <summary>
    /// A place at whole pixels: a percentage can put a box between two (10% of 48 is 4.8), which Avalonia's layout rounding
    /// draws at the nearest whole one at a scale of 1, as a browser snaps a box's painting to pixels.
    /// </summary>
    private static (double, double, double, double) Pixels(double x, double y, double width, double height) =>
        (Math.Round(x), Math.Round(y), Math.Round(width), Math.Round(height));
}
