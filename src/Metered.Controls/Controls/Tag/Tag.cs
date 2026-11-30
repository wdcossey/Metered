using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// Base Web's Tag (<c>tag/tag.js</c>): a compact label, closeable by default, clickable when asked, in one of the supported
/// kinds or a custom colour, by hierarchy and size.
/// </summary>
/// <remarks>
/// <para>Parts, by Base Web's names: <c>Root</c> (a <see cref="TagRoot"/>: its box, its overlay and its focus ring),
/// <c>StartEnhancerContainer</c>, <c>Text</c>, <c>Action</c> and <c>ActionIcon</c>; their themes <c>Tag.Styled{Part}</c>, the
/// tag's own <see cref="Overrides"/> merged over. States on it and every part, tag.js's sharedProps: <c>:kind-*</c>,
/// <c>:hierarchy-*</c>, <c>:size-*</c> (<c>xsmall</c>, <c>small</c>, <c>medium</c>, <c>large</c>), <c>:closeable</c>,
/// <c>:clickable</c>, <c>:no-margin</c>, <c>:has-content-max-width</c>, <c>:focus-visible</c> and Avalonia's
/// <c>:disabled</c>; and the root's own CSS <c>:hover</c> (a mouse's) and <c>:active</c> (pressed), which draw its
/// overlay.</para>
/// <para>As tag.js: while it is closeable or clickable and not disabled it is a focusable button to UI Automation, named
/// <c>Remove …</c> while closeable. A click or a tap on it raises <see cref="Click"/> while it is clickable; one on its action
/// raises <see cref="ActionClick"/>, not <see cref="Click"/>. Enter and Space on it raise <see cref="Click"/>; Backspace
/// and Delete <see cref="ActionClick"/> and <see cref="ActionKeyDown"/> while it is closeable. Disabled, it does none of
/// these.</para>
/// <para>Inside another control's code, Avalonia's own <c>Tag</c> property hides this type's name in an expression:
/// write <c>Metered.Controls.Tag.ClickEvent</c> there.</para>
/// </remarks>
[TemplatePart(RootPart, typeof(TagRoot))]
[TemplatePart(StartEnhancerContainerPart, typeof(Avalonia.Controls.Presenters.ContentPresenter))]
[TemplatePart(TextPart, typeof(Avalonia.Controls.Presenters.ContentPresenter))]
[TemplatePart(ActionPart, typeof(Control))]
[TemplatePart(ActionIconPart, typeof(InputIcon))]
[PseudoClasses(":kind-gray", ":kind-custom", ":kind-red", ":kind-orange", ":kind-yellow", ":kind-green", ":kind-blue", ":kind-purple",
    ":kind-magenta", ":kind-teal", ":kind-lime", ":hierarchy-secondary", ":hierarchy-primary", ":size-xsmall", ":size-small",
    ":size-medium", ":size-large", ":closeable", ":clickable", ":no-margin", ":has-content-max-width", ":is-hovered", ":is-active")]
public class Tag : TemplatedControl
{
    public const string RootPart = "Root";
    public const string StartEnhancerContainerPart = "StartEnhancerContainer";
    public const string TextPart = "Text";
    public const string ActionPart = "Action";
    public const string ActionIconPart = "ActionIcon";

    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Tag, object?>(nameof(Content));

    public static readonly StyledProperty<TagKind> KindProperty =
        AvaloniaProperty.Register<Tag, TagKind>(nameof(Kind), TagKind.Gray);

    public static readonly StyledProperty<TagHierarchy> HierarchyProperty =
        AvaloniaProperty.Register<Tag, TagHierarchy>(nameof(Hierarchy), TagHierarchy.Secondary);

    public static readonly StyledProperty<TagSize> SizeProperty =
        AvaloniaProperty.Register<Tag, TagSize>(nameof(Size), TagSize.Small);

    public static readonly StyledProperty<bool> CloseableProperty =
        AvaloniaProperty.Register<Tag, bool>(nameof(Closeable), true);

