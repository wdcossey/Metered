using Avalonia;
using Avalonia.Controls.Metadata;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>Badge</c> (baseui 18.2.0, <c>badge/badge.js</c>): a small label (<see cref="Content"/>) in a rectangle or
/// a pill, primary or secondary, in one of five colours; placed over its <see cref="BadgeBase.Anchor"/> at a corner or an
/// edge (<see cref="Placement"/>), or inline where it has none.
/// </summary>
/// <remarks>
/// Its part is Base Web's <c>StyledBadge</c>, its theme <c>Badge.StyledBadge</c>; the states it adds are
/// <c>:hierarchy-primary</c> or <c>:hierarchy-secondary</c> and <c>:shape-rectangle</c> or <c>:shape-pill</c>.
/// </remarks>
[PseudoClasses(":hierarchy-primary", ":hierarchy-secondary", ":shape-rectangle", ":shape-pill")]
public class Badge : BadgeBase
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<Badge, object?>(nameof(Content));

    public static readonly StyledProperty<BadgeHierarchy> HierarchyProperty =
        AvaloniaProperty.Register<Badge, BadgeHierarchy>(nameof(Hierarchy));

    public static readonly StyledProperty<BadgeShape> ShapeProperty =
        AvaloniaProperty.Register<Badge, BadgeShape>(nameof(Shape));

    public static readonly StyledProperty<BadgePlacement> PlacementProperty =
        AvaloniaProperty.Register<Badge, BadgePlacement>(nameof(Placement), BadgePlacement.TopRight);

    public Badge()
        : base("Badge")
    {
    }

    /// <summary>Base Web's <c>content</c>: what the badge shows, any content; text and numbers as one line.</summary>
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>Base Web's <c>hierarchy</c>: primary by default.</summary>
    public BadgeHierarchy Hierarchy { get => GetValue(HierarchyProperty); set => SetValue(HierarchyProperty, value); }

    /// <summary>Base Web's <c>shape</c>: a rectangle by default.</summary>
    public BadgeShape Shape { get => GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    /// <summary>Base Web's <c>placement</c>: the top right by default.</summary>
    public BadgePlacement Placement { get => GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }

    private protected override BadgePlacement EffectivePlacement => Placement;

    private protected override bool Affects(AvaloniaProperty p) =>
        p == HierarchyProperty || p == ShapeProperty || p == PlacementProperty || base.Affects(p);

    private protected override void Update()
    {
        Set("hierarchy", ":hierarchy-" + Kebab(Hierarchy.ToString()));
        Set("shape", ":shape-" + Kebab(Shape.ToString()));
        base.Update();
    }
}
