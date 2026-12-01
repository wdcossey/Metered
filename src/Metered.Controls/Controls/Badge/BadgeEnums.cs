namespace Metered.Controls;

/// <summary>Base Web's badge <c>HIERARCHY</c>: a primary badge's bright fill, or a secondary one's light fill.</summary>
public enum BadgeHierarchy
{
    Primary,
    Secondary,
}

/// <summary>Base Web's badge <c>SHAPE</c>.</summary>
public enum BadgeShape
{
    Rectangle,
    Pill,
}

/// <summary>Base Web's badge <c>COLOR</c>.</summary>
public enum BadgeColor
{
    Accent,
    Primary,
    Positive,
    Negative,
    Warning,
}

/// <summary>
/// Base Web's badge <c>PLACEMENT</c>: a corner inside the anchor, or an edge, by side and end (<c>TopLeftEdge</c> is on
/// the top edge, at its left; <c>LeftTopEdge</c> on the left edge, at its top), or the middle of the top or bottom edge.
/// A notification circle is placed at the top left or right: any other placement is placed as the top right, though an
/// offset still takes the side the given placement names, as Base Web's does.
/// </summary>
public enum BadgePlacement
{
    TopLeft,
    TopRight,
    BottomRight,
    BottomLeft,
    TopLeftEdge,
    TopEdge,
    TopRightEdge,
    BottomRightEdge,
    BottomEdge,
    BottomLeftEdge,
    LeftTopEdge,
    RightTopEdge,
    RightBottomEdge,
    LeftBottomEdge,
}
