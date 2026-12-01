using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Metered.Controls;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Controls;

/// <summary>
/// Drawn pixels of a tag: its fill and border in Base Web's colours; pressed, the overlay over its border and over its
/// content, as tag.js's positioned <c>::before</c> with its box-shadow's spread draws it; focused by the keys, its ring
/// outside its border. And, when METERED_FRAMES names a folder, a gallery of Base Web's tag examples, light and dark,
/// saved there for docs/controls/Tag.
/// </summary>
public class TagFrames
{
    private static Color At(Scene scene, WriteableBitmap frame, Visual v, double x, double y)
    {
        var p = v.TranslatePoint(new Point(x, y), scene.Window)!.Value;
        return Frames.PixelAt(frame, (int)Math.Floor(p.X), (int)Math.Floor(p.Y));
    }

    /// <summary>A translucent colour over an opaque one, as a browser blends it (source over).</summary>
    private static Color Over(Color top, Color under)
    {
        var a = top.A / 255.0;
        byte C(byte t, byte u) => (byte)Math.Round(t * a + u * (1 - a));
        return Color.FromArgb(255, C(top.R, under.R), C(top.G, under.G), C(top.B, under.B));
    }

    private static void Near(Color want, Color got, string what)
    {
        Assert.True(Math.Abs(want.R - got.R) <= 1 && Math.Abs(want.G - got.G) <= 1 && Math.Abs(want.B - got.B) <= 1 && got.A == 255,
            $"{what}: {got}, not {want}");
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void The_overlay_is_drawn_over_the_border_and_the_content_and_the_ring_outside(string theme)
    {
        var c = TagOracle.Data.Colours.Single(x => x is { Kind: "blue", Hierarchy: "secondary", Disabled: false, Clickable: true, Closeable: true } && x.Theme == theme);
        var layout = TagOracle.Data.Layout.Single(x => x is { Size: "large", Closeable: true, Enhancer: false, NoMargin: false });
        // A large tag: its border 2 wide. Its content a box of one colour, so that the overlay over it shows.
        var content = new Border { Width = 40, Height = 16, Background = new SolidColorBrush(Color.Parse("#FF808080")) };
        var tag = new MeteredTag { Content = content, Kind = TagKind.Blue, Size = TagSize.Large, Clickable = true };
        var before = new Avalonia.Controls.Button { Content = "Before" };
        var page = new StackPanel { Margin = new Thickness(20), Children = { before, tag } };
        using var scene = new Scene(page, TagColourTests.Variant(theme));
        scene.Window.Background = new SolidColorBrush(theme == "Dark" ? Colors.Black : Colors.White);
        var root = TagColourTests.Root(tag);
        var middle = root.Bounds.Height / 2;
        Assert.Equal(layout.Border, root.BorderThickness.Left);

        var frame = scene.Capture();
        Near(Color.Parse(c.Border), At(scene, frame, root, layout.Border / 2, middle), "the border");
        Near(Color.Parse(c.Background!), At(scene, frame, root, layout.Border + 2, middle), "the fill");
        Near(Color.Parse("#FF808080"), At(scene, frame, content, 20, 8), "the content");

        // Pressed: the press's overlay over the border, the fill and the content.
        scene.Press(content);
        frame = scene.Capture();
        var active = Color.Parse(c.Active!);
        Near(Over(active, Color.Parse(c.Border)), At(scene, frame, root, layout.Border / 2, middle), "the border pressed");
        Near(Over(active, Color.Parse(c.Background!)), At(scene, frame, root, layout.Border + 2, middle), "the fill pressed");
        Near(Over(active, Color.Parse("#FF808080")), At(scene, frame, content, 20, 8), "the content pressed");
        scene.Window.MouseUp(scene.CentreOf(content), MouseButton.Left);
        scene.Window.MouseMove(new Point(1, 1));
        scene.Pump();

        // Focused by the keys: the ring, 3 wide, outside the border box.
        before.Focus(NavigationMethod.Tab);
        tag.Focus(NavigationMethod.Tab);
        frame = scene.Capture();
        Near(Color.Parse(c.FocusRing!.Colour), At(scene, frame, root, -1.5, middle), "the ring");
        Near(Color.Parse(c.Border), At(scene, frame, root, layout.Border / 2, middle), "the border, focused");
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Gallery(string theme)
    {
        var folder = Environment.GetEnvironmentVariable(ButtonFrames.Variable);
        if (string.IsNullOrEmpty(folder)) return;
        var dark = theme == "Dark";
        var left = new StackPanel { Width = 380, Margin = new Thickness(10) };
        var right = new StackPanel { Width = 380, Margin = new Thickness(10) };
        foreach (var kind in Enum.GetValues<TagKind>().Where(k => k != TagKind.Custom))
        {
            left.Children.Add(new WrapPanel
            {
                Children =
                {
                    new MeteredTag { Content = kind.ToString().ToLowerInvariant(), Kind = kind, Clickable = true },
                    new MeteredTag { Content = kind.ToString().ToLowerInvariant(), Kind = kind, Clickable = true, Hierarchy = TagHierarchy.Primary },
                    new MeteredTag { Content = "disabled", Kind = kind, IsEnabled = false },
                },
            });
        }

        var sizes = new WrapPanel();
        foreach (var size in Enum.GetValues<TagSize>()) sizes.Children.Add(new MeteredTag { Content = size.ToString(), Size = size });
        right.Children.Add(sizes);
        right.Children.Add(new WrapPanel
        {
            Children =
            {
                new MeteredTag { Content = "not closeable", Closeable = false },
                new MeteredTag { Content = "clickable", Closeable = false, Clickable = true, Kind = TagKind.Blue },
                new MeteredTag { Content = "long text inside the tag, cut" },
            },
        });
        foreach (var hierarchy in new[] { TagHierarchy.Primary, TagHierarchy.Secondary })
        {
            right.Children.Add(new MeteredTag { Content = "custom", Kind = TagKind.Custom, Color = Color.Parse("#4327F1"), Clickable = true, Hierarchy = hierarchy });
        }

        right.Children.Add(new MeteredTag { Content = "custom", Kind = TagKind.Custom, Color = Color.Parse("#4327F1"), IsEnabled = false });
        var hovered = new MeteredTag { Content = "hovered", Kind = TagKind.Green, Clickable = true };
        var focused = new MeteredTag { Content = "focused", Kind = TagKind.Purple, Clickable = true, Hierarchy = TagHierarchy.Primary };
        right.Children.Add(new WrapPanel { Children = { hovered, focused } });
        using var scene = new Scene(new StackPanel { Orientation = Orientation.Horizontal, Children = { left, right } },
            dark ? ThemeVariant.Dark : ThemeVariant.Light, width: 800, height: 420);
        scene.Window.Background = dark ? Brushes.Black : Brushes.White;
        focused.Focus(NavigationMethod.Tab);
        scene.Hover(TagColourTests.Root(hovered));
        var frame = scene.Capture();
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, $"tag-gallery-{theme.ToLowerInvariant()}.png"), PngBitmapEncoderOptions.Default);
    }
}
