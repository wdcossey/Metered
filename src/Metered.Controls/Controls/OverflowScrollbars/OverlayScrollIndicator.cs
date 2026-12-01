using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Metered.Controls;

/// <summary>
/// The thumb of a phone's overlay scroll bar (<see cref="OverflowScrollbars.WhenScrolling"/>), as Chromium draws a page's
/// on Android: the template of the <see cref="ScrollBar"/> it is in, which it reads for its place, drawn at the bar's far
/// edge (the right of a vertical bar, the foot of a horizontal one) in <see cref="Fill"/>, never hit. Hidden until the
/// content first scrolls; each change of the bar's <see cref="RangeBase.Value"/> (a scroll) shows it at once, and
/// <see cref="FadeDelay"/> after the last it fades out over <see cref="FadeDuration"/>, linearly.
/// </summary>
/// <remarks>
/// The values are Chromium 141's (docs/controls/OverflowScrollbars):
/// <list type="bullet">
/// <item><see cref="ThicknessDip"/>, no margin, and the colour (the token <c>overflowScrollbars.overlayThumb</c>):
/// <c>WebThemeEngineHelper::AndroidScrollbarStyle</c> (third_party/blink/renderer/platform/theme/web_theme_engine_helper.cc).
/// The thickness in device pixels is that times the scale, cut to a whole pixel, as
/// <c>ScrollbarThemeOverlay::ThumbThickness</c> (third_party/blink/renderer/core/scroll/scrollbar_theme_overlay.cc).</item>
/// <item>The delay and the fade: <c>InitializeScrollbarFadeAndDelay</c> (third_party/blink/renderer/platform/widget/compositing/layer_tree_settings.cc),
/// run by cc/input/scrollbar_animation_controller.cc (<c>DidScrollUpdate</c> shows it, <c>RunAnimationFrame</c> fades it
/// from the first frame on); hidden at first, as <c>SolidColorScrollbarLayer</c> starts at opacity 0
/// (cc/layers/solid_color_scrollbar_layer.cc); nothing drawn on an axis that can't scroll (<c>CanScrollOrientation</c>).</item>
/// <item>The thumb's length and place: <c>SolidColorScrollbarLayerImpl::ThumbLength</c> and
/// <c>ScrollbarLayerImplBase::ComputeThumbQuadRectWithThumbThicknessScale</c> (cc/layers/), in device pixels; the track
/// short of the other bar's thickness where the box scrolls both ways, as Blink lays its bars out.</item>
/// </list>
/// </remarks>
public class OverlayScrollIndicator : Control
{
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<OverlayScrollIndicator, IBrush?>(nameof(Fill));

    /// <summary>Chromium's Android bar's thickness, in device-independent pixels.</summary>
    internal const int ThicknessDip = 4;

    /// <summary>From a scroll's last change to the start of the fade.</summary>
    internal static readonly TimeSpan FadeDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>The fade, from fully shown to gone.</summary>
    internal static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(300);

    private ScrollBar? _bar;
    private ScrollViewer? _scroller;
    private TopLevel? _top;
    private IDisposable? _delay;
    private int _fade;
    private TimeSpan? _fadeStart;

    static OverlayScrollIndicator()
    {
        AffectsRender<OverlayScrollIndicator>(FillProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<OverlayScrollIndicator>(false);
        OpacityProperty.OverrideDefaultValue<OverlayScrollIndicator>(0);
    }

    /// <summary>The thumb's colour.</summary>
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>The thumb as it is drawn now, in this control's coordinates; null when there is none to draw.</summary>
    internal Rect? ThumbRect => _bar is { } bar
        ? Thumb(Bounds.Size, bar.Orientation, bar.Maximum - bar.Minimum, bar.ViewportSize, bar.Value - bar.Minimum,
            (VisualRoot as TopLevel)?.RenderScaling ?? 1, OtherAxisHasBar(bar.Orientation))
        : null;

    /// <summary>
    /// The thumb of a bar of <paramref name="box"/>'s size, Chromium's, at the box's far edge: its length the track's
    /// share that the viewport is of the extent, no less than its thickness, and its place the share of the scroll range
    /// scrolled, both cut to whole device pixels; null if the axis can't scroll.
    /// </summary>
    /// <param name="maximum">The scroll range: the extent less the viewport.</param>
    /// <param name="corner">The box scrolls the other way too: the track is short of the other bar's thickness.</param>
    internal static Rect? Thumb(Size box, Orientation orientation, double maximum, double viewport, double value, double scaling, bool corner)
    {
        if (!(maximum > 0)) return null;
        var thickness = (int)(ThicknessDip * scaling);
        var vertical = orientation == Orientation.Vertical;
        var track = Math.Round((vertical ? box.Height : box.Width) * scaling) - (corner ? thickness : 0);
        if (track <= 0 || thickness <= 0) return null;
        var length = Math.Max((int)(track * viewport / (maximum + viewport)), thickness);
        var offset = (int)(Math.Clamp(value, 0, maximum) / maximum * (track - length));
        var across = thickness / scaling;
        return vertical
            ? new Rect(box.Width - across, offset / scaling, across, length / scaling)
            : new Rect(offset / scaling, box.Height - across, length / scaling, across);
    }

    public override void Render(DrawingContext context)
    {
        if (Fill is { } fill && ThumbRect is { } thumb) context.FillRectangle(fill, thumb);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty) InvalidateVisual();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _bar = TemplatedParent as ScrollBar;
        _scroller = _bar?.TemplatedParent as ScrollViewer;
        if (_bar is not null) _bar.PropertyChanged += OnBarChanged;
        if (_scroller is not null) _scroller.PropertyChanged += OnScrollerChanged;
        _top = TopLevel.GetTopLevel(this);
        if (_top is not null) _top.ScalingChanged += OnScalingChanged;
        InvalidateVisual();
    }

