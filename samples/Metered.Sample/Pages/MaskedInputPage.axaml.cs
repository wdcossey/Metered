using Avalonia.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's MaskedInput, as its documentation's example (a phone number, its value said under it as it is typed) with
/// the documentation's accessibility note, its scenario's date, and react-input-mask's other rules: a mask character of its
/// own, none, a mask always shown, letters, rules of its own (a time of day: its first digit 0 to 2, its minutes' first 0 to
/// 5), and a clearable one.
/// </summary>
[SamplePage("MaskedInput", Order = 87)]
public partial class MaskedInputPage : UserControl
{
    public MaskedInputPage()
    {
        InitializeComponent();
        Time.FormatChars = new Dictionary<char, string> { ['#'] = "[0-2]", ['9'] = "[0-9]", ['5'] = "[0-5]" };
        Say();
        Phone.TextChanged += (_, _) => Say();
    }

    private void Say() => State.Text = "Value: " + Phone.Text;
}
