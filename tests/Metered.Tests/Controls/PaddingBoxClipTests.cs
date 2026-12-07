using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// CSS's <c>overflow: hidden</c> on a box with a border and a radius (#220): its content is clipped to its padding box,
/// whose corners are the border radius less the border's width (CSS Backgrounds and Borders 3, §5.3 "Corner Shaping"), so
/// a filled child never covers the border's inner curve. The parts that are such a box in Base Web, each with a filled
/// child: Input's and Textarea's Root (input/styled-components.js, getRootStyles: <c>overflow: hidden</c>, a 2 px border,
/// inputBorderRadius) round their filled InputContainer, and Select's ControlContainer (select/styled-components.js,
/// StyledControlContainer: the same) round a ValueContainer an app's override fills. Each corner's pixels are drawn as
/// CSS's geometry gives them, from the oracle's radius and border and colours, light and dark: the border box's curve
/// the radius (an Avalonia Border's would be half the border's width rounder), the padding box's the radius less the
/// border. And the geometry itself against CSS's rules.
/// </summary>
public class PaddingBoxClipTests
{
    // ---- Drawn corners ----

    public static TheoryData<string, string, string> InputCases => new()
    {
        { "Light", "positive", "default" }, { "Light", "error", "default" }, { "Dark", "positive", "default" },
        { "Dark", "error", "default" }, { "Light", "error", "large" }, { "Dark", "positive", "compact" }, { "Light", "error", "mini" },
        { "Dark", "positive", "mini" },
    };

