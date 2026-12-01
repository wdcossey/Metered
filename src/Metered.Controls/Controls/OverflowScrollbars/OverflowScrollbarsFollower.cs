using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// One scroller's hold on <see cref="MeteredConfig.OverflowScrollbars"/>: what it shows of its bars, set on its template's
/// <c>PART_VerticalScrollBar</c> and <c>PART_HorizontalScrollBar</c> and on its <c>AllowAutoHide</c> at Avalonia's
/// <c>Animation</c> priority (<see cref="Hold"/>), so its own values and its theme's stay beneath and come back when it
/// stops following or the setting is <c>Default</c> on a desktop.
/// </summary>
/// <remarks>
/// <c>WhenScrolling</c> gives each bar part Metered's overlay bar's theme (<see cref="WhenScrollingTheme"/>): 4 wide and
/// of no width in layout, drawn over the content's edge (<see cref="OverlayScrollIndicator"/>). <c>AlwaysHidden</c> gives
/// it a bar of no size (<see cref="AlwaysHiddenTheme"/>). <c>AlwaysVisible</c> leaves the theme's bar and holds
/// <c>AllowAutoHide</c> off. The scroller's own <c>ScrollBarVisibility</c> is never changed, so an axis it disables or
/// hides stays so. A scroller is listed while it is in a visual tree, so a change of the setting reaches it; one out of
/// the tree is set again as it comes back.
/// </remarks>
internal sealed class OverflowScrollbarsFollower
{
    /// <summary>The theme Metered's overlay bar is (Controls/OverflowScrollbars.axaml).</summary>
    internal const string WhenScrollingTheme = "OverflowScrollbars.WhenScrolling";

    /// <summary>The theme of a bar of no size (Controls/OverflowScrollbars.axaml).</summary>
    internal const string AlwaysHiddenTheme = "OverflowScrollbars.AlwaysHidden";

    internal const string VerticalPart = "PART_VerticalScrollBar";
    internal const string HorizontalPart = "PART_HorizontalScrollBar";

    private static readonly ConditionalWeakTable<ScrollViewer, OverflowScrollbarsFollower> Followers = new();

    /// <summary>The followers in a visual tree, which a change of the setting reaches.</summary>
    private static readonly HashSet<OverflowScrollbarsFollower> Live = [];

    private readonly ScrollViewer _scroller;
    private readonly Hold _hold;
    private (ScrollBar Bar, Hold Hold)? _vertical;
    private (ScrollBar Bar, Hold Hold)? _horizontal;
    private bool _partsFound;

    private OverflowScrollbarsFollower(ScrollViewer scroller)
    {
        _scroller = scroller;
        _hold = new Hold(scroller);
        scroller.AttachedToVisualTree += OnAttached;
        scroller.DetachedFromVisualTree += OnDetached;
        scroller.ResourcesChanged += OnResourcesChanged;
        if (scroller.IsAttachedToVisualTree()) Live.Add(this);
    }

    /// <summary>The follower of <paramref name="scroller"/>, if it has one.</summary>
    internal static OverflowScrollbarsFollower? Of(ScrollViewer scroller) => Followers.TryGetValue(scroller, out var f) ? f : null;

    /// <summary>The scroller follows the setting, or stops following it, as its attached property now says.</summary>
    internal static void Update(ScrollViewer scroller)
    {
        if (scroller.GetValue(MeteredConfig.FollowsOverflowScrollbarsProperty))
        {
            if (!Followers.TryGetValue(scroller, out var follower))
            {
                follower = new OverflowScrollbarsFollower(scroller);
                Followers.Add(scroller, follower);
            }

            follower.Apply();
        }
        else if (Followers.TryGetValue(scroller, out var follower))
        {
            follower.Stop();
            Followers.Remove(scroller);
        }
    }

    /// <summary>A new template: its bar parts are found again.</summary>
    internal static void TemplateApplied(ScrollViewer scroller)
    {
        if (Followers.TryGetValue(scroller, out var follower))
        {
            follower.LetParts();
            follower._partsFound = false;
        }

        Update(scroller);
    }