    public static readonly StyledProperty<bool> ClickableProperty =
        AvaloniaProperty.Register<Tag, bool>(nameof(Clickable));

    public static readonly StyledProperty<Color?> ColorProperty =
        AvaloniaProperty.Register<Tag, Color?>(nameof(Color));

    public static readonly StyledProperty<double?> ContentMaxWidthProperty =
        AvaloniaProperty.Register<Tag, double?>(nameof(ContentMaxWidth));

    public static readonly StyledProperty<bool> NoMarginProperty =
        AvaloniaProperty.Register<Tag, bool>(nameof(NoMargin));

    public static readonly StyledProperty<object?> StartEnhancerProperty =
        AvaloniaProperty.Register<Tag, object?>(nameof(StartEnhancer));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<Tag, string?>(nameof(Title));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<Tag, OverrideCollection?>(nameof(Overrides));

    public static readonly DirectProperty<Tag, double> ActionSizeProperty =
        AvaloniaProperty.RegisterDirect<Tag, double>(nameof(ActionSize), t => t.ActionSize);

    public static readonly DirectProperty<Tag, double> ActualContentMaxWidthProperty =
        AvaloniaProperty.RegisterDirect<Tag, double>(nameof(ActualContentMaxWidth), t => t.ActualContentMaxWidth);

    public static readonly DirectProperty<Tag, IBrush?> CustomForegroundProperty =
        AvaloniaProperty.RegisterDirect<Tag, IBrush?>(nameof(CustomForeground), t => t.CustomForeground);

    public static readonly DirectProperty<Tag, IBrush?> CustomBackgroundProperty =
        AvaloniaProperty.RegisterDirect<Tag, IBrush?>(nameof(CustomBackground), t => t.CustomBackground);

    public static readonly DirectProperty<Tag, IBrush?> CustomBorderBrushProperty =
        AvaloniaProperty.RegisterDirect<Tag, IBrush?>(nameof(CustomBorderBrush), t => t.CustomBorderBrush);

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<Tag, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<RoutedEventArgs> ActionClickEvent =
        RoutedEvent.Register<Tag, RoutedEventArgs>(nameof(ActionClick), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<TagActionKeyDownEventArgs> ActionKeyDownEvent =
        RoutedEvent.Register<Tag, TagActionKeyDownEventArgs>(nameof(ActionKeyDown), RoutingStrategies.Bubble);

    private static readonly string[] Kinds =
        [":kind-gray", ":kind-custom", ":kind-red", ":kind-orange", ":kind-yellow", ":kind-green", ":kind-blue", ":kind-purple", ":kind-magenta", ":kind-teal", ":kind-lime"];

    private static readonly string[] Sizes = [":size-xsmall", ":size-small", ":size-medium", ":size-large"];

    private readonly Parts _parts;
    private readonly BackplatePointer _pointer;
    private double _actionSize;
    private double _actualContentMaxWidth = double.PositiveInfinity;
    private IBrush? _customForeground;
    private IBrush? _customBackground;
    private IBrush? _customBorderBrush;
    private (IPointer Pointer, Point At, bool OnAction)? _press;
    private IDisposable? _title;

    static Tag()
    {
        // Its focus ring is Base Web's box-shadow, drawn by its root, not Avalonia's adorner.
        FocusAdornerProperty.OverrideDefaultValue<Tag>(null);
        TextElement.ForegroundProperty.Changed.AddClassHandler<Tag>((t, _) => t.UpdateCustomColours());
    }

    public Tag() : this("Tag")
    {
    }

    /// <summary>A tag whose parts' themes are another component's, <c>{component}.Styled{Part}</c> (Select's).</summary>
    protected Tag(string component)
    {
        _parts = new Parts(this, component, [RootPart, StartEnhancerContainerPart, TextPart, ActionPart, ActionIconPart]);
        _pointer = new BackplatePointer(this, () => _parts[RootPart], SetState, leaveEndsPress: false);
        UpdateAllStates();
        UpdateFocusable();
        UpdateActionSize();

        // The ramp units the custom kind reads follow a theme given or changed above the tag, and a variant switch.
        ResourcesChanged += (_, _) => UpdateCustomColours();
        ActualThemeVariantChanged += (_, _) => UpdateCustomColours();
    }

    /// <summary>Base Web's <c>children</c>: the label. Text (a string, a number) is a line cut with an ellipsis.</summary>
    [Content]
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>Base Web's <c>kind</c>: a colour by name, or <see cref="TagKind.Custom"/> for <see cref="Color"/>. Gray by default.</summary>
    public TagKind Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }

    /// <summary>Base Web's <c>hierarchy</c>. Secondary by default.</summary>
    public TagHierarchy Hierarchy { get => GetValue(HierarchyProperty); set => SetValue(HierarchyProperty, value); }

    /// <summary>Base Web's <c>size</c>. Small by default.</summary>
    public TagSize Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Base Web's <c>closeable</c>: the action (the "x") and its removal. True by default.</summary>
    public bool Closeable { get => GetValue(CloseableProperty); set => SetValue(CloseableProperty, value); }

    /// <summary>
    /// Whether the tag is clickable: Base Web's is when it is given an <c>onClick</c>, which Avalonia can't see of a routed
    /// event, so it is said here. While it is, a click, a tap, Enter or Space raise <see cref="Click"/>. False by default.
    /// </summary>
    public bool Clickable { get => GetValue(ClickableProperty); set => SetValue(ClickableProperty, value); }

    /// <summary>Base Web's <c>color</c>: the custom kind's colour, its content, fill and border tints and shades of it.</summary>
    public Color? Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    /// <summary>
    /// Base Web's <c>contentMaxWidth</c>: the text's widest, past which it is cut with an ellipsis. Unset (null), the theme's
    /// (<c>sizing.scale3200</c>); <see cref="double.PositiveInfinity"/> for none (Base Web's <c>null</c>, CSS's <c>auto</c>).
    /// </summary>
    public double? ContentMaxWidth { get => GetValue(ContentMaxWidthProperty); set => SetValue(ContentMaxWidthProperty, value); }

    /// <summary>Base Web's <c>noMargin</c>: no margin round the tag.</summary>
    public bool NoMargin { get => GetValue(NoMarginProperty); set => SetValue(NoMarginProperty, value); }

    /// <summary>Base Web's <c>startEnhancer</c>: content before the text, an icon. Size an icon by <see cref="ActionSize"/>, as tag.js does.</summary>
    public object? StartEnhancer { get => GetValue(StartEnhancerProperty); set => SetValue(StartEnhancerProperty, value); }

    /// <summary>Base Web's <c>title</c>: the text's tooltip; unset, the text's own when it is text.</summary>
    public string? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    /// <summary>Base Web's <c>overrides</c>: <c>Root</c>, <c>StartEnhancerContainer</c>, <c>Text</c>, <c>Action</c>, <c>ActionIcon</c>.</summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>tag.js's <c>actionSize</c>, by size: the action icon's and the start enhancer's size (12, 12, 16, 20).</summary>
    public double ActionSize { get => _actionSize; private set => SetAndRaise(ActionSizeProperty, ref _actionSize, value); }

    /// <summary>
    /// The text's widest while <see cref="ContentMaxWidth"/> is given (its theme binds it): the width, or none for a negative
    /// one, which a browser drops.
    /// </summary>
    public double ActualContentMaxWidth { get => _actualContentMaxWidth; private set => SetAndRaise(ActualContentMaxWidthProperty, ref _actualContentMaxWidth, value); }

    /// <summary>The custom kind's content colour for the tag's state, customOnRamp's (its theme binds it).</summary>
    public IBrush? CustomForeground { get => _customForeground; private set => SetAndRaise(CustomForegroundProperty, ref _customForeground, value); }

