namespace Metered.Controls;

/// <summary>
/// Base Web's popover <c>PLACEMENT</c> (<c>popover/constants.js</c>, the same as <c>layer/constants.js</c>'s
/// <c>TETHER_PLACEMENT</c>): where the body goes against its anchor. The first word is the side, the second the end of
/// that side it lines up with; <see cref="Auto"/> is the side with the most room (popper.js's <c>auto</c>).
/// </summary>
public enum PopoverPlacement
{
    /// <summary>Base Web's default.</summary>
    Auto,
    TopLeft,
    Top,
    TopRight,
    RightTop,
    Right,
    RightBottom,
    BottomRight,
    Bottom,
    BottomLeft,
    LeftBottom,
    Left,
    LeftTop,
}

/// <summary>Base Web's <c>TRIGGER_TYPE</c>: what opens a popover that keeps its own state.</summary>
public enum PopoverTriggerType
{
    /// <summary>Base Web's default: a click or a tap on the anchor toggles it.</summary>
    Click,

    /// <summary>A mouse over the anchor opens it, after <see cref="Popover.MouseEnterDelay"/>; a finger never hovers.</summary>
    Hover,
}

/// <summary>Base Web's <c>ACCESSIBILITY_TYPE</c>: what the popover is to assistive technology.</summary>
public enum PopoverAccessibilityType
{
    /// <summary>Nothing is added.</summary>
    None,

    /// <summary>Base Web's default: the anchor has a popup, expanded while open.</summary>
    Menu,

    /// <summary>The body is a tooltip that describes the anchor; it doesn't take focus.</summary>
    Tooltip,
}

/// <summary>
/// What an open popover does while its anchor is scrolled wholly out of its scroll viewer's view (Metered's, #166): Base
/// Web's follows it; Metered's hides by default.
/// </summary>
public enum PopoverAnchorOutOfViewMode
{
    /// <summary>
    /// Metered's default: hidden (not drawn, not hit) while the anchor is wholly outside its scroll viewer's view, as
    /// popper.js's <c>hide</c> modifier tells it, and shown again when the anchor comes back. It stays open.
    /// </summary>
    Hide,

    /// <summary>Base Web's: it moves with its anchor wherever that goes, over anything above the page on the way.</summary>
    Follow,
}
