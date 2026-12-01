using Avalonia.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's Link, as its documentation and its scenario: the documentation's default (its yard's children and href),
/// link.scenario.tsx's plain and animated links in a font450 block, a visited link, and links whose text wraps.
/// </summary>
[SamplePage("Link", Order = 179)]
public partial class LinkPage : UserControl
{
    public LinkPage()
    {
        InitializeComponent();
    }
}
