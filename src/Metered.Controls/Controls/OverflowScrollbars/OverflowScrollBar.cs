using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// A scroll bar part of Metered's own scrollers (the menu's list, the textarea's text), styled as the app's theme styles a
/// <see cref="ScrollBar"/> (its style key is <see cref="ScrollBar"/>'s), and out of UI Automation's control and content
/// views, its template's buttons and thumb with it: a browser lists no CSS scroll bar, and a listbox's children are its
/// options, as Base Web's. Its peer still lists its children, so each, which a hit test can give, reaches the window (#169).
/// </summary>
public class OverflowScrollBar : ScrollBar
{
    private readonly List<IDisposable> _raw = [];

    protected override Type StyleKeyOverride => typeof(ScrollBar);

    protected override AutomationPeer OnCreateAutomationPeer() => new OverflowScrollBarAutomationPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        foreach (var raw in _raw) raw.Dispose();
        _raw.Clear();
        // The template's elements, at the template's priority, so an app's own value wins.
        foreach (var control in this.GetVisualDescendants().OfType<Control>())
        {
            if (control.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw, BindingPriority.Template) is { } raw)
                _raw.Add(raw);
        }
    }
}

/// <summary>An <see cref="OverflowScrollBar"/>'s peer: a scroll bar in the raw view only, its children listed as any peer's.</summary>
public class OverflowScrollBarAutomationPeer(OverflowScrollBar owner) : ControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ScrollBar;

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;
}
