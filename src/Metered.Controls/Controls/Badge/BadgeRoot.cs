using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Metered.Controls;

/// <summary>
/// The <c>Root</c> part of a badge, Base Web's <c>StyledRoot</c> (<c>position: relative; display: inline-block</c>): the
/// anchor at its own size, and the <see cref="BadgePositioner"/> absolutely positioned in it, as CSS places an absolutely
/// positioned box in its containing block, the Root's padding box (CSS 2.2 §10.1, item 4), here the anchor's box.
/// </summary>
/// <remarks>
/// <para>Across, CSS 2.2 §10.3.7, and down, §10.6.4, for a box with no margin, border or padding whose width and height are
/// its content's (the part, which doesn't wrap): a side set and its opposite <c>auto</c>, the box is that far in from
/// it; both <c>auto</c>, it takes its static place, the start of a line below the anchor (the left, or the right right to
/// left); both set, it stretches between them, to nothing at least, the end side then ignored. A percentage is of the
/// anchor's width across and of its height down (§9.3.2). <see cref="BadgePositioner.TranslateX"/> moves it by its own
/// width's share (CSS Transforms 1).</para>
/// <para>Base Web's sides are the page's own, left and right whatever the direction: right to left (Avalonia's
/// <see cref="FlowDirection.RightToLeft"/>, which mirrors what it draws), the Positioner is arranged where the mirror
/// draws it at Base Web's place.</para>
/// <para>With no anchor (<see cref="IsAnchored"/> false), Base Web renders the part alone, inline: the Root is the
/// Positioner's own size and holds it at its top left.</para>
/// </remarks>
public class BadgeRoot : Panel
{
    public static readonly DirectProperty<BadgeRoot, bool> IsAnchoredProperty =
        AvaloniaProperty.RegisterDirect<BadgeRoot, bool>(nameof(IsAnchored), r => r.IsAnchored);

    private bool _isAnchored = true;

    static BadgeRoot()
    {
        AffectsMeasure<BadgeRoot>(IsAnchoredProperty);
        // Right to left the Positioner is arranged mirrored, so a new direction arranges it again.
        AffectsArrange<BadgeRoot>(FlowDirectionProperty);
    }

    /// <summary>
    /// Whether the badge has an anchor: set by the badge. Without one the part is laid out inline, and the template hides
    /// the anchor's presenter (Base Web renders none).
    /// </summary>
    public bool IsAnchored { get => _isAnchored; internal set => SetAndRaise(IsAnchoredProperty, ref _isAnchored, value); }

    private BadgePositioner? Positioner => Children.OfType<BadgePositioner>().FirstOrDefault();

    protected override Size MeasureOverride(Size availableSize)
    {
        var positioner = Positioner;
        var size = default(Size);
        foreach (var child in Children)
        {
            if (child == positioner) continue;
            child.Measure(availableSize);
            if (IsAnchored) size = new Size(Math.Max(size.Width, child.DesiredSize.Width), Math.Max(size.Height, child.DesiredSize.Height));
        }

        positioner?.Measure(Size.Infinity);
        return IsAnchored || positioner is null ? size : positioner.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var positioner = Positioner;
        foreach (var child in Children)
        {
            if (child != positioner) child.Arrange(new Rect(finalSize));
        }

        if (positioner is null) return finalSize;
        if (!IsAnchored)
        {
            positioner.Arrange(new Rect(positioner.DesiredSize));
            return finalSize;
        }

        var rtl = FlowDirection == FlowDirection.RightToLeft;
        var box = Place(positioner, finalSize, positioner.DesiredSize, rtl);
        // Right to left Avalonia mirrors the Root's drawing: arranged mirrored, the box is drawn at Base Web's place.
        if (rtl) box = box.WithX(finalSize.Width - box.Right);
        positioner.Arrange(box);
        return finalSize;
    }

    /// <summary>
    /// The Positioner's box in an anchor of <paramref name="anchor"/>'s size, for content of <paramref name="content"/>'s,
    /// in the page's own coordinates: CSS 2.2 §10.3.7 and §10.6.4, then its translateX.
    /// </summary>
    internal static Rect Place(BadgePositioner p, Size anchor, Size content, bool rtl)
    {
        double W = anchor.Width, H = anchor.Height, x, width, y, height;
        BadgeLength top = p.Top, right = p.Right, bottom = p.Bottom, left = p.Left;
        if (left.IsAuto && right.IsAuto)
        {
            width = content.Width;
            x = rtl ? W - width : 0;
        }
        else if (right.IsAuto)
        {
            width = content.Width;
            x = left.Resolve(W);
        }
        else if (left.IsAuto)
        {
            width = content.Width;
            x = W - right.Resolve(W) - width;
        }
        else
        {
            width = W - left.Resolve(W) - right.Resolve(W);
            if (width < 0)
            {
                // Over-constrained at its least width: the end side is ignored (§10.3.7).
                width = 0;
                x = rtl ? W - right.Resolve(W) : left.Resolve(W);
            }
            else x = left.Resolve(W);
        }

        if (top.IsAuto && bottom.IsAuto)
        {
            height = content.Height;
            y = H;
        }
        else if (bottom.IsAuto)
        {
            height = content.Height;
            y = top.Resolve(H);
        }
        else if (top.IsAuto)
        {
            height = content.Height;
            y = H - bottom.Resolve(H) - height;
        }
        else
        {
            height = Math.Max(0, H - top.Resolve(H) - bottom.Resolve(H));
            y = top.Resolve(H);
        }

        x += p.TranslateX.Resolve(width);
        return new Rect(x, y, width, height);
    }
}
