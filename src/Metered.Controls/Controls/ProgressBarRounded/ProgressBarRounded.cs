using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>ProgressBarRounded</c> (baseui 18.2.0, <c>progress-bar/progressbar-rounded.js</c>): a rounded
/// rectangle stroked round its edge as far as the progress goes, the percentage inside, with Base Web's props, its five
/// named parts and its overrides.
/// </summary>
/// <remarks>
/// <para>Base Web's <c>progress</c> is <see cref="Progress"/>, a number from 0 to 1 that, as Base Web's, nothing clamps:
/// the text says <c>Math.min(progress * 100, 100)</c> rounded, so −0.1 is "-10%", and the drawing takes what Base Web's
/// takes (below).</para>
/// <para>The template has <c>Root</c>, <c>Svg</c>, <c>TrackBackground</c>, <c>TrackForeground</c> and <c>Text</c>. The
/// state pseudoclasses, set on the bar and on each part, are Base Web's <c>$</c> props: <c>:size-small</c>,
/// <c>:size-medium</c>, <c>:size-large</c>, and <c>:inline</c>.</para>
/// <para>The drawing is Base Web's: the foreground's <c>stroke-dasharray</c> is the path's length and its
/// <c>stroke-dashoffset</c> that length times one less the progress drawn, set on the element where no theme or override
/// reaches, as Base Web's inline style. The progress drawn follows <see cref="Progress"/> as Base Web's effect moves it
/// (<see cref="StartAnimation"/>): from the progress drawn to the new one in a straight line over
/// <c>max(1000 × Δ, 250)</c> ms, a frame at a time (<see cref="TopLevel.RequestAnimationFrame"/>, the browser's
/// <c>requestAnimationFrame</c>), clamped to 0 to 1; when the bar is loaded, from 0, as Base Web's from its first state;
/// without <see cref="Animate"/>, at once and unclamped. The path's length is read again whenever the path changes,
/// where Base Web reads it once, on mount (a known difference).</para>
/// </remarks>
[TemplatePart(RootPart, typeof(StyledElement))]
[TemplatePart(SvgPart, typeof(ProgressBarRoundedSvg))]
[TemplatePart(TrackBackgroundPart, typeof(ProgressBarRoundedTrack))]
[TemplatePart(TrackForegroundPart, typeof(ProgressBarRoundedTrack))]
[TemplatePart(TextPart, typeof(TextBlock))]
[PseudoClasses(":size-small", ":size-medium", ":size-large", ":inline")]
public class ProgressBarRounded : TemplatedControl
{
    public const string RootPart = "Root";
    public const string SvgPart = "Svg";
    public const string TrackBackgroundPart = "TrackBackground";
    public const string TrackForegroundPart = "TrackForeground";
    public const string TextPart = "Text";

    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<ProgressBarRounded, double>(nameof(Progress));

    public static readonly StyledProperty<ProgressBarSize> SizeProperty =
        AvaloniaProperty.Register<ProgressBarRounded, ProgressBarSize>(nameof(Size), ProgressBarSize.Medium);

    public static readonly StyledProperty<bool> AnimateProperty =
        AvaloniaProperty.Register<ProgressBarRounded, bool>(nameof(Animate), true);

    public static readonly StyledProperty<bool> InlineProperty =
        AvaloniaProperty.Register<ProgressBarRounded, bool>(nameof(Inline));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<ProgressBarRounded, OverrideCollection?>(nameof(Overrides));

    private readonly Parts _parts;

    /// <summary>The foreground whose path's length is followed.</summary>
    private ProgressBarRoundedTrack? _foreground;

    /// <summary>Base Web's <c>pathProgress</c>, the progress drawn.</summary>
    private double _pathProgress;

    /// <summary>The foreground path's length (Base Web's <c>pathLength</c>).</summary>
    private double _pathLength;

    /// <summary>The animation running: its frames stop once another starts (Base Web's <c>cancelAnimationFrame</c>).</summary>
    private int _animation;

    public ProgressBarRounded()
    {
        _parts = new Parts(this, "ProgressBarRounded", [RootPart, SvgPart, TrackBackgroundPart, TrackForegroundPart, TextPart]);
        UpdateSize();
        SetState(":inline", Inline);
    }

