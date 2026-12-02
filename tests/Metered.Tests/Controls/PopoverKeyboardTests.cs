using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// A text field in a popover on a phone (#208): the soft keyboard opened for it neither hides the popover nor takes its
/// focus, and the field is brought above the keyboard. Found on the Android emulator on the sample's Popover page: the
/// keyboard, padded under the page by <see cref="KeyboardInset"/>, put the anchor out of the page's view, so the popover
/// hid its body (#166), and the focus with it, and Android hid the keyboard, at every tap. A phone's browser keeps its
/// layout viewport when the keyboard opens and resizes only the visual viewport (CSS Viewport Module Level 1,
/// <c>interactive-widget</c>, <c>resizes-visual</c> its default), so popper.js's <c>hide</c> boundaries never shrink for
/// it, and it scrolls the focused field, part of the document, above the keyboard. Base Web has no value for this: what
/// each test expects is the scene's own geometry, the keyboard's rect against the page's. Avalonia's headless platform
/// has no input pane and no input method, so <see cref="FakeInputPane"/> stands for the keyboard, and the field's focus
/// for the input method's client (Avalonia gives Android the focused text box's).
/// </summary>
public class PopoverKeyboardTests
{
    /// <summary>A phone's keyboard 300 high at the foot of the scene's 844.</summary>
    private static readonly Rect Keyboard = new(0, Scene.Height - 300, Scene.Width, 300);

    /// <summary>The anchor's place in the page, and its size (<see cref="PopoverTests.Fixed"/>'s).</summary>
    private const double AnchorY = 1000, AnchorHeight = 40;

    private static Visual Body(Popover p) => (Visual)p.Part(Popover.BodyPart)!;

    private static bool Hidden(Popover p) => p.PopupHost!.IsOpen && !Body(p).IsVisible;

