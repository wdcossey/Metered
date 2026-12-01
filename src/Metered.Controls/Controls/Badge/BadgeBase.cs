using System.Globalization;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Metadata;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// What Base Web's <c>Badge</c>, <c>NotificationCircle</c> and <c>HintDot</c> (baseui 18.2.0, <c>badge/</c>) share: an
/// anchor (Base Web's <c>children</c>), its <c>color</c>, <c>horizontalOffset</c>, <c>verticalOffset</c>,
/// <c>hidden</c> and <c>overrides</c>, and the three parts <c>Root</c>, <c>Positioner</c> and <c>Badge</c>.
/// </summary>
/// <remarks>
/// <para>The <c>$</c> props are state pseudoclasses, set on the control and on every part, which the parts' themes
/// (<c>{Component}.Styled{Part}</c>) read as Base Web's style functions read the props: <c>:color-*</c>,
/// <c>:placement-*</c> (Base Web's names in kebab case), <c>:hidden</c>, and <c>:has-horizontal-offset</c> and
/// <c>:has-vertical-offset</c> for an offset JavaScript reads as true, whose length (<see cref="HorizontalLength"/>,
/// <see cref="VerticalLength"/>) the Positioner's theme then takes for the side the placement gives it.</para>
/// <para>An anchor that is none, a boolean, the number 0 or empty text (React's <c>Children.toArray</c> drops none and the
/// booleans, and badge.js's
/// <c>if (!anchor)</c>) leaves a <see cref="Badge"/> or a <see cref="NotificationCircle"/> inline: Base Web renders its
/// part alone, with no Root or Positioner, so their overrides don't apply. A <see cref="HintDot"/> is always anchored.</para>
/// </remarks>
[TemplatePart(RootPart, typeof(BadgeRoot))]
[TemplatePart(PositionerPart, typeof(BadgePositioner))]
[TemplatePart(BadgePart, typeof(BadgeBox))]
[PseudoClasses(":color-accent", ":color-primary", ":color-positive", ":color-negative", ":color-warning", ":hidden",
    ":has-horizontal-offset", ":has-vertical-offset",
    ":placement-top-left", ":placement-top-right", ":placement-bottom-right", ":placement-bottom-left",
    ":placement-top-left-edge", ":placement-top-edge", ":placement-top-right-edge", ":placement-bottom-right-edge",
    ":placement-bottom-edge", ":placement-bottom-left-edge", ":placement-left-top-edge", ":placement-right-top-edge",
    ":placement-right-bottom-edge", ":placement-left-bottom-edge")]
public abstract class BadgeBase : TemplatedControl
{
    public const string RootPart = "Root";
    public const string PositionerPart = "Positioner";
    public const string BadgePart = "Badge";

    public static readonly StyledProperty<object?> AnchorProperty =
        AvaloniaProperty.Register<BadgeBase, object?>(nameof(Anchor));

    public static readonly StyledProperty<BadgeColor> ColorProperty =
        AvaloniaProperty.Register<BadgeBase, BadgeColor>(nameof(Color));

    public static readonly StyledProperty<string?> HorizontalOffsetProperty =
        AvaloniaProperty.Register<BadgeBase, string?>(nameof(HorizontalOffset));

    public static readonly StyledProperty<string?> VerticalOffsetProperty =
        AvaloniaProperty.Register<BadgeBase, string?>(nameof(VerticalOffset));

    public static readonly StyledProperty<bool> IsHiddenProperty =
        AvaloniaProperty.Register<BadgeBase, bool>(nameof(IsHidden));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<BadgeBase, OverrideCollection?>(nameof(Overrides));

    public static readonly DirectProperty<BadgeBase, BadgeLength> HorizontalLengthProperty =
        AvaloniaProperty.RegisterDirect<BadgeBase, BadgeLength>(nameof(HorizontalLength), b => b.HorizontalLength);

    public static readonly DirectProperty<BadgeBase, BadgeLength> VerticalLengthProperty =
        AvaloniaProperty.RegisterDirect<BadgeBase, BadgeLength>(nameof(VerticalLength), b => b.VerticalLength);

