using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// Drawn pixels of the link, light and dark: its underline in Base Web's linkText at rest and linkHover under a mouse, the
/// animated link's line in linkText, the hover colour's sweep in linkHover, and the keyboard's ring in borderAccent
/// (LinkOracle). And, when METERED_FRAMES names a folder, a gallery of links in each state, light and dark, saved there for
/// docs/controls/Link.
/// </summary>
public class LinkFrames
{
    private static Color Parse(string hex) => Color.Parse(hex);

    private static LinkCase Case(string theme, bool animate, Func<LinkCase, bool> which) =>
        LinkOracle.Value.Cases.First(c => c.Theme == theme && c.AnimateUnderline == animate && which(c));

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Its_lines_and_its_ring_are_drawn_in_Base_Webs_colours(string theme)
    {
        var variant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var plain = new Link { Content = "I am a Link!" };
        var animated = new Link { Content = "animate underline", AnimateUnderline = true };
        using var scene = LinkTests.Show(new StackPanel { Spacing = 24, Children = { plain, animated } }, variant: variant);
        scene.Window.Background = theme == "Dark" ? Brushes.Black : Brushes.White;

        (int X, int Y) Underline(Link link)
        {
            var f = ((LinkPresenter)link.Part(Link.LinkPart)!).Fragments().Single();
            var at = link.TranslatePoint(new Point(f.Box.X + f.Box.Width / 2, f.UnderlineTop), scene.Window)!.Value;
            return ((int)at.X, (int)Math.Floor(at.Y + 0.5));
        }

        (int X0, int X1, int Y) Foot(Link link)
        {
            var f = ((LinkPresenter)link.Part(Link.LinkPart)!).Fragments().Single();
            var at = link.TranslatePoint(f.Box.BottomLeft, scene.Window)!.Value;
            return ((int)Math.Round(at.X) + 1, (int)Math.Round(at.X + f.Box.Width) - 2, (int)Math.Round(at.Y) - 1);
        }

        var rest = Case(theme, false, c => c.State == "rest");
        var u = Underline(plain);
        Assert.Equal(Parse(rest.Foreground), Frames.PixelAt(scene.Capture(), u.X, u.Y));

        var foot = Foot(animated);
        var animatedRest = Case(theme, true, c => c.State == "rest");
        var frame = scene.Capture();
        Assert.Equal(Parse(animatedRest.Lines!.Lower), Frames.PixelAt(frame, foot.X0, foot.Y));
        Assert.Equal(Parse(animatedRest.Lines!.Lower), Frames.PixelAt(frame, foot.X1, foot.Y));

        scene.Hover(plain);
        Assert.Equal(Parse(Case(theme, false, c => c.State == "hover").Foreground), Frames.PixelAt(scene.Capture(), u.X, u.Y));

        scene.Hover(animated);
        scene.Advance(600);
        var hovered = Case(theme, true, c => c.State == "hover");
        Assert.Equal(1, hovered.Lines!.UpperShare);
        frame = scene.Capture();
        Assert.Equal(Parse(hovered.Lines.Upper), Frames.PixelAt(frame, foot.X0, foot.Y));
        Assert.Equal(Parse(hovered.Lines.Upper), Frames.PixelAt(frame, foot.X1, foot.Y));

        scene.Window.MouseMove(new Point(380, 800));
        plain.Focus(NavigationMethod.Tab);
        var ring = Case(theme, false, c => c.State == "focus(keyboard)").Outline!;
        var box = ((LinkPresenter)plain.Part(Link.LinkPart)!).Fragments().Single().Box;
        var top = plain.TranslatePoint(box.TopLeft, scene.Window)!.Value;
        Assert.Equal(Parse(ring.Colour), Frames.PixelAt(scene.Capture(), u.X, (int)Math.Round(top.Y) - (int)ring.Offset - 2));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Gallery(string theme)
    {
        var folder = Environment.GetEnvironmentVariable(ButtonFrames.Variable);
        if (string.IsNullOrEmpty(folder)) return;
        var dark = theme == "Dark";

        Link Make(string text, bool animate = false, bool visited = false) =>
            new() { Content = text, AnimateUnderline = animate, IsVisited = visited, Margin = new Thickness(0, 0, 0, 16) };
        var rest = Make("Rest");
        var focus = Make("Keyboard focus");
        var visited = Make("Visited", visited: true);
        var active = Make("Active");
        var animated = Make("Animated, rest", animate: true);
        var sweeping = Make("Animated, half swept", animate: true);
        var swept = Make("Animated, hover", animate: true);
        var wrapped = Make("A link whose text wraps at the end of its line, a line under each line.");
        var column = new StackPanel { Width = 260, Children = { rest, focus, visited, active, animated, sweeping, swept, wrapped } };
        using var scene = LinkTests.Show(column, variant: dark ? ThemeVariant.Dark : ThemeVariant.Light, width: 320);
        scene.Window.Height = 560;
        scene.Window.Background = dark ? Brushes.Black : Brushes.White;
        scene.Pump();

        // A finger on one (:active), the mouse on another (:hover), the keyboard's focus on a third; one sweep held half way.
        scene.Window.TouchBegin(scene.CentreOf(active), RawInputModifiers.None);
        ((LinkPresenter)sweeping.Part(Link.LinkPart)!).Sweep = 0.5;
        scene.Hover(swept);
        focus.Focus(NavigationMethod.Tab);
        scene.Advance(600);
        var frame = scene.Capture();
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, $"link-gallery-{theme.ToLowerInvariant()}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