    /// <summary>
    /// A page that scrolls, in a <see cref="KeyboardInset"/> told of the keyboard by <paramref name="pane"/>, holding a
    /// popover placed beside its anchor (the sample's example's body is) whose content is an <see cref="Input"/>, scrolled so
    /// the anchor's top is at <paramref name="anchorTop"/> in the window, then opened (autoFocus on, unless
    /// <paramref name="autoFocus"/> says not).
    /// </summary>
    private static (Popover Popover, Input Input, ScrollViewer Page, Scene Scene) Open(FakeInputPane pane, double anchorTop, bool autoFocus = true,
        Func<ScrollViewer, Control>? round = null)
    {
        var (popover, _, _) = PopoverTests.Fixed(10, AnchorY, height: AnchorHeight);
        var input = new Input { Width = 200 };
        popover.Content = input;
        popover.Placement = PopoverPlacement.Right;
        popover.AutoFocus = autoFocus;
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { popover } } };
        var scene = PopoverTests.Show(new KeyboardInset { InputPane = pane, Child = round?.Invoke(page) ?? page });
        page.Offset = new Vector(0, AnchorY - anchorTop);
        PopoverTests.Settle(scene);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        return (popover, input, page, scene);
    }

    // The issue's case: the anchor low on the page, its popover's Input focused as it opens; the keyboard covers the anchor.
    [AvaloniaFact]
    public void The_Keyboard_Opened_For_A_Field_In_A_Popover_Leaves_It_Shown_And_Focused_Above_The_Keyboard()
    {
        var pane = new FakeInputPane { Docked = true };
        var (popover, input, _, scene) = Open(pane, anchorTop: Keyboard.Y + 100);
        using var _ = scene;
        Assert.True(input.IsFocused, "auto focus");
        Assert.True(PopoverTests.BoxOf(input, scene).Bottom > Keyboard.Y, "the scene doesn't test the bug: the field is above the keyboard already");

        pane.Open(Keyboard);
        PopoverTests.Settle(scene);

        Assert.False(Hidden(popover), "hidden as the keyboard opened");
        Assert.True(input.IsFocused, "the focus taken off the field");
        var box = PopoverTests.BoxOf(input, scene);
        Assert.True(box.Bottom <= Keyboard.Y, $"the field ends at {box.Bottom}, under the keyboard's top at {Keyboard.Y}");
        Assert.True(box.Top >= 0, $"the field starts at {box.Top}, above the window");

        // Typed into, and the keyboard closed (Back): still open and focused.
        scene.Window.KeyTextInput("typed");
        pane.Close(Keyboard);
        PopoverTests.Settle(scene);
        Assert.Equal("typed", input.Text);
        Assert.False(Hidden(popover));
        Assert.True(input.IsFocused);
    }

    // The view the out-of-view test reads is the page's as it is with no keyboard: an anchor under the keyboard, inside that,
    // is in view; one past it, out of view whatever the keyboard.
    [AvaloniaFact]
    public void An_Anchor_Under_The_Keyboard_Is_In_View_And_One_Past_The_Pages_Foot_Out_Of_It()
    {
        var pane = new FakeInputPane { Docked = true };
        var (popover, _, page, scene) = Open(pane, anchorTop: 100, autoFocus: false);
        using var _ = scene;
        pane.Open(Keyboard);
        PopoverTests.Settle(scene);
        var view = PopoverTests.BoxOf(page.GetVisualDescendants().OfType<ScrollContentPresenter>().First(), scene);
        Assert.Equal(Keyboard.Y, view.Bottom, 0.5);

        // Wholly below the cut view, under the keyboard, inside the page's whole view.
        page.Offset = new Vector(0, AnchorY - (Keyboard.Y + 100));
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover), "an anchor under the keyboard hidden");

        // Wholly below the page's whole view.
        page.Offset = new Vector(0, AnchorY - (Scene.Height + 10));
        PopoverTests.Settle(scene);
        Assert.True(Hidden(popover), "an anchor past the page's foot shown");

        // And above its top, as before.
        page.Offset = new Vector(0, AnchorY + AnchorHeight + 10);
        PopoverTests.Settle(scene);
        Assert.True(Hidden(popover), "an anchor above the page's top shown");
    }

    // Only the view the keyboard cut gets its inset back: a list of a fixed height at the page's top lost nothing to it, so an
    // anchor scrolled past its foot is out of view with the keyboard up as without.
    [AvaloniaFact]
    public void An_Anchor_Past_The_Foot_Of_A_List_The_Keyboard_Never_Cut_Stays_Out_Of_View()
    {
        var pane = new FakeInputPane { Docked = true };
        var (popover, _, _) = PopoverTests.Fixed(10, 400, height: AnchorHeight);
        popover.AutoFocus = false;
        var list = new ScrollViewer { Height = 200, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Content = new Panel { Height = 1000, Children = { popover } } };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { list } } };
        using var scene = PopoverTests.Show(new KeyboardInset { InputPane = pane, Child = page });
        list.Offset = new Vector(0, 300);
        PopoverTests.Settle(scene);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));

        // 100 below the list's foot: out of view.
        list.Offset = new Vector(0, 100);
        PopoverTests.Settle(scene);
        Assert.True(Hidden(popover), "the scene doesn't test the bug: shown with no keyboard");

        pane.Open(Keyboard);
        PopoverTests.Settle(scene);
        Assert.True(PopoverTests.BoxOf(list, scene).Bottom < Keyboard.Y, "the list reaches the keyboard");
        Assert.True(Hidden(popover), "shown as the keyboard opened, its anchor still past the list's foot");
    }

    // The keyboard cuts a page that ends above a footer, or has a padding, as much as one that ends at its foot: the footer
    // moves up with it, and the view ends above it. Its view is still tested as it was with no keyboard.
    [AvaloniaFact]
    public void A_Page_Above_A_Footer_And_Padded_Keeps_Its_Popover_Shown_And_Focused_As_The_Keyboard_Opens()
    {
        var pane = new FakeInputPane { Docked = true };
        var (popover, input, page, scene) = Open(pane, anchorTop: Keyboard.Y + 100, round: p =>
        {
            p.Padding = new Thickness(0, 0, 0, 12);
            var footer = new Border { Height = 56 };
            DockPanel.SetDock(footer, Avalonia.Controls.Dock.Bottom);
            return new DockPanel { Children = { footer, p } };
        });
        using var _ = scene;
        Assert.True(input.IsFocused, "auto focus");
        var before = PopoverTests.BoxOf(page.GetVisualDescendants().OfType<ScrollContentPresenter>().First(), scene);
        Assert.True(before.Bottom <= Scene.Height - 56 + 0.5, "the scene doesn't test the bug: the view ends at the decorator's foot");

        pane.Open(Keyboard);
        PopoverTests.Settle(scene);

        Assert.False(Hidden(popover), "hidden as the keyboard opened");
        Assert.True(input.IsFocused, "the focus taken off the field");
        Assert.True(PopoverTests.BoxOf(input, scene).Bottom <= Keyboard.Y, "the field under the keyboard");
    }

    // A list of a fixed height that happens to end where the keyboard's top comes lost nothing to the keyboard: an anchor
    // scrolled past its foot is out of view with the keyboard up as without.
    [AvaloniaFact]
    public void An_Anchor_Past_The_Foot_Of_A_List_Ending_At_The_Keyboards_Top_Stays_Out_Of_View()
    {
        var pane = new FakeInputPane { Docked = true };
        var (popover, _, _) = PopoverTests.Fixed(10, 400, height: AnchorHeight);
        popover.AutoFocus = false;
        var list = new ScrollViewer { Height = Keyboard.Y - 300, Margin = new Thickness(0, 300, 0, 0),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, Content = new Panel { Height = 1000, Children = { popover } } };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { list } } };
        using var scene = PopoverTests.Show(new KeyboardInset { InputPane = pane, Child = page });
        list.Offset = new Vector(0, 300);
        PopoverTests.Settle(scene);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        list.Offset = new Vector(0, 400 - (Keyboard.Y - 300) - 100 + 0);
        PopoverTests.Settle(scene);
        Assert.True(Hidden(popover), "the scene doesn't test the bug: shown with no keyboard");

        pane.Open(Keyboard);
        PopoverTests.Settle(scene);
        Assert.Equal(Keyboard.Y, PopoverTests.BoxOf(list, scene).Bottom, 0.5);
        Assert.True(Hidden(popover), "shown as the keyboard opened, its anchor still past the list's foot");
    }

    // Opened with the keyboard already up, no height kept: the view that ends at the foot of the room above the keyboard
    // (the page) gets the inset back, so an anchor under the keyboard is in view; a list of a fixed height near the top
    // doesn't, so an anchor past its foot is out of view.
    [AvaloniaFact]
    public void Opened_With_The_Keyboard_Up_Only_The_View_At_The_Rooms_Foot_Gets_The_Inset_Back()
    {
        var pane = new FakeInputPane { Docked = true };
        var (low, _, _) = PopoverTests.Fixed(10, AnchorY, height: AnchorHeight);
        var (listed, _, _) = PopoverTests.Fixed(10, 400, height: AnchorHeight);
        low.AutoFocus = listed.AutoFocus = false;
        // At the window's top once the page is scrolled to put the low anchor under the keyboard.
        var list = new ScrollViewer { Height = 200, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Margin = new Thickness(0, AnchorY - (Keyboard.Y + 100), 0, 0), Content = new Panel { Height = 1000, Children = { listed } } };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { list, low } } };
        using var scene = PopoverTests.Show(new KeyboardInset { InputPane = pane, Child = page });
        pane.Open(Keyboard);
        PopoverTests.Settle(scene);
        page.Offset = new Vector(0, AnchorY - (Keyboard.Y + 100));
        list.Offset = new Vector(0, 100);
        PopoverTests.Settle(scene);

        low.IsOpen = true;
        listed.IsOpen = true;
        PopoverTests.Settle(scene);

        Assert.Equal(0, PopoverTests.BoxOf(list, scene).Top, 0.5);
        Assert.Equal(200, PopoverTests.BoxOf(list, scene).Bottom, 0.5);
        Assert.False(Hidden(low), "an anchor under the keyboard hidden");
        Assert.True(Hidden(listed), "an anchor past the list's foot shown");
    }
}