    private readonly Parts _parts;
    private readonly Dictionary<string, string?> _states = new(StringComparer.Ordinal);
    private OverrideCollection? _watched;
    private BadgeLength _horizontalLength;
    private BadgeLength _verticalLength;
    private bool _overridesAnchored = true;

    private protected BadgeBase(string component)
    {
        _parts = new Parts(this, component, [RootPart, PositionerPart, BadgePart]);
        Update();
    }

    /// <summary>Base Web's <c>children</c>: what the badge is placed over. The XAML content.</summary>
    [Content]
    public object? Anchor { get => GetValue(AnchorProperty); set => SetValue(AnchorProperty, value); }

    /// <summary>Base Web's <c>color</c>: accent by default.</summary>
    public BadgeColor Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    /// <summary>
    /// Base Web's <c>horizontalOffset</c>: CSS's text for the side the placement sets across, in place of its default:
    /// <c>right</c> for a placement on the right, <c>left</c> otherwise. Unset or empty, the default.
    /// </summary>
    public string? HorizontalOffset { get => GetValue(HorizontalOffsetProperty); set => SetValue(HorizontalOffsetProperty, value); }

    /// <summary>
    /// Base Web's <c>verticalOffset</c>: CSS's text for the side the placement sets down, in place of its default:
    /// <c>top</c> for a placement at the top, <c>bottom</c> for one at the bottom. Unset or empty, the default.
    /// </summary>
    public string? VerticalOffset { get => GetValue(VerticalOffsetProperty); set => SetValue(VerticalOffsetProperty, value); }

    /// <summary>Base Web's <c>hidden</c>: the part is drawn as nothing, keeping its place (CSS's <c>visibility: hidden</c>).</summary>
    public bool IsHidden { get => GetValue(IsHiddenProperty); set => SetValue(IsHiddenProperty, value); }

    /// <summary>Base Web's <c>overrides</c>: <c>Root</c>, <c>Positioner</c> and <c>Badge</c>.</summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>The length of the horizontal offset Base Web's Positioner is given, as CSS reads it; <c>auto</c> for none.</summary>
    public BadgeLength HorizontalLength { get => _horizontalLength; private set => SetAndRaise(HorizontalLengthProperty, ref _horizontalLength, value); }

    /// <summary>The length of the vertical offset Base Web's Positioner is given, as CSS reads it; <c>auto</c> for none.</summary>
    public BadgeLength VerticalLength { get => _verticalLength; private set => SetAndRaise(VerticalLengthProperty, ref _verticalLength, value); }

    /// <summary>A part of the current template by its Base Web name, for tests and tools.</summary>
    internal StyledElement? Part(string name) => _parts[name];

    /// <summary>
    /// Whether the part is placed over an anchor: for a badge and a circle, not for none or a boolean (React's
    /// <c>Children.toArray</c> drops them), nor for what JavaScript reads as false (badge.js's <c>if (!anchor)</c>).
    /// </summary>
    internal virtual bool IsAnchored => Anchor is not bool && Truthy(Anchor);

    /// <summary>The placement Base Web's Positioner is given.</summary>
    private protected abstract BadgePlacement EffectivePlacement { get; }

    /// <summary>The offsets Base Web's Positioner is given: the props, or a hint dot's defaults.</summary>
    private protected virtual (string? Horizontal, string? Vertical) EffectiveOffsets => (HorizontalOffset, VerticalOffset);

    /// <summary>JavaScript's truth of a value: none, <c>false</c>, the number 0 (or NaN) and empty text are false.</summary>
    internal static bool Truthy(object? value) => value switch
    {
        null => false,
        bool b => b,
        string s => s.Length > 0,
        _ => JsNumber(value) is not { } n || (n != 0 && !double.IsNaN(n)),
    };

