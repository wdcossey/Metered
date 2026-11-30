using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Metered.Controls;

/// <summary>
/// Base Web's link (baseui 18.2.0, <c>link/</c>): <c>StyledLink</c>, an <c>&lt;a&gt;</c>, as an Avalonia
/// <see cref="HyperlinkButton"/> of one part, <c>Link</c>, Base Web's styled component, with its props and overrides.
/// </summary>
/// <remarks>
/// <para>Base Web's <c>animateUnderline</c> is <see cref="AnimateUnderline"/>; <c>href</c> is
/// <see cref="HyperlinkButton.NavigateUri"/>, which a click launches; the browser's <c>:visited</c> is
/// <see cref="HyperlinkButton.IsVisited"/>, set once a launch succeeds, or by the app; <c>onClick</c> is <c>Click</c>
/// and <c>Command</c>; <c>children</c> is <c>Content</c>.</para>
/// <para>The state pseudoclasses, set on the link and on its part, are Base Web's <c>$</c> props,
/// <c>:animate-underline</c> (<c>$isAnimateUnderline</c>) and <c>:focus-visible</c> (<c>$isFocusVisible</c>: focused by
/// the keyboard, until the focus leaves), and CSS's: <c>:hover</c> (a mouse over it), <c>:active</c> (the primary
/// button, a finger or a pen down on it, until it lifts), and on the part <c>:focus</c> and <c>:visited</c>, which
/// Avalonia sets on the link itself. <c>:loaded</c> is set once it is loaded, so the animated link's transition doesn't
/// run on its first paint, as CSS's doesn't.</para>
/// <para>An <c>&lt;a&gt;</c>'s keys: Enter clicks it, Space doesn't (it is left to the page). A finger or a pen that
/// moves past the platform's tap size before it lifts doesn't click it, as a browser gives no click for a drag.</para>
/// </remarks>
[TemplatePart(LinkPart, typeof(StyledElement))]
[PseudoClasses(":loaded", ":hover", ":active", ":focus-visible", ":animate-underline")]
public class Link : HyperlinkButton
{
    public const string LinkPart = "Link";

    public static readonly StyledProperty<bool> AnimateUnderlineProperty =
        AvaloniaProperty.Register<Link, bool>(nameof(AnimateUnderline));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<Link, OverrideCollection?>(nameof(Overrides));

    private readonly Parts _parts;
    private bool _hover;
    private readonly HashSet<int> _pressing = [];
    private readonly Dictionary<int, Point> _pressedAt = [];

    public Link()
    {
        _parts = new Parts(this, "Link", [LinkPart]);
        SetState(":animate-underline", AnimateUnderline);
    }

    /// <summary>
    /// Base Web's <c>animateUnderline</c>: no underline, but a line at its foot that the hover colour sweeps across on
    /// hover, and the colour's change and the sweep's over half a second.
    /// </summary>
    public bool AnimateUnderline { get => GetValue(AnimateUnderlineProperty); set => SetValue(AnimateUnderlineProperty, value); }

    /// <summary>
    /// The part's overrides: Base Web's link is one styled component, restyled with <c>withStyle</c> or <c>$style</c>;
    /// here by part, <c>Link</c>.
    /// </summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>A part of the current template by its Base Web name, for tests and tools.</summary>
    internal StyledElement? Part(string name) => _parts[name];

