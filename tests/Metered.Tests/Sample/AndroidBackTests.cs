using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using Metered.Tests.Controls;
using MeteredButton = Metered.Controls.Button;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's shell on Android (#191), where one Back is an Escape key down and up and then the back request
/// (<see cref="ShellFrames.AndroidBack"/>, from Avalonia 12.1.4's Android backend, named there): the three pages it was
/// found on, the Popover page's click example, the Menu page's Open Recent child and the Select page's basic dropdown, each
/// closed alone by one Back, the shell staying on its page, and the second Back leaving it. The headless platform isn't
/// Android: <see cref="AndroidBackKey.Fake"/> makes the window's keys read as Android's.
/// </summary>
public class AndroidBackTests
{
    private static (SampleShell Shell, Scene Scene) Open(string title)
    {
        // No cost footer over the page's foot, where a control is brought into view.
        var shell = new SampleShell { Report = _ => { }, ShowsCost = false };
        var scene = PopoverTests.Show(shell);
        AndroidBackKey.Fake(scene.Window, true);
        shell.Open(title);
        ShellFrames.Draw();
        PopoverTests.Settle(scene);
        return (shell, scene);
    }

    [AvaloniaFact]
    public void Back_Closes_The_Popover_Pages_Click_Example_And_Stays_Then_Goes_Back()
    {
        var (shell, scene) = Open("Popover");
        using var _s = scene;
        var page = Assert.IsType<PopoverPage>(shell.Shown);
        var open = (MeteredButton)page.Click.Anchor!;
        MenuTests.Tap(scene, scene.CentreOf(open));
        PopoverTests.Settle(scene);
        Assert.True(page.Click.IsOpen);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(page.Click.IsOpen);
        Assert.True(shell.IsShowingPage);

        PopoverTests.Settle(scene, 60);
        // The always-open example (DismissOnEsc false) is passed over, as before.
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(shell.IsShowingPage);
    }

    [AvaloniaFact]
    public void Back_Closes_The_Menu_Pages_Child_Menu_And_Stays_Then_Goes_Back()
    {
        var (shell, scene) = Open("Menu");
        using var _s = scene;
        var page = Assert.IsType<MenuPage>(shell.Shown);
        var option = page.Child.OptionAt(4)!;
        option.BringIntoView();
        scene.Pump();
        MenuTests.Tap(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);
        Assert.True(option.ChildMenuPopover!.IsOpen);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(option.ChildMenuPopover!.IsOpen);
        Assert.Equal(-1, page.Child.HighlightedIndex);
        Assert.True(shell.IsShowingPage);

        PopoverTests.Settle(scene);
        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(shell.IsShowingPage);
    }

    [AvaloniaFact]
    public void Back_Closes_The_Select_Pages_Dropdown_And_Stays_Then_Goes_Back()
    {
        var (shell, scene) = Open("Select");
        using var _s = scene;
        var page = Assert.IsType<SelectPage>(shell.Shown);
        SelectKit.Tap(scene, SelectKit.ControlPoint(scene, page.Basic));
        PopoverTests.Settle(scene);
        Assert.True(page.Basic.IsOpen);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(page.Basic.IsOpen);
        Assert.True(shell.IsShowingPage);

        PopoverTests.Settle(scene);
        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(shell.IsShowingPage);
    }
}
