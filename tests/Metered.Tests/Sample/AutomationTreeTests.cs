using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Sample.Pages;
using Metered.Tests.Controls;

namespace Metered.Tests.Sample;

/// <summary>
/// Each page's UI Automation tree holds together as Windows' UI Automation walks it (#169): every peer's parent is the
/// peer that lists it among its children, and from every peer its parents lead to the window's, the fragment root.
/// Avalonia's Windows provider (Avalonia.Win32.Automation's <c>AutomationNode</c>, 12.1.4) answers a next or previous
/// sibling from the parent's children, and the fragment root by following <c>GetParent</c> to the root's peer; a peer
/// whose parent doesn't list it, or whose parents stop short of the window, fails UI Automation's whole-tree search
/// (<c>FindAll</c>) with E_FAIL, as the Menu page's did in the real-window run. Not Base Web's: the platform's contract,
/// checked on each page's own tree. One exception, Avalonia's own: an overlay popup's host (an <c>OverlayPopupHost</c>, a popup
/// drawn in the window, as every Popover's is on every platform, and every popup is in the headless window and on a phone)
/// is listed both by its <c>Popup</c>, its parent, and by the window's overlay layer, its visual parent
/// (docs/avalonia-issues.md §4); a desktop window's other popups (Avalonia's own menus) are windows of their own, and
/// listed once.
/// </summary>
public class AutomationTreeTests
{
    public static TheoryData<string> Pages() => new(SampleShell.Pages.Select(page => page.Title));

    [AvaloniaTheory]
    [MemberData(nameof(Pages))]
    public void Each_Peers_Parent_Lists_It_And_Its_Parents_Reach_The_Window(string title)
    {
        var page = SampleShell.Pages.Single(p => p.Title == title).Create();
        using var scene = PopoverTests.Show(page);
        scene.Pump();
        AssertHoldsTogether(scene.Window);
    }

    // A hit test hands UI Automation the peer of the control under the point (Avalonia's WindowBaseAutomationPeer.GetPeerFromPoint,
    // 12.1.4), and Windows finds its fragment root by following GetParent: the peer of every control shown in the window as the
    // page opens, listed or not (a part kept out of the control view, a tag's aria-hidden action), reaches the window's. Popups
    // closed as the page opens aren't visited here.
    [AvaloniaTheory]
    [MemberData(nameof(Pages))]
    public void Every_Controls_Peer_As_A_Hit_Test_Gives_It_Reaches_The_Window(string title)
    {
        var page = SampleShell.Pages.Single(p => p.Title == title).Create();
        using var scene = PopoverTests.Show(page);
        scene.Pump();
        AssertEveryShownControlReachesTheWindow(scene.Window);
    }

    // #195: the Popover page in the shell, as the real-window run had it. The always-open example's anchor scrolled wholly
    // out of the page's view and back, and the page's end bringing the overrides example's anchor in (open from the start,
    // hidden until then): at each step the tree holds together, before and after a walk. A popover hidden is its body, not
    // its popup's host: a host hidden after the overlay layer has listed it loses its parent, and Windows' whole-tree
    // search fails (docs/avalonia-issues.md §7). The real-window run's raw-view FindAll failed here.
    [AvaloniaFact]
    public void The_Popover_Pages_Tree_Holds_Together_As_Its_Popovers_Are_Hidden_And_Shown()
    {
        var shell = new SampleShell { Report = _ => { } };
        using var scene = PopoverTests.Show(shell);
        shell.Open("Popover");
        ShellFrames.Draw();
        var page = Assert.IsType<PopoverPage>(shell.Shown);
        PopoverTests.Settle(scene);
        var scroller = page.GetVisualDescendants().OfType<ScrollViewer>().First();
        var view = page.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
        Rect Box(Visual v) => new(v.TranslatePoint(default, scene.Window)!.Value, v.Bounds.Size);
        var always = (Control)page.AlwaysOpen.Anchor!;
        var overrides = (Control)page.Overridden.Anchor!;
        Assert.True(Box(overrides).Top > Box(view).Bottom, "the overrides example's anchor starts below the view");
        AssertHoldsTogether(scene.Window);

        void Step(Vector offset)
        {
            scroller.Offset = offset;
            PopoverTests.Settle(scene, 400);
            AssertEveryShownControlReachesTheWindow(scene.Window);
            AssertHoldsTogether(scene.Window);
        }

        // The always-open example's anchor wholly above the view, then back; then the page's end.
        Step(new Vector(0, Box(always).Bottom - Box(view).Top + 8));
        Assert.True(Box(always).Bottom < Box(view).Top);
        Step(default);
        Step(new Vector(0, scroller.Extent.Height - scroller.Viewport.Height));
        Assert.True(Box(overrides).Bottom <= Box(view).Bottom && Box(overrides).Top >= Box(view).Top, "the overrides example's anchor is in view");
        Assert.True(page.Overridden.IsOpen);
        Assert.True(((Visual)page.Overridden.Part(Popover.BodyPart)!).IsEffectivelyVisible);
    }