    protected override Type StyleKeyOverride => typeof(Link);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _parts.Attach(e.NameScope);
        _parts.SetState(":focus", IsFocused);
        _parts.SetState(":visited", IsVisited);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        SetState(":loaded", true);
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        SetState(":loaded", false);
        // Out of the tree it takes no pointer to see it leave or lift: shown again, it starts at rest.
        EndPointers();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == AnimateUnderlineProperty) SetState(":animate-underline", AnimateUnderline);
        else if (p == IsVisitedProperty) _parts.SetState(":visited", IsVisited);
        else if (p == OverridesProperty) _parts.SetOverrides(Overrides);
        // A disabled control takes no pointer to see it leave or lift.
        else if (p == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled) EndPointers();
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        // CSS's :focus is the link's own: a control inside it that takes the focus leaves it unfocused.
        if (e.Source != this) return;
        _parts.SetState(":focus", true);
        // StyledLink's LinkFocus: isFocusVisible(event) on focus, the keyboard's.
        SetState(":focus-visible", e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (e.Source != this) return;
        _parts.SetState(":focus", false);
        SetState(":focus-visible", false);
    }

    /// <summary>An <c>&lt;a&gt;</c> takes Enter (Avalonia's button clicks on it), not Space, which goes on to the page.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Space) return;
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Space) return;
        base.OnKeyUp(e);
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        Track(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Track(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (e.Pointer.Type == PointerType.Mouse) SetHover(false);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        // Where each finger or pen came down: its own tap is measured from there.
        if (e.Pointer.Type is PointerType.Touch or PointerType.Pen) _pressedAt[e.Pointer.Id] = e.GetPosition(null);
        // CSS's :active: the primary button, or a finger or a pen in contact (Avalonia's left button for both).
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && _pressing.Add(e.Pointer.Id)) SetActive();
        base.OnPointerPressed(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_pressedAt.Remove(e.Pointer.Id, out var at))
        {
            var tap = Application.Current?.PlatformSettings?.GetTapSize(e.Pointer.Type) ?? new Size(10, 10);
            var moved = e.GetPosition(null) - at;
            // A drag, not a tap: let the press go, so the link doesn't click.
            if (Math.Abs(moved.X) > tap.Width / 2 || Math.Abs(moved.Y) > tap.Height / 2) e.Pointer.Capture(null);
        }

        // Its press ends as the pointer lets go of it: OnPointerCaptureLost.
        base.OnPointerReleased(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        // The pointer let go of it as it lifted, or a scroller took the press: no tap, and no longer :active unless
        // another finger is still on it.
        _pressedAt.Remove(e.Pointer.Id);
        if (_pressing.Remove(e.Pointer.Id)) SetActive();
        base.OnPointerCaptureLost(e);
    }

    /// <summary>Base Web's <c>&lt;a href&gt;</c>, a link to UI Automation, named by its text.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new LinkAutomationPeer(this);

    /// <summary>
    /// CSS's <c>:hover</c>: a mouse over it, over one of its fragments (a browser's inline box takes the pointer only
    /// there). One that pressed it and moved off isn't over it, though it holds the press.
    /// </summary>
    private void Track(PointerEventArgs e)
    {
        // A finger or a pen never hovers here, and leaves the mouse's hover as it is.
        if (e.Pointer.Type != PointerType.Mouse) return;
        SetHover(IsEffectivelyEnabled && (_parts[LinkPart] is LinkPresenter part
            ? part.IsOver(e.GetPosition(part))
            : new Rect(Bounds.Size).Contains(e.GetPosition(this))));
    }

    /// <summary>Every pointer's state ends: it was disabled or left the tree, and sees no pointer leave or lift.</summary>
    private void EndPointers()
    {
        SetHover(false);
        _pressing.Clear();
        _pressedAt.Clear();
        SetActive();
    }

    private void SetHover(bool on)
    {
        if (_hover == on) return;
        _hover = on;
        SetState(":hover", on);
    }

    /// <summary>CSS's <c>:active</c> while any pointer holds a press on it.</summary>
    private void SetActive() => SetState(":active", _pressing.Count > 0);

    private void SetState(string pseudoClass, bool on)
    {
        PseudoClasses.Set(pseudoClass, on);
        _parts.SetState(pseudoClass, on);
    }
}

/// <summary>
/// A link to UI Automation: a hyperlink (an <c>&lt;a href&gt;</c>'s role), invoked by its click, named by an app's
/// own name, else its text (a string's, or a text block's).
/// </summary>
public class LinkAutomationPeer(Link owner) : ButtonAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Hyperlink;

    protected override string? GetNameCore() =>
        AutomationProperties.GetName(Owner) is { Length: > 0 } name ? name
        : ((Link)Owner).Content switch
        {
            string text => text,
            TextBlock { Text: { } text } => text,
            _ => base.GetNameCore(),
        };
}
