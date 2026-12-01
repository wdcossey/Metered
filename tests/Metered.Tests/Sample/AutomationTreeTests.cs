using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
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
/// drawn in the window, as the headless window and a phone draw them) is listed both by its <c>Popup</c>, its parent, and
/// by the window's overlay layer, its visual parent (docs/avalonia-issues.md §4); a desktop window's popup is a window of
/// its own, and listed once.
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
        var top = ControlAutomationPeer.CreatePeerForElement(scene.Window);
        var controls = scene.Window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible).ToList();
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
