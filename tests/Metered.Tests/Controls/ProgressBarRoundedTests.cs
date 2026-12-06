using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// Base Web's rounded progress bar (progress-bar/progressbar-rounded.js, its unit tests progressbar-rounded.test.tsx and
/// its scenarios), against ProgressBarRoundedOracle: the parts' boxes, strokes and type for each size; their colours
/// light and dark; the percentage, the name and the ARIA values for each progress; the overrides scenario; the path as
/// headless Chromium measures it and the dash drawn along it as SVG dashes a stroke; and the motion, frame by frame
/// against Base Web's own function driven in Node at the test clock's 16 ms frames (#127).
/// </summary>
public class ProgressBarRoundedTests
{
    private static ProgressBarRoundedReference Data => ProgressBarRoundedOracle.Data;

    public static TheoryData<int> Layouts => new(Enumerable.Range(0, Data.Layout.Length));

    public static TheoryData<int> Values => new(Enumerable.Range(0, Data.Values.Length));

    public static TheoryData<int> Sequences => new(Enumerable.Range(0, Data.Motion.Sequences.Length));

    public static TheoryData<string> Sizes => new(Data.Paths.Paths.Select(p => p.Size));

    private static ProgressBarSize SizeOf(string size) => Enum.Parse<ProgressBarSize>(size, ignoreCase: true);

    private static Color Parse(string colour) => Color.Parse(colour);

    // Each size, block and inline: the root's box, the svg over it at the same size with the size's viewBox, the strokes'
    // width and the text's type. display: flex and inline-flex lay out the same here (no inline formatting context).
    [AvaloniaTheory]
    [MemberData(nameof(Layouts))]
    public void Parts_are_sized_and_placed_as_Base_Webs(int index)
    {
        var c = Data.Layout[index];
        var bar = new ProgressBarRounded { Size = SizeOf(c.Size), Inline = c.Inline, Progress = 0.5, Animate = false };
        using var scene = new Scene(bar);

        Assert.Equal(c.Inline ? "inline-flex" : "flex", c.Root.Display);
        Assert.Equal(("relative", "center", "center"), (c.Root.Position, c.Root.AlignItems, c.Root.JustifyContent));
        var root = (Panel)bar.Part(ProgressBarRounded.RootPart)!;
        Assert.Equal(new Size(c.Root.Width, c.Root.Height), root.Bounds.Size);
        Assert.Equal(root.Bounds.Size, bar.Bounds.Size);
        // A block with a width of its own: at the start of its line.
        Assert.Equal(HorizontalAlignment.Left, bar.HorizontalAlignment);
        Assert.Equal(new Point(0, 0), bar.TranslatePoint(default, scene.Window));

        // The svg: absolute, as large as the root, so over it at its origin; its viewBox the size's; no fill; cut at its box.
        Assert.Equal(("absolute", "none"), (c.Svg.Position, c.Svg.Fill));
        var svg = (ProgressBarRoundedSvg)bar.Part(ProgressBarRounded.SvgPart)!;
        Assert.Equal(new Size(c.Svg.Width, c.Svg.Height), svg.Bounds.Size);
        Assert.Equal(new Point(0, 0), svg.TranslatePoint(default, root));
        Assert.Equal(new Rect(c.Svg.ViewBox[0], c.Svg.ViewBox[1], c.Svg.ViewBox[2], c.Svg.ViewBox[3]), svg.ViewBox);
        Assert.Equal(Matrix.Identity, svg.ViewBoxTransform(svg.Bounds.Size));
        Assert.True(svg.ClipToBounds);

        // The tracks: the size's stroke width, over the svg's whole box.
        foreach (var (part, width) in new[] { (ProgressBarRounded.TrackBackgroundPart, c.StrokeWidth.Background), (ProgressBarRounded.TrackForegroundPart, c.StrokeWidth.Foreground) })
        {
            var track = (ProgressBarRoundedTrack)bar.Part(part)!;
            Assert.Equal(width, track.StrokeThickness);
            Assert.Equal(svg.Bounds.Size, track.Bounds.Size);
        }

        // The text: the size's type, centred in the root (a flex item, centred on both axes).
        var text = (TextBlock)bar.Part(ProgressBarRounded.TextPart)!;
        Assert.Equal(c.Text.FontSize, text.FontSize);
        Assert.Equal(Enum.Parse<FontWeight>(c.Text.FontWeight), text.FontWeight);
        Assert.Equal(c.Text.LineHeight, text.LineHeight);
        Assert.Equal(c.Text.LineHeight, text.Bounds.Height);
        var at = text.TranslatePoint(default, root)!.Value;
        Assert.Equal((c.Root.Width - text.Bounds.Width) / 2, at.X, 0.5);
        Assert.Equal((c.Root.Height - c.Text.LineHeight) / 2, at.Y, 0.5);
    }