    /// <summary>The custom kind's fill for the tag's state, customOnRamp's (its theme binds it).</summary>
    public IBrush? CustomBackground { get => _customBackground; private set => SetAndRaise(CustomBackgroundProperty, ref _customBackground, value); }

    /// <summary>The custom kind's border colour for the tag's state, customOnRamp's (its theme binds it).</summary>
    public IBrush? CustomBorderBrush { get => _customBorderBrush; private set => SetAndRaise(CustomBorderBrushProperty, ref _customBorderBrush, value); }

    /// <summary>Base Web's <c>onClick</c>: a click or a tap on the tag (not its action), Enter or Space, while it is <see cref="Clickable"/>.</summary>
    public event EventHandler<RoutedEventArgs>? Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }

    /// <summary>Base Web's <c>onActionClick</c>: a click or a tap on the action, Backspace or Delete, while it is <see cref="Closeable"/>.</summary>
    public event EventHandler<RoutedEventArgs>? ActionClick { add => AddHandler(ActionClickEvent, value); remove => RemoveHandler(ActionClickEvent, value); }

    /// <summary>Base Web's <c>onActionKeyDown</c>: Backspace or Delete on the tag while it is <see cref="Closeable"/>, after <see cref="ActionClick"/>.</summary>
    public event EventHandler<TagActionKeyDownEventArgs>? ActionKeyDown { add => AddHandler(ActionKeyDownEvent, value); remove => RemoveHandler(ActionKeyDownEvent, value); }

    /// <summary>
    /// The <c>Text</c> part's template for a label React renders as text, a string or a number (as JavaScript's
    /// <c>String(n)</c> writes it, whatever the culture): a line as tall as its line height, centred in the tag's row, so
    /// that where the line is taller than the tag's inside it overflows the padding both ways and is drawn whole, as tag.js's
    /// flex row (<c>alignItems: center</c>) centres its Text span and lets it overflow. A line longer than the room is as
    /// wide as the room, cut with an ellipsis, as the span's <c>max-width</c> makes it. A control is laid out as itself,
    /// and any other label is left to the app's data templates; an override's <c>ContentTemplate</c> comes first.
    /// </summary>
    public static IDataTemplate TextTemplate { get; } = new FuncDataTemplate<object>(IsText, (label, _) =>
    {
        var line = new TextLine { Text = TextOf(label), VerticalAlignment = VerticalAlignment.Center };
        line.Bind(HeightProperty, line.GetObservable(TextBlock.LineHeightProperty));
        return line;
    });

    /// <summary>
    /// The text's line: a text block as wide as its text, or, where the text is wider than the room, as the room (CSS's
    /// span with a <c>max-width</c> and <c>overflow: hidden</c>), where Avalonia's would be as wide as its cut text.
    /// </summary>
    private sealed class TextLine : TextBlock
    {
        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override Size MeasureOverride(Size availableSize)
        {
            var natural = base.MeasureOverride(new Size(double.PositiveInfinity, availableSize.Height));
            if (natural.Width <= availableSize.Width) return natural;
            var cut = base.MeasureOverride(availableSize);
            return new Size(availableSize.Width, cut.Height);
        }
    }

    private static bool IsText(object? label) =>
        label is string or sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;

    private static string TextOf(object? label) => label switch
    {
        string s => s,
        double d => Slider.JsNumber(d),
        float f => Slider.JsNumber(f),
        IFormattable n => n.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => "",
    };

    /// <summary>utils.js's getTextFromChildren: the label's text when it is text, else none.</summary>
    internal static string? TextOfContent(object? content) => IsText(content) ? TextOf(content) : null;

    /// <summary>A part of the current template by its Base Web name, for tests and tools.</summary>
    internal StyledElement? Part(string name) => _parts[name];

    /// <summary>Whether tag.js makes it a button: closeable or clickable, and not disabled.</summary>
    internal bool IsButton => (Closeable || Clickable) && IsEffectivelyEnabled;

    protected override Type StyleKeyOverride => typeof(Tag);

    private void SetState(string pseudo, bool on)
    {
        PseudoClasses.Set(pseudo, on);
        _parts.SetState(pseudo, on);
    }

    private void UpdateAllStates()
    {
        var kind = (int)Kind;
        for (var i = 0; i < Kinds.Length; i++) SetState(Kinds[i], i == kind);
        SetState(":hierarchy-secondary", Hierarchy == TagHierarchy.Secondary);
        SetState(":hierarchy-primary", Hierarchy == TagHierarchy.Primary);
        var size = (int)Size;
        for (var i = 0; i < Sizes.Length; i++) SetState(Sizes[i], i == size);
        SetState(":closeable", Closeable);
        SetState(":clickable", Clickable);
        SetState(":no-margin", NoMargin);
        // Base Web's `$contentMaxWidth || scale3200`: unset, 0 or NaN is the theme's.
        SetState(":has-content-max-width", ContentMaxWidth is { } most && most != 0 && !double.IsNaN(most));
        // A negative width is one a browser drops: no maximum.
        ActualContentMaxWidth = ContentMaxWidth is < 0 ? double.PositiveInfinity : ContentMaxWidth ?? double.PositiveInfinity;
    }

    /// <summary>tag.js's tabIndex: 0 while it is a button. Set when Closeable or Clickable change (and at first): an app's own
    /// Focusable stands until one of them changes, as tag.js recomputes its tabIndex from them.</summary>
    private void UpdateFocusable() => SetCurrentValue(FocusableProperty, Closeable || Clickable);

    private void UpdateActionSize() => ActionSize = Size switch
    {
        TagSize.Medium => 16,
        TagSize.Large => 20,
        _ => 12,
    };

    /// <summary>
    /// The custom kind's colours for the tag's state, as customColorStates gives them: customOnRamp's tint or shade of
    /// <see cref="Color"/> by the theme's ramp units. Where it gives none, the content's colour is the one the tag inherits
    /// (CSS's inherit) and the border's the content's (CSS's currentColor).
    /// </summary>
    private void UpdateCustomColours()
    {
        if (Kind != TagKind.Custom)
        {
            CustomForeground = CustomBackground = CustomBorderBrush = null;
            return;
        }

        string? Unit(string key) => this.TryFindResource("colors." + key, ActualThemeVariant, out var v) ? v as string : null;
        var color = Color;
        Color? fg, bg = null, border = null;
        if (!IsEffectivelyEnabled)
        {
            fg = TagRamp.OnRamp(color, Unit("tagFontDisabledRampUnit"));
            border = TagRamp.OnRamp(color, Unit("tagSolidDisabledRampUnit"));
        }
        else if (Hierarchy == TagHierarchy.Primary)
        {
            fg = TagRamp.OnRamp(color, Unit("tagSolidFontRampUnit"));
            bg = TagRamp.OnRamp(color, Unit("tagSolidRampUnit"));
        }
        else
        {
            fg = TagRamp.OnRamp(color, Unit("tagOutlinedFontRampUnit"));
            border = TagRamp.OnRamp(color, Unit("tagOutlinedRampUnit"));
        }

        var inherited = GetValue(TextElement.ForegroundProperty);
        CustomForeground = fg is { } f ? Brush(CustomForeground, f) : inherited;
        CustomBackground = bg is { } b ? Brush(CustomBackground, b) : null;
        CustomBorderBrush = border is { } c ? Brush(CustomBorderBrush, c) : CustomForeground;
    }

    /// <summary>The brush of a colour: the one already given when it is that colour, so nothing changes or redraws.</summary>
    private static IBrush Brush(IBrush? old, Color colour) =>
        old is ImmutableSolidColorBrush { Opacity: 1 } same && same.Color == colour ? same : new ImmutableSolidColorBrush(colour);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _title?.Dispose();
        _title = null;
        _parts.Attach(e.NameScope);
        _parts.SetOverrides(Overrides);
        _parts.SetState(":focus-visible", IsFocused && PseudoClasses.Contains(":focus-visible"));
        _pointer.TemplateApplied();
        _press = null;
        UpdateParts();
    }

    /// <summary>tag.js's <c>StartEnhancer &amp;&amp; StartEnhancer !== 0</c>: JavaScript's truth (no null, false, "", 0 or NaN).</summary>
    private static bool IsTruthy(object? value) => value switch
    {
        null or false or "" => false,
        double d => d != 0 && !double.IsNaN(d),
        float f => f != 0 && !float.IsNaN(f),
        IConvertible n when value is sbyte or byte or short or ushort or int or uint or long or ulong or decimal =>
            n.ToDecimal(System.Globalization.CultureInfo.InvariantCulture) != 0,
        _ => true,
    };

    /// <summary>
    /// What tag.js renders: the start enhancer's container only with an enhancer, the action only while closeable, at the
    /// template's priority so an override can hide them; the text's title.
    /// </summary>
    private void UpdateParts()
    {
        if (_parts[StartEnhancerContainerPart] is { } enhancer)
            enhancer.SetValue(IsVisibleProperty, IsTruthy(StartEnhancer), BindingPriority.Template);
        if (_parts[ActionPart] is { } action) action.SetValue(IsVisibleProperty, Closeable, BindingPriority.Template);
        if (_parts[TextPart] is { } text)
        {
            var title = !string.IsNullOrEmpty(Title) ? Title : TextOfContent(Content);
            _title?.Dispose();
            // A browser shows no tooltip for an empty title.
            _title = string.IsNullOrEmpty(title) ? null : text.SetValue(ToolTip.TipProperty, title, BindingPriority.Template);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == OverridesProperty) _parts.SetOverrides(Overrides);
        else if (p == KindProperty || p == CloseableProperty || p == ClickableProperty || p == NoMarginProperty || p == ContentMaxWidthProperty)
        {
            UpdateAllStates();
            if (p == KindProperty) UpdateCustomColours();
            if (p == CloseableProperty || p == ClickableProperty) UpdateFocusable();
            UpdateParts();
        }
        else if (p == HierarchyProperty)
        {
            UpdateAllStates();
            UpdateCustomColours();
        }
        else if (p == SizeProperty)
        {
            UpdateAllStates();
            UpdateActionSize();
        }
        else if (p == ColorProperty) UpdateCustomColours();
        else if (p == StartEnhancerProperty || p == TitleProperty || p == ContentProperty) UpdateParts();
        else if (p == IsEffectivelyEnabledProperty)
        {
            UpdateCustomColours();
            if (!IsEffectivelyEnabled)
            {
                _pointer.End();
                _press = null;
            }
        }
    }

    protected override void OnAttachedToLogicalTree(Avalonia.LogicalTree.LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        UpdateCustomColours();
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _parts.SetState(":focus-visible", PseudoClasses.Contains(":focus-visible"));
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _parts.SetState(":focus-visible", false);
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _pointer.Entered(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        _pointer.Moved(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _pointer.Exited();
    }

    /// <summary>
    /// A press that may become a click: a mouse's main button, a finger or a pen's tip, where it was and whether on the
    /// action. The element under it keeps the pointer (Avalonia's capture on a press), so a scroller that takes it for a
    /// drag takes the click with it: the release never comes here.
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsEffectivelyEnabled) return;
        _pointer.Pressed(e);
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed || !OnRoot(e)) return;
        _press = (e.Pointer, e.GetPosition(this), OnAction(e));
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pointer.CaptureLost();
        if (_press is { } press && press.Pointer == e.Pointer) _press = null;
    }

    /// <summary>
    /// A click, a browser's: the press and the release both on the tag, a finger's or a pen's within the tap distance. Both
    /// on the action, it is the action's (its handler stops it there: onActionClick, not onClick); else the tag's, its
    /// onClick while it is clickable, as a click's target is the closest element holding both.
    /// </summary>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _pointer.CaptureLost();
        if (_press is not { } press || press.Pointer != e.Pointer) return;
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonReleased) return;
        _press = null;
        if (!IsEffectivelyEnabled) return;
        // The press's gesture still the tag's: the element it was pressed on (Avalonia's capture on a press) still holds it, so
        // nothing took it (a scroller's drag, a capture let go) in between.
        if (e.Pointer.Captured is not Visual held || (held != this && !this.IsVisualAncestorOf(held))) return;
        // On the root's box, not its margin: the span a browser's click lands on.
        if (!OnRoot(e)) return;
        var at = e.GetPosition(this);
        if (e.Pointer.Type != PointerType.Mouse)
        {
            var tap = Application.Current?.PlatformSettings?.GetTapSize(e.Pointer.Type) ?? new Avalonia.Size(10, 10);
            if (Math.Abs(at.X - press.At.X) > tap.Width / 2 || Math.Abs(at.Y - press.At.Y) > tap.Height / 2) return;
        }

        if (press.OnAction && OnAction(e))
        {
            if (!Closeable) return;
            e.Handled = true;
            OnActionClick(pointer: true);
        }
        else if (Clickable) RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }

    private bool OnRoot(PointerEventArgs e) =>
        _parts[RootPart] is Visual root && new Rect(root.Bounds.Size).Contains(e.GetPosition(root));

    private bool OnAction(PointerEventArgs e) =>
        Closeable && _parts[ActionPart] is Visual { IsEffectivelyVisible: true } action && new Rect(action.Bounds.Size).Contains(e.GetPosition(action));

    /// <summary>The action's click, by the pointer or UI Automation: onActionClick, then what a subclass does after.</summary>
    private void OnActionClick(bool pointer)
    {
        RaiseEvent(new RoutedEventArgs(ActionClickEvent, this));
        ActionDone(pointer);
    }

    /// <summary>
    /// After the action's events have been raised, while the tag is still in the tree for them to bubble: what a subclass
    /// does with the action (Select's tag removes its value). By the pointer or not.
    /// </summary>
    private protected virtual void ActionDone(bool pointer)
    {
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pointer.End();
        _press = null;
    }

    /// <summary>
    /// tag.js's handleKeyDown, on the tag itself: Enter and Space are its onClick while it is clickable; Backspace and
    /// Delete its onActionClick then its onActionKeyDown while it is closeable. Avalonia's own <c>KeyDown</c> comes after,
    /// as tag.js's <c>onKeyDown</c> does, handled where the tag acted.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Source != this || !IsEffectivelyEnabled) return;
        if (Clickable && e.Key is Key.Enter or Key.Space)
        {
            e.Handled = true;
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        }

        if (Closeable && e.Key is Key.Back or Key.Delete)
        {
            e.Handled = true;
            RaiseEvent(new RoutedEventArgs(ActionClickEvent, this));
            RaiseEvent(new TagActionKeyDownEventArgs(ActionKeyDownEvent, e.Key));
            ActionDone(pointer: false);
        }
    }

    /// <summary>UI Automation's invoke: the tag's click while it is clickable, else its action's while it is closeable.</summary>
    internal void Invoke()
    {
        if (Clickable) RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        else if (Closeable) OnActionClick(pointer: false);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new TagAutomationPeer(this);
}

