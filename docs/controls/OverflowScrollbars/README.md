# OverflowScrollbars

`Metered.Controls.MeteredConfig.OverflowScrollbars`, the scroll bars of every scroller that follows it (#200). Base Web
gives a box CSS's `overflow: auto` and leaves its bar to the browser, so what a page shows is the platform's: a phone's
browser draws a thin bar over the content while it moves, a desktop's draws one beside it. An Avalonia app gets its
theme's `ScrollViewer` everywhere, so a phone showed a desktop's wide bar (SimpleTheme's, always there). This setting
says what to show, once, for the whole app:

```csharp
// At start, before the first window or view; it can change later too.
MeteredConfig.OverflowScrollbars = OverflowScrollbars.Default;
```

| Value | A following scroller shows | As |
|---|---|---|
| `Default` | `WhenScrolling` on Android and iOS; on Windows, macOS and Linux the app's theme's own bar, untouched | each platform's browser |
| `WhenScrolling` | a thin bar drawn over the content's far edge, taking no room, shown as it scrolls and faded out after; a touch on it goes to the content | Chromium on Android; macOS's "Show scroll bars: When scrolling" |
| `AlwaysVisible` | the app's theme's own bar, its auto-hide (`AllowAutoHide`) held off, beside the content while the content overflows | a desktop browser's `overflow: auto`; macOS's "Always" |
| `AlwaysHidden` | no bar; the content still scrolls, by a finger, the wheel and the keys | CSS's `scrollbar-width: none` |

A change takes effect at once on every following scroller on screen, and on any other as it comes back into a visual
tree. It is set on Avalonia's UI thread (another thread is refused, `Dispatcher.VerifyAccess`). `Default` is resolved by the platform the app runs on (`OperatingSystem.IsAndroid()`, `IsIOS()`), not by its
pointer or its window's size.

## Which scrollers follow it

A `ScrollViewer` follows it while its attached `MeteredConfig.FollowsOverflowScrollbars` is true. Its own
`HorizontalScrollBarVisibility` and `VerticalScrollBarVisibility` still hold: an axis it disables or hides shows no bar,
whatever the setting.

| Scroller | Follows | Base Web |
|---|---|---|
| A menu's list (`MenuList`), so Select's dropdown too | yes, by default | `StyledList`: `overflow: 'auto'` (`menu/styled-components.js`); Select's dropdown is a `Menu` |
| A textarea's text (`Textarea.TextScrollViewer`) | yes, in its template | a `<textarea>`: Chromium makes its `overflow: visible` `auto` (`third_party/blink/renderer/core/css/resolver/style_adjuster.cc`) |
| Tabs' line (`TabList`) | no, and it shows none if marked | `scrollbarWidth: 'none'` and `::-webkit-scrollbar` hidden (`tabs-motion/styled-components.js`) |
| ButtonGroup's row | no, and it shows none if marked | `overflowX: 'auto'` with `scrollbarWidth: 'none'` (`button-group/styled-components.js`) |
| Select's control, Input's text | no | `overflow: 'hidden'` (`select/styled-components.js`); an `<input>` never shows one |
| An app's own `ScrollViewer` | once marked | |
| The sample's list and pages | yes, marked | |

An app marks its own scrollers in XAML, or every one at once with an app style (one global rule, in the app's own
budget):

```xml
<ScrollViewer b:MeteredConfig.FollowsOverflowScrollbars="True">…</ScrollViewer>

<Style Selector="ScrollViewer">
  <Setter Property="(b:MeteredConfig.FollowsOverflowScrollbars)" Value="True" />
</Style>
```

## How

No global style: BaseTheme's budget stays at 0 of 10. A following scroller's template parts `PART_VerticalScrollBar`
and `PART_HorizontalScrollBar` (Avalonia's own names, in its themes' templates and in Metered's) are given one of two
themes, held at Avalonia's `Animation` priority so the theme's own comes back when it is let go
(`OverflowScrollbarsFollower`):

- `OverflowScrollbars.WhenScrolling` (`Controls/OverflowScrollbars.axaml`): a bar 4 wide whose margin takes back its
  width, so the scroller's column (or row) for it is 0 and the content keeps its whole width; it lies over the content's
  far edge, drawn after it, and is never hit. Its template is `OverlayScrollIndicator`, which draws the thumb.
- `OverflowScrollbars.AlwaysHidden`: a bar of no size, with no template.

`AlwaysVisible` gives no theme and holds the scroller's `AllowAutoHide` off; `Default` on a desktop lets everything go.
A template with no such parts (Input's text) shows nothing in any mode. The themes are looked up again when the
resources round the scroller change, so a `BaseTheme` added after the scroller is shown still reaches it.

Both themes are raw to UI Automation, and the bars of the menu's list and the textarea are `OverflowScrollBar`s, styled as
the app's theme styles a `ScrollBar` but out of UI Automation's control and content views, their buttons and thumb
included (their peers still listed, so each reaches the window, #169): a browser lists no CSS scroll
bar, and a listbox's children are its options, as Base Web's. The colour token is BaseTheme's resource but no token of a
built theme (`ThemeDefaults` reads only the generated `Tokens/*.g.axaml`), as it isn't Base Web's. A resizable textarea keeps its grip's corner
(16, `TextareaResizerCorner`) below its vertical bar, as Blink ends a bar at its scroll corner, so the grip covers no part
of the bar and the overlay thumb never runs under it.

## The overlay bar: Chromium's on Android

Every value is Chromium 141's (tag `141.0.7390.54`), as Chrome draws a page's bar on Android:

| What | Value | Source |
|---|---|---|
| Thickness | 4 DIP, no margin; in device pixels 4 × the scale, cut to a whole pixel (10 px on a Pixel 8's 2.625) | `WebThemeEngineHelper::AndroidScrollbarStyle` (`third_party/blink/renderer/platform/theme/web_theme_engine_helper.cc`); `ScrollbarThemeOverlay::ThumbThickness` (`third_party/blink/renderer/core/scroll/scrollbar_theme_overlay.cc`) |
| Colour | `{0.5, 0.5, 0.5, 0.5}`: `#80808080`, the token `overflowScrollbars.overlayThumb` (`Tokens/OverflowScrollbars.axaml`); the same light and dark | `AndroidScrollbarStyle` |
| Before any scroll | hidden | `SolidColorScrollbarLayer` starts at opacity 0 (`cc/layers/solid_color_scrollbar_layer.cc`) |
| On a scroll | shown at once, in full | `ScrollbarAnimationController::DidScrollUpdate` → `Show` (`cc/input/scrollbar_animation_controller.cc`) |
| After the last scroll | 300 ms, then a linear fade over 300 ms, timed from the fade's first frame | `InitializeScrollbarFadeAndDelay` (`third_party/blink/renderer/platform/widget/compositing/layer_tree_settings.cc`); `RunAnimationFrame` |
| On an axis that can't scroll | nothing | `ApplyOpacityToScrollbars`: `CanScrollOrientation` |
| The thumb's length | the track × the viewport ÷ the extent, cut to a whole device pixel, no less than the thickness | `SolidColorScrollbarLayerImpl::ThumbLength` (`cc/layers/solid_color_scrollbar_layer_impl.cc`) |
| Its place | the share scrolled × (the track − the thumb), cut to a whole device pixel, at the bar's far edge | `ScrollbarLayerImplBase::ComputeThumbQuadRectWithThumbThicknessScale` (`cc/layers/scrollbar_layer_impl_base.cc`) |
| Scrolling both ways | each track short of the other bar's thickness | Blink lays its bars out so |

Tested in `tests/Metered.Tests/Controls/OverflowScrollbarsTests.cs` against these, at scales 1, 2 and 2.625.

## Known differences

1. **`Default` on a desktop is the app's theme's bar, not a desktop browser's** (chosen, kept 2026-12-02): Chrome on Windows
   draws its own (a classic or a Fluent bar), on macOS the system's overlay or legacy scroller by the system's "Show
   scroll bars" setting, on Linux its Aura bar. Metered leaves the app's theme to draw it, as the rest of the app's
   scrollers do. It doesn't read macOS's setting.
2. **iOS gets Chromium's Android bar** (not yet; kept until measured, 2026-12-02): WebKit on iOS shows UIKit's scroll indicator, whose size, colour and
   timing Apple doesn't document. To measure on a device.
3. **An app's own scrollers follow only once marked** (chosen, kept 2026-12-02), where a browser draws every `overflow: auto`
   box's the same way. Marking every one is one app style (above).
4. **The menu's list and the textarea now draw a bar** (kept 2026-12-02): before #200 they drew none on any platform. On a
   desktop the theme's bar now takes room beside the options or the text, as a desktop browser's does; the textarea's
   width with no `Width` (20 columns) doesn't add the bar's, as Chromium's does.
5. **A resizable textarea's scroll corner is its grip's 16**, Metered's own grip (Textarea 2), where Blink's is the scroll
   bar's thickness.
6. **Metered's own templates lay their bars out as Avalonia's Simple theme does** (as built): beside the content, in a
   column of their own. Under the Fluent theme, whose own scroller lays its auto-hiding bar over the content, the menu's
   list and the textarea keep the bar's width beside their content under `Default`.
7. **Any change of the offset shows the overlay bar**, a caret or a chosen option brought into view among them
   (as built): Chromium shows it for a scroll on the compositor (input, and animated scrolls), which an instant scroll by
   script may not be.
8. **A track shorter than the thickness** puts the thumb partly outside the bar, as Chromium 141's own arithmetic does
   (no clamp in `ComputeThumbQuadRectWithThumbThicknessScale`).
9. **The overlay bar isn't dragged** (as Chromium's on Android, which isn't hit), and **a thumb Chromium would shorten
   at the ends of an overscroll** isn't: Avalonia doesn't overscroll.

## Trying it

The sample takes a value by name, in any case: on Android `am start … --es scrollbars AlwaysVisible`, on the desktop
`dotnet run --project samples/Metered.Sample.Desktop -- --scrollbars WhenScrolling`. Without one, `Default`.
