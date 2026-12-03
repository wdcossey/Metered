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
/// <para>Every control in the app is covered once this assembly is loaded (any Metered control or <c>BaseTheme</c> loads
/// it), Metered's parts and an app's own alike: a class handler on <see cref="Visual.IsVisibleProperty"/>, added by a
/// module initializer, has the visual parent's peer read its children again once a control with a peer is shown, in the
/// same call as the change. The class handler runs before the control's peer marks its parent's children out of date
/// (Avalonia raises a property's class handlers before an object's own <c>PropertyChanged</c>), so a reading in it would
/// give back the list read while the control was hidden: it waits for the parent's peer's <c>ChildrenChanged</c>, which
/// that marking raises, and reads them there, so the control has its parent before the change returns (a focus given to it
/// next, and the focus event UI Automation raises, find it). A job posted at <see cref="DispatcherPriority.Send"/> reads
/// them too, and lets the wait go, for a peer that never raises it.</para>
/// <para>Its cost where no UI Automation client has asked for anything (no peer made) is one type test and one field read
/// for each change of <c>IsVisible</c> anywhere, and nothing per frame.</para>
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
        // Shown, not a value under a local true changing: only a change from hidden can have left it unparented.
        if (e is AvaloniaPropertyChangedEventArgs<bool> { OldValue: { HasValue: true, Value: true } }) return;
        if (control.GetVisualParent() is not Control parent || ControlAutomationPeer.FromElement(parent) is not { } peer) return;
        EventHandler? read = null;
        read = (_, _) =>
        {
            peer.ChildrenChanged -= read;
            peer.GetChildren();
        };
        peer.ChildrenChanged += read;
        Dispatcher.UIThread.Post(() => read(peer, EventArgs.Empty), DispatcherPriority.Send);
    }
}
