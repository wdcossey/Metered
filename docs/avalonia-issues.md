# Avalonia's own issues

What Metered found to be Avalonia's, not its own: each with how it was measured, what Metered does about it, and when to
look again. Avalonia 12.1.4 throughout; the source read is its decompiled assemblies (no `v12.1.4` sources are vendored).

## 1. A text box keeps its selection and touch handles after the focus leaves it while a menu is open (#109)

**Seen** on the Pixel 8 (Android 17 (API 37), Release, 2026-11-21): a long press on a word in one input selects it with
Avalonia's two handles; a long press on another input moves the focus there, and the first keeps its selection highlight
and its handles, unfocused, until it is touched again.

**Why.** `TextBox.OnLostFocus` clears the selection (`ClearSelectionOnLostFocus`), removes the touch handles
(`TextPresenter.RemoveTextSelectionCanvas`) and hides a revealed password only when neither its `ContextFlyout` nor its
`ContextMenu` is open, so that the focus going into the cut, copy and paste menu keeps the selection the menu is for.
Nothing does it later, when the menu closes. Two ways that leaves them on a text box that isn't focused:

- **The menu is shared.** Avalonia's Simple theme gives every text box the same `MenuFlyout` (measured: B's menu is open
  while A's is), and so does Metered's `Input.ContextFlyout`, a `StaticResource` in a theme setter. A long press on text
  box B opens that one menu for B as the hold fires (`TextBox.OnHolding`, then `TextSelectionHandleCanvas.ShowFlyout`), before the finger lifts,
  and a finger's focus moves on its release (`FocusManager`), so A loses the focus while "its" menu is open.
- **Its own menu left open** while the focus goes elsewhere without a press (the light-dismiss layer takes a press, and
  closes the menu first): a key, the soft keyboard's next, code.