    /// <summary>Every scroller in a visual tree takes the setting as it is now.</summary>
    internal static void ApplyAll()
    {
        foreach (var follower in Live.ToList()) follower.Apply();
    }

    /// <summary>Whether a change of the setting reaches <paramref name="scroller"/> now: it follows it and is in a visual tree.</summary>
    internal static bool IsLive(ScrollViewer scroller) => Of(scroller) is { } follower && Live.Contains(follower);

    /// <summary>The bar part of each axis, as found in the template; null where the template has none.</summary>
    internal ScrollBar? VerticalBar => _vertical?.Bar;

    internal ScrollBar? HorizontalBar => _horizontal?.Bar;

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        Live.Add(this);
        Apply();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Live.Remove(this);

    /// <summary>The resources round it changed (a theme added or taken away): its bar themes are looked up again.</summary>
    private void OnResourcesChanged(object? sender, ResourcesChangedEventArgs e)
    {
        if (Live.Contains(this)) Apply();
    }

    private void Apply()
    {
        FindParts();
        var value = MeteredConfig.Resolved;
        var theme = value switch
        {
            OverflowScrollbars.WhenScrolling => Theme(WhenScrollingTheme),
            OverflowScrollbars.AlwaysHidden => Theme(AlwaysHiddenTheme),
            _ => null,
        };
        Give(_vertical, theme);
        Give(_horizontal, theme);
        if (value == OverflowScrollbars.AlwaysVisible) _hold.Set(ScrollViewer.AllowAutoHideProperty, false);
        else _hold.Let(ScrollViewer.AllowAutoHideProperty);
    }

    private static void Give((ScrollBar Bar, Hold Hold)? part, ControlTheme? theme)
    {
        if (part is not { } p) return;
        if (theme is null) p.Hold.Let(StyledElement.ThemeProperty);
        else p.Hold.Set(StyledElement.ThemeProperty, theme);
    }

    /// <summary>Metered's bar theme <paramref name="key"/>, from the scroller's resources (BaseTheme's), if it is there.</summary>
    private ControlTheme? Theme(string key) =>
        _scroller.TryFindResource(key, _scroller.ActualThemeVariant, out var value) ? value as ControlTheme : null;

    private void Stop()
    {
        _scroller.AttachedToVisualTree -= OnAttached;
        _scroller.DetachedFromVisualTree -= OnDetached;
        _scroller.ResourcesChanged -= OnResourcesChanged;
        Live.Remove(this);
        LetParts();
        _hold.LetAll();
    }

    private void LetParts()
    {
        _vertical?.Hold.LetAll();
        _horizontal?.Hold.LetAll();
        _vertical = null;
        _horizontal = null;
    }

    /// <summary>
    /// The template's two bar parts, by name, among the scroller's own template children: the search stops at its content
    /// presenter, so a scroller inside isn't searched and the content isn't walked.
    /// </summary>
    private void FindParts()
    {
        if (_partsFound) return;
        ScrollBar? vertical = null, horizontal = null;
        var pending = new Stack<Visual>(_scroller.GetVisualChildren());
        while (pending.Count > 0)
        {
            var visual = pending.Pop();
            if (visual is ScrollBar bar && ReferenceEquals(bar.TemplatedParent, _scroller))
            {
                if (bar.Name == VerticalPart) vertical ??= bar;
                else if (bar.Name == HorizontalPart) horizontal ??= bar;
                continue;
            }

            if (visual is ScrollContentPresenter) continue;
            foreach (var child in visual.GetVisualChildren()) pending.Push(child);
        }

        // Before the template is applied there is nothing to find: looked for again once it is.
        _partsFound = _scroller.GetVisualChildren().Any();
        _vertical = Keep(_vertical, vertical);
        _horizontal = Keep(_horizontal, horizontal);
    }

    /// <summary>The part's hold, kept if it is the same bar, else a new one, the old let go.</summary>
    private static (ScrollBar Bar, Hold Hold)? Keep((ScrollBar Bar, Hold Hold)? held, ScrollBar? found)
    {
        if (held is { } h && ReferenceEquals(h.Bar, found)) return h;
        held?.Hold.LetAll();
        return found is null ? null : (found, new Hold(found));
    }
}