    /// <summary>Base Web's <c>progress</c>: a number from 0 to 1, 0.75 for three quarters. 0 by default; not clamped.</summary>
    public double Progress { get => GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    /// <summary>Base Web's <c>size</c>: the box, the stroke and the text's type. Medium by default.</summary>
    public ProgressBarSize Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>
    /// Base Web's <c>animate</c>: a change of <see cref="Progress"/> is drawn moving to it. True by default. As Base
    /// Web's, read when the progress changes: turning it off stops nothing already moving.
    /// </summary>
    public bool Animate { get => GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    /// <summary>
    /// Base Web's <c>inline</c>: <c>display: inline-flex</c> where it is otherwise <c>flex</c>. Avalonia has no inline
    /// formatting context, so it changes no layout: it sets <c>:inline</c>, which a theme or an override may read.
    /// </summary>
    public bool Inline { get => GetValue(InlineProperty); set => SetValue(InlineProperty, value); }

    /// <summary>Base Web's <c>overrides</c>, by part: <c>Root</c>, <c>Svg</c>, <c>TrackBackground</c>, <c>TrackForeground</c>, <c>Text</c>.</summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>The progress drawn (Base Web's <c>pathProgress</c>), for tests and tools.</summary>
    internal double PathProgress => _pathProgress;

    /// <summary>The foreground path's length (Base Web's <c>pathLength</c>), for tests and tools.</summary>
    internal double PathLength => _pathLength;

    /// <summary>The percentage Base Web shows: <c>`${roundTo(Math.min(progress * 100, 100))}%`</c>.</summary>
    internal string Percentage => ProgressPercentage(Progress);

    /// <summary>The name Base Web gives assistive technology when the app gives none: <c>`${progressPercentage} complete`</c>.</summary>
    internal string DefaultAccessibleName => Percentage + " complete";

    /// <summary>A part of the current template by its Base Web name, for tests and tools.</summary>
    internal StyledElement? Part(string name) => _parts[name];

    /// <summary>Base Web's percentage for a progress: <c>`${roundTo(Math.min(progress * 100, 100))}%`</c>.</summary>
    internal static string ProgressPercentage(double progress) => ProgressBar.Js(RoundTo(Math.Min(progress * 100, 100))) + "%";

    /// <summary>
    /// progressbar-rounded.js's <c>roundTo(n)</c>, to no digits: <c>parseFloat((n).toFixed(11))</c>, then JavaScript's
    /// Math.round (a half towards +∞), then <c>+test.toFixed(0)</c>, which makes −0 a 0. <c>toFixed</c> writes a number of
    /// 10²¹ or more as <c>String(n)</c>, which is the number again; .NET's "F11" is correctly rounded as <c>toFixed</c> is,
    /// and the two differ only on an exact tie at the eleventh digit, which no tie of the rounding to an integer can be.
    /// </summary>
    internal static double RoundTo(double n)
    {
        // Math.min(NaN, 100) is NaN, and so on through; JavaScript's Math.min reads −0 as less than 0, which rounds the same.
        if (double.IsNaN(n)) return n;
        if (Math.Abs(n) < 1e21) n = double.Parse(n.ToString("F11", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        var test = ProgressBar.JsRound(n);
        return test == 0 ? 0 : test;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ProgressBarRoundedAutomationPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_foreground is not null) _foreground.PropertyChanged -= OnForegroundPropertyChanged;
        _parts.Attach(e.NameScope);
        _foreground = _parts[TrackForegroundPart] as ProgressBarRoundedTrack;
        if (_foreground is not null) _foreground.PropertyChanged += OnForegroundPropertyChanged;
        UpdatePathLength();
        UpdateText();
    }

    /// <summary>
    /// Base Web's mount: its state starts at a progress drawn of 0, and its effect runs: an animation from 0 to the
    /// progress, or without <see cref="Animate"/> the progress at once.
    /// </summary>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _animation++;
        SetPathProgress(0);
        StartAnimation();
    }

    /// <summary>Unmounted: no frame of an animation runs on.</summary>
    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        _animation++;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == ProgressProperty)
        {
            UpdateText();
            // Base Web's effect runs on a change of progress alone, and only while mounted.
            if (IsLoaded) StartAnimation();
        }
        else if (p == SizeProperty) UpdateSize();
        else if (p == InlineProperty) SetState(":inline", Inline);
        else if (p == OverridesProperty) _parts.SetOverrides(Overrides);
    }