**Measured headless** (Avalonia.Headless, the test clock's hold, 2026-11-24): two plain Avalonia `TextBox`es under the
Simple theme alone, and two Metered `Input`s, behave the same. A hold on A's "world" selects it, with both handles and the
menu; a tap on nothing closes the menu; a hold on B selects B's word and focuses B, and A is left unfocused with 6 to 11
selected and its handles shown, still after the menu closes, 6 s later and after a tap on B. With A's menu open,
`B.Focus()` leaves them on A the same way. A tap on B straight after the hold on A doesn't reach B at all: the
light-dismiss layer takes it and closes the menu.

**Metered's work round** (`BaseInput.OnLostFocus`): only the focus going into the input's own menu keeps them. A menu
open for another input (the shared one another's hold has just opened, the theme's or an app's) is hidden from the text
box's check while it loses the focus, so Avalonia lets them go as with no menu, and the menu stays the other's. Its own
menu, open as the focus goes anywhere but into it (another control, its own clear icon, where Avalonia lets them go with
the menu closed, another popup of its content, or nowhere), closes first, so Avalonia's own cleanup runs. Focus into the
menu (a mouse's right click focuses it) keeps the selection, as Avalonia's does; so does a tap on Copy, which leaves the
focus on the input, and the menu a right click focused gives the focus back to the input when it closes (measured). Held
by `InputTests` (`A_long_press_on_another_input_leaves_the_first_with_no_selection_or_handles`,
`An_apps_one_menu_for_two_inputs_stays_open_for_the_one_that_opened_it`,
`Its_menu_left_open_closes_with_its_selection_when_the_focus_moves_on` (by Tab and by code),
`Its_menu_closes_with_its_selection_when_the_focus_goes_to_its_clear_icon`,
`Its_menu_closes_with_its_selection_when_the_focus_goes_nowhere`,
`The_focus_going_into_another_popup_of_its_content_closes_its_menu`, `The_focus_going_into_its_menu_keeps_the_selection`,
`After_another_inputs_menu_its_own_opens_on_its_text_alone`)
and `TextareaTests` (`A_long_press_on_another_textarea_leaves_the_first_with_no_selection_or_handles`).

**Not covered:** a `ContextMenu` (Metered gives none), and a flyout that isn't a `PopupFlyoutBase`, whose inside can't
be told from elsewhere, still meet Avalonia's behaviour. Not yet tried on the phone.

**Look again** when Avalonia is upgraded: if `TextBox.OnLostFocus` checks that the open menu is its own and that the
focus went into it, the work round can go. Not reported upstream yet; the nearest open issues are
[#12878](https://github.com/AvaloniaUI/Avalonia/issues/12878) and [#16132](https://github.com/AvaloniaUI/Avalonia/issues/16132)
(touch selection on mobile in general).

## 2. A touch's cut, copy and paste menu opens over the selection (#110)

**Seen** on the Pixel 8 (Android 17 (API 37), Release, 2026-11-21): a long press on a word selects it and opens the menu
over the word, hiding what was just selected.

**Why.** `TextSelectionHandleCanvas.ShowFlyout`, which opens a text box's `ContextFlyout` after a hold selects a word or a
handle is let go, places it with `PlacementMode.Custom`: its anchor's top left at the handles' midpoint, the line's
height and 16 above their top (`LineHeight`, or `FontSize` when it is unset, plus 16), and no gravity, so the popup is
centred on that point and hangs down over the line. A hold on an empty text, or on its selection, asks for the menu at the
pointer, under the finger.

**Measured headless** (Avalonia.Headless, the test clock's hold, 2026-11-24, an `Input` 100 from the window's top under the
Simple theme and Metered's, a fine pointer): a hold on "world" selects it at y 112 to 136, and the menu is drawn at y 71 to
145, over it (`InputTouchMenuTests.Gallery`'s `desktop` frame).

**Metered's work round** (`BaseInput`, `TouchMenu`): on a coarse pointer (a phone) the input opens the menu itself, before
Avalonia's flyout handler, with a place of its own: Android's floating toolbar's, above the selection (Input's README,
known differences 12). Held by `InputTouchMenuTests`. A fine pointer keeps Avalonia's place, so a Windows touch screen's
long press still covers the word.

**Look again** when Avalonia is upgraded: if `ShowFlyout` gives its place a gravity that puts the menu above the
selection, the fine pointer's touch could use it. Not reported upstream yet.

## 3. A frame drawn where things changed can differ from the whole frame drawn afresh (#165)

**Seen** in `PreviewGallery` (main `89b0563` and `ec5c82e`, 2026-11-28): `light__popover-1.png` or
`dark__popover-1.png` differed from run to run on one build, at no difference to the eye; every other picture was the same.

**Why.** The compositor keeps its last frame and draws again only the rectangles that changed, clipped to them. Skia's
edges of a shape drawn under that clip can differ by a level or more from the same shape drawn whole. On the Popover page
the two open popovers' bodies, and their shadows, are placed and enter after the page is drawn, so the buttons' corners
under where they moved were last drawn clipped, and when those frames fell differed from run to run. Measured, not read
in the source.

**Measured headless** (Avalonia.Headless with Skia, render scaling 2, 2026-11-28): three gallery runs of one build gave
two versions of `light__popover-1.png`, differing at 16 pixels of the last placement button's lower corners (rows 1685 and
1686, up to 60 levels); each kept the earlier frames' history. The Popover page opened 12 times in one process, its frame
after 700 ms of settling was the same each time, and differed at 54 pixels of the placement buttons' corners (y 1255 to 1686,
x 36 to 254, where the overrides example's body and shadow had been) from the frame drawn after a change to the window's own
opacity, which marks all of it changed.

**Metered's work round** (`PreviewGallery.DrawWhole`): each picture is drawn once at half the window's opacity and then
at its own, so the frame kept is the whole window drawn at once. Three runs of one build then gave every picture the same,
byte for byte; only the two `popover-1` pictures changed from those committed.

**Look again** when Avalonia is upgraded: a public way to ask for a whole frame (`ServerCompositionTarget.RequestFullRedraw`
is internal, and called by reflection it left the next captured frame black) would be plainer. Not reported upstream: an
incremental renderer is expected to differ at the edges.

## 4. An overlay popup's host is listed twice in the UI Automation tree (#169)

**Seen** in `AutomationTreeTests` (Avalonia.Headless, 2026-11-30): on the Popover and Tooltip pages, and the Menu page
with a child menu open, a popup's `OverlayPopupHost` is a child both of its `Popup`'s peer and of the window's
`PopupOverlayLayer`'s, and its parent is whichever of the two listed it last.

**Why.** `PopupAutomationPeer` lists the popup's host as its one child, and sets itself as the host's parent when the popup
opens or closes (`TrySetParent`, with a comment on why). A popup drawn in the window is an `OverlayPopupHost`, a visual
child of the overlay layer, whose peer lists its visual children as every control's does, so it lists the host too. Read in
the 12.1.4 source (`PopupAutomationPeer.cs`, `ControlAutomationPeer.cs`).

**Where it matters.** Wherever popups are drawn in the window: every Metered popover's, on every platform, as its
template's `Popup` asks for the overlay layer (`ShouldUseOverlayLayer`, so a desktop window draws it in the window too);
and every popup in the headless tests and a single-view app such as a phone's. A desktop window's other popups (Avalonia's
own menus) are windows of their own, listed once. Listed twice, the host's parents still reach the window, so Windows'
whole-tree searches pass on the Popover and Tooltip pages in the real-window run (corrected by #195, which found the
popovers in the overlay layer there too; a host hidden is another matter, §7). On Android it shows: the Android emulator's accessibility tree (uiautomator, Android 15,
2026-12-01) lists each open popover's content twice, the Popover page's "hello world" and a tooltip's text alike, as
Avalonia's Android helper makes a node of every child a peer lists (`AvaloniaAccessHelper`). Whether TalkBack reads it
twice is for a phone (#119).

**Metered's work round.** None yet. `AutomationTreeTests`, which checks that each peer's parent lists it, allows this one
case. If TalkBack reads a popover's content twice on the Pixel (#119), a peer of Metered's own for the popup's host, listed
by the popup alone, is the likely work round.

**Look again** when Avalonia is upgraded, and when #119's TalkBack check is done.

## 5. Android's Back comes as an Escape key before the back request (#191)

**Seen** on the Android emulator (Android 15, Debug, main `93fae47`, 2026-11-30): one Back, by the navigation bar's key
or the edge-swipe gesture, with a popover open (the Popover page's click example), a child menu open (the Menu page's Open
Recent) or Select's dropdown open (the Select page's basic select, the keyboard hidden), both closed it and took the
sample's shell back to the list, where #123 and #131 close only what is open.

**Why.** Read in the 12.1.4 source: `AndroidKeyboardDevice.cs` maps `Keycode.Back` to `Key.Escape`, and
`AndroidKeyboardEventsHelper.cs` raises it as a key down and a key up, then passes the key up on to Android whether it was
handled or not ("nothing to do here more call base"). So Metered's Escape handlers saw an Escape (`Layers` closes the top
popover on Escape's release, as Base Web's layers-manager.js does; Select and the menu act on its press), and then
Android's own back handling ran (`OnBackPressedDispatcher`, `BackPressedCallback.cs`), which has the top level raise
`BackRequested` (`AvaloniaActivity.OnBackInvoked`, `AndroidSystemNavigationManager.cs`, `TopLevel.cs`). By then nothing
was left open for `Layers` to close, and the shell went back. A browser on Android sends a page no Escape for Back, so
Base Web's Escape handling never sees it.

**Telling them apart.** The helper gives a key the physical key of its evdev scan code (`AndroidKeyInterop.cs`) and the
symbol of its character (`GetKeySymbol`). Back has no character, so no symbol, and no scan code when it comes from the
navigation bar, the gesture or an injected key (`PhysicalKey.None`), or `KEY_BACK` (0x9E) from a hardware back key,
which reads as `PhysicalKey.BrowserBack`. A keyboard's Escape key has `PhysicalKey.Escape` (0x01) and the symbol
`"\u001B"`.

**Metered's work round.** `AndroidBackKey.Is`: on Android, an Escape with no symbol and a physical key of `None` or
`BrowserBack` is the back key, and every Escape handler in Metered (`Layers`, `Select`, the menu's type-ahead,
`BaseInput`'s `ClearOnEscape`, and the slider's keys, which end a keyed change on any key) leaves it alone, so one Back is the back request alone, which `Layers` gives to the top
layer. Tested headless by replaying the backend's order through a fake platform (`AndroidBackKey.Fake`;
`AndroidBackKeyTests`, `Sample/AndroidBackTests`). What it can't tell: a soft keyboard that sends `KEYCODE_ESCAPE` has no
scan code and no character either, so its Escape is taken as Back (Popover's known difference 13, docs/deviations.md).

**Not Metered's, so not worked round** (read in the source, not yet tried on a device): Avalonia's own controls still take
Back as Escape. A menu's `DefaultMenuInteractionHandler` closes it on Escape's press, Input's and Textarea's cut, copy and
paste menu (Avalonia's `MenuFlyout`) among them; whether the back request then goes on to the app as well is for the
emulator. A `Button` with `IsCancel` (Avalonia's property, which Metered's Button inherits) is clicked by any Escape.
And the converse, for a hardware keyboard: Android's generic key character map gives `ESCAPE` a fallback of `BACK`,
sent with the Escape's own scan code when the app leaves the Escape's press unhandled, as `Layers` does (Base Web acts
on the release); if so, one Escape would close the top layer and then be Back as well. Each is for the emulator, with a
hardware keyboard for the last.

**Look again** when Avalonia is upgraded (a backend that sends Back as `Key.BrowserBack`, or no key at all, makes the
work round unneeded; one that gives Back a symbol breaks it), and on the emulator and the Pixel after #191.

## 6. A live setting reaches no Android accessibility node, and Windows hears a live region only when its name changes (#184)

**Seen** in the 12.1.4 assemblies, read for Menu's empty state (2026-12-01), which menu.js marks `aria-live="polite"`.

**Why.** On Android, `AvaloniaAccessHelper.OnPopulateNodeForVirtualView` makes a node of every peer and never reads
`GetLiveSetting`: the only node it makes a live region is a value provider's (`ValueNodeInfoProvider`, a text box's, always
polite), so TalkBack is told of no other live region, whatever its peer says. On Windows, `AutomationNode` gives UI
Automation a peer's live setting, and raises `LiveRegionChanged` only from a peer's own name change
(`OnPeerPropertyChanged`, when the name changes and the live setting isn't off): a live element that appears with its text,
as the empty state does when a menu or Select's dropdown becomes empty, raises only the list's structure change.

**Where it matters.** Menu's empty state, in a menu and in Select's dropdown: its live region is an element of the
control view (#184), but whether Narrator says "No results" as it appears, and TalkBack anything at all, is for a real
window and a phone (#202).

**Metered's work round.** For a change in place: a text message's text block raises its own name's change as its text
changes (Avalonia's `TextBlockAutomationPeer`), and a control message's group follows its elements' names and raises its
own (`MenuEmptyStateAutomationPeer`). Nothing yet for a live region that appears: if Narrator says nothing then, the
element could raise its name's change once it is shown. On Android, nothing short of a helper of Metered's own.

**Look again** when Avalonia is upgraded, and after the device check.

## 7. A popup's host hidden after the overlay layer has listed it, or any control shown again, loses its parent in the UI Automation tree (#195, #206)

**Seen** in the real-window run (a Windows machine, Debug, 2026-12-01): on the Popover page, after the always-open
example had been hidden while its anchor was scrolled out of the page's view (#166), UI Automation's whole-tree search in
the raw view (`FindAll` on the window's descendants) failed with E_FAIL, as #169's did. Reproduced headless
(`AutomationTreeTests`, `PopoverOutOfViewTests`): with its host hidden, the host's peer had no parent, though its `Popup`'s
peer still listed it, and from the host and everything in it the parents stopped short of the window. Then found by #195's
review, and reproduced headless for #206 (`AutomationTreeTests`): Input's clear icon and mask toggle, FormControl's
caption and counter, Select's clear icon, arrow, loading indicator and value, Badge's anchor, and the sample shell's Back
button and footer, each hidden while the tree was walked and shown again, had no parent, and the parents of everything in
them stopped at them.

**Why.** Read in the 12.1.4 source (`ControlAutomationPeer.cs`, `PopupAutomationPeer.cs`). A peer reading its children
again (`GetOrCreateChildrenCore`, after a child's `IsVisible` changed) sets the parent of each child it no longer lists to
none (`TrySetParent(null)`), and a control's peer lists only its visible children. So the overlay layer's peer, reading its
children once the host is hidden, takes itself off as the host's parent. `PopupAutomationPeer` lists its host whether it
is shown or not, but sets itself as the host's parent only when the popup opens or closes, and reads its children again
only then: the host is left listed by its popup with no parent at all (§4's double listing is what lets the layer take it
over). Windows finds a node's fragment root by following `GetParent` to the window (`AutomationNode`), and a node that
never gets there fails the search. The same reading leaves any control hidden and shown again with no parent until its
parent's peer reads its children again: the control's peer marks them out of date as it is shown, but nothing reads them
until something asks, and the control's own `GetParent` doesn't (its parent was found once, so it isn't looked for again).
A walk from the top reads them as it goes; a hit test (`ElementProviderFromPoint`) or a focus change that reaches the
control first finds no way up to the window.

**Metered's work round.** For a control shown again (#206), `AutomationShownAgain`: a class handler on `IsVisible` for
every control, added as Metered.Controls loads (a module initializer, kept 2026-12-03: once any Metered control or
`BaseTheme` is used),
has the visual parent's peer read its children again once a control with a peer is shown, in the same call as the
change, so its parents reach the window before anything walks the tree, and before a focus given to it next raises UI
Automation's focus event. It covers an app's own controls as well as Metered's parts (kept 2026-12-03). The class handler can't read them
itself: a property's class handlers run before an object's own `PropertyChanged`, where the control's peer marks its
parent's children out of date, so a reading there gives back the list read while it was hidden. It waits instead for the
parent's peer's `ChildrenChanged`, which that marking raises, and reads them there; a job posted at `Send` reads them
too, and lets the wait go, for a peer that never raises it. Nothing is done where no peer was made (no UI Automation
client has asked): the handler's cost is then one type test and one field read for each change of `IsVisible`, about 15
to 25 ns beside the change's own 450 to 630 ns (headless, Release, 200,000 changes of a `Border`'s), and nothing per frame.

For the popup's host (#195), which that doesn't help (it is hidden, not shown again, and listed while hidden by its
`Popup`), the popover hides its body, the host's one child, not the host: the host stays shown, empty, with no size,
listed by both as §4 says, and the body leaves the tree as any hidden control does, listed by nothing. Shown again, the
body is a control shown again: `AutomationShownAgain` has its parent's peer read its children within the change, before
the popover gives the focus back inside it. Until #206 the popover read them itself as it showed the body.

Tested headless by `PopoverOutOfViewTests` and `AutomationTreeTests` (the Popover page's examples hidden and shown, and
the parts above shown again, the tree walked and every shown control's parents followed at each step).

**Look again** when Avalonia is upgraded: a `PopupAutomationPeer` that keeps its host's parent, or a peer that doesn't
unparent a child another peer lists, would let the host be hidden again; a peer that reads its children again as a child
is shown, or a `GetParent` that looks again for a parent it has lost, would make `AutomationShownAgain` unneeded.

## 8. A control hidden with the focus inside gives it to the window's last focused element, not to nothing (#214)

**Seen** while fixing #208, on the Android emulator and then headless (`PopoverOutOfViewTests`): a popover opened by a
click or a tap on a `Button` anchor, which takes the focus, its content focused (autoFocus). Scrolled so its anchor was
wholly out of the page's view, the popover hid its body (#166); the focus went from the content to the anchor, and the
page's `ScrollViewer` brought the anchor into view (`BringIntoViewOnFocusChange`), so the page snapped back to the anchor
and the popover was shown again. A popover holding the focus couldn't be scrolled out of view, and the focus, on the
anchor, was never given back inside. A browser's focus fixup rule (HTML) leaves the focus on the body: on nothing.

**Why.** Read in the 12.1.4 source (`InputElement.cs`, `FocusManager.cs`). A control whose `IsVisible` turns false with
the keyboard focus within calls `FocusManager.ClearFocusOnElementRemoved`, which clears the focused element of the
hidden control's own focus scope (the popup's host) and calls `Focus(null)`. `Focus(null)` focuses the element the focus
root (the window) last had in its own scope, if it can still be focused, and only otherwise nothing. The anchor, focused
before the popup's content, is that element. A window activated again (`WindowBase.HandleActivated`,
`FocusManager.SetFocusScope`) focuses the same element, so after a hiding left the focus on nothing, switching to another
window and back would snap the page back the same way.

**Metered's work round** (#214). While the popover hides a body that holds the focus, it handles the `GettingFocus` that
move raises and redirects it to nothing (`FocusChangingEventArgs.TrySetNewFocusedElement(null)`; the move is
cancellable). Then it clears the element the window's scope remembers, `FocusManager`'s private attached
`FocusedElement`, found by its public registration (`AvaloniaPropertyRegistry.GetRegisteredAttached`; reaching that
private state so: kept 2026-12-03), so the window's
activation focuses nothing either, as a browser's window gives the focus back to its document's focused area, then the
body. It gives the scope that element back as the body is shown or the opening ends, unless the scope has had another
since, as the popup's closing gives the focus back to it (`Focus(null)` again, as its host leaves the tree). The focus is then on nothing, as a browser's, and the popover gives it back as it shows the body, if nothing has
it. Tested headless by `PopoverOutOfViewTests`, by mouse and by touch, with the window activated again while hidden,
and the popover closed after it is shown again (the focus back on the anchor). Left as it is (kept 2026-12-03): the work
round acts only when the focused element is inside the body as it hides, so a body hidden while its window is inactive
(another window has the keyboard focus) is not covered, and the window's activation later focuses the anchor and the
page snaps back; covering it would mean reading the popup host's remembered element, more of `FocusManager`'s private
state.

**Look again** when Avalonia is upgraded: a `FocusManager` that leaves the focus on nothing when a focused control is
hidden, one whose redirect no longer reaches the change, or one that renames or drops the scope's private
`FocusedElement` (then nothing is cleared), would make the work round needless or broken; the tests say which.

## 9. A Border draws its corners half its border's width rounder than CSS's (#220, #234)

**Seen** on the FormControl page (#220): an Input's 2 px border with an 8 px radius had rounder corners than Base Web's,
and its fill covered the border's inner curve.

**Why.** Read in the 12.1.4 source (`BorderRenderHelper`, `CompositionBorderVisual`). A `Border`, and a
`ContentPresenter`, which draws its own border with the same helper, strokes a uniform border along the middle of its
width round `CornerRadius` (WinUI's semantics), so its outer curve is the radius and half the border, and its inner the
radius less half the border. CSS's are the radius and the radius less the border (CSS Backgrounds and Borders 3, §5.3).
Measured at a render scaling of 4 (#220): an 8 px radius under 2 px is 9 outside and 7 inside, not 8 and 6; a mini
input's 4 px radius was 5 outside. On a circle or a pill, where the radius is at least half the box's shorter side, the
stroke's radius is clamped to the box and the two agree.

**Metered's work round.** Every part with a border and a radius but one is an `OutlinedBox`, which strokes a uniform border
round the radius less half its width, so its curves are CSS's, and draws uneven borders as the border box less the
padding box (#220 moved Input's and Textarea's `Root` and Select's `ControlContainer`; #234 found no other `Border` part
with both). The one is HintDot's ring, a `BadgeBox` (a content presenter), which the clamp above makes CSS's.
`PaddingBoxClipTests` and `BorderCornersTests` check each one's drawn corners against CSS's geometry, light and dark.
`Repository/BorderCornerGuard` fails on a control theme, template style or template element in
`src/Metered.Themes/Controls/` for a `Border` or a content presenter with a border and a radius that aren't zero; HintDot's ring, a 16 px circle under a 4 px
border, is the one exception, as the clamp makes it CSS's. The guard reads the XAML, not a tree: a box made in C#
(none sets a border today) and an app's own styles are not seen. Both kept 2026-12-03 (second decisions page of
2026-12-03).

**Look again** when Avalonia is upgraded: a `Border` that draws CSS's corners would let parts stay `Border`s; the
tests and the guard keep holding either way.

## 10. A line shorter than its font hangs its text below it (#245)

**Seen** in PhoneInput's preview pictures (#245): the selected country's emoji flag in the country picker was cut off, its
foot missing at the default and large sizes and its top pushed down at every size.

**Why.** Read in the 12.1.4 source (`TextLineImpl.CreateLineMetrics`). Where a `TextBlock`'s `LineHeight` is larger than
the line's natural height (its fonts' ascent, descent and line gap), the extra is split above and below, as CSS's
half-leading; where it is smaller, the line is clamped with its baseline at the ascent (`baseline = -ascent`), so the
glyphs keep their top and hang below the line, and a `TextBlock` clips to its bounds (`ClipToBounds` is true by default
for it). CSS splits a shorter line the same way, with a negative half-leading (CSS 2.2 §10.8.1), from the primary font's
ascent and descent alone; Chromium 141 rounds each to a whole pixel and floors the half above (`font_metrics.cc`,
`line_utils.cc`'s `CalculateLeadingSpace`). Avalonia's ascent and descent are also the largest of every run's font, a
fallback's (an emoji's) among them, where CSS's are the primary font's. Base Web's flag is a 32 px emoji on a 24 px line
(20, 24, 32 and 40 px on 20, 20, 24 and 28 by size; a dropdown option's 32 on 20): measured in headless Chromium with
Metered's fonts (`tools/reference/phone-input-flag.js`), the default flag's glyph sat 8 px lower in Metered, its bottom
7 px cut, and the large one's 10.75 px lower.

**Metered's work round.** `CentredLineTextBlock` (internal; `CentredLineAccessText` as an `AccessText`), the flag
container's text: draws its first line's baseline where Chromium puts it (the primary font's rounded ascent and descent,
the half-leading floored), whatever fonts the line holds, and doesn't clip to its bounds, as CSS's inline content overflows
its line; the box round it clips, if it is an `overflow: hidden` box (the select's SingleValue). `PhoneInputFlagTests`
checks the boxes, the baseline and the rows the glyph inks, as drawn and unclipped, against Chromium's at every size and in
a dropdown option, with the flags' font and with one whose ascent and descent are larger than the primary font's.

**Base Web's type tokens (#259).** Measured in headless Chromium 141 with Metered's fonts
(`tools/reference/text-line-chromium.js`): three of Base Web's tokens are lines shorter than their font, `font250` and
`LabelSmall` (14 px on 16: Instrument Sans's rounded ascent and descent are 14 + 4), `font1250` and `DisplaySmall` (44 on
52; the display sizes are Figtree's, 1.2 em, so `font950`, 36 on 44, isn't), and `font1450` and `DisplayLarge` (96 on 112).
Avalonia's text sat 0.58, 0.8 and 2.2 px below Chromium's in them, and a `TextBlock` cut LabelSmall's descenders at the foot
of its line. Only LabelSmall and font250 are a control's: FormControl's label, Badge (primary), the Button (small), a tab,
Radio's label, ProgressBar (small), Menu's group headers, Tag (small) and a multi Select's tags. Their text is drawn by
`CentredLineTextBlock` (a presenter's text content by `CentredLineText.Kind`, where Avalonia's default template would
take it, an app's data templates first), at every size, and `TextLineTests` checks each part's
baseline as drawn (the foot of its first capital) to a device pixel at a render scaling of 4, and its inked rows to a
pixel, against Base Web's own component in Chromium, and the block itself at every token. The cap height and the
descenders aren't the place of the line: Avalonia's Skia and Chromium rasterise the same outlines up to a pixel apart
(Instrument Sans's capital at 18 px is 12.25 px tall in Avalonia, 13.25 in Chromium, on the same baseline, whatever
Avalonia's `TextHintingMode`). Chromium's rounding also
moves text on a line taller than its font, by under a pixel (Avalonia centres it unrounded): by up to 0.6 px at Base Web's
other tokens (`font950` 0.6 px lower in Avalonia, `LabelLarge` 0.48 lower, `LabelMedium` 0.24 higher), which the
centred line follows where it draws; other text (the controls' parts in a token whose line is taller than its font, a
text box's, an app's own) is still on Avalonia's line, within 0.6 px of Chromium's at Base Web's tokens
(`docs/deviations.md`).

**Look again** when Avalonia is upgraded: a line that centres a shorter line height as CSS does, with Chromium's rounding,
would let these be `TextBlock`s again; the tests keep holding either way.
