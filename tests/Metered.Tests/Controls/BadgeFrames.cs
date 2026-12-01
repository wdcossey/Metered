using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;
using Button = Metered.Controls.Button;

namespace Metered.Tests.Controls;

/// <summary>
/// Drawn pixels of the shapes Base Web's radii make (BadgeOracle): a pill's ends and a notification circle round, as CSS
/// scales radii that overlap (CSS Backgrounds 3, §5.5: a corner's radius at most half the box's shorter side here), and a
/// hint dot's ring. And, when METERED_FRAMES names a folder, a gallery of each component light and dark, saved there for
/// docs/controls/Badge.
/// </summary>
public class BadgeFrames
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void A_pill_and_a_circle_are_round_at_their_ends(string theme)
    {
        var pill = BadgeOracle.Value.Looks.First(l => l.Component == "Badge" && l.Theme == theme && l.Shape == "pill" && l.Color == "accent" && l.Hierarchy == "primary");
        var circle = BadgeOracle.Value.Looks.First(l => l.Component == "NotificationCircle" && l.Theme == theme && l.Color == "accent");
        var badge = new Badge { Content = "Pill", Shape = BadgeShape.Pill };
        var notification = new NotificationCircle { Content = 5 };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Spacing = 20, Children = { badge, notification } },
            theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        scene.Window.Background = Brushes.Transparent;
        scene.Pump();
        var frame = scene.Capture();

        foreach (var (control, look) in new (BadgeBase, BadgeLook)[] { (badge, pill), (notification, circle) })
        {
            var at = BadgeLayoutTests.OnPage((Visual)control.Part(BadgeBase.BadgePart)!, scene.Window);
            // Half the height: the radius CSS draws once it scales the radii that overlap.
            var r = Math.Min(look.Radius, at.Height / 2);
            Assert.Equal(at.Height / 2, r);
            string Pixel(double x, double y) => BadgeColourTests.Hex(Frames.PixelAt(frame, (int)(at.X + x), (int)(at.Y + y)));
            // The end's middle is filled; its corner, outside the round end, is not.
            Assert.Equal(look.Background, Pixel(1, r));
            Assert.Equal("#00000000", Pixel(1, 1));
            Assert.Equal("#00000000", Pixel(at.Width - 1.5, 1));
            Assert.Equal("#00000000", Pixel(1, at.Height - 1.5));
        }
    }

    [AvaloniaTheory]
    [InlineData("Badge")]
    [InlineData("NotificationCircle")]
    [InlineData("HintDot")]
    public void Outside_its_anchor_the_part_is_drawn_and_takes_the_pointer(string component)
    {
        // CSS's overflow: visible. Each at its default placement, over a box: the part's top right corner lies outside it
        // for a circle and a dot (top and right -10px, -4px), and a rightTopEdge badge's right (right -8px).
        var anchor = new Border { Width = 100, Height = 60 };
        BadgeBase control = component switch
        {
            "Badge" => new Badge { Content = "Badge", Placement = BadgePlacement.RightTopEdge },
            "NotificationCircle" => new NotificationCircle { Content = 5 },
            _ => new HintDot(),
        };
        control.Anchor = anchor;
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { control } });
        var part = (BadgeBox)control.Part(BadgeBase.BadgePart)!;
        var box = BadgeLayoutTests.OnPage(anchor, scene.Window);
        var at = BadgeLayoutTests.OnPage(part, scene.Window);
        // A point of the part's fill (a badge's padding, a circle's beside its text, a dot's ring) beyond the anchor's
        // right edge, in the middle of the part's height.
        var outside = new Point(Math.Floor(at.Right - 2.5), Math.Floor(at.Center.Y));
        Assert.True(outside.X > box.Right);
        var look = BadgeOracle.Value.Looks.First(l => l.Component == component && l.Theme == "Light" && l.Color == "accent" && l.Hierarchy is null or "primary" && l.Shape is null or "rectangle");
        var expected = look.Border is { } ring && outside.X >= at.Right - ring.Width ? ring.Colour : look.Background;
        Assert.Equal(expected, BadgeColourTests.Hex(Frames.PixelAt(scene.Capture(), (int)outside.X, (int)outside.Y)));
        Assert.True(scene.Window.InputHitTest(outside) is Visual v && (v == part || part.IsVisualAncestorOf(v)));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Gallery(string theme)
    {
        var folder = Environment.GetEnvironmentVariable(ButtonFrames.Variable);
        if (string.IsNullOrEmpty(folder)) return;
        var dark = theme == "Dark";

        WrapPanel Row(params Control[] items)
        {
            var row = new WrapPanel { ItemSpacing = 12, LineSpacing = 12, Margin = new Thickness(0, 0, 0, 20) };
            row.Children.AddRange(items);
            return row;
        }

        var colours = Enum.GetValues<BadgeColor>();
        Border Box(string text) => new()
        {
            Width = 150, Height = 70, Child = new TextBlock { Text = text, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center },
            [!Border.BackgroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("colors.backgroundTertiary"),
        };
        var column = new StackPanel
        {
            Margin = new Thickness(20, 24),
            Children =
            {
                Row(colours.Select(c => (Control)new Badge { Content = "Rect", Color = c }).ToArray()),
                Row(colours.Select(c => (Control)new Badge { Content = "Rect", Color = c, Hierarchy = BadgeHierarchy.Secondary }).ToArray()),
                Row(colours.Select(c => (Control)new Badge { Content = "Pill", Color = c, Shape = BadgeShape.Pill }).ToArray()),
                Row(colours.Select((c, i) => (Control)new NotificationCircle { Content = new[] { 5, 8, 24, 5, 34 }[i], Color = c }).ToArray()),
                Row(colours.Select(c => (Control)new HintDot { Color = c, Anchor = new Button { Content = "Default", Size = ButtonSize.Small, Kind = ButtonKind.Secondary } }).ToArray()),
                Row(
                    new Badge { Content = "Badge", Placement = BadgePlacement.TopLeft, Anchor = Box("topLeft") },
                    new Badge { Content = "Badge", Placement = BadgePlacement.BottomEdge, Anchor = Box("bottomEdge") }),
                Row(
                    new Badge { Content = "Badge", Placement = BadgePlacement.RightTopEdge, Anchor = Box("rightTopEdge") },
                    new NotificationCircle { Content = 7, Placement = BadgePlacement.TopRight, Anchor = Box("NotificationCircle") }),
                Row(
                    new Badge { Content = "Hidden", IsHidden = true },
                    new HintDot { Anchor = "This is some text" },
                    new HintDot { Anchor = new Button { Content = "Button" }, FlowDirection = FlowDirection.RightToLeft }),
            },
        };
        using var scene = new Scene(column, dark ? ThemeVariant.Dark : ThemeVariant.Light, width: 420, height: 560);
        scene.Window.Background = dark ? Brushes.Black : Brushes.White;
        scene.Pump();
        var frame = scene.Capture();
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, $"badge-gallery-{theme.ToLowerInvariant()}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