    // #206: a part hidden while UI Automation reads its parent's children, then shown again, is unlisted and unparented by
    // that reading, and Avalonia 12.1.4 sets its parent back only when the parent's peer reads its children again
    // (docs/avalonia-issues.md §7). Each part below is shown, walked, hidden, walked (its parent reads its children without
    // it), and shown again: then every shown control's parents reach the window with nothing walked first, as a hit test
    // or the focus finds them, and the tree holds together.

    [AvaloniaFact]
    public void Inputs_Clear_Icon_Shown_Again_Reaches_The_Window()
    {
        var input = new Input { Clearable = true, Text = "a" };
        using var scene = PopoverTests.Show(Wrap(input));
        AssertShownAgainReachesTheWindow(scene,
            () => [input.Part(BaseInput.ClearIconContainerPart), input.Part(BaseInput.ClearIconPart)],
            hide: () => input.Text = "", show: () => input.Text = "a");
    }

    [AvaloniaFact]
    public void Inputs_Mask_Toggle_Shown_Again_Reaches_The_Window()
    {
        var input = new Input { Type = InputType.Password, Text = "a" };
        using var scene = PopoverTests.Show(Wrap(input));
        AssertShownAgainReachesTheWindow(scene,
            () => [input.Part(BaseInput.MaskToggleButtonPart)],
            hide: () => input.Type = InputType.Text, show: () => input.Type = InputType.Password);
    }

    [AvaloniaFact]
    public void Form_Controls_Caption_And_Counter_Shown_Again_Reach_The_Window()
    {
        var control = new FormControl { Label = "Label", Caption = "Caption", Content = new Input { Text = "a" } };
        using var scene = PopoverTests.Show(Wrap(control));
        AssertShownAgainReachesTheWindow(scene,
            () => [control.Part(FormControl.CaptionPart)],
            hide: () => control.Caption = null, show: () => control.Caption = "Caption");
        // The counter is the label's end enhancer.
        control.Counter = true;
        AssertShownAgainReachesTheWindow(scene,
            () => [control.Part(FormControl.LabelEndEnhancerPart)],
            hide: () => control.Counter = null, show: () => control.Counter = true);
    }

    [AvaloniaFact]
    public void Selects_Parts_Shown_Again_Reach_The_Window()
    {
        var option = new SelectOption("a", "A");
        var select = new Select { Options = new[] { option }, Value = [option], Clearable = true };
        using var scene = PopoverTests.Show(Wrap(select));
        AssertShownAgainReachesTheWindow(scene,
            () => [select.Part(Select.ClearIconPart)],
            hide: () => select.Clearable = false, show: () => select.Clearable = true);
        AssertShownAgainReachesTheWindow(scene,
            () => [select.Part(Select.SelectArrowPart)],
            hide: () => select.Type = SelectType.Search, show: () => select.Type = SelectType.Select);
        select.Clearable = false;
        select.IsLoading = true;
        AssertShownAgainReachesTheWindow(scene,
            () => [select.Part(Select.LoadingIndicatorPart)],
            hide: () => select.IsLoading = false, show: () => select.IsLoading = true);
        AssertShownAgainReachesTheWindow(scene,
            () => [select.Part(Select.SingleValuePart)],
            hide: () => select.Value = null, show: () => select.Value = [option]);
    }

