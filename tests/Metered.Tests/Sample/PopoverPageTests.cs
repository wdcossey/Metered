using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using Metered.Tests.Controls;
using MeteredButton = Metered.Controls.Button;

namespace Metered.Tests.Sample;

/// <summary>
/// The sample's Popover page: its place in the catalogue (its issue's number, 106, after FormControl and before the
/// theme), the documentation's examples as set; a finger's tap opening a popover and its tap outside closing it; a tap
/// toggling the hover example (#123); the dismiss example closed from its content and by nothing else; each placement;
/// in the shell, Back closing the open popovers Escape would close before it goes back (#123); the text field example,
/// low on the page, its Input focused as it opens and both fields typed into with it open, closed by a tap or a click
/// outside (#199).
/// </summary>
public class PopoverPageTests
{
    private static Scene Show(PopoverPage page) => PopoverTests.Show(page);

    private static void Tap(Scene scene, Point at)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
    }

    private static void Into(Scene scene, Control control)
    {
        control.BringIntoView();
        scene.Pump();
    }

    [AvaloniaFact]
    public void The_Popover_Page_Takes_Its_Issues_Number_After_FormControl()
    {
        var titles = SampleShell.Pages.Select(page => page.Title).ToList();
        var entry = Assert.Single(SampleShell.Pages, page => page.Type == typeof(PopoverPage));
        Assert.Equal("Popover", entry.Title);
        Assert.Equal(106, typeof(PopoverPage).GetCustomAttributes(typeof(SamplePageAttribute), false).Cast<SamplePageAttribute>().Single().Order);
        // Select (97) came between them after (#97).
        Assert.Equal(titles.IndexOf("Select") + 1, titles.IndexOf(entry.Title));
        Assert.True(titles.IndexOf(entry.Title) < titles.IndexOf("Theme"));
    }

    [AvaloniaFact]
    public void The_Examples_Are_As_Base_Webs_Documentation_Sets_Them()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        PopoverTests.Settle(scene);
        var popovers = page.GetVisualDescendants().OfType<Popover>().ToList();
        // stateless, stateful-click, with-arrow, stateful-hover, dismiss, the 13 placements, Metered's text field (#199),
        // overrides.
        Assert.Equal(20, popovers.Count);
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(page.Overridden.IsOpen);
        Assert.True(page.Arrow.ShowArrow);
        Assert.Equal(PopoverTriggerType.Hover, page.Hover.TriggerType);
        Assert.False(page.Dismiss.DismissOnEsc);
        Assert.False(page.Dismiss.DismissOnClickOutside);
        Assert.Equal(Enum.GetValues<PopoverPlacement>(), page.Placements.Children.OfType<Popover>().Select(p => p.Placement));
        Assert.Equal(3, page.Overridden.Overrides!.Count);
    }

    [AvaloniaFact]
    public void A_Tap_Opens_The_Click_Example_And_A_Tap_Outside_Closes_It()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        var open = (MeteredButton)page.Click.Anchor!;
        PopoverTests.Settle(scene);
        // The always-open example's body covers none of it.
        Assert.True(Layers.IsWithin(scene.Window.GetVisualAt(scene.CentreOf(open)), open));
        Tap(scene, scene.CentreOf(open));
        PopoverTests.Settle(scene);
        Assert.True(page.Click.IsOpen);
        Tap(scene, new Point(370, 830));
        Assert.False(page.Click.IsOpen);
    }

    // A finger never hovers: a tap on the hover example's anchor toggles it (#123).
    [AvaloniaFact]
    public void A_Tap_Toggles_The_Hover_Example()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        var anchor = (Control)page.Hover.Anchor!;
        Into(scene, anchor);
        PopoverTests.Settle(scene);
        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene);
        Assert.True(page.Hover.IsOpen);
        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene, 60);
        Assert.False(page.Hover.IsOpen);
    }

    // Back closes the top popover that Escape would close, and the shell stays on the page: the overrides example, open
    // from the start, then one a tap opened; the always-open example (DismissOnEsc false) is passed over, and the shell
    // goes back (#123).
    [AvaloniaFact]
    public void Back_Closes_The_Open_Popovers_Escape_Would_Close_Before_The_Shell_Goes_Back()
    {
        var shell = new SampleShell { Report = _ => { } };
        using var scene = PopoverTests.Show(shell);
        shell.Open("Popover");
        ShellFrames.Draw();
        var page = Assert.IsType<PopoverPage>(shell.Shown);
        PopoverTests.Settle(scene);
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(page.Overridden.IsOpen);
        // The overrides example's anchor is below the page's view: hidden (#166), it is passed over, so it is brought
        // into view first.
        var scroller = page.GetVisualDescendants().OfType<ScrollViewer>().First();
        ((Control)page.Overridden.Anchor!).BringIntoView();
        PopoverTests.Settle(scene);
        Assert.True(scroller.Offset.Y > 0);
        Assert.True(ShellFrames.Back(scene.Window));
        Assert.False(page.Overridden.IsOpen);
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(shell.IsShowingPage);
        scroller.Offset = default;
        PopoverTests.Settle(scene);

        var open = (MeteredButton)page.Click.Anchor!;
        Tap(scene, scene.CentreOf(open));
        PopoverTests.Settle(scene);
        Assert.True(page.Click.IsOpen);
        Assert.True(ShellFrames.Back(scene.Window));
        Assert.False(page.Click.IsOpen);
        Assert.True(shell.IsShowingPage);

        PopoverTests.Settle(scene, 60);
        Assert.True(ShellFrames.Back(scene.Window));
        Assert.False(shell.IsShowingPage);
    }

    // #195: the overrides example, open from the start (overrides.tsx's initialState) with its anchor below the page's
    // view, is hidden (#166) until the page's end brings its anchor in, then shown beside it and drawn in its override's
    // fill, Base Web's colors.warning; nothing pressed meanwhile.
    [AvaloniaFact]
    public void The_Overrides_Example_Open_From_The_Start_Is_Drawn_When_Its_Anchor_Scrolls_In()
    {
        var (shell, page, scene) = InShell();
        using var _ = scene;
        var scroller = page.GetVisualDescendants().OfType<ScrollViewer>().First();
        var view = PopoverTests.BoxOf(page.GetVisualDescendants().OfType<ScrollContentPresenter>().First(), scene);
        var anchor = (Visual)page.Overridden.Anchor!;
        var body = (Visual)page.Overridden.Part(Popover.BodyPart)!;
        Assert.True(PopoverTests.BoxOf(anchor, scene).Top > view.Bottom);
        Assert.True(page.Overridden.IsOpen);
        Assert.False(body.IsEffectivelyVisible);

        scroller.Offset = new Vector(0, scroller.Extent.Height - scroller.Viewport.Height);
        PopoverTests.Settle(scene, 400);
        var a = PopoverTests.BoxOf(anchor, scene);
        Assert.True(a.Top >= view.Top && a.Bottom <= view.Bottom, $"the anchor {a} in the view {view}");
        Assert.True(page.Overridden.IsOpen);
        Assert.True(body.IsEffectivelyVisible);
        var b = PopoverTests.BoxOf(body, scene);
        Assert.True(b.Bottom <= a.Top || b.Top >= a.Bottom, $"the body {b} beside its anchor {a}");
        Assert.True(view.Contains(b), $"the body {b} in the view {view}");
        Assert.True(scene.Window.TryFindResource("colors.warning", scene.Window.ActualThemeVariant, out var warning));
        // Inside its top edge, clear of its rounded corner and of its text.
        Assert.Equal(((ISolidColorBrush)warning!).Color, Frames.PixelAt(scene.Capture(), (int)b.X + 8, (int)b.Y + 2));
        Assert.True(shell.IsShowingPage);
    }

    // #195: a press anywhere outside the overrides example, its layer the top one with a click handler (it is mounted after
    // the always-open example), closes it, hidden or not (known difference 3: a hidden popover keeps its layer), as Base
    // Web's layers-manager.js gives a mousedown to the top layer and its popover closes on a click outside: a press on the
    // shell's footer, which hides it, is one. The real-window run pressed the footer first, so the example was closed by
    // the time its anchor came into view.
    [AvaloniaFact]
    public void A_Press_On_The_Footer_Is_A_Press_Outside_And_Closes_The_Overrides_Example()
    {
        var (shell, page, scene) = InShell();
        using var _ = scene;
        // A Debug build shows the page's cost there; a test shows one in any build.
        shell.ShowCost("Popover: 97 ms, 314 elements, 6 rules (6), layout 43.1, render 0.9");
        PopoverTests.Settle(scene);
        var footer = ShellFrames.InShell<Border>(shell, "Footer");
        Assert.True(footer.IsVisible);
        Assert.False(((Visual)page.Overridden.Part(Popover.BodyPart)!).IsEffectivelyVisible);
        scene.Click(footer);
        PopoverTests.Settle(scene);
        Assert.False(footer.IsVisible);
        Assert.False(page.Overridden.IsOpen);
        // The always-open example (dismissOnClickOutside false in Metered's sample, Base Web's stateless.tsx has no
        // onClickOutside) and the shell stay.
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(shell.IsShowingPage);
    }

    // #195: so is a finger's tap on another popover's anchor, which opens that one: the overrides example, its layer on top,
    // is closed by it first, as Base Web's layers-manager.js gives the mousedown to the top layer. The Android emulator's
    // Popover page showed it: another example opened by a tap, and no overrides body at the page's end.
    [AvaloniaFact]
    public void A_Tap_On_Another_Popovers_Anchor_Closes_The_Overrides_Example()
    {
        var (shell, page, scene) = InShell();
        using var _ = scene;
        Assert.True(page.Overridden.IsOpen);
        Tap(scene, scene.CentreOf((Visual)page.Click.Anchor!));
        PopoverTests.Settle(scene);
        Assert.True(page.Click.IsOpen);
        Assert.False(page.Overridden.IsOpen);
        Assert.True(page.AlwaysOpen.IsOpen);
        Assert.True(shell.IsShowingPage);
    }

    /// <summary>The Popover page opened in the sample's shell, the page at its top.</summary>
    private static (SampleShell Shell, PopoverPage Page, Scene Scene) InShell()
    {
        var shell = new SampleShell { Report = _ => { } };
        var scene = PopoverTests.Show(shell);
        shell.Open("Popover");
        ShellFrames.Draw();
        PopoverTests.Settle(scene);
        return (shell, Assert.IsType<PopoverPage>(shell.Shown), scene);
    }

    [AvaloniaFact]
    public void The_Dismiss_Example_Is_Closed_By_Its_Content_Alone()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        var anchor = (MeteredButton)page.Dismiss.Anchor!;
        Into(scene, anchor);
        scene.Click(anchor);
        PopoverTests.Settle(scene);
        Assert.True(page.Dismiss.IsOpen);
        scene.Key(Key.Escape);
        scene.Window.MouseDown(new Point(370, 830), MouseButton.Left);
        scene.Window.MouseUp(new Point(370, 830), MouseButton.Left);
        scene.Pump();
        Assert.True(page.Dismiss.IsOpen);
        var dismiss = ((Control)page.Dismiss.Part(Popover.InnerPart)!).GetVisualDescendants().OfType<MeteredButton>().Single();
        Assert.Equal("Dismiss", dismiss.Content);
        scene.Click(dismiss);
        Assert.False(page.Dismiss.IsOpen);
    }

    [AvaloniaFact]
    public void Each_Placement_Opens_On_Its_Side_Or_Flipped()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        foreach (var popover in page.Placements.Children.OfType<Popover>().Where(p => p.Placement != PopoverPlacement.Auto))
        {
            var anchor = (MeteredButton)popover.Anchor!;
            Into(scene, anchor);
            scene.Click(anchor);
            PopoverTests.Settle(scene, 150);
            Assert.True(popover.IsOpen, $"{popover.Placement}");
            // Where it says, or flipped to the other side where a phone's width has no room (popper.js's flip).
            var asked = Tether.SideOf(popover.Placement);
            var got = Tether.SideOf(popover.ActualPlacement);
            Assert.True(got == asked || (int)got == ((int)asked + 2) % 4, $"{popover.Placement} shown {popover.ActualPlacement}");
            Assert.Equal(popover.Placement.ToString()[asked.ToString().Length..], popover.ActualPlacement.ToString()[got.ToString().Length..]);
            scene.Click(anchor);
            PopoverTests.Settle(scene, 60);
            Assert.False(popover.IsOpen, $"{popover.Placement}");
        }
    }

    // #199: Metered's own example, a click popover with an Input and a Textarea in it, for a phone's soft keyboard over an
    // open popover. In the shell, scrolled to the page's end, its anchor is in the screen's lower half, where a keyboard
    // comes up, and the open overrides example's body, above its own anchor there, covers none of it; a tap opens it with
    // its Input focused, and Back closes it with the Input focused, the shell staying on the page (#123), and so does
    // Android's Back, its Escape key first (#191). With
    // METERED_FRAMES naming a folder, it is drawn open there: popover-text-field.png.
    [AvaloniaFact]
    public void The_Text_Field_Example_Sits_Low_On_The_Page()
    {
        var shell = new SampleShell { Report = _ => { }, ShowsCost = false };
        using var scene = PopoverTests.Show(shell);
        shell.Open("Popover");
        ShellFrames.Draw();
        var page = Assert.IsType<PopoverPage>(shell.Shown);
        var anchor = (MeteredButton)page.TextField.Anchor!;
        var scroller = page.GetVisualDescendants().OfType<ScrollViewer>().First();
        PopoverTests.Settle(scene);
        scroller.Offset = new Vector(0, scroller.Extent.Height - scroller.Viewport.Height);
        PopoverTests.Settle(scene);
        Assert.True(scroller.Offset.Y > 0);
        Assert.True(scene.CentreOf(anchor).Y > scene.Window.Bounds.Height / 2, $"{scene.CentreOf(anchor).Y}");
        Assert.True(page.Overridden.IsOpen);
        Assert.True(Layers.IsWithin(scene.Window.GetVisualAt(scene.CentreOf(anchor)), anchor));

        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene);
        Assert.True(page.TextField.IsOpen);
        var inner = (Control)page.TextField.Part(Popover.InnerPart)!;
        Assert.Same(page.TextFieldInput, inner.GetVisualDescendants().OfType<Input>().Single());
        Assert.Same(page.TextFieldTextarea, inner.GetVisualDescendants().OfType<Textarea>().Single());
        Assert.True(page.TextFieldInput.IsFocused);

        if (Environment.GetEnvironmentVariable(ButtonFrames.Variable) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            scene.Capture().Save(Path.Combine(folder, "popover-text-field.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        }

        Assert.True(ShellFrames.Back(scene.Window));
        Assert.False(page.TextField.IsOpen);
        Assert.True(shell.IsShowingPage);

        // Android's one Back (#191), an Escape key down and up and then the back request, with the Input focused and
        // typed into: it closes the popover alone, the text kept, the shell staying on its page.
        PopoverTests.Settle(scene, 60);
        AndroidBackKey.Fake(scene.Window, true);
        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene);
        Assert.True(page.TextField.IsOpen);
        Assert.True(page.TextFieldInput.IsFocused);
        scene.Window.KeyTextInput("typed");
        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(page.TextField.IsOpen);
        Assert.Equal("typed", page.TextFieldInput.Text);
        Assert.True(shell.IsShowingPage);
    }

    // A finger's tap opens it and its Input takes the focus (autoFocus); typing, a tap on the Textarea and typing there,
    // Enter among it, leave it open; a tap outside closes it.
    [AvaloniaFact]
    public void A_Tap_Opens_The_Text_Field_Example_Focused_And_It_Stays_Open_While_Typed_In()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        var anchor = (MeteredButton)page.TextField.Anchor!;
        Into(scene, anchor);
        PopoverTests.Settle(scene);
        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene);
        Assert.True(page.TextField.IsOpen);
        Assert.True(page.TextFieldInput.IsFocused);

        foreach (var ch in "hello") scene.Window.KeyTextInput(ch.ToString());
        scene.Key(Key.Back);
        PopoverTests.Settle(scene);
        Assert.Equal("hell", page.TextFieldInput.Text);
        Assert.True(page.TextField.IsOpen);

        Tap(scene, scene.CentreOf(page.TextFieldTextarea));
        PopoverTests.Settle(scene);
        Assert.True(page.TextField.IsOpen);
        Assert.True(page.TextFieldTextarea.IsFocused);
        scene.Window.KeyTextInput("one");
        scene.Key(Key.Enter);
        scene.Window.KeyTextInput("two");
        PopoverTests.Settle(scene);
        Assert.Equal("one" + page.TextFieldTextarea.NewLine + "two", page.TextFieldTextarea.Text);
        Assert.True(page.TextField.IsOpen);

        Tap(scene, new Point(370, 830));
        PopoverTests.Settle(scene, 60);
        Assert.False(page.TextField.IsOpen);
    }

    // The same by mouse and keys: a click opens it with its Input focused, typing leaves it open, a click outside closes it.
    [AvaloniaFact]
    public void A_Click_Opens_The_Text_Field_Example_Focused_And_A_Click_Outside_Closes_It()
    {
        var page = new PopoverPage();
        using var scene = Show(page);
        var anchor = (MeteredButton)page.TextField.Anchor!;
        Into(scene, anchor);
        PopoverTests.Settle(scene);
        scene.Click(anchor);
        PopoverTests.Settle(scene);
        Assert.True(page.TextField.IsOpen);
        Assert.True(page.TextFieldInput.IsFocused);
        scene.Window.KeyTextInput("typed");
        PopoverTests.Settle(scene);
        Assert.Equal("typed", page.TextFieldInput.Text);
        Assert.True(page.TextField.IsOpen);
        scene.Window.MouseDown(new Point(370, 830), MouseButton.Left);
        scene.Window.MouseUp(new Point(370, 830), MouseButton.Left);
        PopoverTests.Settle(scene, 60);
        Assert.False(page.TextField.IsOpen);
    }
}
