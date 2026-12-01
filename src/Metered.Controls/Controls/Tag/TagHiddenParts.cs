using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>Action</c> part: a border out of UI Automation's control and content views, as
/// tag.js's <c>aria-hidden</c> action, which puts its child (the icon) in the raw view too. Its peer still lists its children
/// and is listed by its parent, so every peer in it reaches the window (#169).
/// </summary>
public class TagAction : Border
{
    private readonly RawChild _raw = new();

    protected override Type StyleKeyOverride => typeof(Border);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty) _raw.Hold(Child);
    }
}

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>StartEnhancerContainer</c> part: a presenter out of UI Automation's control and
/// content views, as tag.js's <c>aria-hidden</c> container, which puts the enhancer it presents in the raw view too. An
/// enhancer's own descendants keep their views (Tag's known difference 13).
/// </summary>
public class TagStartEnhancerContainer : ContentPresenter
{
    private readonly RawChild _raw = new();

    protected override Type StyleKeyOverride => typeof(ContentPresenter);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty) _raw.Hold(Child);
    }
}

/// <summary>
/// The raw view a hidden part gives its child, at the template's priority (so an app's local value wins, as over any
/// template value), let go when the child changes.
/// </summary>
internal sealed class RawChild
{
    private Control? _child;
    private IDisposable? _value;

    public void Hold(Control? child)
    {
        if (ReferenceEquals(child, _child)) return;
        _value?.Dispose();
        _value = null;
        _child = child;
        if (child is not null) _value = child.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw, BindingPriority.Template);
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
