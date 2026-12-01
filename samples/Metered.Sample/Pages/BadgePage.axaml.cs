using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Media;
using Metered.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's Badge, NotificationCircle and HintDot, as their documentation and scenarios show them: inline badges, the
/// fourteen placements over a box, the offsets, notification circles with numbers and with the check icon, and hint dots
/// over buttons, over text and right to left.
/// </summary>
[SamplePage("Badge", Order = 181)]
public partial class BadgePage : UserControl
{
    /// <summary>Base Web's check icon (icon/check.js): its path in a 24 × 24 view box.</summary>
    public const string CheckPath = "M17.6 7.20006C18.0418 7.53143 18.1314 8.15823 17.8 8.60006L11.8 16.6001C11.6261 16.832 11.3601 16.977 11.0709 16.9975C10.7817 17.0181 10.4979 16.9122 10.2929 16.7072L7.29289 13.7072C6.90237 13.3166 6.90237 12.6835 7.29289 12.293C7.68342 11.9024 8.31658 11.9024 8.70711 12.293L10.8918 14.4777L16.2 7.40006C16.5314 6.95823 17.1582 6.86869 17.6 7.20006Z";

    public BadgePage()
    {
        InitializeComponent();
        foreach (var circle in Checks.Children.Concat(PlacedCircles.Children).OfType<NotificationCircle>()) circle.Content = CheckIcon();
    }

    /// <summary>
    /// Base Web's <c>&lt;Check /&gt;</c>: an Icon of the theme's scale600 (16px) square, its path filled in the text's colour
    /// (currentColor), here the part's foreground.
    /// </summary>
    public static Control CheckIcon()
    {
        var path = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(CheckPath) };
        path.Bind(Shape.FillProperty, new Binding(nameof(BadgeBox.Foreground)) { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor) { AncestorType = typeof(BadgeBox) } });
        var box = new Viewbox { Child = new Canvas { Width = 24, Height = 24, Children = { path } } };
        box.Bind(WidthProperty, box.GetResourceObservable("sizing.scale600"));
        box.Bind(HeightProperty, box.GetResourceObservable("sizing.scale600"));
        return box;
    }
}
