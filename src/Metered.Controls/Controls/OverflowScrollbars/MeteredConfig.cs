using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

namespace Metered.Controls;

/// <summary>
/// Settings an app sets once for all of Metered, where Base Web leaves the choice to the browser.
/// </summary>
/// <remarks>
/// <para><see cref="OverflowScrollbars"/>: the scroll bars of every scroller that follows it
/// (<see cref="FollowsOverflowScrollbarsProperty"/>). Metered's own scrollers that Base Web gives CSS's <c>overflow: auto</c>
/// follow it: the menu's list (Select's dropdown is one) and the textarea's text. Those Base Web hides the bar of (Tabs,
/// ButtonGroup) never show one. An app's own <c>ScrollViewer</c> follows it once it is marked, as the sample's pages are:
/// <c>&lt;ScrollViewer b:MeteredConfig.FollowsOverflowScrollbars="True"&gt;</c>, or every one at once by an app style.</para>
/// <para>A change takes effect at once on every following scroller on screen, and on the others as they come back
/// (docs/controls/OverflowScrollbars).</para>
/// </remarks>
public static class MeteredConfig
{
    /// <summary>
    /// Whether a <see cref="ScrollViewer"/> follows <see cref="OverflowScrollbars"/>: false by default, true on a menu's
    /// list and in a textarea's template. Its own <see cref="ScrollViewer.VerticalScrollBarVisibility"/> and
    /// <see cref="ScrollViewer.HorizontalScrollBarVisibility"/> still hold: an axis that is <c>Disabled</c> or
    /// <c>Hidden</c> shows no bar whatever the setting.
    /// </summary>
    public static readonly AttachedProperty<bool> FollowsOverflowScrollbarsProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("FollowsOverflowScrollbars", typeof(MeteredConfig));

    private static OverflowScrollbars _overflowScrollbars;
    private static bool? _phone;

    static MeteredConfig()
    {
        FollowsOverflowScrollbarsProperty.Changed.AddClassHandler<ScrollViewer>((scroller, _) => OverflowScrollbarsFollower.Update(scroller));
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ScrollViewer>((scroller, _) => OverflowScrollbarsFollower.TemplateApplied(scroller));
    }

    /// <summary>
    /// The scroll bars of every scroller that follows this (<see cref="FollowsOverflowScrollbarsProperty"/>);
    /// <see cref="Controls.OverflowScrollbars.Default"/>, the platform's, by default. Set on Avalonia's UI thread.
    /// </summary>
    /// <exception cref="InvalidOperationException">Set on another thread.</exception>
    public static OverflowScrollbars OverflowScrollbars
    {
        get => _overflowScrollbars;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value), value, "Not an OverflowScrollbars value.");
            // It changes controls on screen: Avalonia's UI thread only.
            Dispatcher.UIThread.VerifyAccess();
            if (_overflowScrollbars == value) return;
            _overflowScrollbars = value;
            OverflowScrollbarsFollower.ApplyAll();
        }
    }

    public static bool GetFollowsOverflowScrollbars(ScrollViewer scroller) => scroller.GetValue(FollowsOverflowScrollbarsProperty);

    public static void SetFollowsOverflowScrollbars(ScrollViewer scroller, bool value) => scroller.SetValue(FollowsOverflowScrollbarsProperty, value);

    /// <summary>
    /// A phone's or a tablet's platform, Android or iOS, whose browsers draw a page's bar over it while it moves. Once
    /// set, it holds whatever the platform; tests set it, and null gives the platform's again.
    /// </summary>
    internal static bool? Phone
    {
        get => _phone;
        set
        {
            _phone = value;
            OverflowScrollbarsFollower.ApplyAll();
        }
    }

    internal static bool IsPhone => _phone ?? (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS());

    /// <summary>
    /// What a following scroller shows now: <see cref="OverflowScrollbars"/>, with <c>Default</c> made
    /// <c>WhenScrolling</c> on a phone; <c>Default</c> on a desktop is the theme's own bar.
    /// </summary>
    internal static OverflowScrollbars Resolved => Resolve(_overflowScrollbars, IsPhone);

    internal static OverflowScrollbars Resolve(OverflowScrollbars value, bool phone) =>
        value == OverflowScrollbars.Default && phone ? OverflowScrollbars.WhenScrolling : value;
}