    // The path each size draws is Base Web's: its length and the points along it as Chromium measures them, and the
    // length the bar dashes by (Base Web's getTotalLength()).
    [AvaloniaTheory]
    [MemberData(nameof(Sizes))]
    public void The_path_is_Base_Webs_as_a_browser_measures_it(string size)
    {
        var expected = Data.Paths.Paths.Single(p => p.Size == size);
        Assert.Equal(Data.Layout.First(l => l.Size == size).D, expected.D);
        var bar = new ProgressBarRounded { Size = SizeOf(size) };
        using var scene = new Scene(bar);
        foreach (var part in new[] { ProgressBarRounded.TrackBackgroundPart, ProgressBarRounded.TrackForegroundPart })
        {
            var data = ((ProgressBarRoundedTrack)bar.Part(part)!).Data!;
            Assert.Equal(expected.Length, ProgressBarRounded.ArcLength(data), 0.002);
            // Its points, measured as the length is (at a thousand times the size, so Skia's measure follows the curves).
            var scaled = data.Clone();
            scaled.Transform = new ScaleTransform(1000, 1000);
            for (var i = 0; i < expected.Points.Length; i++)
            {
                Assert.True(scaled.TryGetPointAtDistance(expected.Length * 1000 * i / (expected.Points.Length - 1), out var p));
                Assert.Equal(expected.Points[i][0], p.X / 1000, 0.002);
                Assert.Equal(expected.Points[i][1], p.Y / 1000, 0.002);
            }
        }

        Assert.Equal(expected.Length, bar.PathLength, 0.002);
        var fg = (ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackForegroundPart)!;
        Assert.Equal(bar.PathLength, fg.StrokeDashArray);
    }

    // A path with a transform of its own (an override's) is measured as it is drawn: Base Web's medium path at twice
    // its size is twice Chromium's length.
    [AvaloniaFact]
    public void A_paths_own_transform_is_measured()
    {
        var path = Data.Paths.Paths.Single(p => p.Size == "medium");
        var data = Geometry.Parse(path.D);
        data.Transform = new ScaleTransform(2, 2);
        Assert.Equal(2 * path.Length, ProgressBarRounded.ArcLength(data), 0.004);
    }

    // A browser never mirrors an SVG for rtl: in a right-to-left window the progress still runs clockwise from the top's
    // middle, so a quarter is the top right (Chromium's points a tenth along the path, the foreground's colour).
    [AvaloniaFact]
    public void Right_to_left_draws_as_Base_Webs()
    {
        const double Scale = 2;
        var path = Data.Paths.Paths.Single(p => p.Size == "medium");
        var colours = Data.Colours.Single(c => c.Theme == "Light");
        var bar = new ProgressBarRounded { Progress = 0.25, Animate = false };
        using var scene = new Scene(bar);
        scene.Window.FlowDirection = FlowDirection.RightToLeft;
        scene.Window.SetRenderScaling(Scale);
        var frame = scene.Capture();
        var svg = (Visual)bar.Part(ProgressBarRounded.SvgPart)!;
        Point At(int i) => svg.TranslatePoint(new Point(path.Points[i][0], path.Points[i][1]), scene.Window)!.Value;
        Pixel(At(5), colours.TrackForeground);
        Pixel(At(35), colours.TrackBackground);
        // The top's middle and the first tenth: drawn to its right on the screen, as Base Web's.
        Assert.True(At(4).X > At(0).X);

        void Pixel(Point at, string colour) => Assert.Equal(Parse(colour), Frames.PixelAt(frame, (int)(at.X * Scale), (int)(at.Y * Scale)));
    }

