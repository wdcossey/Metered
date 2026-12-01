using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Menu"/>'s <c>EmptyState</c> part, Base Web's <c>StyledEmptyState</c>: the message of an empty
/// menu, any content, which menu.js marks <c>aria-live="polite"</c> and <c>aria-atomic</c>. A presenter, as before, with a
/// peer of its own (<see cref="MenuEmptyStateAutomationPeer"/>), so the live region is an element UI Automation's control view
/// shows (#184): a plain presenter's peer is no control element, and the view went past it to the message's own element,
/// whose live setting is off. A message the presenter makes from text (its <see cref="TextBlock"/>) is kept in the raw view
/// at the template's priority, as the live region is that text itself.
/// </summary>
public class MenuEmptyState : ContentPresenter
{
    private readonly RawChild _raw = new();

    public MenuEmptyState()
    {
        // aria-live="polite": said when it changes.
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
    }

    /// <summary>The text block the presenter made from its content, when its content is no control: the message's text.</summary>
    internal TextBlock? MadeText => Content is not Control && Child is TextBlock text ? text : null;

    protected override Type StyleKeyOverride => typeof(ContentPresenter);

    protected override AutomationPeer OnCreateAutomationPeer() => new MenuEmptyStateAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty || change.Property == ContentProperty) _raw.Hold(MadeText);
    }
}

/// <summary>
/// An empty menu's message to UI Automation: Base Web's live region (<c>aria-live="polite"</c>), a control and content element
/// in the list's control view, its live setting the part's. Named by its whole message (<c>aria-atomic</c>: the region read
/// whole), unless an app names it: a text message is a text element of that text; a control is a group round it, named by
/// the names of the elements the control view shows in it, in order (an element with no name by its own elements'), each one
/// still its own element. Its children are its visual children, as every control's, so each one's parent is the peer that
/// lists it (#169).
/// </summary>
public class MenuEmptyStateAutomationPeer(MenuEmptyState owner) : ControlAutomationPeer(owner)
{
    private new MenuEmptyState Owner => (MenuEmptyState)base.Owner;

    protected override AutomationControlType GetAutomationControlTypeCore() =>
        Owner.MadeText is not null ? AutomationControlType.Text : AutomationControlType.Group;

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;

    protected override string? GetNameCore()
    {
        if (base.GetNameCore() is { Length: > 0 } name) return name;
        if (Owner.MadeText is { } text) return CreatePeerForElement(text).GetName();
        var names = new List<string>();
        Collect(this, names);
        return names.Count > 0 ? string.Join(" ", names) : null;
    }

    // The names of the control view's elements under a peer, in order: a named element's own, or, for a peer the view passes
    // over or an element with no name, its children's.
    private static void Collect(AutomationPeer peer, List<string> names)
    {
        foreach (var child in peer.GetChildren())
        {
            if (child.IsControlElement() && child.GetName() is { Length: > 0 } name) names.Add(name);
            else Collect(child, names);
        }
    }
}
