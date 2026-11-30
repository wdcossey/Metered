using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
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

    internal static void AssertHoldsTogether(Control root)
    {
        var top = ControlAutomationPeer.CreatePeerForElement(root);
        Assert.NotNull(top.GetProvider<IRootProvider>());
        var problems = new List<string>();
        var count = 0;
        void Walk(AutomationPeer peer, string path)
        {
            foreach (var (child, i) in peer.GetChildren().Select((c, i) => (c, i)))
            {
                count++;
                var at = $"{path} / {i} {child.GetClassName()} '{child.GetName()}'";
                if (!ReferenceEquals(child.GetParent(), peer) && !OverlayLayersListing(peer, child))
                    problems.Add($"{at}: its parent is {child.GetParent()?.GetClassName() ?? "none"}, not {peer.GetClassName()}");
                var up = child;
                for (var hops = 0; up.GetProvider<IRootProvider>() is null && up.GetParent() is { } next && hops < 1000; hops++) up = next;
                if (!ReferenceEquals(up, top)) problems.Add($"{at}: its parents end at {up.GetClassName()}, not the window");
                Walk(child, at);
            }
        }

        // An overlay popup's host is listed by its own Popup and by the window's overlay layer, and its parent is whichever
        // of the two listed it last (§4): Avalonia's. Its parent must still be one of those two, its own Popup or the lister.
        static bool OverlayLayersListing(AutomationPeer lister, AutomationPeer child) =>
            child is ControlAutomationPeer { Owner: OverlayPopupHost }
            && (IsOwnPopup(lister, child) && IsLayer(child.GetParent()) || IsLayer(lister) && IsOwnPopup(child.GetParent(), child));
        // Its own Popup's peer lists the host as its one child (PopupAutomationPeer; the popup's host is internal).
        static bool IsOwnPopup(AutomationPeer? peer, AutomationPeer host) =>
            peer is ControlAutomationPeer { Owner: Popup } && peer.GetChildren() is [var only] && ReferenceEquals(only, host);
        // PopupOverlayLayer is internal to Avalonia: known by its name.
        static bool IsLayer(AutomationPeer? peer) =>
            peer is ControlAutomationPeer { Owner: { } o } && o.GetType().Name == "PopupOverlayLayer";

        Walk(top, top.GetClassName());
        Assert.True(count > 10, $"only {count} peers");
        Assert.True(problems.Count == 0, $"{problems.Count} of {count} peers:\n" + string.Join("\n", problems.Take(20)));
    }
}
