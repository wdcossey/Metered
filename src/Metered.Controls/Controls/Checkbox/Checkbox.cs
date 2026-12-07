using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaCheckBox = Avalonia.Controls.CheckBox;

namespace Metered.Controls;

/// <summary>
/// Base Web's checkbox-v2 <c>LABEL_PLACEMENT</c>: where the label sits beside the mark. checkbox-v2 has right and
/// left only: its <c>constants.js</c> deprecates top and bottom.
/// </summary>
public enum CheckboxLabelPlacement
{
    /// <summary>Base Web's default.</summary>
    Right,

    Left,
}

/// <summary>
/// Base Web's checkbox-v2 <c>Checkbox</c> (baseui 18.2.0, <c>checkbox-v2/checkbox.js</c>): an Avalonia
/// <see cref="AvaloniaCheckBox"/> with Base Web's props, its named parts and its overrides.
/// </summary>
/// <remarks>
/// <para>Base Web's <c>checked</c> is <c>IsChecked</c>; <c>disabled</c> is <c>IsEnabled</c>; <c>children</c> is
/// <c>Content</c>, the label; <c>onChange</c> is <c>IsCheckedChanged</c> (and <c>Click</c>, <c>Command</c>). A click
/// or Space toggles <c>IsChecked</c>, as on Base Web's native input, and Enter toggles it when it is let go
/// (checkbox.js's <c>onKeyUp</c>). <see cref="IsIndeterminate"/> is Base Web's <c>isIndeterminate</c>, left as the app
/// set it by a click (Base Web's own stateful checkbox leaves it too); Avalonia's <c>IsChecked = null</c> is drawn
/// indeterminate as well.</para>
/// <para>The state pseudoclasses, set on the checkbox and on each part, are Base Web's <c>$</c> props:
/// <c>:checked</c>, <c>:is-indeterminate</c>, <c>:error</c>, <c>:label-placement-right</c> and <c>-left</c>,
/// <c>:is-hovered</c> (a mouse over the checkbox), <c>:is-active</c> (pressed by any pointer until it is let go or the
/// mouse leaves, or Space or Enter held), <c>:focus-visible</c> (focused by keyboard) and <c>:pointer-coarse</c>
/// (Base Web's <c>@media (pointer: coarse)</c>: a phone's touch screen). <c>:disabled</c> is Avalonia's own. The
/// <c>CheckmarkContainer</c> part alone also takes CSS's <c>:hover</c> (a mouse over it) and <c>:active</c> (the
/// primary button or a finger pressed on it), which Base Web styles on that element. <c>:loaded</c> is set once the
/// checkbox is loaded, so the mark's transition doesn't run on its first appearance, as CSS's doesn't.</para>
/// <para>Base Web's <c>Input</c> part, the hidden <c>input</c>, is the checkbox itself.</para>
/// </remarks>
[TemplatePart(RootPart, typeof(StyledElement))]
[TemplatePart(CheckmarkContainerPart, typeof(StyledElement))]
[TemplatePart(CheckmarkPart, typeof(StyledElement))]
[TemplatePart(LabelPart, typeof(StyledElement))]
[PseudoClasses(":loaded", ":is-indeterminate", ":error", ":is-hovered", ":is-active", ":focus-visible", ":pointer-coarse",
    ":label-placement-right", ":label-placement-left")]
public class Checkbox : AvaloniaCheckBox
{
    public const string RootPart = "Root";
    public const string CheckmarkContainerPart = "CheckmarkContainer";
    public const string CheckmarkPart = "Checkmark";
    public const string LabelPart = "Label";

    public static readonly StyledProperty<CheckboxLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<Checkbox, CheckboxLabelPlacement>(nameof(LabelPlacement));

    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<Checkbox, bool>(nameof(IsIndeterminate));

    public static readonly StyledProperty<bool> ErrorProperty =
        AvaloniaProperty.Register<Checkbox, bool>(nameof(Error));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<Checkbox, OverrideCollection?>(nameof(Overrides));

    private readonly Parts _parts;
    private readonly InteractionStates _states;

