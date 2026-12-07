using Avalonia;
using Avalonia.Headless;
using Avalonia.Media;

namespace Metered.Tests.Controls;

/// <summary>
/// A box's corners as CSS draws them (CSS Backgrounds and Borders 3, §5.3 "Corner Shaping"): the border box's curve the
/// radius, the padding box's the radius less the border's width. An Avalonia <see cref="Avalonia.Controls.Border"/>
/// strokes its border along the middle of its width round its radius, so both its curves are half the border's width
/// rounder (#220, #234). Checked on the drawn pixels at a render scaling of <see cref="Scaling"/>.
/// </summary>
internal static class CssCorners
{
    public const double Scaling = 4;

    /// <summary>
    /// How far a pixel may be from CSS's share of the border, by default: the edges' antialiasing. A curve half a border's
    /// width rounder, as an Avalonia Border draws it, is a whole device pixel or more off at this scale.
    /// </summary>
    public const double Tolerance = 0.2;

    /// <summary>
    /// Skia's stroked rounded rectangle, as <see cref="Metered.Controls.OutlinedBox"/> draws a uniform border, puts a pill's
    /// inner edge up to a quarter of a device pixel off the curve (a switch's track: 0.24 at most, measured): a pill's
    /// tolerance.
    /// </summary>
    public const double PillTolerance = 0.3;

    /// <summary>The message of a pixel drawn off CSS's share, which no other failure of the check gives.</summary>
    public const string Mismatch = "off CSS's corner";

    /// <summary>What lies inside the padding box, over the box's own background.</summary>
    public enum Inside
    {
        /// <summary>
        /// The box's own fill (or what shows through it, or a child's fill over a background of the border's colour): at
        /// the inner curve the border covers its share s of a pixel, and that share of the border shows.
        /// </summary>
        Fill,

        /// <summary>
        /// A child's fill, clipped to the padding box, over the box's own background of the same colour: the border covers
        /// s of the pixel, then the child the other 1 - s over it, leaving s × s of the border, as a browser's antialiased
        /// clip over an antialiased border does (#220).
        /// </summary>
        ClippedChild,
    }

    /// <summary>
    /// Each corner of <paramref name="box"/>: every device pixel of the radius's square that lies wholly inside the border
    /// box's curve, a device pixel clear of it (so nothing outside the box mixes in), is the border's colour where it lies
    /// outside the padding box and <paramref name="inside"/>'s inside it, mixed by how much of it is on each side (worked
    /// out on a 16 × 16 grid, give or take <paramref name="tolerance"/> for the edges' antialiasing). With <paramref name="ring"/>, only the pixels
    /// that reach within a device pixel of the inner curve, so what a box draws well inside its padding box (a switch's
    /// knob, a radio's dot, a tag's text) is left out. Drawn as an Avalonia Border draws it, the outer curve would leave
    /// the page in pixels CSS's border covers, and the inner one would leave the border in pixels CSS's fill covers. At
    /// least one pixel inside the border's width on both axes is the border's, at each corner. Given the <paramref name="page"/>,
/// each pixel wholly outside the outer curve is the page's too, where a curve squarer than CSS's would draw the border. Only the left corners when
    /// <paramref name="left"/>.
    /// </summary>
    public static void AssertDrawn(Scene scene, Visual box, double radius, double border, Color borderColour, Color inside,
        Inside kind = Inside.Fill, bool ring = false, bool left = false, double tolerance = Tolerance, Color? page = null)
    {
        // Opaque, so a pixel lies on the line between them; a translucent colour would first be composited over the page.
        Assert.True(borderColour.A == 255 && inside.A == 255, $"{borderColour} and {inside}: both opaque");
        Assert.False(borderColour.R == inside.R && borderColour.G == inside.G && borderColour.B == inside.B, "the border and the inside are one colour");
        Assert.True(border > 0 && radius > border, $"a {radius} px radius under a {border} px border has no inner curve to check");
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
            var checkedPixels = 0;
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                if (page is { } outsideColour && Nearest(i, j, r) > r)
                {
                    // Wholly outside the border box's curve: the page's, where a curve squarer than CSS's would draw.
                    var (px, py) = pixel(i, j);
                    var drawn = Share(Frames.PixelAt(frame, px, py), outsideColour, borderColour);
                    Assert.True(Math.Abs(drawn) <= tolerance,
                        $"{name} device pixel ({i}, {j}), outside a {radius} px radius at {Scaling}x: {drawn:F2} of the way from the page to the border, not the page ({Mismatch})");
                    continue;
                }

                if (Farthest(i, j, r) > r - 1) continue;
                if (ring && Farthest(i, j, r) < r - b - 1) continue;
                var outside = OutsideShare(i, j, r, b);
                var expected = kind == Inside.ClippedChild ? outside * outside : outside;
                var (x, y) = pixel(i, j);
                var actual = Share(Frames.PixelAt(frame, x, y), inside, borderColour);
                Assert.True(Math.Abs(actual - expected) <= tolerance,
                    $"{name} device pixel ({i}, {j}) of a {radius} px radius under a {border} px border at {Scaling}x: {actual:F2} of the way from the inside to the border, not {expected:F2} ({Mismatch})");
                checkedPixels++;
                if (i >= b && j >= b && expected >= 0.75) bordered++;
            }

            Assert.True(checkedPixels > 0, $"{name}: no pixel checked");
            Assert.True(bordered > 0, $"{name}: no border pixel inside the border's width on both axes");
        }
    }

    // The nearest point of the pixel to the curve's centre, (r, r).
    private static double Nearest(int i, int j, double r)
    {
        var dx = r < i ? i - r : r > i + 1 ? r - (i + 1) : 0;
        var dy = r < j ? j - r : r > j + 1 ? r - (j + 1) : 0;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // The farthest of the pixel's corners from the curve's centre, (r, r).
    private static double Farthest(int i, int j, double r)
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

    // Where a pixel's colour lies on the line from the inside (0) to the border (1).
    private static double Share(Color c, Color inside, Color border)
    {
        double dr = border.R - inside.R, dg = border.G - inside.G, db = border.B - inside.B;
        return ((c.R - inside.R) * dr + (c.G - inside.G) * dg + (c.B - inside.B) * db) / (dr * dr + dg * dg + db * db);
    }
}
