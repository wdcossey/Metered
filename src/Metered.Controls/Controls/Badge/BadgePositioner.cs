using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// The <c>Positioner</c> part of a badge, Base Web's <c>StyledPositioner</c>: a box absolutely positioned over the anchor
/// by its <see cref="Top"/>, <see cref="Right"/>, <see cref="Bottom"/> and <see cref="Left"/>, moved across by
/// <see cref="TranslateX"/>, which its theme sets by the placement and the offsets; the <see cref="BadgeRoot"/> places
/// it. Its one child, the badge's own part, is at the start of its line: its top left (its top right right to left, which
/// Avalonia's mirror gives), at its own size.
/// </summary>
public class BadgePositioner : Decorator
{
    public static readonly StyledProperty<BadgeLength> TopProperty =
        AvaloniaProperty.Register<BadgePositioner, BadgeLength>(nameof(Top));

    public static readonly StyledProperty<BadgeLength> RightProperty =
        AvaloniaProperty.Register<BadgePositioner, BadgeLength>(nameof(Right));

    public static readonly StyledProperty<BadgeLength> BottomProperty =
        AvaloniaProperty.Register<BadgePositioner, BadgeLength>(nameof(Bottom));

    public static readonly StyledProperty<BadgeLength> LeftProperty =
        AvaloniaProperty.Register<BadgePositioner, BadgeLength>(nameof(Left));

    public static readonly StyledProperty<BadgeLength> TranslateXProperty =
        AvaloniaProperty.Register<BadgePositioner, BadgeLength>(nameof(TranslateX));

    /// <summary>CSS's <c>top</c>: from the anchor's top; a percentage of its height.</summary>
    public BadgeLength Top { get => GetValue(TopProperty); set => SetValue(TopProperty, value); }

    /// <summary>CSS's <c>right</c>: from the anchor's right; a percentage of its width.</summary>
    public BadgeLength Right { get => GetValue(RightProperty); set => SetValue(RightProperty, value); }

    /// <summary>CSS's <c>bottom</c>: from the anchor's bottom; a percentage of its height.</summary>
    public BadgeLength Bottom { get => GetValue(BottomProperty); set => SetValue(BottomProperty, value); }

    /// <summary>CSS's <c>left</c>: from the anchor's left; a percentage of its width.</summary>
    public BadgeLength Left { get => GetValue(LeftProperty); set => SetValue(LeftProperty, value); }

    /// <summary>CSS's <c>transform: translateX(…)</c>: moved across, a percentage of its own width. <c>auto</c> is none.</summary>
    public BadgeLength TranslateX { get => GetValue(TranslateXProperty); set => SetValue(TranslateXProperty, value); }

    /// <summary>A side or the translation moved: the Root places it again.</summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == TopProperty || p == RightProperty || p == BottomProperty || p == LeftProperty || p == TranslateXProperty)
            (this.GetVisualParent() as Layoutable)?.InvalidateArrange();
    }

    /// <summary>Its content at its own size, whatever room it is given: a part that doesn't wrap (CSS's shrink-to-fit).</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not { } child) return default;
        child.Measure(Size.Infinity);
        return child.DesiredSize;
    }

    /// <summary>Its content at the start of its line, at its own size: stretched between two sides, it doesn't stretch.</summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(Child.DesiredSize));
        return finalSize;
    }
}
