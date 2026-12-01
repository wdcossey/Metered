namespace Metered.Controls;

/// <summary>
/// What a scroller that follows <see cref="MeteredConfig.OverflowScrollbars"/> shows of its scroll bars. Base Web gives a
/// box CSS's <c>overflow: auto</c> and leaves the bar to the browser, so a page shows the platform's: a phone's thin bar
/// over the content while it moves, a desktop's beside it (docs/controls/OverflowScrollbars).
/// </summary>
public enum OverflowScrollbars
{
    /// <summary>
    /// The platform's: <see cref="WhenScrolling"/> on Android and iOS, as their browsers draw a page's bar; on Windows,
    /// macOS and Linux the app's theme's own scroll bar, as the theme draws it, untouched.
    /// </summary>
    Default,

    /// <summary>
    /// A thin bar drawn over the content's edge, taking no room, shown as the content scrolls and faded out after it, as
    /// Chromium draws a page's on Android; a touch on it goes to the content. macOS calls it "When scrolling".
    /// </summary>
    WhenScrolling,

    /// <summary>
    /// The app's theme's own scroll bar, never hidden by its theme's auto-hide (<c>AllowAutoHide</c> off), beside the
    /// content while the content overflows, as a desktop browser draws <c>overflow: auto</c>'s. macOS calls it "Always".
    /// </summary>
    AlwaysVisible,

    /// <summary>No bar, the content still scrolling, as CSS's <c>scrollbar-width: none</c>.</summary>
    AlwaysHidden,
}
