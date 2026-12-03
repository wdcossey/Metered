using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Menu"/>'s <c>EmptyState</c> part, Base Web's <c>StyledEmptyState</c>: the message of an empty
/// menu, any content, which menu.js marks <c>aria-live="polite"</c> and <c>aria-atomic</c>. Its live region is an element
/// UI Automation's control view shows (#184), where a plain presenter's live setting was on an element the view passes over.
/// A text message: the text block the presenter makes from it is the live region, given the part's live setting at the
/// template's priority, and the presenter passes it over as before. A control as the message: the presenter's own peer is
/// the live region round it (<see cref="MenuEmptyStateAutomationPeer"/>). The part's live setting, menu.js's
/// <c>aria-live="polite"</c>, is its theme's (<c>Menu.StyledEmptyState</c>), so an <c>EmptyState</c> override's theme
/// replaces it, as an override's props replace menu.js's (#210).
/// </summary>
public class MenuEmptyState : ContentPresenter
{
    private IDisposable? _live;

    // aria-live="polite" also where its theme isn't Menu.StyledEmptyState (an EmptyState override's component, a theme
    // based on another, a part on its own): menu.js gives a component override the prop too. A default, which any theme
    // replaces.
    static MenuEmptyState() =>
        AutomationProperties.LiveSettingProperty.OverrideDefaultValue<MenuEmptyState>(AutomationLiveSetting.Polite);

    /// <summary>The text block the presenter made from its content, when its content is no control: the message's text.</summary>
    internal TextBlock? MadeText => Content is not Control && Child is TextBlock text ? text : null;

    protected override Type StyleKeyOverride => typeof(ContentPresenter);

    protected override AutomationPeer OnCreateAutomationPeer() => new MenuEmptyStateAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty || change.Property == ContentProperty || change.Property == AutomationProperties.LiveSettingProperty)
            Hold();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Shown again: its message's names followed again.
        (ControlAutomationPeer.FromElement(this) as MenuEmptyStateAutomationPeer)?.Refresh();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        (ControlAutomationPeer.FromElement(this) as MenuEmptyStateAutomationPeer)?.Unwatch();
    }

    // The made text block's live setting the part's, let go when it is no longer the message.
    private void Hold()
    {
        _live?.Dispose();
        _live = null;
        if (MadeText is { } text)
            _live = text.SetValue(AutomationProperties.LiveSettingProperty, AutomationProperties.GetLiveSetting(this), BindingPriority.Template);
        (ControlAutomationPeer.FromElement(this) as MenuEmptyStateAutomationPeer)?.Refresh();
    }
}

/// <summary>
/// An empty menu's message to UI Automation. A text message's text block is the live region, a text element of its own, so
/// this peer passes it over (no control or content element, its live setting off), as a plain presenter's does. A control as
/// the message: this peer is Base Web's live region round it (<c>aria-live</c>), a group in the control view with the
/// part's live setting, named by its whole message (<c>aria-atomic</c>: the region read whole) unless an app names it: the
/// names of the elements the control view shows in it, in order (an element with no name by its own elements'), each one
/// still its own element. It follows those names and raises its own name's change, which Avalonia's Windows provider makes
/// a live region's change. Its children are its visual children, as every control's, so each one's parent is the peer that
/// lists it (#169).
/// </summary>
public class MenuEmptyStateAutomationPeer : ControlAutomationPeer
{
    private readonly List<AutomationPeer> _watched = [];
    // The name last raised, or known when it was made.
    private string? _name;

    public MenuEmptyStateAutomationPeer(MenuEmptyState owner) : base(owner)
    {
        _name = Name();
        ChildrenChanged += (_, _) => Refresh();
    }

    private new MenuEmptyState Owner => (MenuEmptyState)base.Owner;

    private bool IsText => Owner.MadeText is not null;

    protected override AutomationControlType GetAutomationControlTypeCore() =>
        IsText ? AutomationControlType.None : AutomationControlType.Group;

    protected override bool IsControlElementCore() => !IsText;

    protected override bool IsContentElementCore() => !IsText;

    protected override AutomationLiveSetting GetLiveSettingCore() => IsText ? AutomationLiveSetting.Off : base.GetLiveSettingCore();

    protected override string? GetNameCore() => Name();

    /// <summary>
    /// Its name again, its change raised; none while its content is let go (the menu made again), which would say an empty
    /// region just before the new one comes.
    /// </summary>
    internal void Refresh()
    {
        var now = Name();
        if (IsText || Owner.Content is null || now == _name) return;
        var old = _name;
        _name = now;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, old, now);
    }

    /// <summary>Lets go of the peers whose names it follows.</summary>
    internal void Unwatch()
    {
        foreach (var peer in _watched)
        {
            peer.PropertyChanged -= Changed;
            peer.ChildrenChanged -= ChildrenOf;
        }

        _watched.Clear();
    }

    private string? Name()
    {
        Unwatch();
        if (base.GetNameCore() is { } own && !string.IsNullOrWhiteSpace(own)) return own;
        if (IsText) return null;
        var names = new List<string>();
        Collect(this, names);
        return names.Count > 0 ? string.Join(" ", names) : null;
    }

    // The names of the control view's elements under a peer, in order: a named element's own, or, for a peer the view passes
    // over or an element with no name, its children's. Each peer visited is followed.
    private void Collect(AutomationPeer peer, List<string> names)
    {
        foreach (var child in peer.GetChildren())
        {
            _watched.Add(child);
            child.PropertyChanged += Changed;
            child.ChildrenChanged += ChildrenOf;
            if (child.IsControlElement() && child.GetName() is { } name && !string.IsNullOrWhiteSpace(name)) names.Add(name);
            else Collect(child, names);
        }
    }

    private void Changed(object? sender, AutomationPropertyChangedEventArgs e)
    {
        if (e.Property == AutomationElementIdentifiers.NameProperty) Refresh();
    }

    private void ChildrenOf(object? sender, EventArgs e) => Refresh();
}
