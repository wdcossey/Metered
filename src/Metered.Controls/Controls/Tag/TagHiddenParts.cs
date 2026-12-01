using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>Action</c> part: a border out of UI Automation's control and content views, as
/// tag.js's <c>aria-hidden</c> action. Its peer still lists its children and is listed by its parent, so every peer in it
/// reaches the window (#169); the icon in it is raw too (the template's <c>AccessibilityView</c>).
/// </summary>
public class TagAction : Border
{
    protected override Type StyleKeyOverride => typeof(Border);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);
}

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>StartEnhancerContainer</c> part: a presenter out of UI Automation's control and
/// content views, as tag.js's <c>aria-hidden</c> container, which also puts the enhancer it presents in the raw view (at the
/// template's priority, so an app's own setting wins). An enhancer's own descendants keep theirs: tag.js hides them all.
/// </summary>
public class TagStartEnhancerContainer : ContentPresenter
{
    private Control? _hidden;
    private IDisposable? _raw;

    protected override Type StyleKeyOverride => typeof(ContentPresenter);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ChildProperty || ReferenceEquals(Child, _hidden)) return;
        _raw?.Dispose();
        _raw = null;
        _hidden = Child;
        if (_hidden is not null) _raw = _hidden.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw, BindingPriority.Template);
    }
}

/// <summary>
/// An <c>aria-hidden</c> part to UI Automation: in the raw view only, no control or content element, its children listed
/// as any peer's, so that each of them, which a hit test can hand to UI Automation, has a parent that reaches the window.
/// </summary>
internal sealed class TagHiddenAutomationPeer(Control owner) : ControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.None;

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;
}
