using Avalonia.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's Tag, as its documentation's examples show it: basic, the supported kinds, hierarchy, sizes, closeable and
/// clickable or not, disabled, a custom colour, no margin; and the start enhancer of its scenario.
/// </summary>
[SamplePage("Tag", Order = 180)]
public partial class TagPage : UserControl
{
    public TagPage()
    {
        InitializeComponent();
    }
}
