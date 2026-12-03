using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using Metered.Tests.Controls;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's PhoneInput page: its place in the catalogue (its issue's number, 89, after FormControl and before Select),
/// Metered's phone inputs throughout, each within a phone's width, and its examples' props.
/// </summary>
public class PhoneInputPageTests
{
    [AvaloniaFact]
    public void The_PhoneInput_Page_Takes_Its_Issues_Number()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(PhoneInputPage));
        Assert.Equal("PhoneInput", entry.Title);
        Assert.Equal(89, typeof(PhoneInputPage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        Assert.True(titles.IndexOf("FormControl") < titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("Select"));
    }

    [AvaloniaFact]
    public void Every_Phone_Input_On_The_Page_Is_Metereds_And_Fits_A_Phones_Width()
    {
        var page = new PhoneInputPage();
        using var scene = SelectKit.Show(page);
        var phones = page.GetVisualDescendants().OfType<PhoneInput>().ToList();
        Assert.Equal(11, phones.Count);
        Assert.All(phones, phone =>
        {
            Assert.NotNull(phone.CountrySelect);
            Assert.NotNull(phone.PhoneTextInput);
            Assert.True(phone.Bounds.Width > 0);
            Assert.True(phone.TranslatePoint(new Point(phone.Bounds.Width, 0), scene.Window)!.Value.X <= Scene.Width);
        });
    }

    [AvaloniaFact]
    public void Its_Examples_Are_As_Described()
    {
        var page = new PhoneInputPage();
        using var scene = SelectKit.Show(page);
        PhoneInput P(string name) => page.FindControl<PhoneInput>(name)!;

        Assert.Equal("US", P("Basic").Country.Id);
        Assert.Equal(("GB", "7700 900123"), (P("Chosen").Country.Id, P("Chosen").Text));
        Assert.Equal([InputSize.Mini, InputSize.Compact, InputSize.Default, InputSize.Large], new[] { "Mini", "Compact", "Default", "Large" }.Select(n => P(n).Size));
        Assert.Equal(PhoneInputPage.LiteCountries, P("Lite").CountrySelect!.Options!.Cast<PhoneInputCountry>().Select(c => c.Id));
        Assert.Single(P("Images").ValueFlag.GetVisualDescendants().OfType<Flag>());
        Assert.True(P("Positive").Positive);
        Assert.True(P("Error").Error);
        Assert.False(P("Disabled").IsEffectivelyEnabled);
    }
}
