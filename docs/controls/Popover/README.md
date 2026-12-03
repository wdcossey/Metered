# Popover

Base Web's `Popover` and `StatefulPopover` (baseui 18.2.0, `popover/`), as one `Metered.Controls.Popover`, an Avalonia
`TemplatedControl`: content shown in a layer against its anchor, opened by a click or a hover, placed as popper.js places
it, dismissed by a click outside and Escape. Its anchoring (`Tether`) and its dismissal (`Layers`) are shared, for Select
(#97) and Menu (#107).

<p>
<img src="../../preview/light__popover-1.png" width="270" alt="Popover, light: always open, the examples' anchors">
<img src="../../preview/dark__popover-2.png" width="270" alt="Popover, dark: the placements and the overrides example">
</p>

The sample's page, drawn headless by `PreviewGallery` in Instrument Sans, the substitute for Uber Move Text
([ADR 0003](../../decisions/0003-font.md)). The documentation's placements, from `PopoverFrames`' gallery (headless),
every other one with its arrow:

<p>
<img src="frames/popover-gallery-light.png" width="390" alt="Popover's placements, light">
<img src="frames/popover-gallery-dark.png" width="390" alt="Popover's placements, dark">
</p>

## Which popover

Read from `node_modules/baseui/popover/` (`popover.js`, `stateful-container.js`, `styled-components.js`, `utils.js`,
`constants.js`, `default-props.js`, `types.d.ts`), the layer it renders in (`layer/layer.js`, `layer/layers-manager.js`,
`layer/tether.js`, `layer/utils.js`), popper.js 1.16.1, which `tether.js` drives, its scenarios and end-to-end tests
(`src/popover/__tests__/`: `popover.scenario.tsx`, `popover-click.scenario.tsx`, `popover-hover.scenario.tsx`,
`popover-large-margin.scenario.tsx`, `popover-position.scenario.tsx`, `popover.e2e.ts`, `popover-autofocus.e2e.ts`) and
its documentation page and examples (`documentation-site/pages/components/popover.mdx`, `examples/popover/`) at commit
`3adb0478c96569dc4e593ab39c24f36dc59e39f5`, the 18.2.0 publish. There is no `popover-v2`, the page has no deprecation
notice, and no prop is marked deprecated.

## API

| Base Web | Metered |
|---|---|
| `children` (the anchor) | `Anchor`, the XAML content; `AnchorTemplate` |
| `content`: a node, or a function (StatefulPopover's is given `{close}`) | `Content`: any content (text, a control, data with `ContentTemplate`), or a `Func<Action, object?>` called with a function that closes it each time it opens; shown by the `Inner` part |
| `isOpen` (Popover), `initialState` (StatefulPopover) | `IsOpen`, two-way |
| `triggerType` (`click`, `hover`) | `TriggerType` (`Click`, `Hover`) |
| `placement` (`auto` and the twelve) | `Placement` (`PopoverPlacement`); the one popper.js chose is `ActualPlacement` |
| `showArrow`, `popoverMargin` (8) | `ShowArrow`, `PopoverMargin` |
| `onMouseEnterDelay`, `onMouseLeaveDelay` (200 ms) | `MouseEnterDelay`, `MouseLeaveDelay`, in milliseconds |
| `animateOutTime` (0 ms) | `AnimateOutTime`, in milliseconds |
| `autoFocus` (true), `focusLock` (false), `returnFocus` (true) | `AutoFocus`, `FocusLock`, `ReturnFocus` |
| `accessibilityType` (`menu`, `tooltip`, `none`) | `AccessibilityType` |
| `ignoreBoundary` | `IgnoreBoundary` |
| `dismissOnClickOutside`, `dismissOnEsc` (StatefulPopover's, true) | `DismissOnClickOutside`, `DismissOnEsc` |
| none: Base Web's follows its anchor out of view | `AnchorOutOfViewMode` (`PopoverAnchorOutOfViewMode`): `Hide`, the default, or `Follow`, Base Web's (known difference 3, #166) |
| `onOpen`, `onClose` (StatefulPopover's), `onClickOutside`, `onEsc` | the routed events `Open`, `Close`, `ClickOutside`, `Esc` |
| `onClick`, `onMouseEnter`, `onMouseLeave`, `onFocus`, `onBlur` (on the anchor) | the anchor's own Avalonia events |
| `overrides` (`Body`, `Arrow`, `Inner`) | `Overrides`, the same three parts |
| `StyledPadding` (12 px) | the `Popover.StyledPadding` theme, for a `Border` round content |
| `mountNode`, `renderAll`, `popperOptions`, `stateReducer`, `focusOptions`, `id`, `data-baseweb` | none (known difference 9) |

The states, set on the popover and its three parts (popover.js's `sharedProps`): `:is-open`, `:is-animating`,
`:show-arrow`, `:is-hover-trigger`, and `:placement-*`, the placement popper.js chose (`:placement-bottom-left`).

## Built on Avalonia's `Popup`

The template is the anchor's presenter and a `Popup` whose child is `Body`, its `PopoverBodyPanel`, `Arrow` and `Inner`
(the decision, with `FlyoutBase` and a hand-made overlay against it, is the plan on #106):

- **In the template**, so the three parts are named template parts with `Popover.Styled{Part}` themes and overrides, as
  every Metered control's are (ADR 0001); the content is a logical child, so data context and inherited text flow from
  the page.
- **In the window's overlay layer** (`ShouldUseOverlayLayer`), as Base Web's layer is in the page, never outside the
  window; on Android and iOS the overlay is all there is. A window needs a template with an overlay layer, as every
  theme's window has (known difference 8).
- **Placed exactly** by `Tether`: `AnchorAndGravity`, top-left to bottom-right, the offset in the window's coordinates,
  no constraint adjustment. Avalonia's popup puts its child's border box at its offset, its margin round it, so the body's
  margin is added to popper.js's offset (its margin box's). The popup follows: the anchor's box, the body's size and the
  window's size are read after each layout pass, and a change places it again, as popper.js's update on a scroll or a
  resize and `Tether`'s on a size change.
- **Light dismiss and Avalonia's placement are off**: Metered does Base Web's own. The popup's host clips its child and
  keeps Tab inside it; Base Web's layer does neither, so the host's clip is turned off (the body's shadow reaches past its
  box) and Tab may leave it unless the focus is locked.
- **Cut to the window's safe area** (#129, the developer, 2026-11-24): the overlay layer covers the whole screen, a
  phone's status and navigation bars included, where a phone's browser ends its page above them. So the safe area (the
  client area less `TopLevel.InsetsManager`'s `SafeAreaPadding`: on the Pixel 8, 50.29 at the top and 24 at the foot)
  is popper.js's viewport, which `auto` and `flip` keep to, and the popup's host is clipped to it: nothing of the body,
  its arrow or its shadow is drawn over the bars, and the part cut off takes no press. It still follows its anchor, so
  one whose anchor has scrolled under a bar is cut away with it, as a browser's below the fold. Read
  again when the safe area changes (`SafeAreaChanged`: a rotation, the bars shown or hidden); with no bars (a desktop
  window), no clip. Select's dropdown and Menu's child menu, both Popovers, are cut the same.
- **Hidden while its anchor is out of view** (#166): one whose anchor has scrolled wholly out of its scroll viewer's view
  is hidden, by default, until the anchor comes back (known difference 3). What is hidden is the body, not the popup's
  host, which stays shown and empty: Avalonia's UI Automation tree loses a host hidden after the overlay layer has listed
  it, and Windows' whole-tree search fails ([Avalonia's issues](../../avalonia-issues.md), 7; #195).

### For Select and Menu

- **`Tether.Compute`** (`internal`): the anchor's rectangle, the body's border-box size and margins, the arrow's size,
  the placement, the viewport and `preventOverflow`'s boundaries; it gives the placement chosen, the margin box's
  offset and the arrow's offset, as popper.js's first update does with Base Web's options. A dropdown builds on the
  Popover (Select renders its dropdown in one, with `PopoverMargin` 0) or calls `Tether` itself.
- **`Layers.Of(topLevel).Add(new Layer(onEscape, onDocumentClick))`** (`internal`): Base Web's `LayersManager`. A layer
  added is on top; Escape's release goes to the top layer's handler, a press (a finger's tap) to the top click layer's
  with the element pressed, which decides whether it was outside (`Layers.IsWithin`), and Avalonia's back request, not yet
  handled below the top level, to the top layer whose `onBack` (optional, Metered's) returns true, which handles it. Dispose the result to take
  it off.

## Behaviour, as Base Web's

From `stateful-container.js` and `popover.js`:

- **A click trigger** toggles on a click on the anchor: a button anchor's `Click` (a press and release, a tap, Enter or
  Space), any other anchor's tap or click (a second one soon after is Avalonia's double tap, and a click all the same).
- **A hover trigger** opens `MouseEnterDelay` after a mouse enters the anchor, and closes `MouseLeaveDelay` after it
  leaves, unless it reaches the body first; leaving the body closes it after the same delay. Keyboard focus on the anchor
  (Tab or the arrow keys, Base Web's `isFocusVisible`) opens it; losing it closes it unless `AutoFocus` or `FocusLock`
  (which is why a default hover popover stays open when the anchor loses focus). Its body takes no pointer for its
  first 0.1 s each time it opens (`animationName`). A finger never hovers: a finger's or a pen's tap on its anchor toggles
  it instead (known difference 2).
- **Dismissal** (`layer.js`, `layers-manager.js`): a press outside the anchor and the body closes a click popover
  (`onClickOutside`, `DismissOnClickOutside`); a hover popover has no such handler, unless a tap opened it (known difference 2).
  Escape's release closes it (`onEsc`, `DismissOnEsc`). Each goes to the layer on top only: of two popovers open, the later; of a popover in
  another's content, the inner one, and a press in its body is inside it and never reaches the outer. A popover that
  closes keeps its layer until it is gone (20 ms on), and one opened again in that time keeps its place in the stack
  (unless it then takes the document click where it didn't, or the other way: known difference 2).
  **Touch:** a mouse's or a pen's press is Base Web's `mousedown`; a finger's is a tap (its release within the
  platform's tap distance), as a phone's browser sends `mousedown` only for a tap, so a finger's drag outside (a page
  scrolled) leaves it open.
- **Back** (Metered's, known difference 12): Avalonia's back request (a phone's back button or gesture, Alt+Left on
  desktop), if nothing on its route has handled it, closes the topmost open popover that Escape would close
  (`DismissOnEsc`) and is handled, so an app's own Back (the sample's shell) doesn't run; a popover without
  `DismissOnEsc`, or already closing, is passed over for the one below. With none, the request is left to the app.
  `Esc` isn't raised; but a controlled popover whose Escape handler closes it (Select's dropdown, #97, and a child menu's,
  #131: the internal `EscOnBack`) takes the request as its Escape: `Esc` is raised, and the request is handled if that
  closed it. **Android's back key is no Escape** (#191): Avalonia's Android backend sends Back as an Escape key down and
  up before the request, with no symbol and no Escape key (`AndroidBackKey`, docs/avalonia-issues.md), so it closes
  nothing on its release and one Back is the request alone: it closes one popover, and the next Back goes on to the app,
  as a phone's browser sends Base Web no Escape for Back. A keyboard's Escape key on Android is Escape.
- **Placement** (`tether.js`, popper.js): `Tether` is popper.js's first update with Base Web's options, ported, its
  quirks kept (a side read after a modifier moved the other is the one computed before, sizes are whole pixels, `auto`'s
  areas are the viewport's unpadded size): `auto` (the side with the most room that the body fits), the placement's start
  or end, `preventOverflow` (padding 0, Base Web's; off with `IgnoreBoundary`), `keepTogether`, the arrow, and `flip` (to
  the other side when the body overlaps the anchor or leaves the viewport less 5 px); the viewport is the window's safe
  area (above). The body's margin is read as
  popper.js reads it, its own: the margin at Base Web's state's placement, which is the one asked for until popper.js
  has run (none for `auto`) and the one chosen after. The new margin is popper.js's next update at once (known
  difference 11). When it has gone, the state's placement goes back to the one asked for.
- **What counts as inside**: the anchor and the body, and a popup the content opened (a text box's menu, a combo box's
  drop-down: a host of its own, its logical parent the content).
- **Its entrance** (`getBodyStyles`): shown at opacity 0 at its start, `getStartPosition`'s, 16 px towards the anchor
  (12 with the arrow, 2 × `popoverMargin` without); 20 ms after it is placed (`ANIMATE_IN_TIME`), `$isAnimating`: opacity
  1 and its place over 0.1 s on `easeOutCurve`. **Its exit**: `$isOpen` goes false at once, opacity 0 over
  `animateOutTime` on `easeInCurve` (at once by default); it is gone 20 ms plus `animateOutTime` later. Opened again in
  that time, it stays.
- **Focus** (`react-focus-lock`): once placed, focus goes to the first focusable element inside (`autoFocus`), unless it
  is a tooltip or focus is already inside; shown with the focus ring if focus was the keyboard's. `FocusLock` keeps Tab
  inside the body and gives focus back to where it was when it closes (`returnFocus`; Avalonia's popup does this for every popover: known difference 4), never for a hover popover or a
  tooltip.
- **Accessibility** (`getAnchorProps`, `getPopoverBodyProps`): a tooltip's body is a tooltip to UI Automation, and its
  text is the anchor's help text while it is open (`aria-describedby`), new content's at once (#154).

From its style functions (`styled-components.js`): `Body` in `backgroundTertiary`, `popoverBorderRadius`, `shadow600`,
its margin on the side facing the anchor `ARROW_SIZE + popoverMargin` (`getPopoverMarginStyles`); `Arrow` a 9 px
(`ARROW_WIDTH`) square turned 45° in `backgroundTertiary` with `shadow600`, `ARROW_SIZE - 2` = 4 px beyond the body's
side and popper.js's offset along it (`getArrowPositionStyles`), drawn under `Inner`, which covers its inner half;
`Inner` in `backgroundTertiary`, the radius, `contentPrimary` text.

What the theme holds and what the popover gives its parts: the theme holds each part's look by state, generated; the
body's margin and its entrance's start depend on `popoverMargin`, a number, and its exit's transition on
`animateOutTime`, so the popover gives those from Base Web's helpers (`getPopoverMarginStyles`, `getStartPosition`) at
the template's priority, below an override's (an override of the body's margin wins, and the body is placed with it),
and the arrow's offset as its margin. The exit's transitions are the body's own value for the exit alone, above the
theme's entrance, so its opacity goes over them the moment the state changes.

## Held by

- `Controls/PopoverTetherTests`: `Tether` against popper.js itself, 1443 cases from `tether.g.json`: eleven anchors
  (the middle, each corner and edge, the page's width, a fractional one, two out of the page), three bodies (small, wide,
  taller than the room on either side), each placement, with and without the arrow, a margin of 8 and of 0, and no
  boundary: the placement chosen, the body's offset and the arrow's, on popper.js's first update and on its next ones
  with the margin at the placement chosen.
- `Controls/PopoverLayoutTests`: the body and the arrow drawn where popper.js and Base Web put them, popper.js run
  again with the margin at the placement chosen (200 cases: four anchors including a fractional one laid out unrounded,
  and every case whose next update moves it); every `getPopoverMarginStyles` and `getStartPosition` case
  (96); the margin given at the placement chosen.
- `Controls/PopoverColourTests`: Body's, Arrow's and Inner's fill, radius, shadow and text colour, light and dark; the
  arrow's size and turn; `StyledPadding`; the entrance's transitions and none before or at the exit; a hover body's first
  0.1 s.
- `Controls/PopoverTests`: Base Web's defaults; a click, a tap, a button's click, Enter and Space; a hover trigger not
  opened by a click; a press outside (a press, not a click), inside the body, on the anchor; a finger's tap and drag
  outside; `DismissOnClickOutside`; a hover popover not closed by a press; Escape on its release, `DismissOnEsc`; the
  top layer of two, and a popover in another's; the hover delays, the body keeping it open, a finger not hovering,
  keyboard focus, `AutoFocus` and the blur; the entrance from its start, the exit at once and over `animateOutTime`,
  opened again during it; focus going inside or not by `AutoFocus` and accessibility type; the focus lock; content as a
  function, text, a control and data with its template; a binding following the clicks, `Open` and `Close`; opened on
  load and taken out; overrides of the three parts, and of the body's margin; UI Automation; a page that scrolls (the body leaving with its anchor, and held at the page's end); a flip
  near the window's foot; changes while it is shown (an Avalonia toggle button as the anchor, the arrow shown, the
  trigger type, a new anchor), a tab put away and back, a window close that is cancelled; a press in a combo box's
  drop-down in the content; an anchor that handles its own tap; focus in Tab's order; a finger's pointer entering a hover
  anchor; a tap toggling a hover popover, a button anchor's (not a mouse's click) and a pen's, a tap elsewhere closing one
  a tap opened (whatever `DismissOnClickOutside`, no `ClickOutside`) and a press outside not one a mouse opened, a
  finger's drag that scrolls the page opening nothing, nor a second touch soon after a tap that drags; Back
  closing the top popover then the next, passing over one without `DismissOnEsc` and one closing, left alone with none
  or when handled first, a hover popover, before the window's own handler, a mouse's back button (and one no layer
  takes, a press outside), Alt+Left; a popover a
  tap opened put away and back, opened again by a tap or a mouse as it fades out; a window with no overlay layer; an arrow shown under an override's margin; a placement changed while open.
- `Controls/AndroidBackKeyTests` (#191, Android's order for one Back, the platform faked by `AndroidBackKey.Fake`): Back
  closing the top popover alone, then the next, then going back, with no `Esc`; a hardware back key the same; a keyboard's
  Escape on Android still Escape; on another platform the same key Escape; the menu's type-ahead, Select's dropdown and
  its value, an Input's and a Textarea's `ClearOnEscape`, a slider's keyed change (their READMEs); the check, key by key.
- `Controls/PopoverFrames`: the body and the arrow's tip drawn in Base Web's fill, light and dark; the gallery above.
- `Controls/PopoverKeyboardTests` (#208, through `FakeInputPane`): the keyboard opened for an Input in a popover whose
  anchor it covers leaves the popover shown and the Input focused (Avalonia.Headless has no input method: the focus
  stands for its client), brought above the keyboard, typed into, and still so once the keyboard closes; with the keyboard
  up, an anchor under it in view and one past the page's foot or above its top out of view; one past the foot of a list
  of a fixed height, which the keyboard never cut, out of view with the keyboard up as without, and so for one ending
  where the keyboard's top comes; a page above a footer, padded, keeping its popover shown and focused; opened with the
  keyboard up, the page's view given the inset back and a list's not.
- `Controls/PopoverOutOfViewTests` (#166): hidden while its anchor is scrolled wholly out of its scroll viewer's view
  (not drawn, not hit, open all the while, no `Open` or `Close`) and shown where popper.js puts it when it comes back;
  popper.js's `hide` test on each side, the anchor touching the edge shown and a pixel past it hidden; `Follow` moving with
  its anchor over the bar; the property changed while hidden; opened while its anchor is out of view, then shown with its
  entrance; closed while hidden and opened again; no scroll viewer, never hidden; an anchor in a strip the page scrolled
  away; a popover in a hidden popover's content; focus inside taken off and given back, or left where it went; opened by
  a click or a tap on a focusable anchor, the focus inside left on nothing as it is hidden (not on the anchor), the page
  kept where it was scrolled, also as the window is activated again, and the focus given back as it is shown, or left
  on a button the user clicked meanwhile or where an app moved it as it left, and Escape after it is shown giving the
  focus back to the anchor (#214); Back
  passing over it while hidden; set by a style; a Tooltip, Select's
  dropdown and a Menu's child menu (its option scrolled out of its parent's list) hidden the same; its body hidden, its
  host left shown, empty, and the UI Automation tree holding together through a hiding and a showing; its body shown
  again once it closes, and when it comes back into the window with its anchor in view (#195).
- `Controls/PopoverSafeAreaTests`: the safe area, through a fake the tests set (`SafeArea.Fake`, as KeyboardInset's
  tests fake the input pane: Avalonia.Headless has no bars), the Pixel 8's bars: an anchor scrolled out of view below
  (the issue's case) and one under the status bar, each body cut off at the bar, its drawn pixels the window's there and
  a press there not the body's, and still following its anchor; a flip near the navigation bar as `Tether` places it in
  the safe area; the safe area changing while it is shown, to none, to side bars; opened again; Select's dropdown
  flipped above the navigation bar and cut, and Menu's child menu cut off at it.
- `Sample/PopoverPageTests`: the sample's page, 13: its place, the examples as set, a tap opening and closing, a tap
  toggling the hover example, the dismiss example, each placement; in the shell, Back closing the overrides example (brought into view: hidden below it, #166) and
  then a popover a tap opened, passing over the always-open example, then going back; Metered's own text field example
  (#199, for a phone's soft keyboard over an open popover): in the shell, low on the page at its end, opened by a tap with
  its Input focused and closed by Back, and by Android's Back (its Escape key first, #191) with the Input typed into, the
  shell staying on its page; on the page alone, opened by a tap with its Input
  focused, typed into, its Textarea tapped and typed into with Enter, open throughout, and closed by a tap outside; by
  mouse and keys, opened by a click with its Input focused, typed into and closed by a click outside; the overrides example, open from
  the start and hidden, shown beside its anchor and drawn in its fill when the page's end brings the anchor in, and
  closed by a press on the shell's footer or a tap on another popover's anchor, each a press outside it (#195).
- `Sample/AutomationTreeTests` (#169, #195): with the Popover page in the shell, its always-open example hidden and shown
  again and the overrides example shown at the page's end, the tree holding together at each step.
- `Sample/AndroidBackTests` (#191): in the shell, Android's one Back (an Escape key down and up, then the request)
  closing the Popover page's click example, the Menu page's child menu and the Select page's dropdown, each alone, the
  shell staying on its page; the second Back leaving it.

The oracle: `tools/reference/tether.js` runs popper.js 1.16.1 (`node_modules/popper.js`) in headless Chromium on plain
boxes in a 390 × 844 page with `TetherBehavior`'s and `Popover`'s options and the margin Base Web's Body has before
popper.js runs, and writes `tools/reference/tether.g.json` (generated; by hand, as `fonts.js`: it needs a Chromium, not
the network). `tools/reference/popover.js` folds it into `popover.oracle.json` with the style functions evaluated on the
real themes, the helpers, the constants and the default props, so `cases.js --check` needs no browser. The part themes
are generated (`tools/tokens/popover.js`): the style functions evaluated with each colour, radius and shadow replaced by
its token's name, for every combination of the states, through radio.js's writer as the fewest layered styles, with the
entrance's transition and the hover body's pointer as Base Web's.

## Known differences

1. **Controlled and stateful are one** (as ButtonGroup's and RadioGroup's): a click on the anchor, a click outside and
   Escape set `IsOpen` whatever bound it. Base Web's controlled `Popover` only calls `onClick`, `onClickOutside` and
   `onEsc`; its `StatefulPopover` changes its own state. `DismissOnClickOutside` and `DismissOnEsc` false give the
   controlled behaviour for those two. `Open` and `Close` are raised whenever it opens or closes, an app's change
   included, where StatefulPopover's `onOpen` and `onClose` are called for its own changes.
2. **A tap toggles a hover popover** (the developer, 2026-11-23, #123). A finger never hovers (touch first; as Radio's,
   Checkbox's and Switch's `:is-hovered`), so a finger's pointer entering the anchor opens nothing; a finger's or a
   pen's tap on the anchor opens a hover popover and a second closes it. A tap is the anchor's own press and release,
   the release within the platform's tap distance: a button anchor's too, a control's in the anchor's content too (as a
   click popover's anchor takes every click), not a drag, nor one a scroll viewer took. Not Avalonia's `Tapped`, whose
   second touch within the double-tap time is a `DoubleTapped` at its press, before a drag from it is known. Opened by a
   tap, its layer takes the document click, so a tap (or a press) elsewhere closes it, as a phone's browser's
   `mouseleave` closes Base Web's: at once, whatever `DismissOnClickOutside` says, and with no `ClickOutside`, which a
   hover layer has none of. Opened by a mouse or keyboard focus, it is Base Web's hover layer, which a press outside
   leaves open (also when it opens so while one a tap opened fades out). As a click layer on top, a tap outside goes to
   it alone, not to a click popover below it (one a tap outside doesn't close, as the tap on the hover anchor would
   first have closed any other). A mouse is unchanged: hover opens and closes it, a click does nothing. A phone's
   browser fires `mouseenter` on a tap, so Base Web's opens on a tap and stays open until a tap elsewhere (its
   `mouseleave`, after `onMouseLeaveDelay`), and a second tap on the anchor leaves it open.
3. **`preventOverflow` keeps the body inside what the anchor's scroll viewer scrolls, all of it.** popper.js keeps it
   inside the anchor's scroll parent: in a page that scrolls as a document (Base Web's layer is in the body), the whole
   document, so a popover goes off the screen with its anchor; in a scrolling element, that element's box. An app's page
   is a scroll viewer: Metered takes what it scrolls as the document, so a popover goes with its anchor, as on
   baseweb.design (`flip` keeps to the window, the viewport). A popover in a small scrolling box inside a page leaves
   that box with its anchor, where popper.js would hold it at the box's edge. Without a scroll viewer, the viewport: the window's safe area (#129). The overlay layer is the
   window's: a popover that follows its anchor under something above the page (an app's bar) is drawn over it, where a
   browser's page takes it off the top of the screen. The system's bars are not: nothing is drawn over them (#129: Built
   on Avalonia's `Popup`).
   **Hidden while its anchor is out of view** (decided on the 2026-11-28 decisions page, card 1; #166; its choices kept on the 2026-11-30 decisions page, cards 1 to 5).
   `AnchorOutOfViewMode`, a styled property (a style or a theme sets it; a `Popover` selector reaches Select's dropdown
   and Menu's child menus too, `Tooltip` the tooltip), is `Hide` by default: while the anchor is wholly outside its
   scroll viewer's view (the `ScrollContentPresenter`'s box), the popover's layer is hidden (its body; its popup's host
   stays shown, empty, #195): not drawn, not hit. It stays open (`IsOpen` doesn't change, no `Open` or `Close`), keeps its layer (Escape and a press
   outside still reach it and close it; Avalonia's back request passes over it, to the layer below or the app, as there
   is nothing seen to close), loses the focus it held while hidden, to nothing, as a browser's focus fixup leaves it on
   the body (Avalonia would give it to the element its window's focus scope last had, the anchor when a click or a tap
   on a focusable one opened it, and the page's scroll viewer would bring that into view, snapping the page back: the
   popover sends that move to nothing, and has the window forget that element while hidden, which its activation would
   focus too, giving it back as the body is shown or the opening ends, so closing still gives the focus to the anchor,
   #214, docs/avalonia-issues.md §8) and gets it back as it is shown, even after a tap on empty page while hidden, which
   leaves the focus on nothing (kept 2026-12-03), unless the focus has gone to another element meanwhile; a
   Select's keys still drive its hidden dropdown, as the select keeps the focus, and is placed again as it is shown, as soon as any of the anchor is in view, where
   popper.js puts it then. "Wholly out" is popper.js 1.16.1's own `hide` modifier (`dist/popper.js`, `function hide`): the
   reference's rectangle against `preventOverflow`'s boundaries, which are the anchor's scroll parent's own box when it
   is a scrolling element (`getBoundaries`; Metered's `preventOverflow` boundaries are what a page scrolls, which an
   anchor never leaves, so the scroll viewer's view is the box tested), by four strict comparisons, so an anchor touching the edge is in (`Tether.OutOfBoundaries`). popper.js
   computes it and sets `x-out-of-boundaries`, but Base Web's `applyReactStyle` never reads it, so Base Web's popover
   follows: `Follow`. Beyond popper.js: every scroll viewer round the anchor is tested, not only its nearest, so an anchor
   in a strip or a list that the page has scrolled away is out of view; an anchor in another popover's hidden layer (a
   child menu's option, its menu's popover hidden) is out of view with it; and it hides with `IgnoreBoundary` too
   (popper.js runs `hide` only after `preventOverflow`; a child menu has it off). Built on the overlay layer's host, as
   the safe area's cut is: a template whose popup isn't in the overlay layer hides nothing. Tested in
   `PopoverOutOfViewTests`.
   **A phone's keyboard doesn't put an anchor out of view** (#208; kept 2026-12-02): a scroll viewer's view is tested as it is with no
   keyboard: its height read while no `KeyboardInset` round it has an inset is kept, and with the keyboard up it is
   tested as high as that, so whatever the keyboard cut off it (a page ending at the decorator's foot, or above a footer,
   or padded) is given back, and a view the keyboard never touched (a list of a fixed height) is tested as it is. A view
   first read with the keyboard up (a popover opened then) gets the inset back if it ends at the foot of the room the
   decorator leaves above the keyboard. A phone's browser keeps its layout
   viewport, which popper.js's boundaries read, as the keyboard opens, and resizes only the visual viewport (CSS Viewport
   Module Level 1, `interactive-widget`, `resizes-visual` its default; Chrome on Android's since 108). Tested with the
   keyboard, an anchor under it is in view and one past the view's foot out of it. Found on the Android emulator: the
   keyboard opened for a text field in a popover whose anchor it covered hid the body, the focus went with it, and Android
   hid the keyboard again, at every tap. `KeyboardInset` brings the field above the keyboard in a page that scrolls (its
   README); in one that doesn't, nothing moves it. Tested in
   `PopoverKeyboardTests` and `ShellKeyboardTests`.
4. **Focus goes back to the anchor when it closes, with or without a focus lock, whatever `ReturnFocus` says.** Base Web's leaves focus on the page when the
   focused element inside goes; Avalonia's popup gives focus back to what had it before it opened.
5. **A menu's anchor isn't marked as having a popup or expanded** (`aria-haspopup`, `aria-expanded`,
   `aria-controls`/`aria-owns`): Avalonia has no way to add an expand state to another control's automation peer. A
   tooltip's description is its text as the anchor's help text (a string, where `aria-describedby` names an element), as
   FormControl's caption.
6. **The sample's placements open on a click**, so a finger can open them; Base Web's example opens them on hover.
7. **The window's overlay layer**: a popover in a window without a template (no theme's) shows nothing, where Avalonia's
   popup would throw.
8. **Closed as its window closes.** Avalonia 12.1.4 fails taking down a window with an overlay popup open in another's
   content (each closes itself as the overlay layer's children are walked), so a popover closes on its window's
   `Closing`, and is shown again if a handler cancels the close.
9. **Not ported:** `mountNode` (the overlay layer is the window's), `renderAll` (server-side rendering), `popperOptions`
   (popper.js's own modifiers), `stateReducer`, `focusOptions`, `id` and `data-baseweb`.
10. **On a phone, tried on a Pixel 8** (Android 17, 2026-11-23, #119, the build before #123): a tap on a click anchor
    opens it, a drag that scrolls the page leaves it open and it goes with its anchor, a tap elsewhere closes it. Found:
    an anchor scrolled out of view *below* leaves its popover drawn at the screen's foot over Android's navigation bar
    (the overlay isn't limited to the page's viewport; a browser's would be below the fold). Decided 2026-11-24 (#129):
    nothing is drawn over the system bars; since, the popover is cut to the safe area (above), tried headless only, with a
    fake safe area. Still to check on the phone: the cut at the Pixel's own bars (the issue's case, the Overrides
    example, and one under the status bar), a flip against the navigation bar (a Select near the screen's foot), a
    rotation, gesture and three-button navigation, and the keyboard up (the safe area is read as the bars alone: Avalonia's
    `SafeAreaPadding`, which `AutoSafeAreaPadding` pads the page by, holds no keyboard, as its Android backend was read for
    KeyboardInset, docs/controls/KeyboardInset). Again on 2026-11-24 (main with #123): a tap on a hover
    anchor opens it and a second closes it; with one open, Back closes it and the page stays. On the Android emulator
    (Android 15, 2026-11-30, #191), one Back closed the open popover and left the page too: Avalonia's Android backend
    sends Back as an Escape key first, which closed it on its release. Since #191 that key is no Escape (known
    difference 12), tried headless; to try again on the emulator and the Pixel. Not tried yet: the
    placements' flips near the edges, a text field in a popover under the keyboard, and everything in a real window (the
    hover trigger under a mouse, focus, the overlay unclipped).

11. **A new margin is placed at once.** When popper.js has chosen a placement, Base Web's body takes the margin at it,
    but popper.js runs again only at the next scroll, resize or change of size: a body that opens with `auto` and goes
    above or to the left of its anchor touches it until then (Base Web's margin is on the far side), and a flip near an
    edge can leave it a few pixels off. Metered runs popper.js's next update at once (`tether.g.json`'s `steady`, which
    the drawn cases are held to), so it never shows that. The alternative: Base Web's first update kept until the
    anchor moves.
12. **Back closes the top popover first** (the developer, 2026-11-23, #123; a popover hidden while its anchor is out of view is passed over, #166, kept on the 2026-11-30 decisions page, card 4). Base Web has no counterpart: a browser's
    back button leaves the page. Avalonia's back request closes the topmost open popover that Escape would close
    (`DismissOnEsc`) and is marked handled, so the sample's shell stays on its page; with none open the shell goes back.
    It is a request nothing on its route below the top level has handled: `Layers` takes it by a class handler on
    `TopLevel`, before an app's own `BackRequested` on its window, however early that was added. `Esc` isn't raised.
    A popover that Escape wouldn't close is passed over, even one in the content of the popover below it, which closes
    and takes it with it. A hover popover open under a mouse closes on a desktop's Alt+Left as on Escape. A mouse's back
    button is Avalonia's back request, raised (Avalonia 12.1.4) before the button's press, which is routed only if the
    request went unhandled: one a popover took closes it and goes no further; one no layer took (a popover Escape
    wouldn't close) goes on to the app, and its press, as any other, closes a click popover outside it, as a browser's
    `mousedown` would. On Android, the Escape key Avalonia sends before the request for Back is no Escape (#191,
    `AndroidBackKey`), so one Back closes one popover, as the request alone does elsewhere.
13. **On Android, a soft keyboard's Escape key is taken as Back** (forced, #191). Avalonia's Android backend sends Back as
    an Escape key with no symbol and no physical key (or `BrowserBack`, a hardware back key), and a soft keyboard's
    `KEYCODE_ESCAPE` comes the same, with no scan code and no character (`AndroidKeyboardEventsHelper`,
    docs/avalonia-issues.md 5), so it can't be told apart: it closes no popover on its release, clears no Input,
    Textarea or closed Select, and is no letter of a menu's type-ahead; no back request follows it, so it does nothing,
    where a phone's browser sends Base Web an Escape for it. A hardware keyboard's Escape key (its scan code, `PhysicalKey.Escape`) is Escape.
