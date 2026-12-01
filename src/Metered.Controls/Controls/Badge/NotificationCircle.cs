using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>NotificationCircle</c> (baseui 18.2.0, <c>badge/notification-circle.js</c>): a circle with a number or an
/// icon (<see cref="Content"/>), a number over 9 shown as <c>9+</c>; placed over its <see cref="BadgeBase.Anchor"/> at the
/// top left or right (<see cref="Placement"/>: any other is placed as the top right is, though an offset still takes the
/// side the given placement names, as Base Web's does), or inline where it has none.
/// </summary>
/// <remarks>
/// Its part is Base Web's <c>StyledNotificationCircle</c>, under the override key <c>Badge</c>, its theme
/// <c>NotificationCircle.StyledBadge</c>.
/// </remarks>
public class NotificationCircle : BadgeBase
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<NotificationCircle, object?>(nameof(Content));

    public static readonly StyledProperty<BadgePlacement> PlacementProperty =
        AvaloniaProperty.Register<NotificationCircle, BadgePlacement>(nameof(Placement), BadgePlacement.TopRight);

    public NotificationCircle()
        : base("NotificationCircle")
    {
    }

    /// <summary>
    /// Base Web's <c>content</c>: a number or an icon. A number over 9 (any of .NET's number types; text is text, as
    /// JavaScript's <c>typeof content === 'number'</c>) is shown as <c>9+</c>.
    /// </summary>
    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }

    /// <summary>
    /// Base Web's <c>placement</c>: the top right by default; only the top left is placed elsewhere, but an offset takes the
    /// side the given placement names (<c>BottomLeft</c> with a horizontal offset sets <c>left</c> as well as the top
    /// right's <c>right</c>, and the Positioner stretches between them), as Base Web's does.
    /// </summary>
    public BadgePlacement Placement { get => GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }

    /// <summary>
    /// notification-circle.js's content: <c>typeof content === 'number' &amp;&amp; content &gt; 9</c> is <c>'9+'</c>; a boolean,
    /// as React renders it, nothing.
    /// </summary>
    public static IValueConverter ContentConverter { get; } = new FuncValueConverter<object?, object?>(Shown);

    internal static object? Shown(object? content) => content switch
    {
        bool => null,
        _ when BadgeBase.JsNumber(content) > 9 => "9+",
        _ => content,
    };

    private protected override BadgePlacement EffectivePlacement => Placement;

    private protected override bool Affects(AvaloniaProperty p) => p == PlacementProperty || base.Affects(p);
}