    /// <summary>
    /// Base Web's effect on <c>[progress]</c>, ported: without <c>animate</c>, the progress drawn is the progress, and
    /// nothing is cancelled. Otherwise any animation is cancelled and another runs from the progress drawn to the new one
    /// over <c>max(1000 × (progress − pathProgress), 250)</c> ms: <c>loop()</c> called at once with a time of 0, then on
    /// each frame with the frame's time; its start the first nonzero time it sees (JavaScript's
    /// <c>if (!animationTimeStarted)</c>), so the first frame draws where it started; each frame draws
    /// <c>min((progress − from) × elapsed / duration + from, 1)</c>, at least 0, and asks for another while the time
    /// elapsed is no more than the duration, so the last frame drawn is the first past it, a little past the progress.
    /// </summary>
    private void StartAnimation()
    {
        var progress = Progress;
        if (!Animate)
        {
            SetPathProgress(progress);
            return;
        }

        var run = ++_animation;
        var from = _pathProgress;
        var duration = JsMax(1000 * (progress - from), 250);
        var started = 0d;

        void Loop(double now)
        {
            if (run != _animation) return;
            if (started == 0) started = now;
            var elapsed = now - started;
            var current = JsMin((progress - from) * (elapsed / duration) + from, 1);
            current = JsMax(current, 0);
            SetPathProgress(current);
            if (elapsed <= duration) TopLevel.GetTopLevel(this)?.RequestAnimationFrame(time => Loop(time.TotalMilliseconds));
        }

        Loop(0);
    }

    /// <summary>JavaScript's Math.max of two: NaN if either is.</summary>
    private static double JsMax(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : Math.Max(a, b);

    /// <summary>JavaScript's Math.min of two: NaN if either is.</summary>
    private static double JsMin(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : Math.Min(a, b);

    private void SetPathProgress(double value)
    {
        _pathProgress = value;
        UpdateDash();
    }

    private void OnForegroundPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ProgressBarRoundedTrack.DataProperty) UpdatePathLength();
    }

    /// <summary>The foreground path's length, as a browser's <c>getTotalLength()</c> gives it: the path Metered draws.</summary>
    private void UpdatePathLength()
    {
        _pathLength = _foreground?.Data is { } data ? ArcLength(data) : 0;
        UpdateDash();
    }

    /// <summary>How many times larger a path is measured (<see cref="ArcLength"/>).</summary>
    private const double MeasureScale = 1000;

    /// <summary>
    /// A path's length, as a browser's <c>getTotalLength()</c> gives it: its arc length. Avalonia's
    /// <see cref="Geometry.ContourLength"/> is Skia's measure at the path's own size, which follows a curve to within half
    /// a unit and so falls short (Base Web's medium path: 184.44, where Chromium's is 185.07); measured at a thousand
    /// times the size it is the arc length to within a thousandth. A transform of the path's own is kept: the length is
    /// the drawn path's.
    /// </summary>
    internal static double ArcLength(Geometry data)
    {
        var scaled = data.Clone();
        var own = data.Transform?.Value ?? Matrix.Identity;
        scaled.Transform = new MatrixTransform(own * Matrix.CreateScale(MeasureScale, MeasureScale));
        return scaled.ContourLength / MeasureScale;
    }

    /// <summary>Base Web's inline style: <c>strokeDasharray: pathLength</c>, <c>strokeDashoffset: pathLength × (1 − pathProgress)</c>.</summary>
    private void UpdateDash()
    {
        if (_foreground is not { } foreground) return;
        foreground.SetValue(ProgressBarRoundedTrack.StrokeDashArrayProperty, _pathLength);
        foreground.SetValue(ProgressBarRoundedTrack.StrokeDashOffsetProperty, _pathLength * (1 - _pathProgress));
    }

    /// <summary>The Text part's text: Base Web's <c>children</c>, the percentage.</summary>
    private void UpdateText()
    {
        if (_parts[TextPart] is TextBlock text) text.Text = Percentage;
    }

    private void UpdateSize()
    {
        SetState(":size-small", Size == ProgressBarSize.Small);
        SetState(":size-medium", Size == ProgressBarSize.Medium);
        SetState(":size-large", Size == ProgressBarSize.Large);
    }

    private void SetState(string pseudoClass, bool on)
    {
        PseudoClasses.Set(pseudoClass, on);
        _parts.SetState(pseudoClass, on);
    }
}
