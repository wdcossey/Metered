using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// Each component's part light and dark, in every hierarchy, shape and colour Base Web has (BadgeOracle's looks): its fill,
/// its text's colour and font, its size, radius, padding and border, and where its content goes, against Base Web's style
/// functions (badge/styled-components.js); and the fill and ring it draws.
/// </summary>
public class BadgeColourTests
{
    public static TheoryData<int> Cases => new(Enumerable.Range(0, BadgeOracle.Value.Looks.Length));

    internal static BadgeBase Make(BadgeLook c) => c.Component switch
    {
        "Badge" => new Badge
        {
            Content = "Badge",
            Hierarchy = Enum.Parse<BadgeHierarchy>(c.Hierarchy!, ignoreCase: true),
            Shape = Enum.Parse<BadgeShape>(c.Shape!, ignoreCase: true),
            Color = Enum.Parse<BadgeColor>(c.Color, ignoreCase: true),
        },
        "NotificationCircle" => new NotificationCircle { Content = 5, Color = Enum.Parse<BadgeColor>(c.Color, ignoreCase: true) },
        _ => new HintDot { Color = Enum.Parse<BadgeColor>(c.Color, ignoreCase: true), Anchor = new Border { Width = 40, Height = 40 } },
    };

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void The_part_matches_Base_Web(int index)
    {
        var c = BadgeOracle.Value.Looks[index];
        var control = Make(c);
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { control } },
            c.Theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        var part = (BadgeBox)control.Part(BadgeBase.BadgePart)!;

        Assert.Equal(c.Background, Colour(part.Background));
        Assert.Equal(c.Foreground, Colour(part.Foreground));
        if (c.Font is { } font)
        {
            Assert.Equal(FontFamily.Parse(font.Family), part.FontFamily);
            Assert.Equal((font.Size, Enum.Parse<FontWeight>(font.Weight), font.LineHeight), (part.FontSize, part.FontWeight, part.LineHeight));
            // The text it makes takes them.
            // A line where a browser puts it (#259).
            var text = Assert.IsType<CentredLineTextBlock>(part.Child);
            Assert.Equal((FontFamily.Parse(font.Family), font.Size, Enum.Parse<FontWeight>(font.Weight), font.LineHeight, c.Foreground),
                (text.FontFamily, text.FontSize, text.FontWeight, text.LineHeight, Colour(text.Foreground)));
        }

        Assert.Equal(c.Height, part.Bounds.Height);
        if (c.Width is { } width) Assert.Equal(width, part.Bounds.Width);
        else Assert.Equal(c.Padding.Left + part.Child!.Bounds.Width + c.Padding.Right, part.Bounds.Width);
        Assert.Equal(new CornerRadius(c.Radius), part.CornerRadius);
        Assert.Equal(new Thickness(c.Padding.Left, 0, c.Padding.Right, 0), part.Padding);
        Assert.Equal(c.Border is null ? default : new Thickness(c.Border.Width), part.BorderThickness);
        if (c.Border is not null) Assert.Equal(c.Border.Colour, Colour(part.BorderBrush));
        // align-items: center; justify-content: flex-start (none given) or center. A hint dot is a block with no content.
        if (c.Justify is not null)
        {
            Assert.Equal(VerticalAlignment.Center, part.VerticalContentAlignment);
            Assert.Equal(c.Justify == "center" ? HorizontalAlignment.Center : HorizontalAlignment.Left, part.HorizontalContentAlignment);
        }

        // Drawn: the fill inside its rounded corners, beside its content; a hint dot's ring round its fill.
        var frame = scene.Capture();
        var at = BadgeLayoutTests.OnPage(part, scene.Window);
        string Pixel(double x, double y) => Hex(Frames.PixelAt(frame, (int)(at.X + x), (int)(at.Y + y)));
        if (c.Border is { } ring)
        {
            Assert.Equal(c.Background, Pixel(at.Width / 2, at.Height / 2));
            Assert.Equal(ring.Colour, Pixel(ring.Width / 2, at.Height / 2));
        }
        else Assert.Equal(c.Background, Pixel(2, at.Height / 2));
    }

    [AvaloniaTheory]
    [InlineData("Badge")]
    [InlineData("NotificationCircle")]
    [InlineData("HintDot")]
    public void Hidden_it_draws_nothing_and_takes_no_pointer_in_its_place(string component)
    {
        Assert.Equal(["inherit", "hidden"], BadgeOracle.Value.Visibility.Where(v => v.Component == component).Select(v => v.Visibility));
        var c = BadgeOracle.Value.Looks.First(l => l.Component == component && l.Theme == "Light");
        var control = Make(c);
        using var scene = new Scene(new StackPanel { Margin = new Thickness(40), Children = { control } });
        scene.Window.Background = Brushes.White;
        scene.Pump();
        var part = (BadgeBox)control.Part(BadgeBase.BadgePart)!;
        var shown = part.Bounds;
        var at = BadgeLayoutTests.OnPage(part, scene.Window);
        // In its fill: beside a badge's or a circle's text, a hint dot's middle.
        var fill = c.Border is null ? new Point(at.X + 2, at.Y + at.Height / 2) : at.Center;
        string Pixel() => Hex(Frames.PixelAt(scene.Capture(), (int)fill.X, (int)fill.Y));
        bool Hit() => scene.Window.InputHitTest(fill) is Visual v && (v == part || part.IsVisualAncestorOf(v));
        Assert.Equal(c.Background, Pixel());
        Assert.True(Hit());

        control.IsHidden = true;
        scene.Pump();
        Assert.Contains(":hidden", part.Classes);
        Assert.Equal(shown, part.Bounds);
        Assert.Equal("#FFFFFFFF", Pixel());
        Assert.False(Hit());

        control.IsHidden = false;
        scene.Pump();
        Assert.Equal(c.Background, Pixel());
        Assert.True(Hit());
    }

    [AvaloniaFact]
    public void Its_colours_follow_the_theme_variant()
    {
        var light = BadgeOracle.Value.Looks.First(l => l.Component == "Badge" && l.Theme == "Light" && l.Hierarchy == "secondary" && l.Color == "positive");
        var dark = BadgeOracle.Value.Looks.First(l => l.Component == "Badge" && l.Theme == "Dark" && l.Hierarchy == "secondary" && l.Color == "positive" && l.Shape == light.Shape);
        var control = Make(light);
        using var scene = new Scene(control);
        var part = (BadgeBox)control.Part(BadgeBase.BadgePart)!;
        Assert.Equal((light.Background, light.Foreground), (Colour(part.Background), Colour(part.Foreground)));
        scene.Window.RequestedThemeVariant = ThemeVariant.Dark;
        scene.Pump();
        Assert.Equal((dark.Background, dark.Foreground), (Colour(part.Background), Colour(part.Foreground)));
    }

    internal static string Colour(IBrush? brush) => RadioColourTests.Colour(brush);

    internal static string Hex(Color colour) => "#" + colour.ToUInt32().ToString("X8");
}
