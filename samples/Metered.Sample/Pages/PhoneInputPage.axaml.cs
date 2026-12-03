using Avalonia.Controls;
using Avalonia.Styling;
using Metered.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's PhoneInput: the stateful phone input, a country and a number, its sizes, PhoneInputLite's countries, the
/// flag's picture by Base Web's StyledFlag, and its states.
/// </summary>
[SamplePage("PhoneInput", Order = 89)]
public partial class PhoneInputPage : UserControl
{
    /// <summary>The "Some countries" example's countries, by ISO code.</summary>
    public static readonly string[] LiteCountries = ["CA", "FR", "DE", "IN", "JP", "GB", "US"];

    public PhoneInputPage()
    {
        InitializeComponent();
        Lite.Countries = [.. LiteCountries.Select(id => PhoneInputCountries.Get(id)!)];
        Lite.Country = PhoneInputCountries.Get("CA")!;
        Images.AttachedToVisualTree += (_, _) =>
        {
            if (Images.Overrides is null && Images.TryFindResource(StyledFlag, Images.ActualThemeVariant, out var theme) && theme is ControlTheme flag)
            {
                Images.Overrides = [new Override { Part = PhoneInput.FlagContainerPart, Component = flag }];
            }
        };
    }

    /// <summary>The theme of Base Web's StyledFlag as the FlagContainer's component.</summary>
    public const string StyledFlag = "PhoneInput.StyledFlag";
}