    public Checkbox()
    {
        _parts = new Parts(this, "Checkbox", [RootPart, CheckmarkContainerPart, CheckmarkPart, LabelPart]);
        _states = new InteractionStates(this, () => _parts[CheckmarkContainerPart], SetState, leaveEndsPress: true);
        UpdateChecked();
        UpdatePlacement();
        SetState(":error", Error);
        _states.UpdateCoarse();
    }

    /// <summary>Base Web's <c>labelPlacement</c>: right (its default) or left.</summary>
    public CheckboxLabelPlacement LabelPlacement { get => GetValue(LabelPlacementProperty); set => SetValue(LabelPlacementProperty, value); }

    /// <summary>Base Web's <c>isIndeterminate</c>: drawn half checked, whatever <c>IsChecked</c> is.</summary>
    public bool IsIndeterminate { get => GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }

    /// <summary>Base Web's <c>error</c>.</summary>
    public bool Error { get => GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }

    /// <summary>Base Web's <c>overrides</c>, by part: <c>Root</c>, <c>CheckmarkContainer</c>, <c>Checkmark</c>, <c>Label</c>.</summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>
    /// Base Web's <c>@media (pointer: coarse)</c>: true on a phone or tablet (Android, iOS), where the root gets the
    /// padding that makes a 48 px target: the platform's until set; tests set it.
    /// </summary>
    internal bool CoarsePointer
    {
        get => _states.Coarse;
        set => _states.Coarse = value;
    }

    /// <summary>A part of the current template by its Base Web name, for tests and tools.</summary>
    internal StyledElement? Part(string name) => _parts[name];

    protected override Type StyleKeyOverride => typeof(Checkbox);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _parts.Attach(e.NameScope);
        _states.TemplateApplied();
        UpdateLabel();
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
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _states.End();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == IsCheckedProperty || p == IsIndeterminateProperty) UpdateChecked();
        else if (p == ErrorProperty) SetState(":error", Error);
        else if (p == LabelPlacementProperty) UpdatePlacement();
        else if (p == ContentProperty) UpdateLabel();
        else if (p == OverridesProperty) _parts.SetOverrides(Overrides);
        // A disabled checkbox takes no pointer or key: a hover or a press it had would come back stale when it is enabled.
        else if (p == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled) _states.End();
    }

    // Base Web's onKeyDown and onKeyUp (InteractionStates): Space or Enter held is $isActive, and Enter toggles the
    // checkbox on its release, taken so a default button doesn't fire.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_states.KeyDown(e)) base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (_states.KeyUp(e, OnClick)) base.OnKeyUp(e);
    }

    // Base Web's $isHovered and $isActive, and the CheckmarkContainer's CSS :hover and :active (InteractionStates).
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _states.Entered(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _states.Moved(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _states.Exited();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _states.Pressed(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _states.CaptureLost();
    }

    // Base Web's onFocus and onBlur (InteractionStates): $isFocusVisible while focused by keyboard.
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _states.GotFocus(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _states.LostFocus(e);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new CheckboxAutomationPeer(this);

    /// <summary>A click, for the automation peer: it toggles, and raises <c>Click</c> and runs <c>Command</c>.</summary>
    internal void ClickFromAutomation() => OnClick();

    private void SetState(string pseudoClass, bool on)
    {
        PseudoClasses.Set(pseudoClass, on);
        _parts.SetState(pseudoClass, on);
    }

    private void UpdateChecked()
    {
        SetState(":checked", IsChecked == true);
        SetState(":is-indeterminate", IsIndeterminate || IsChecked is null);
    }

    private void UpdatePlacement()
    {
        SetState(":label-placement-right", LabelPlacement == CheckboxLabelPlacement.Right);
        SetState(":label-placement-left", LabelPlacement == CheckboxLabelPlacement.Left);
    }

    /// <summary>Base Web renders the label only for children that are something: not for none or an empty string.</summary>
    private void UpdateLabel()
    {
        if (_parts[LabelPart] is Visual label) label.IsVisible = Content is not (null or "");
    }
}
