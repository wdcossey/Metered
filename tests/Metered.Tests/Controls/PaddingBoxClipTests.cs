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
        var root = (RadioMark)input.Part(Input.RootPart)!;
        Assert.Equal(new CornerRadius(layout.RootRadius), root.CornerRadius);
        Assert.Equal(new Thickness(0), root.Padding);
        AssertCorners(scene, root, layout.RootRadius, Uniform(layout.RootBorder), Color.Parse(c.RootBorder), Color.Parse(c.ContainerBackground));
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
        var root = (RadioMark)textarea.Part(Textarea.RootPart)!;
        AssertCorners(scene, root, layout.RootRadius, Uniform(layout.RootBorder), Color.Parse(c.RootBorder), Color.Parse(c.ContainerBackground));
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
            var control = select.P<RadioMark>(Select.ControlContainerPart);
            AssertCorners(scene, control, layout.Radius, Uniform(layout.Border), Color.Parse(c.Border), Color.Parse(c.Background), left: true);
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
        var root = (RadioMark)input.Part(Input.RootPart)!;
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
        Assert.Equal(devicePixels, RadioMark.Snap(new Thickness(width), scale).Left * scale, 6);

        // An input's root at that scale lays its container out inside the snapped border, and clips it there.
        var input = new Input { Text = "Value" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 40, 20, 20), Children = { input } });
        scene.Window.SetRenderScaling(scale);
        scene.Pump();
        var root = (RadioMark)input.Part(Input.RootPart)!;
        var grid = (Control)root.Child!;
        var b = RadioMark.Snap(new Thickness(2), scale).Left;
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

    /// <summary>
    /// Each corner of <paramref name="box"/> as CSS draws it, at a render scaling of <see cref="Scaling"/>: every device
    /// pixel of the radius's square that lies wholly inside the border box's curve, a device pixel clear of it (so no page
    /// colour mixes in), is the border's colour where it lies outside the padding box and the fill's inside it, mixed by
    /// how much of it is on each side (worked out on a 16 × 16 grid, give or take 0.2 for the edges' antialiasing). Drawn
    /// square, the fill would cover the pixels the inner curve leaves to the border inside the border's width on both
    /// axes: at least one such pixel is checked at each corner. Only the left corners when <paramref name="left"/>.
    /// </summary>
    private static void AssertCorners(Scene scene, Visual box, double radius, double border, Color borderColour, Color fill, bool left = false)
    {
        Assert.NotEqual(borderColour, fill);
        scene.Window.SetRenderScaling(Scaling);
        var frame = scene.Capture();
        var at = box.TranslatePoint(default, scene.Window)!.Value * Scaling;
        Assert.Equal(new Point(Math.Round(at.X), Math.Round(at.Y)), at);
        var (x0, y0) = ((int)at.X, (int)at.Y);
        var (w, h) = ((int)Math.Round(box.Bounds.Width * Scaling), (int)Math.Round(box.Bounds.Height * Scaling));
        var corners = new List<(string Name, Func<int, int, (int, int)> Pixel)>
        {
            ("top left", (i, j) => (x0 + i, y0 + j)),
            ("bottom left", (i, j) => (x0 + i, y0 + h - 1 - j)),
        };
        if (!left)
        {
            corners.Add(("top right", (i, j) => (x0 + w - 1 - i, y0 + j)));
            corners.Add(("bottom right", (i, j) => (x0 + w - 1 - i, y0 + h - 1 - j)));
        }

        // In device pixels.
        var r = radius * Scaling;
        var b = border * Scaling;
        var n = (int)Math.Ceiling(r);
        foreach (var (name, pixel) in corners)
        {
            var bordered = 0;
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                if (Distance(i, j, r) > r - 1) continue;
                // The share outside the padding box, s, is drawn twice at the inner curve: the box's border covers s of the
                // pixel (the rest is the box's own fill), then the child's fill, clipped there, covers the other 1 - s over
                // it, leaving s × s of the border, as a browser's antialiased clip over an antialiased border does.
                var outside = OutsideShare(i, j, r, b);
                var expected = outside * outside;
                var (x, y) = pixel(i, j);
                var actual = Share(Frames.PixelAt(frame, x, y), fill, borderColour);
                Assert.True(Math.Abs(actual - expected) <= 0.2,
                    $"{name} device pixel ({i}, {j}) of a {radius} px radius under a {border} px border at {Scaling}x: {actual:F2} of the way from the fill to the border, not {expected:F2}");
                if (i >= b && j >= b && expected >= 0.75) bordered++;
            }

            Assert.True(bordered > 0, $"{name}: no border pixel inside the border's width on both axes");
        }
    }

    private const double Scaling = 4;

    // The farthest of the pixel's corners from the curve's centre, (r, r).
    private static double Distance(int i, int j, double r)
    {
        var dx = Math.Max(Math.Abs(i - r), Math.Abs(i + 1 - r));
        var dy = Math.Max(Math.Abs(j - r), Math.Abs(j + 1 - r));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // How much of pixel (i, j) lies outside the padding box: inside the border's width on either axis, or outside the
    // inner curve, of radius r - b round (r, r).
    private static double OutsideShare(int i, int j, double r, double b)
    {
        const int grid = 16;
        var inner = Math.Max(0, r - b);
        var outside = 0;
        for (var v = 0; v < grid; v++)
        for (var u = 0; u < grid; u++)
        {
            var x = i + (u + 0.5) / grid;
            var y = j + (v + 0.5) / grid;
            var inCurve = x >= r || y >= r || Math.Sqrt((x - r) * (x - r) + (y - r) * (y - r)) <= inner;
            if (x < b || y < b || !inCurve) outside++;
        }

        return outside / (double)(grid * grid);
    }

    // Where a pixel's colour lies on the line from the fill (0) to the border (1).
    private static double Share(Color c, Color fill, Color border)
    {
        double dr = border.R - fill.R, dg = border.G - fill.G, db = border.B - fill.B;
        return ((c.R - fill.R) * dr + (c.G - fill.G) * dg + (c.B - fill.B) * db) / (dr * dr + dg * dg + db * db);
    }
}