    /// <summary>
    /// A .NET number as the number JavaScript would hold, a double: any of the number types (a float by its own shortest
    /// digits, so 0.1f is 0.1); null for anything else.
    /// </summary>
    internal static double? JsNumber(object? value) => value switch
    {
        double d => d,
        float f => double.Parse(f.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
        decimal m => (double)m,
        Half h => (double)h,
        sbyte or byte or short or ushort or int or uint or long or ulong => Convert.ToDouble(value, CultureInfo.InvariantCulture),
        nint i => i,
        nuint u => u,
        Int128 i => (double)i,
        UInt128 u => (double)u,
        BigInteger b => (double)b,
        _ => null,
    };

    /// <summary>
    /// The app's collection is followed only while the badge is shown, so that one shared by many badges (a resource)
    /// doesn't keep those gone; shown again, it is read afresh.
    /// </summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Watch(Overrides);
        ApplyOverrides();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Watch(null);
    }

    private void Watch(OverrideCollection? overrides)
    {
        if (ReferenceEquals(_watched, overrides)) return;
        if (_watched is not null) _watched.CollectionChanged -= OnOverridesChanged;
        _watched = overrides;
        if (_watched is not null) _watched.CollectionChanged += OnOverridesChanged;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _parts.Attach(e.NameScope);
        Update();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OverridesProperty)
        {
            Watch(this.IsAttachedToVisualTree() ? Overrides : null);
            ApplyOverrides();
        }
        else if (Affects(change.Property)) Update();
    }

    /// <summary>Whether a property moves a state, the lengths or whether the badge is anchored.</summary>
    private protected virtual bool Affects(AvaloniaProperty p) =>
        p == AnchorProperty || p == ColorProperty || p == HorizontalOffsetProperty || p == VerticalOffsetProperty ||
        p == IsHiddenProperty || p == FlowDirectionProperty;

    /// <summary>The states and lengths for the current props.</summary>
    private protected virtual void Update()
    {
        Set("color", ":color-" + Kebab(Color.ToString()));
        Set("placement", ":placement-" + Kebab(EffectivePlacement.ToString()));
        Set("hidden", IsHidden ? ":hidden" : null);
        var (horizontal, vertical) = EffectiveOffsets;
        Set("h", Truthy(horizontal) ? ":has-horizontal-offset" : null);
        Set("v", Truthy(vertical) ? ":has-vertical-offset" : null);
        HorizontalLength = BadgeLength.Parse(horizontal);
        VerticalLength = BadgeLength.Parse(vertical);
        var anchored = IsAnchored;
        if (_parts[RootPart] is BadgeRoot root) root.IsAnchored = anchored;
        if (anchored != _overridesAnchored) ApplyOverrides();
    }

    private void OnOverridesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => ApplyOverrides();

    /// <summary>
    /// The overrides the parts take: all of them over an anchor; inline only the part's own, as Base Web renders no Root
    /// or Positioner there.
    /// </summary>
    private void ApplyOverrides()
    {
        _overridesAnchored = IsAnchored;
        if (Overrides is null)
        {
            _parts.SetOverrides(null);
            return;
        }

        // A copy of its own, so that only the badge follows the app's collection and the parts take each change once.
        var taken = new OverrideCollection();
        foreach (var entry in Overrides)
        {
            if (_overridesAnchored || (entry.Part != RootPart && entry.Part != PositionerPart)) taken.Add(entry);
        }

        _parts.SetOverrides(taken);
    }

    /// <summary>Sets the state of one prop: its pseudoclass in place of the last, or none.</summary>
    private protected void Set(string prop, string? pseudoClass)
    {
        _states.TryGetValue(prop, out var current);
        if (current == pseudoClass) return;
        if (current is not null) SetState(current, false);
        _states[prop] = pseudoClass;
        if (pseudoClass is not null) SetState(pseudoClass, true);
    }

    private void SetState(string pseudoClass, bool on)
    {
        PseudoClasses.Set(pseudoClass, on);
        _parts.SetState(pseudoClass, on);
    }

    /// <summary>A name as Base Web's value in kebab case: TopRightEdge is top-right-edge.</summary>
    private protected static string Kebab(string name) =>
        string.Concat(name.Select((c, i) => char.IsUpper(c) ? (i > 0 ? "-" : "") + char.ToLowerInvariant(c) : c.ToString()));
}
