using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's MaskedInput page: its place in the catalogue (its issue's number, 87, after Input and Textarea and before
/// FormControl), Metered's masked inputs throughout, each within a phone's width, the documentation's example and its
/// scenario as set, and the first one's value said under it as it is typed.
/// </summary>
public class MaskedInputPageTests
{
    [AvaloniaFact]
    public void The_MaskedInput_Page_Takes_Its_Issues_Number()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(MaskedInputPage));

        Assert.Equal("MaskedInput", entry.Title);
        Assert.Equal(87, typeof(MaskedInputPage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        Assert.True(titles.IndexOf("Textarea") < titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("FormControl"));
    }

    [AvaloniaFact]
    public void Every_Masked_Input_Fits_A_Phones_Width_And_Is_Set_As_The_Docs_Show()
    {
        var page = new MaskedInputPage();
        using var scene = new Scene(page);
        var inputs = page.GetVisualDescendants().OfType<MaskedInput>().ToList();

        Assert.Equal(8, inputs.Count);
        Assert.All(inputs, input =>
        {
            Assert.NotNull(input.Part(Input.RootPart));
            Assert.False(string.IsNullOrEmpty(input.Mask));
            Assert.True(input.TranslatePoint(new Point(input.Bounds.Width, 0), scene.Window)!.Value.X <= Scene.Width);
        });
        // The documentation's example (input/mask.tsx) and the scenario (input-mask.scenario.tsx).
        var phone = page.FindControl<MaskedInput>("Phone")!;
        Assert.Equal("(999) 999-9999", phone.Mask);
        Assert.Equal("Phone number", phone.PlaceholderText);
        Assert.Equal(MaskedInput.DefaultMaskChar, phone.MaskChar);
        Assert.Equal(MaskedInputOracle.Case("scenario").Initial.Value, page.FindControl<MaskedInput>("Date")!.Text);
        Assert.Null(page.FindControl<MaskedInput>("NoMaskChar")!.MaskChar);
        Assert.Equal(MaskedInputOracle.Case("always-show-mask").Initial.Value, page.FindControl<MaskedInput>("Always")!.Text);
        Assert.NotNull(page.FindControl<MaskedInput>("Time")!.FormatChars);
        Assert.True(page.FindControl<MaskedInput>("Clearable")!.Part(BaseInput.ClearIconPart) is Visual { IsEffectivelyVisible: true });
    }

    [AvaloniaFact]
    public void The_Phone_Numbers_Value_Is_Said_As_It_Is_Typed()
    {
        var page = new MaskedInputPage();
        using var scene = new Scene(page);
        var phone = page.FindControl<MaskedInput>("Phone")!;
        var state = page.FindControl<Avalonia.Controls.TextBlock>("State")!;
        Assert.Equal("Value: ", state.Text);

        phone.Focus();
        scene.Advance(20);
        foreach (var ch in MaskedInputOracle.Case("phone-typed").Steps[1].Text!)
        {
            scene.Window.KeyTextInput(ch.ToString());
            scene.Advance(20);
        }

        var typed = MaskedInputOracle.Case("phone-typed").Results[1].Value;
        Assert.Equal(typed, phone.Text);
        Assert.Equal("Value: " + typed, state.Text);
    }
}