    // Base Web reads the path's length once, on mount; Metered again when the path changes (a size changed after it is
    // shown), so the dash still covers the new path as far as the progress (docs/controls/ProgressBarRounded, known
    // difference 3).
    [AvaloniaFact]
    public void The_length_is_read_again_when_the_path_changes()
    {
        var bar = new ProgressBarRounded { Progress = 1, Animate = false };
        using var scene = new Scene(bar);
        Assert.Equal(Data.Paths.Paths.Single(p => p.Size == "medium").Length, bar.PathLength, 0.002);
        bar.Size = ProgressBarSize.Large;
        scene.Pump();
        var large = Data.Paths.Paths.Single(p => p.Size == "large").Length;
        Assert.Equal(large, bar.PathLength, 0.002);
        var fg = (ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackForegroundPart)!;
        Assert.Equal(large, fg.StrokeDashArray, 0.002);
        Assert.Equal(0, fg.StrokeDashOffset);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Colours_are_Base_Webs(string theme)
    {
        var c = Data.Colours.Single(x => x.Theme == theme);
        var bar = new ProgressBarRounded { Progress = 0.5, Animate = false };
        using var scene = new Scene(bar, theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);
        Assert.Equal(c.TrackBackground, RadioColourTests.Colour(((ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackBackgroundPart)!).Stroke));
        Assert.Equal(c.TrackForeground, RadioColourTests.Colour(((ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackForegroundPart)!).Stroke));
        Assert.Equal(c.Text, RadioColourTests.Colour(((TextBlock)bar.Part(ProgressBarRounded.TextPart)!).Foreground));
    }

    // For each progress: the percentage Base Web shows (roundTo, Math.min, JavaScript's numbers), the name it gives
    // assistive technology (its own, or the app's: aria-label first, then ariaLabel), the progress bar's role and its
    // range: aria-valuenow the progress as given, 0 to 1, and aria-live polite.
    [AvaloniaTheory]
    [MemberData(nameof(Values))]
    public void It_says_what_Base_Webs_says_for_the_progress(int index)
    {
        var c = Data.Values[index];
        var bar = new ProgressBarRounded { Progress = c.Progress, Animate = false };
        if ((c.AriaLabelAttribute ?? c.AriaLabel) is { } name) AutomationProperties.SetName(bar, name);
        using var scene = new Scene(bar);
        Assert.Equal(c.Text, ((TextBlock)bar.Part(ProgressBarRounded.TextPart)!).Text);
        Assert.Equal(c.Text, ProgressBarRounded.ProgressPercentage(c.Progress));

        var peer = ControlAutomationPeer.CreatePeerForElement(bar);
        Assert.Equal("progressbar", c.Role);
        Assert.Equal(AutomationControlType.ProgressBar, peer.GetAutomationControlType());
        Assert.Equal(c.Name, peer.GetName());
        var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer);
        Assert.Equal(c.ValueNow, range.Value);
        Assert.Equal(c.ValueMin, range.Minimum);
        Assert.Equal(c.ValueMax, range.Maximum);
        Assert.True(range.IsReadOnly);
        Assert.Equal("polite", c.Live);
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(bar));
        Assert.True(peer.IsControlElement());
        Assert.False(bar.Focusable);

