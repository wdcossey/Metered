using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// Not Base Web's: a work round for Avalonia 12.1.4's UI Automation tree (#206, docs/avalonia-issues.md §7). A control
/// shown again after its parent's peer read its children while it was hidden has no parent: that reading took the parent
/// off it (<c>ControlAutomationPeer.GetOrCreateChildrenCore</c>'s <c>TrySetParent(null)</c>; a control's peer lists only
/// its visible children), and nothing sets it back until the parent's peer reads its children again. A walk from the top
/// does that as it goes, but a hit test or a focus change that reaches the control first finds no way up to the window,
/// and Windows' search fails with E_FAIL (#169, #195).
/// </summary>
/// <remarks>
/// <para>Every control in the app is covered, Metered's parts and an app's own alike: a class handler on
/// <see cref="Visual.IsVisibleProperty"/>, added as this assembly loads, has the visual parent's peer read its children
/// again once a control with a peer is shown. It runs after the change is done, posted at
/// <see cref="DispatcherPriority.Send"/>, before any input or any other job: the class handler runs before the control's
/// peer marks its parent's children out of date (Avalonia raises a property's class handlers before an object's own
/// <c>PropertyChanged</c>), and a reading then would give back the list read while it was hidden.</para>
/// <para>Its cost where no UI Automation client has asked for anything (no peer made) is one type test, one property
/// read and one field read for each change of <c>IsVisible</c> anywhere, and nothing per frame. With peers made, one job
/// for each control with a peer shown: the first job for a parent reads its children, and the rest find them read.</para>
/// </remarks>
internal static class AutomationShownAgain
{
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "Avalonia's UI Automation tree is repaired for every control as soon as Metered is loaded: no app code to call.")]
    internal static void Register() => Visual.IsVisibleProperty.Changed.AddClassHandler<Control>(OnIsVisibleChanged);

    private static void OnIsVisibleChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        // A control with no peer was never listed: a peer reading its children makes one for each of them, shown or not.
        if (ControlAutomationPeer.FromElement(control) is null || !control.IsVisible) return;
        if (control.GetVisualParent() is not Control parent || ControlAutomationPeer.FromElement(parent) is null) return;
        Dispatcher.UIThread.Post(() => ReadChildren(parent), DispatcherPriority.Send);
    }

    /// <summary>
    /// Has the peer of <paramref name="visual"/>'s visual parent, if one was made, read its children again now, so that
    /// <paramref name="visual"/>, shown again, has its parent: for a caller that shows a control and needs its parents at
    /// once (the popover, giving the focus back inside its body). Call it after the change, not in a class handler.
    /// </summary>
    internal static void ReadParentsChildren(Visual visual)
    {
        if (visual.GetVisualParent() is Control parent) ReadChildren(parent);
    }

    // Only a peer already made: with none, nothing has read them.
    private static void ReadChildren(Control parent) => ControlAutomationPeer.FromElement(parent)?.GetChildren();
}
