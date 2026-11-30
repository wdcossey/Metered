using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Metered.Controls;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Controls;

/// <summary>
/// What Base Web's Tag renders for each case (TagOracle's structure: Base Web's own Tag rendered, each part's props
/// recorded): which parts are shown, in order; the root a button, a tab stop and named <c>Remove …</c> while it is closeable
/// or clickable and not disabled, its text otherwise; the action and the start enhancer's container hidden from UI
/// Automation (aria-hidden); the text's title; the icon's size and the size given to the enhancer.
/// </summary>
public class TagStructureTests
{
    public static TheoryData<int> Cases => new(Enumerable.Range(0, TagOracle.Data.Structure.Length));

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void A_tag_shows_and_names_what_Base_Webs_renders(int i)
    {
        var c = TagOracle.Data.Structure[i];
        var tag = new MeteredTag
        {
            Content = TagOracle.Content(c.Children),
            Closeable = c.Closeable,
            Clickable = c.Clickable,
            IsEnabled = !c.Disabled,
            Size = TagOracle.Size(c.Size),
            Title = c.Title,
            StartEnhancer = c.Enhancer ? new Border() : null,
        };
        using var scene = new Scene(new StackPanel { Children = { tag } });

        // The parts shown, in Base Web's order.
        var shown = new[] { MeteredTag.RootPart, MeteredTag.StartEnhancerContainerPart, MeteredTag.TextPart, MeteredTag.ActionPart, MeteredTag.ActionIconPart }
            .Where(p => tag.Part(p) is Visual { IsEffectivelyVisible: true }).ToArray();
        Assert.Equal(c.Parts, shown);
        var order = shown.Select(p => ((Visual)tag.Part(p)!).TranslatePoint(default, tag)!.Value.X).ToArray();
        Assert.Equal(order.OrderBy(x => x), order);

        // The root: a button and a tab stop, or neither; its name, Base Web's aria-label or its text.
        var peer = ControlAutomationPeer.CreatePeerForElement(tag);
        Assert.Equal(c.Root.Role == "button" ? AutomationControlType.Button : AutomationControlType.Text, peer.GetAutomationControlType());
        Assert.Equal(c.Root.TabIndex == 0, tag.Focusable && tag.IsEffectivelyEnabled && tag.IsTabStop);
        Assert.Equal(c.Root.AriaDisabled == true, !peer.IsEnabled());
        Assert.Equal(c.Root.AriaLabel ?? (c.Children is "text" or "number" ? c.Text : null), peer.GetName() is "" ? null : peer.GetName());
        Assert.Equal(c.Root.Clickable, tag.Classes.Contains(":clickable"));
        Assert.Equal(c.Root.Closeable, tag.Classes.Contains(":closeable"));

        // aria-hidden: out of UI Automation's view.
        if (c.Action is { AriaHidden: true }) Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView((Control)tag.Part(MeteredTag.ActionPart)!));
        if (c.StartEnhancerContainer is { AriaHidden: true })
            Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView((Control)tag.Part(MeteredTag.StartEnhancerContainerPart)!));

        // Nor in its peers: the tag's only child is its text's.
        var peers = new List<AutomationPeer>();
        void Walk(AutomationPeer p)
        {
            foreach (var child in p.GetChildren())
            {
                peers.Add(child);
                Walk(child);
            }
        }

        Walk(peer);
        var owners = peers.OfType<ControlAutomationPeer>().Select(p => p.Owner).ToList();
        Assert.DoesNotContain(owners, o => o is InputIcon || o == tag.Part(MeteredTag.ActionPart) || o == tag.StartEnhancer);
        Assert.Contains(tag.Part(MeteredTag.TextPart), owners);

        // The text's title: the title given, else the text's own when it is text.
        var text = (Control)tag.Part(MeteredTag.TextPart)!;
        Assert.Equal(c.TextTitle, ToolTip.GetTip(text) as string);
        // Its text, drawn.
        var drawn = string.Concat(text.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.Equal(c.Text, drawn);

        if (c.ActionIconSize is { } size) Assert.Equal(size, ((Control)tag.Part(MeteredTag.ActionIconPart)!).Bounds.Width);
        if (c.EnhancerSize is { } given) Assert.Equal(given, tag.ActionSize);
    }
}