    /// <summary>The thumb is whole device pixels: a new scale (another screen) cuts it again.</summary>
    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateVisual();

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_bar is not null) _bar.PropertyChanged -= OnBarChanged;
        if (_scroller is not null) _scroller.PropertyChanged -= OnScrollerChanged;
        if (_top is not null) _top.ScalingChanged -= OnScalingChanged;
        _top = null;
        _bar = null;
        _scroller = null;
        Hide();
    }

    private void OnBarChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty) Show();
        else if (e.Property == RangeBase.MaximumProperty || e.Property == RangeBase.MinimumProperty
                 || e.Property == ScrollBar.ViewportSizeProperty || e.Property == ScrollBar.OrientationProperty)
            InvalidateVisual();
    }

    private void OnScrollerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.ScrollBarMaximumProperty
            || e.Property == ScrollViewer.HorizontalScrollBarVisibilityProperty
            || e.Property == ScrollViewer.VerticalScrollBarVisibilityProperty)
            InvalidateVisual();
    }

    /// <summary>
    /// Blink's <c>HasHorizontalScrollbar</c> or <c>HasVerticalScrollbar</c> for the other axis: always for
    /// <c>Visible</c> (<c>overflow: scroll</c>), while it overflows for <c>Auto</c>, never for one hidden or disabled.
    /// </summary>
    private bool OtherAxisHasBar(Orientation orientation)
    {
        if (_scroller is not { } scroller) return false;
        var horizontal = orientation == Orientation.Vertical;
        var visibility = horizontal ? scroller.HorizontalScrollBarVisibility : scroller.VerticalScrollBarVisibility;
        var maximum = horizontal ? scroller.ScrollBarMaximum.X : scroller.ScrollBarMaximum.Y;
        return visibility == ScrollBarVisibility.Visible || (visibility == ScrollBarVisibility.Auto && maximum > 0);
    }

    /// <summary>A scroll: shown at once, and faded after <see cref="FadeDelay"/> unless it scrolls again.</summary>
    private void Show()
    {
        _fade++;
        _fadeStart = null;
        SetCurrentValue(OpacityProperty, 1d);
        InvalidateVisual();
        _delay?.Dispose();
        _delay = DispatcherTimer.RunOnce(StartFade, FadeDelay, DispatcherPriority.Normal);
    }

    private void Hide()
    {
        _fade++;
        _delay?.Dispose();
        _delay = null;
        SetCurrentValue(OpacityProperty, 0d);
    }

    private void StartFade()
    {
        _delay = null;
        var fade = ++_fade;
        _fadeStart = null;
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(time => Frame(fade, time));
    }

    /// <summary>A frame of the fade: <c>RunAnimationFrame</c>'s opacity, from the fade's first frame's time.</summary>
    private void Frame(int fade, TimeSpan time)
    {
        if (fade != _fade) return;
        _fadeStart ??= time;
        var progress = Math.Clamp((time - _fadeStart.Value) / FadeDuration, 0, 1);
        SetCurrentValue(OpacityProperty, Math.Min(1 - progress, Opacity));
        if (progress < 1) TopLevel.GetTopLevel(this)?.RequestAnimationFrame(next => Frame(fade, next));
    }
}