    [AvaloniaFact]
    public void Badges_Anchor_Shown_Again_Reaches_The_Window()
    {
        var badge = new Badge { Content = "New", Anchor = new Border { Width = 40, Height = 40 } };
        using var scene = PopoverTests.Show(Wrap(badge));
        AssertShownAgainReachesTheWindow(scene,
            () => [badge.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_AnchorPresenter")],
            hide: () => badge.Anchor = null, show: () => badge.Anchor = new Border { Width = 40, Height = 40 });
    }

    [AvaloniaFact]
    public void The_Shells_Back_Button_And_Footer_Shown_Again_Reach_The_Window()
    {
        var shell = new SampleShell { Report = _ => { } };
        using var scene = PopoverTests.Show(shell);
        shell.Open("Button");
        shell.ShowCost("cost");
        AssertShownAgainReachesTheWindow(scene,
            () => [ShellFrames.InShell<Control>(shell, "BackButton"), ShellFrames.InShell<Control>(shell, "Footer")],
            hide: shell.ShowIndex,
            show: () =>
            {
                shell.Open("Button");
                shell.ShowCost("cost");
            });
    }

    // Shown and focused in one call, as a popover gives the focus back inside its body: when the focus arrives (where
    // Avalonia's WindowBaseAutomationPeer raises UI Automation's focus event), the control's parents already reach the
    // window, with no job run between. An app's own Avalonia Button, too.
    [AvaloniaFact]
    public void A_Control_Shown_And_Focused_In_One_Call_Reaches_The_Window_As_The_Focus_Arrives()
    {
        var input = new Input { Type = InputType.Password, Text = "a" };
        var button = new Avalonia.Controls.Button { Content = "Own" };
        using var scene = PopoverTests.Show(Wrap(new StackPanel { Children = { input, button } }));
        scene.Pump();
        var toggle = Assert.IsAssignableFrom<Control>(input.Part(BaseInput.MaskToggleButtonPart));
        foreach (var (shown, hide, show) in new (Control, Action, Action)[]
                 {
                     (toggle, () => input.Type = InputType.Text, () => input.Type = InputType.Password),
                     (button, () => button.IsVisible = false, () => button.IsVisible = true),
                 })
        {
            AssertHoldsTogether(scene.Window);
            hide();
            scene.Pump();
            AssertHoldsTogether(scene.Window);
            var top = ControlAutomationPeer.CreatePeerForElement(scene.Window);
            AutomationPeer? reached = null;
            void OnGotFocus(object? s, Avalonia.Input.FocusChangedEventArgs e)
            {
                var up = ControlAutomationPeer.CreatePeerForElement(shown);
                for (var hops = 0; up.GetProvider<IRootProvider>() is null && up.GetParent() is { } next && hops < 1000; hops++) up = next;
                reached = up;
            }

            shown.GotFocus += OnGotFocus;
            show();
            Assert.True(shown.Focus(), $"{shown.Name} takes the focus");
            shown.GotFocus -= OnGotFocus;
            Assert.NotNull(reached);
            Assert.True(ReferenceEquals(reached, top), $"{shown.GetType().Name}'s parents end at {reached!.GetClassName()}");
            scene.Pump();
        }
    }

    /// <summary>A page that scrolls round the control, as the sample's do.</summary>
    private static Control Wrap(Control control) => new ScrollViewer { Content = new StackPanel { Margin = new Thickness(16), Children = { control } } };

    /// <summary>
    /// Walks the tree, hides <paramref name="parts"/>, walks it again while they are hidden, shows them again, and follows
    /// every shown control's parents to the window before any walk.
    /// </summary>
    private static void AssertShownAgainReachesTheWindow(Scene scene, Func<StyledElement?[]> parts, Action hide, Action show)
    {
        scene.Pump();
        var shown = parts().Select(p => Assert.IsAssignableFrom<Control>(p)).ToList();
        Assert.All(shown, p => Assert.True(p.IsEffectivelyVisible, $"{p.Name} starts shown"));
        AssertHoldsTogether(scene.Window);
        hide();
        scene.Pump();
        Assert.All(shown, p => Assert.False(p.IsVisible, $"{p.Name} is hidden"));
        AssertHoldsTogether(scene.Window);
        show();
        // In the same call, before any job runs: as a hit test or a focus that comes first finds it.
        AssertEveryShownControlReachesTheWindow(scene.Window);
        scene.Pump();
        shown = parts().Select(p => Assert.IsAssignableFrom<Control>(p)).ToList();
        Assert.All(shown, p => Assert.True(p.IsEffectivelyVisible, $"{p.Name} is shown again"));
        AssertEveryShownControlReachesTheWindow(scene.Window);
        AssertHoldsTogether(scene.Window);
    }

    /// <summary>
    /// The peer of every control shown in the window, as a hit test or the focus gives it, reaches the window's by its
    /// parents, as Windows finds the fragment root, with nothing walked from the top first.
    /// </summary>
    internal static void AssertEveryShownControlReachesTheWindow(Window window)
    {
        var top = ControlAutomationPeer.CreatePeerForElement(window);
        var controls = window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible).ToList();
        Assert.True(controls.Count > 10, $"only {controls.Count} controls");
        var bad = new List<string>();
        foreach (var c in controls)
        {
            var up = ControlAutomationPeer.CreatePeerForElement(c);
            for (var hops = 0; up.GetProvider<IRootProvider>() is null && up.GetParent() is { } next && hops < 1000; hops++) up = next;
            if (!ReferenceEquals(up, top)) bad.Add($"{c.GetType().Name} '{c.Name}' under {c.GetVisualParent()?.GetType().Name}: ends at {up.GetClassName()}");
        }

        Assert.True(bad.Count == 0, $"{bad.Count} of {controls.Count} controls:\n" + string.Join("\n", bad.GroupBy(b => b).Select(g => $"{g.Count()} x {g.Key}").Take(20)));
    }