    [AvaloniaTheory]
    [MemberData(nameof(InputCases))]
    public void An_inputs_fill_stays_inside_its_borders_inner_corners(string theme, string state, string size)
    {
        var c = InputOracle.Value.Colours.Single(x => x.Theme == theme && x.State == state);
        var layout = InputOracle.Value.Layout.First(x => x.Size == size && x.Enhancers == "none" && x.Trailing == "none");
        // No enhancer and no trailing icon: the root has no padding (getRootPadding), so the container fills its padding box.
        var input = new Input { Text = "Value", Error = state == "error", Positive = state == "positive", Size = Enum.Parse<InputSize>(size, true) };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 40, 20, 20), Children = { input } }, Variant(theme));
        var root = (OutlinedBox)input.Part(Input.RootPart)!;
        Assert.Equal(new CornerRadius(layout.RootRadius), root.CornerRadius);
        Assert.Equal(new Thickness(0), root.Padding);
        CssCorners.AssertDrawn(scene, root, layout.RootRadius, Uniform(layout.RootBorder), Color.Parse(c.RootBorder), Color.Parse(c.ContainerBackground), CssCorners.Inside.ClippedChild);
    }

    [AvaloniaTheory]
    [InlineData("Light", "positive")]
    [InlineData("Light", "error")]
    [InlineData("Dark", "positive")]
    [InlineData("Dark", "error")]
    public void A_textareas_fill_stays_inside_its_borders_inner_corners(string theme, string state)
    {
        var c = TextareaOracle.Value.Colours.Single(x => x.Theme == theme && x.State == state);
        var layout = TextareaOracle.Value.Layout.First(x => x.Size == "default");
        var textarea = new Textarea { Text = "Value", Error = state == "error", Positive = state == "positive" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 40, 20, 20), Children = { textarea } }, Variant(theme));
        var root = (OutlinedBox)textarea.Part(Textarea.RootPart)!;
        CssCorners.AssertDrawn(scene, root, layout.RootRadius, Uniform(layout.RootBorder), Color.Parse(c.RootBorder), Color.Parse(c.ContainerBackground), CssCorners.Inside.ClippedChild);
    }

    [AvaloniaTheory]
    [InlineData("Light", "error")]
    [InlineData("Dark", "positive")]
    public void A_selects_filled_value_container_stays_inside_its_borders_inner_corners(string theme, string state)
    {
        var c = SelectOracle.Data.Colours.Single(x => x.Theme == theme && x.State == state);
        var layout = SelectOracle.Data.Layout.First(x => x.Size == "default");
        // An app's override fills the ValueContainer, which touches the padding box's top left and bottom left corners.
        var fill = new ControlTheme(typeof(SelectValueContainer))
        {
            Setters = { new Setter(Panel.BackgroundProperty, new SolidColorBrush(Color.Parse(c.Background))) },
        };
        var select = new Select
        {
            Options = new List<object> { new SelectOption("a", "Alpha") }, Error = state == "error", Positive = state == "positive",
            Overrides = [new Override { Part = Select.ValueContainerPart, Style = fill }],
        };
        var (scene, _) = SelectKit.Page(select, Variant(theme));
        using (scene)
        {
            var control = select.P<OutlinedBox>(Select.ControlContainerPart);
            CssCorners.AssertDrawn(scene, control, layout.Radius, Uniform(layout.Border), Color.Parse(c.Border), Color.Parse(c.Background), CssCorners.Inside.ClippedChild, left: true);
        }
    }

    [AvaloniaFact]
    public void At_a_phones_scaling_the_border_is_whole_device_pixels_and_the_clip_follows_it()
    {
        // At 2.625, 2 px is 5.25 device pixels: a browser draws a border a whole number of device pixels wide, 5, as an
        // Avalonia Border lays one out; the container starts 5 device pixels in and the clip at the same edge.
        var input = new Input { Text = "Value" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 40, 20, 20), Children = { input } });
        scene.Window.SetRenderScaling(2.625);
        scene.Pump();
        var root = (OutlinedBox)input.Part(Input.RootPart)!;
        var grid = (Control)root.Child!;
        Assert.Equal(5 / 2.625, grid.Bounds.X, 6);
        Assert.Equal(5 / 2.625, grid.Bounds.Y, 6);
        var clip = grid.Clip!.Bounds;
        Assert.Equal(0, clip.X, 4);
        Assert.Equal(0, clip.Y, 4);
        Assert.Equal(root.Bounds.Width - 10 / 2.625, clip.Width, 4);
        Assert.Equal(root.Bounds.Height - 10 / 2.625, clip.Height, 4);
    }

    [AvaloniaTheory]
    [InlineData(2, 1.25, 2)]
    [InlineData(2, 2.625, 5)]
    [InlineData(3, 2.625, 7)]
    [InlineData(2, 2, 4)]
    [InlineData(0.2, 1, 1)]
    [InlineData(0, 2.625, 0)]
    public void A_border_is_snapped_as_a_browser_snaps_its_width(double width, double scale, double devicePixels)
    {
        // CSS Values 4, "snap as a border width": whole device pixels stay; under one device pixel, one; past it, down.
        Assert.Equal(devicePixels, OutlinedBox.Snap(new Thickness(width), scale).Left * scale, 6);

        // An input's root at that scale lays its container out inside the snapped border, and clips it there.
        var input = new Input { Text = "Value" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 40, 20, 20), Children = { input } });
        scene.Window.SetRenderScaling(scale);
        scene.Pump();
        var root = (OutlinedBox)input.Part(Input.RootPart)!;
        var grid = (Control)root.Child!;
        var b = OutlinedBox.Snap(new Thickness(2), scale).Left;
        Assert.Equal(b, grid.Bounds.X, 4);
        Assert.Equal(root.Bounds.Width - 2 * b, grid.Clip!.Bounds.Width, 4);
    }

    // ---- The geometry, against CSS's rules ----

    [AvaloniaFact]
    public void Inner_radii_are_the_outer_less_the_border_on_each_axis()
    {
        // border-radius: 10px; border widths left 4, top 2, right 0, bottom 12 on a 100 × 60 box: the padding box is
        // (4, 2) to (100, 48); top left 6 across and 8 down; top right 10 and 8; bottom right 10 across and none down,
        // so square; bottom left square.
        var g = PaddingBoxClip.Geometry(new Size(100, 60), new Thickness(4, 2, 0, 12), new CornerRadius(10));
        Assert.Equal(new Rect(4, 2, 96, 46), g.Bounds);
        // Top left: the ellipse round (10, 10) with radii 6 and 8.
        Assert.True(g.FillContains(new Point(10 - 6 * 0.6, 10 - 8 * 0.6)));
        Assert.False(g.FillContains(new Point(10 - 6 * 0.8, 10 - 8 * 0.8)));
        // Near its top: inside an ellipse 6 across and 8 down, outside one 8 across and 6 down.
        Assert.True(g.FillContains(new Point(10 - 6 * 0.2, 10 - 8 * 0.97)));
        // Top right: round (90, 10), radii 10 and 8.
        Assert.True(g.FillContains(new Point(90 + 10 * 0.6, 10 - 8 * 0.6)));
        Assert.False(g.FillContains(new Point(90 + 10 * 0.8, 10 - 8 * 0.8)));
        // The square corners: just inside them.
        Assert.True(g.FillContains(new Point(99.9, 47.9)));
        Assert.True(g.FillContains(new Point(4.1, 47.9)));
    }

    [AvaloniaFact]
    public void A_radius_past_the_border_leaves_a_square_corner_and_radii_too_large_are_scaled_together()
    {
        // A radius of 2 under a 2 px border: square inside.
        Assert.IsType<RectangleGeometry>(PaddingBoxClip.Geometry(new Size(40, 20), new Thickness(2), new CornerRadius(2)));
        // Radii of 100 on a 40 × 20 box: scaled by 20 / 200 to 10 (CSS's §5.5), so 8 inside a 2 px border: the
        // padding box is a 36 × 16 stadium.
        var g = PaddingBoxClip.Geometry(new Size(40, 20), new Thickness(2), new CornerRadius(100));
        Assert.Equal(new Rect(2, 2, 36, 16), g.Bounds);
        Assert.True(g.FillContains(new Point(10 - 8 * 0.7, 10 - 8 * 0.7)));
        Assert.False(g.FillContains(new Point(10 - 8 * 0.72, 10 - 8 * 0.72)));
    }

    [AvaloniaFact]
    public void The_child_is_clipped_in_its_own_coordinates_and_follows_the_box()
    {
        var child = new Border { Background = Brushes.Transparent };
        var box = new Border { Width = 100, Height = 40, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8), Padding = new Thickness(5), Child = child };
        PaddingBoxClip.SetIsEnabled(box, true);
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { box } });
        // The child at (7, 7): the padding box from (-5, -5).
        Assert.Equal(new Rect(-5, -5, 96, 36), child.Clip!.Bounds);

        box.Padding = new Thickness(3);
        box.Width = 120;
        scene.Pump();
        Assert.Equal(new Rect(-3, -3, 116, 36), child.Clip!.Bounds);

        // Asked again with nothing changed (whole pixels at a scale of 1 either way): the same clip, not a new one.
        var clip = child.Clip;
        box.UseLayoutRounding = false;
        scene.Pump();
        Assert.Same(clip, child.Clip);
        box.UseLayoutRounding = true;
        scene.Pump();
        Assert.Same(clip, child.Clip);

        // Turned off: the clip goes.
        PaddingBoxClip.SetIsEnabled(box, false);
        Assert.Null(child.Clip);
    }

    [AvaloniaFact]
    public void A_new_child_is_clipped_the_old_one_let_go_and_a_clip_of_its_own_kept_until_it_goes()
    {
        var first = new Border();
        var box = new Border { Width = 100, Height = 40, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(8), Child = first };
        PaddingBoxClip.SetIsEnabled(box, true);
        using var scene = new Scene(new StackPanel { Children = { box } });
        Assert.NotNull(first.Clip);

        var own = new RectangleGeometry(new Rect(0, 0, 10, 10));
        var second = new Border { Clip = own };
        box.Child = second;
        scene.Pump();
        Assert.Null(first.Clip);
        Assert.Same(own, second.Clip);

        // Its own clip taken away: ours again.
        second.Clip = null;
        Assert.Equal(new Rect(0, 0, 96, 36), second.Clip!.Bounds);

        var third = new Border();
        box.Child = third;
        scene.Pump();
        Assert.Null(second.Clip);
        Assert.Equal(new Rect(0, 0, 96, 36), third.Clip!.Bounds);
    }

    // ---- Helpers ----

    private static ThemeVariant Variant(string theme) => theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;

    private static double Uniform(double[] border)
    {
        Assert.All(border, b => Assert.Equal(border[0], b));
        return border[0];
    }
}
