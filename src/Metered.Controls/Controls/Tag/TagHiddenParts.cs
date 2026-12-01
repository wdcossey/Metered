using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace Metered.Controls;

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>Action</c> part: a border that UI Automation doesn't see, nor anything in it, as
/// tag.js's <c>aria-hidden</c> action. Still listed by its parent, so the tree holds together (#169).
/// </summary>
public class TagAction : Border
{
    protected override Type StyleKeyOverride => typeof(Border);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);
}

/// <summary>
/// The element of a <see cref="Tag"/>'s <c>StartEnhancerContainer</c> part: a presenter that UI Automation doesn't see,
/// nor the enhancer in it, as tag.js's <c>aria-hidden</c> container.
/// </summary>
public class TagStartEnhancerContainer : ContentPresenter
{
    protected override Type StyleKeyOverride => typeof(ContentPresenter);

    protected override AutomationPeer OnCreateAutomationPeer() => new TagHiddenAutomationPeer(this);
}

/// <summary>An <c>aria-hidden</c> part to UI Automation: no control or content element, and no children.</summary>
internal sealed class TagHiddenAutomationPeer(Control owner) : ControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.None;

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;

    protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => [];
}