    // A child menu, in its popover over the page, holds together too.
    [AvaloniaFact]
    public void The_Menu_Pages_Child_Menu_Open_Holds_Together()
    {
        var page = new MenuPage();
        using var scene = PopoverTests.Show(page);
        var option = page.Child.OptionAt(4)!;
        option.BringIntoView();
        scene.Pump();
        MenuTests.Tap(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);
        Assert.True(option.ChildMenuPopover!.IsOpen);
        AssertHoldsTogether(scene.Window);
    }

    // Select's dropdown, a menu in its popover, holds together too: the other place the menu's list is.
    [AvaloniaFact]
    public void The_Select_Pages_Dropdown_Open_Holds_Together()
    {
        var page = new SelectPage();
        using var scene = SelectKit.Show(page);
        SelectKit.Tap(scene, SelectKit.ControlPoint(scene, page.Basic));
        PopoverTests.Settle(scene);
        Assert.True(page.Basic.IsOpen);
        Assert.NotNull(page.Basic.DropdownMenu);
        AssertHoldsTogether(scene.Window);
    }

    // The exception below names an Avalonia internal, PopupOverlayLayer: an upgrade that renames it fails here, plainly,
    // rather than as a broken parent on every page with a popup (docs/avalonia-issues.md §4).
    [AvaloniaFact]
    public void The_Popover_Pages_Overlay_Popups_Are_Listed_Twice_As_Section_4_Says()
    {
        var page = new PopoverPage();
        using var scene = PopoverTests.Show(page);
        PopoverTests.Settle(scene);
        Assert.True(AssertHoldsTogether(scene.Window) > 0,
            "no overlay popup host listed by both its Popup and the PopupOverlayLayer: see docs/avalonia-issues.md §4 and look again");
    }

    /// <summary>Walks the tree from <paramref name="root"/>, and returns how many of Avalonia's double listings (§4) it allowed.</summary>
    internal static int AssertHoldsTogether(Control root)
    {
        var top = ControlAutomationPeer.CreatePeerForElement(root);
        Assert.NotNull(top.GetProvider<IRootProvider>());
        var problems = new List<string>();
        var listedBy = new Dictionary<AutomationPeer, AutomationPeer>();
        var count = 0;
        var allowed = 0;
        void Walk(AutomationPeer peer, string path)
        {
            foreach (var (child, i) in peer.GetChildren().Select((c, i) => (c, i)))
            {
                count++;
                var at = $"{path} / {i} {child.GetClassName()} '{child.GetName()}'";
                // Listed by two peers: whichever listed it last is its parent, and Windows walks the other path to a peer
                // whose parent isn't the one that lists it, whatever order the walk here takes.
                if (listedBy.TryGetValue(child, out var first))
                {
                    if (ReferenceEquals(first, peer)) continue;
                    if (OverlayLayersListing(child, first, peer)) allowed++;
                    else problems.Add($"{at}: listed by both {first.GetClassName()} and {peer.GetClassName()}");
                    continue;
                }

                listedBy[child] = peer;
                if (!ReferenceEquals(child.GetParent(), peer) && !OverlayLayersListing(child, peer, child.GetParent()))
                    problems.Add($"{at}: its parent is {child.GetParent()?.GetClassName() ?? "none"}, not {peer.GetClassName()}");
                var up = child;
                for (var hops = 0; up.GetProvider<IRootProvider>() is null && up.GetParent() is { } next && hops < 1000; hops++) up = next;
                if (!ReferenceEquals(up, top)) problems.Add($"{at}: its parents end at {up.GetClassName()}, not the window");
                Walk(child, at);
            }
        }

        // An overlay popup's host is listed by its own Popup and by the window's overlay layer, and its parent is whichever
        // of the two listed it last (§4): Avalonia's. Allowed only where the two peers, the listers or a lister and the
        // parent, are just those two: its own Popup and the layer.
        static bool OverlayLayersListing(AutomationPeer child, AutomationPeer a, AutomationPeer? b) =>
            child is ControlAutomationPeer { Owner: OverlayPopupHost }
            && (IsOwnPopup(a, child) && IsLayer(b) || IsLayer(a) && IsOwnPopup(b, child));
        // Its own Popup's peer lists the host as its one child (PopupAutomationPeer; the popup's host is internal).
        static bool IsOwnPopup(AutomationPeer? peer, AutomationPeer host) =>
            peer is ControlAutomationPeer { Owner: Popup } && peer.GetChildren() is [var only] && ReferenceEquals(only, host);
        // PopupOverlayLayer is internal to Avalonia: known by its name.
        static bool IsLayer(AutomationPeer? peer) =>
            peer is ControlAutomationPeer { Owner: { } o } && o.GetType().Name == "PopupOverlayLayer";

        Walk(top, top.GetClassName());
        Assert.True(count > 10, $"only {count} peers");
        Assert.True(problems.Count == 0, $"{problems.Count} of {count} peers:\n" + string.Join("\n", problems.Take(20)));
        return allowed;
    }
}
