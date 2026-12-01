using Avalonia;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>HintDot</c> (baseui 18.2.0, <c>badge/hint-dot.js</c>): a dot in a ring of the page's background, at the
/// top right of its <see cref="BadgeBase.Anchor"/>, or its top left right to left (Base Web's <c>theme.direction</c>,
/// here the <see cref="Avalonia.Visual.FlowDirection"/>). Always placed over its anchor, even none; for an anchor that is
/// text, its offsets default to <c>-14px</c> across and <c>-4px</c> down.
/// </summary>
/// <remarks>
/// Its part is Base Web's <c>StyledHintDot</c>, under the override key <c>Badge</c>, its theme <c>HintDot.StyledBadge</c>.
/// </remarks>
public class HintDot : BadgeBase
{
    public HintDot()
        : base("HintDot")
    {
    }

    /// <summary>hint-dot.js renders its Root whatever its children.</summary>
    internal override bool IsAnchored => true;

    private protected override BadgePlacement EffectivePlacement =>
        FlowDirection == Avalonia.Media.FlowDirection.RightToLeft ? BadgePlacement.TopLeft : BadgePlacement.TopRight;

    /// <summary>hint-dot.js: for an anchor that is a string, <c>if (!horizontalOffset) horizontalOffset = '-14px'</c>, and <c>-4px</c> down.</summary>
    private protected override (string? Horizontal, string? Vertical) EffectiveOffsets => Anchor is string
        ? (Truthy(HorizontalOffset) ? HorizontalOffset : "-14px", Truthy(VerticalOffset) ? VerticalOffset : "-4px")
        : (HorizontalOffset, VerticalOffset);
}