/// <summary>Base Web's <c>onActionKeyDown</c>: the key, Backspace or Delete.</summary>
public sealed class TagActionKeyDownEventArgs(RoutedEvent routedEvent, Key key) : RoutedEventArgs(routedEvent)
{
    public Key Key { get; } = key;
}

/// <summary>
/// A tag to UI Automation: tag.js's <c>role="button"</c> while it is closeable or clickable and not disabled, named
/// <c>Remove …</c> while closeable (its <c>aria-label</c>), else by its text; invoked as its click, or its action's when it
/// isn't clickable. Otherwise text.
/// </summary>
internal sealed class TagAutomationPeer(Tag owner) : ControlAutomationPeer(owner), IInvokeProvider
{
    private new Tag Owner => (Tag)base.Owner;

    protected override AutomationControlType GetAutomationControlTypeCore() =>
        Owner.IsButton ? AutomationControlType.Button : AutomationControlType.Text;

    protected override string? GetNameCore()
    {
        var set = AutomationProperties.GetName(Owner);
        if (!string.IsNullOrEmpty(set)) return set;
        // tag.js's aria-label: "Remove" and its children only when they are a string, while it is a closeable button.
        if (Owner.IsButton && Owner.Closeable) return "Remove" + (Owner.Content is string s ? " " + s : "");
        return Tag.TextOfContent(Owner.Content) ?? base.GetNameCore();
    }