        // role="progressbar"'s children are presentational (WAI-ARIA 1.2): the percentage is the name, not a text of its
        // own, so it is in neither UI Automation's control view nor its content view.
        var text = ControlAutomationPeer.CreatePeerForElement((Control)bar.Part(ProgressBarRounded.TextPart)!);
        Assert.False(text.IsControlElement());
        Assert.False(text.IsContentElement());
    }

    // aria-live="polite" says a changed aria-label: the peer raises the name's change, and the value's, as the progress
    // moves them.
    [AvaloniaFact]
    public void The_name_and_the_value_change_with_the_progress()
    {
        var from = Data.Values.First(v => v.Progress == 0.5 && v.AriaLabel is null && v.AriaLabelAttribute is null);
        var to = Data.Values.First(v => v.Progress == 0.75);
        var bar = new ProgressBarRounded { Progress = from.Progress };
        using var scene = new Scene(bar);
        var peer = ControlAutomationPeer.CreatePeerForElement(bar);
        var names = new List<AutomationPropertyChangedEventArgs>();
        var values = new List<AutomationPropertyChangedEventArgs>();
        peer.PropertyChanged += (_, e) =>
        {
            if (e.Property == AutomationElementIdentifiers.NameProperty) names.Add(e);
            else if (e.Property == RangeValuePatternIdentifiers.ValueProperty) values.Add(e);
        };
        bar.Progress = to.Progress;
        var name = Assert.Single(names);
        Assert.Equal((from.Name, to.Name), (name.OldValue, name.NewValue));
        var value = Assert.Single(values);
        Assert.Equal((from.ValueNow, to.ValueNow), (value.OldValue, value.NewValue));

        // An app's own name is the name, and changes with it; the progress changes it no more.
        AutomationProperties.SetName(bar, "Uploading file");
        Assert.Equal("Uploading file", names.Last().NewValue);
        bar.Progress = from.Progress;
        Assert.Equal(2, names.Count);
        Assert.Equal(2, values.Count);
    }

    // The dash, drawn: along Chromium's points on the path, each is the foreground's colour where SVG's dash draws the
    // foreground and the track's elsewhere. Base Web's dash is stroke-dasharray: L and stroke-dashoffset: L × (1 − p):
    // a point s along the path is drawn when (s + offset) mod 2L is under L (SVG 2, §13.5.6), so from 0 to p × L for a
    // progress from 0 to 1, and past them (without animate, which clamps nothing) the rest of a period: 1.5 draws the
    // second half, −0.25 the last quarter. Points within half a step of an end of a dash, and the path's two ends, which
    // meet, are left out.
    [AvaloniaTheory]
    [InlineData("small", 0.25)]
    [InlineData("medium", 0)]
    [InlineData("medium", 0.5)]
    [InlineData("medium", 0.8)]
    [InlineData("medium", 1)]
    [InlineData("large", 0.75)]
    [InlineData("medium", 1.5)]
    [InlineData("medium", -0.25)]
    public void The_dash_is_drawn_as_far_as_the_progress(string size, double progress)
    {
        const double Scale = 2;
        var path = Data.Paths.Paths.Single(p => p.Size == size);
        var colours = Data.Colours.Single(c => c.Theme == "Light");
        var bar = new ProgressBarRounded { Size = SizeOf(size), Progress = progress, Animate = false, Margin = new Thickness(10) };
        using var scene = new Scene(bar);
        scene.Window.SetRenderScaling(Scale);
        var frame = scene.Capture();
        var svg = (Visual)bar.Part(ProgressBarRounded.SvgPart)!;
        var length = path.Length;
        var offset = length * (1 - progress);
        var steps = path.Points.Length - 1;
        var seen = (drawn: 0, track: 0);
        for (var i = 1; i < steps; i++)
        {
            var s = length * i / steps;
            var phase = ((s + offset) % (2 * length) + 2 * length) % (2 * length);
            var nearEnd = Math.Min(Math.Min(phase, Math.Abs(phase - length)), 2 * length - phase);
            if (nearEnd < length / steps / 2) continue;
            var at = svg.TranslatePoint(new Point(path.Points[i][0], path.Points[i][1]), scene.Window)!.Value;
            var pixel = Frames.PixelAt(frame, (int)(at.X * Scale), (int)(at.Y * Scale));
            var dashed = phase < length;
            Assert.True(Parse(dashed ? colours.TrackForeground : colours.TrackBackground) == pixel,
                $"At {i}/{steps} of the path ({at}), {(dashed ? "the foreground" : "the track")} was expected, and {pixel} drawn.");
            if (dashed) seen.drawn++;
            else seen.track++;
        }

        // Each case looks at both where it expects them.
        Assert.Equal(progress is > 0 and < 1 or 1.5 or -0.25, seen.drawn > 0 && seen.track > 0);
    }

    // The motion, frame by frame: Base Web's own ProgressBarRounded, driven in Node with a frame every 16 ms
    // (tools/reference/progress-bar-rounded.js), and the bar on the test clock, whose frames come 16 ms apart while it
    // animates. Its first frame is the one the scene draws as it shows the bar; each Advance(16) draws one more. A change
    // Base Web's sequence makes before frame k is made a millisecond before that frame comes, so the frame it asks for
    // is that one, as a browser's next frame is: Avalonia draws a frame asked for outside one at once, where the timer's
    // next would come a frame later.
    [AvaloniaTheory]
    [MemberData(nameof(Sequences))]
    public void It_moves_frame_by_frame_as_Base_Webs(int index)
    {
        var s = Data.Motion.Sequences[index];
        Assert.Equal(16, Data.Motion.FrameMs);
        // A change before the first frame is made on mount, before any frame (the animated scenario's first tick): from a
        // progress drawn of 0, as mounting at it is.
        var progress = s.Changes.Where(c => c.Before == 1).Select(c => c.Props.Progress).LastOrDefault() ?? s.Start.Progress;
        Assert.DoesNotContain(s.Changes, c => c.Before == 1 && c.Props.Animate is not null);
        var bar = new ProgressBarRounded { Progress = progress, Animate = s.Start.Animate };
        using var scene = new Scene(bar);
        Assert.Equal(s.Mounted, s.Drawn[0]);
        Assert.Equal(s.Drawn[0], bar.PathProgress, 1e-9);
        for (var k = 2; k <= s.Frames; k++)
        {
            var due = s.Changes.Where(c => c.Before == k).ToList();
            if (due.Count == 0) scene.Advance(16);
            else
            {
                scene.Advance(15);
                foreach (var c in due)
                {
                    if (c.Props.Progress is { } p) bar.Progress = p;
                    if (c.Props.Animate is { } a) bar.Animate = a;
                }

                scene.Advance(1);
            }

            Assert.True(Math.Abs(s.Drawn[k - 1] - bar.PathProgress) < 1e-9, $"Frame {k}: Base Web's draws {s.Drawn[k - 1]}, the bar {bar.PathProgress}.");
            var fg = (ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackForegroundPart)!;
            Assert.Equal(bar.PathLength * (1 - bar.PathProgress), fg.StrokeDashOffset, 9);
        }

        // Nothing moves once Base Web's last frame is drawn.
        var last = bar.PathProgress;
        scene.Advance(200);
        Assert.Equal(last, bar.PathProgress);
    }

    // Base Web's state starts again when it is mounted again: a bar shown again animates from 0; one not shown draws
    // nothing as its progress changes, and asks for no frame.
    [AvaloniaFact]
    public void Shown_again_it_moves_from_nothing_again()
    {
        var bar = new ProgressBarRounded { Progress = 0.5 };
        var host = new Border { Child = bar };
        using var scene = new Scene(host);
        for (var i = 0; i < 40; i++) scene.Advance(16);
        var done = Data.Motion.Sequences.Single(x => x.Name == "mount at 0.5").Drawn[^1];
        Assert.Equal(done, bar.PathProgress, 9);

        host.Child = null;
        scene.Pump();
        bar.Progress = 0.9;
        scene.Advance(100);
        Assert.Equal(done, bar.PathProgress, 9);

        host.Child = bar;
        scene.Pump();
        Assert.Equal(0, bar.PathProgress);
        scene.Advance(16);
        Assert.True(bar.PathProgress > 0);
    }

    // Base Web's overrides scenario: the root and the svg at 433.33 × 200, the tracks pink and red, the text red at 48 px.
    // The svg keeps its viewBox, scaled into its box as SVG scales it: by the smaller ratio, centred.
    [AvaloniaFact]
    public void Base_Webs_overrides_scenario()
    {
        var o = Data.Overrides;
        ControlTheme Theme(Type type, params (AvaloniaProperty Property, object Value)[] setters)
        {
            var theme = new ControlTheme(type);
            foreach (var (property, value) in setters) theme.Setters.Add(new Setter(property, value));
            return theme;
        }

        IBrush Brush(string colour) => new ImmutableSolidColorBrush(Parse(colour));
        var bar = new ProgressBarRounded
        {
            Progress = o.Progress,
            Animate = false,
            Overrides =
            [
                new Override { Part = ProgressBarRounded.RootPart, Style = Theme(typeof(Panel), (Layoutable.WidthProperty, o.Root.Width), (Layoutable.HeightProperty, o.Root.Height)) },
                new Override { Part = ProgressBarRounded.SvgPart, Style = Theme(typeof(ProgressBarRoundedSvg), (Layoutable.WidthProperty, o.Svg.Width), (Layoutable.HeightProperty, o.Svg.Height)) },
                new Override { Part = ProgressBarRounded.TrackBackgroundPart, Style = Theme(typeof(ProgressBarRoundedTrack), (ProgressBarRoundedTrack.StrokeProperty, Brush(o.TrackBackground))) },
                new Override { Part = ProgressBarRounded.TrackForegroundPart, Style = Theme(typeof(ProgressBarRoundedTrack), (ProgressBarRoundedTrack.StrokeProperty, Brush(o.TrackForeground))) },
                new Override { Part = ProgressBarRounded.TextPart, Style = Theme(typeof(TextBlock), (TextBlock.ForegroundProperty, Brush(o.TextColour)), (TextBlock.FontSizeProperty, o.TextFontSize)) },
            ],
        };
        using var scene = new Scene(bar, width: 500);
        var root = (Panel)bar.Part(ProgressBarRounded.RootPart)!;
        var svg = (ProgressBarRoundedSvg)bar.Part(ProgressBarRounded.SvgPart)!;
        // 433.33 is laid out to a whole pixel (Avalonia's layout rounding), where a browser keeps the fraction.
        Assert.Equal(o.Root.Width, root.Bounds.Width, 1.0);
        Assert.Equal(o.Root.Height, root.Bounds.Height);
        Assert.Equal(o.Svg.Width, svg.Bounds.Width, 1.0);
        Assert.Equal(o.Svg.Height, svg.Bounds.Height);
        Assert.Equal(new Rect(o.ViewBox[0], o.ViewBox[1], o.ViewBox[2], o.ViewBox[3]), svg.ViewBox);
        var scale = Math.Min(o.Svg.Width / o.ViewBox[2], o.Svg.Height / o.ViewBox[3]);
        var m = svg.ViewBoxTransform(svg.Bounds.Size);
        Assert.Equal(scale, m.M11, 0.001);
        Assert.Equal(scale, m.M22, 0.001);
        Assert.Equal((o.Svg.Width - o.ViewBox[2] * scale) / 2, m.M31, 0.5);
        Assert.Equal((o.Svg.Height - o.ViewBox[3] * scale) / 2, m.M32, 0.5);

        var text = (TextBlock)bar.Part(ProgressBarRounded.TextPart)!;
        Assert.Equal(o.Text, text.Text);
        Assert.Equal(o.TextFontSize, text.FontSize);
        Assert.Equal(o.TextColour, RadioColourTests.Colour(text.Foreground));
        var at = text.TranslatePoint(default, root)!.Value;
        Assert.Equal((o.Root.Width - text.Bounds.Width) / 2, at.X, 0.5);

        // Drawn: the track pink, half the path red (the foreground over its first half), scaled with the drawing.
        var frame = scene.Capture();
        var path = Data.Paths.Paths.Single(p => p.Size == "medium");
        Point Pixel(int i) => svg.TranslatePoint(m.Transform(new Point(path.Points[i][0], path.Points[i][1])), scene.Window)!.Value;
        var red = Pixel(10);
        var pink = Pixel(30);
        Assert.Equal(Parse(o.TrackForeground), Frames.PixelAt(frame, (int)red.X, (int)red.Y));
        Assert.Equal(Parse(o.TrackBackground), Frames.PixelAt(frame, (int)pink.X, (int)pink.Y));
        // The stroke scales: 4 in the viewBox, so a point the stroke's width times the scale less one away from the
        // path, straight down from its top edge, is still drawn.
        var edge = Pixel(4);
        Assert.Equal(Parse(o.TrackForeground), Frames.PixelAt(frame, (int)edge.X, (int)(edge.Y + 2 * scale - 1)));
    }

    // The dash is Base Web's inline style, which no override's style outranks.
    [AvaloniaFact]
    public void An_override_doesnt_reach_the_dash()
    {
        var theme = new ControlTheme(typeof(ProgressBarRoundedTrack));
        theme.Setters.Add(new Setter(ProgressBarRoundedTrack.StrokeDashArrayProperty, 5.0));
        theme.Setters.Add(new Setter(ProgressBarRoundedTrack.StrokeDashOffsetProperty, 1.0));
        var bar = new ProgressBarRounded { Progress = 0.5, Animate = false, Overrides = [new Override { Part = ProgressBarRounded.TrackForegroundPart, Style = theme }] };
        using var scene = new Scene(bar);
        var fg = (ProgressBarRoundedTrack)bar.Part(ProgressBarRounded.TrackForegroundPart)!;
        Assert.Equal(bar.PathLength, fg.StrokeDashArray);
        Assert.Equal(bar.PathLength * 0.5, fg.StrokeDashOffset);
    }

    [AvaloniaTheory]
    [InlineData(ProgressBarRounded.RootPart, typeof(Panel))]
    [InlineData(ProgressBarRounded.SvgPart, typeof(ProgressBarRoundedSvg))]
    [InlineData(ProgressBarRounded.TrackBackgroundPart, typeof(ProgressBarRoundedTrack))]
    [InlineData(ProgressBarRounded.TrackForegroundPart, typeof(ProgressBarRoundedTrack))]
    [InlineData(ProgressBarRounded.TextPart, typeof(TextBlock))]
    public void Every_part_takes_an_override_and_the_bars_state(string part, Type type)
    {
        var style = new ControlTheme(type);
        style.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        var bar = new ProgressBarRounded { Size = ProgressBarSize.Small, Overrides = [new Override { Part = part, Style = style }] };
        using var scene = new Scene(bar);
        var element = (Visual)bar.Part(part)!;
        // The Text part a text block that centres its line (#259): an app's theme of TextBlock reaches it.
        Assert.IsAssignableFrom(type, element);
        Assert.Equal(0.5, element.Opacity);
        // The rest of Base Web's style is still there: the small size's.
        if (element is ProgressBarRoundedTrack track) Assert.Equal(Data.Layout.First(l => l.Size == "small").StrokeWidth.Background, track.StrokeThickness);

        // Base Web's $ props on every part: the size and inline.
        Assert.Contains(":size-small", element.Classes);
        Assert.DoesNotContain(":size-medium", element.Classes);
        Assert.DoesNotContain(":inline", element.Classes);
        bar.Size = ProgressBarSize.Large;
        bar.Inline = true;
        Assert.Contains(":size-large", element.Classes);
        Assert.DoesNotContain(":size-small", element.Classes);
        Assert.Contains(":inline", element.Classes);
        Assert.Contains(":inline", bar.Classes);

        bar.Overrides = null;
        scene.Pump();
        Assert.Equal(1, element.Opacity);
    }

    // Base Web's defaults, progressbar-rounded.js's destructured props: `progress = 0`, `size = SIZE.medium`,
    // `animate = true`, `inline = false`.
    [AvaloniaFact]
    public void Its_defaults_are_Base_Webs()
    {
        var bar = new ProgressBarRounded();
        Assert.Equal((0d, ProgressBarSize.Medium, true, false), (bar.Progress, bar.Size, bar.Animate, bar.Inline));
        using var scene = new Scene(bar);
        Assert.Equal(Data.Values.Single(v => v.Progress == 0).Text, ((TextBlock)bar.Part(ProgressBarRounded.TextPart)!).Text);
        Assert.Equal(new Size(Data.Layout.First(l => l.Size == "medium").Root.Width, Data.Layout.First(l => l.Size == "medium").Root.Height), bar.Bounds.Size);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Gallery(string theme)
    {
        var folder = Environment.GetEnvironmentVariable(ButtonFrames.Variable);
        if (string.IsNullOrEmpty(folder)) return;
        var dark = theme == "Dark";
        var column = new StackPanel { Spacing = 16, Margin = new Thickness(16) };
        foreach (var size in new[] { ProgressBarSize.Small, ProgressBarSize.Medium, ProgressBarSize.Large })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 };
            foreach (var p in new[] { 0, 0.25, 0.5, 0.75, 1 }) row.Children.Add(new ProgressBarRounded { Size = size, Progress = p, Animate = false });
            column.Children.Add(row);
        }

        using var scene = new Scene(column, dark ? ThemeVariant.Dark : ThemeVariant.Light, width: 560, height: 220);
        scene.Window.Background = dark ? Brushes.Black : Brushes.White;
        scene.Window.SetRenderScaling(2);
        var frame = scene.Capture();
        Directory.CreateDirectory(folder);
        frame.Save(Path.Combine(folder, $"progress-bar-rounded-gallery-{theme.ToLowerInvariant()}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