    // ControlAutomationPeer's own leave a control out of UI Automation's control view (LESSONS: Metered #56).
    protected override bool IsControlElementCore() => Owner.IsVisible;

    protected override bool IsContentElementCore() => Owner.IsVisible;

    /// <summary>Its text alone: tag.js hides the action and the start enhancer's container (<c>aria-hidden</c>), and all inside them.</summary>
    protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() =>
        Owner.Part(Tag.TextPart) is Control { IsVisible: true } text ? [CreatePeerForElement(text)] : [];

    public void Invoke()
    {
        if (!IsEnabled()) throw new ElementNotEnabledException();
        Owner.Invoke();
    }
}

/// <summary>
/// The custom kind's colours: tag/styled-components.js's customOnRamp, polished 4.3.1's <c>tint</c> and <c>shade</c> of the
/// colour (its <c>mix</c> with <c>rgb(255, 255, 255)</c> or <c>rgb(0, 0, 0)</c>, by weight, floored), by a ramp unit.
/// </summary>
internal static class TagRamp
{
    /// <summary>customOnRamp: the colour for a ramp unit; none where Base Web gives none (no colour, but at 0 and 1000).</summary>
    public static Color? OnRamp(Color? color, string? unit)
    {
        if (color is null && unit is not ("0" or "1000")) return null;
        return unit switch
        {
            // CSS's white and black: tint and shade at a weight of 1, whatever the colour.
            "0" => Toward(byte.MaxValue),
            "50" => Mix(0.8, byte.MaxValue, color!.Value),
            "100" => Mix(0.6, byte.MaxValue, color!.Value),
            "200" => Mix(0.4, byte.MaxValue, color!.Value),
            "300" => Mix(0.2, byte.MaxValue, color!.Value),
            "400" => color,
            "500" => Mix(0.2, 0, color!.Value),
            "600" => Mix(0.4, 0, color!.Value),
            "700" => Mix(0.6, 0, color!.Value),
            "800" => Mix(0.8, 0, color!.Value),
            "1000" => Toward(0),
            _ => color,
        };
    }

    /// <summary>An opaque grey of one channel value: polished's mix target, <c>rgb(255, 255, 255)</c> or <c>rgb(0, 0, 0)</c>.</summary>
    private static Color Toward(byte channel) => new(byte.MaxValue, channel, channel, channel);

    /// <summary>polished's mix(weight, rgb(c, c, c), other), Sass's formula: the alpha-weighted channels floored.</summary>
    private static Color Mix(double weight, byte channel, Color other)
    {
        var a2 = other.A / 255.0;
        var alphaDelta = 1 - a2;
        var x = weight * 2 - 1;
        var y = x * alphaDelta == -1 ? x : x + alphaDelta;
        var z = 1 + x * alphaDelta;
        var w1 = (y / z + 1) / 2.0;
        var w2 = 1 - w1;
        byte Channel(byte c2) => (byte)Math.Floor(channel * w1 + c2 * w2);
        var alpha = weight + a2 * (1 - weight);
        // rgba()'s alpha as a browser keeps it: to the nearest 8 bits.
        var a = alpha >= 1 ? byte.MaxValue : (byte)Math.Round(alpha * 255, MidpointRounding.AwayFromZero);
        return new Color(a, Channel(other.R), Channel(other.G), Channel(other.B));
    }
}
