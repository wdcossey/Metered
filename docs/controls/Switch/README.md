# Switch

Base Web's `Switch` and `StatefulSwitch` (baseui 18.2.0, `switch/`), as `Metered.Controls.Switch`, an Avalonia
`ToggleButton`.

<p>
<img src="../../preview/light__switch-1.png" width="270" alt="Switch, light">
<img src="../../preview/dark__switch-1.png" width="270" alt="Switch, dark">
</p>

The sample's page, drawn headless by `PreviewGallery` in Instrument Sans, the substitute for Uber Move Text
([ADR 0003](../../decisions/0003-font.md)).

## Which switch

Metered reproduces Base Web's v2 controls (the developer's decision of 2026-11-17). Base Web's v1 `Checkbox` had a
toggle style (`checkmarkType="toggle"`); 18.2.0 has a component of its own for it, `baseui/switch`, which this is.
Read from `node_modules/baseui/switch/` (`switch.js`, `styled-components.js`, `constants.js`, `types.d.ts`), its
scenarios and its browser test (`src/switch/__tests__/`), and its documentation page and examples
(`documentation-site/pages/components/switch.mdx`, `documentation-site/examples/switch/`), at commit
`3adb0478c96569dc4e593ab39c24f36dc59e39f5`, the 18.2.0 publish. Neither the page nor its yard config marks a prop
deprecated.

On Avalonia's `ToggleButton`, not its `ToggleSwitch`: Base Web's switch is a checkbox input with one label, and
Avalonia's `ToggleSwitch` brings on and off content and a knob that drags, which Base Web's doesn't have.

## API

| Base Web | Metered |
|---|---|
| `checked` | `IsChecked`, which a click, Space, or an Enter pressed on it toggles on its release |
| `disabled` | `IsEnabled` |
| `children` | `Content`, the label |
| `size` (`SIZE.default`, `SIZE.small`) | `Size` (`SwitchSize`) |
| `labelPlacement` (`LABEL_PLACEMENT.left`, `.right`) | `LabelPlacement` (`SwitchLabelPlacement`), right by default |
| `showIcon` | `ShowIcon` |
| `overrides` | `Overrides`: `Root`, `ToggleTrack`, `Toggle`, `Label` |
| `onChange`, `onFocus`, `onBlur`, `onMouseEnter`, `onKeyUp`, … | Avalonia's own events (`IsCheckedChanged`, `GotFocus`, …) |
| `initialState`, `stateReducer` (`StatefulSwitch`) | not needed: the switch keeps its own state, which an app can bind |
| `title` | Avalonia's `ToolTip.Tip` |
| `containsInteractiveElement` | not needed: a control in the label takes its own press |
| `autoFocus`, `required`, `name`, `value`, `id`, `inputRef`, `aria-*` | not yet |

## Behaviour, as Base Web's

- The track: 52 × 32 (40 × 24 small), fully rounded, 4 padding. Off, `backgroundTertiary` with a 2 px
  `contentTertiary` border; on, `backgroundInversePrimary` and no border; disabled, `backgroundStateDisabled` with a
  2 px `borderStateDisabled` border, on or off.
- The knob: 16 off, 24 on (12 and 16 small), `contentTertiary` off, `contentInversePrimary` on, `contentStateDisabled`
  disabled; at the start of the track, centred across it (the disabled, checked knob, larger than the track's box,
  overflows it both ways, as CSS's does), and on, moved 20 along (16 small) over 350 ms on
  `cubic-bezier(0.27, 1.06, 0.18, 1.00)`, not on the first appearance. Its size changes at once: CSS transitions
  only the transform.
- `ShowIcon`: on, a checkmark in `contentPrimary`, 16 (12 small), in the middle of the knob; its path is Base Web's
  SVG's.
- On or off: `IsThreeState` is held false and a null `IsChecked` is false, as Base Web's switch has no third state.
- Under the mouse (anywhere over the switch, its label included): the track takes `hoverOverlayAlpha` off and
  `hoverOverlayInverseAlpha` on, the knob the other one, each over its fill (Base Web's `inset 0 0 0 999px` shadow).
- Focused by keyboard: a 2 px `brandBorderAccessible` outline, 2 px out from the track. Not on a click's focus.
- The label: `ParagraphMedium` (`ParagraphSmall` small), `contentPrimary` (`contentStateDisabled` disabled), 8 from
  the track and 4 down (2 small), right of the track or left of it; only when there is content. It wraps beside the
  track, which stays at the top.
- A coarse pointer (a phone or tablet) pads the switch by 8 all round (12 small), making it 48 high; a tap in the
  padding toggles it.
- Enter toggles on its release (Base Web's `onKeyUp`), Space as a checkbox's; an Enter only when it was pressed on the
  switch (difference 11). `:is-active` (Base Web's `$isActive`) is set while any pointer presses the switch or Space or
  Enter is held. As in Base Web, where switch.js's handlers are checkbox.js's, it is one state: whichever ends first
  ends it, a button's release, a key's release, or any pointer leaving the switch (a finger dragged off too); and so it
  is the checkbox's, by the same `InteractionStates`. Keys in a control in the label are that control's: they neither
  toggle the switch nor make it active, as Base Web's handlers are its hidden input's.
- While it is active and no mouse is over it, the track and the knob take the pressed tint, `pressedOverlayAlpha`,
  over their fills: Metered's, not Base Web's (difference 12).

## Held by

- `Controls/SwitchColourTests`: 40 cases (on and off × enabled and disabled × the checkmark or not × rest, mouse over,
  finger pressed, keyboard focus; light and dark): the track's fill, border and its width, the overlays, the outline,
  the knob's fill and the checkmark against Base Web's style functions (and, finger pressed, the pressed tint of
  difference 12, from Base Web's `getOverlayColor`). The states are real input.
- `Controls/SwitchLayoutTests`: 32 cases (size × placement × pointer × on and off × enabled and disabled): the parts'
  lengths and type, and where layout puts the track, the knob and the label; and a long label that wraps (33 in all).
- `Controls/BorderCornersTests` (#234): the track's ends drawn as CSS draws them, light and dark: its radius of 999 scaled
  to 16 outside and 14 inside, as `OutlinedBox` draws them.
- `Controls/SwitchTests`: toggling by click, Space and Enter (Base Web's browser test), an Enter pressed elsewhere,
  held as the focus leaves, as its panel is disabled or as it leaves the tree, an Enter taken and a default button not
  firing on it (#49), the parts' state, hover and press by mouse and finger, keyboard focus, keys in a control in the
  label, the label only with content, no third state, hover and press ending on disabling and on leaving the window,
  the coarse pointer, the transition, overrides, and the drawn checkmark (and its clip to the knob's circle), outline
  and overlay; and the pressed tint (#68): drawn under a real held touch and gone when it lifts, never by a mouse (and
  under a mouse's press the hover overlay stays), drawn by a held key, the same brush as Radio's backplate's and
  Checkbox's container's under a finger, light and dark, and a press and a key ending as on the checkbox (3 sequences):
  38 in all.
- `Sample/SwitchPageTests`: the sample's page, 3.

The part themes are generated (`tools/tokens/switch.js`): the switch's style functions evaluated on Base Web's theme
with each colour replaced by its own name, for every combination of the states, written by `parts.js`'s theme writer
as the fewest layered state styles (as the checkbox's are), and checked to reproduce Base Web's for each combination. The pressed tint (difference 12) is added to
Base Web's declarations there, and the generator checks that a press changes nothing else. The oracle
(`tools/reference/switch.js`) evaluates the same functions on the real light and dark themes, and adds the tint on
its own.

## Known differences

1. **No `Input` part.** Base Web's hidden `input` is the switch itself.
2. **Hover is a mouse's.** Base Web's `$isHovered` comes from `mouseenter`, which a phone's browser fires on a tap;
   here a finger never hovers (ADR 0001). A press is any pointer's.
3. **A disabled switch draws no hover overlay.** Base Web's overlays don't look at `$disabled`, and its root's
   `onMouseEnter` fires over a disabled switch, so a browser tints one under the mouse. Avalonia doesn't hit-test a
   disabled control (measured for Radio: the hit is the window's presenter), so it never sees the mouse. For the same
   reason the not-allowed cursor isn't shown; the theme still sets it.
4. **`@media (pointer: coarse)` is the platform**: Android and iOS are coarse, desktops fine.
5. **The root is the v2 controls' panel** (`LabelRootPanel`): Base Web orders the label before the track in its markup for the
   left placement; here the panel's `LabelFirst` lays it out first. `verticalAlign: middle` (the inline box's place in
   a line of text) has no equivalent: the switch's alignment is its parent's.
6. **The track and knob are drawn by `OutlinedBox`** and `SwitchToggle`: the overlay (Base Web's `inset 0 0 0 999px`
   shadow), the outline (CSS's `outline` and `outline-offset`) and the checkmark (a background image in CSS), which a
   `Border` can't take as tokens.
7. **Off, the knob's transform is `translateX(0px)`**, where Base Web sets none, so that Avalonia's transition has two
   ends to move between.
8. **Right to left isn't done.** Base Web negates the knob's move and swaps the label's padding when the theme's
   direction is `rtl`; Metered's themes are generated for left to right, and a `FlowDirection` of `RightToLeft` hasn't
   been tried.
9. **Accessibility is Avalonia's `ToggleButton`'s**: Base Web's `role="switch"` and its `aria-*` props aren't mapped yet.
10. **Fonts**: Base Web's stack starts with Uber Move, which can't ship ([ADR 0003](../../decisions/0003-font.md)).
11. **Enter is the switch's** (the developer's decision of 2026-11-18, #49: the checkbox's rule, for both). Base Web's
    `onKeyUp` toggles on any Enter let go on its input, one pressed on another control whose release finds the switch
    focused included, and lets the key go on to the page. Here only an Enter pressed on the switch toggles it, and the
    switch takes it, press and release, so a window's default button (`IsDefault`) doesn't act on it too. An Enter
    pressed elsewhere is let go unhandled. Why: in a window one Enter has one effect, not a toggle and a default
    button's click, and an Enter whose press went to another control (which may have moved the focus) isn't the
    switch's; and the checkbox and the switch keep one rule.
12. **A press draws the pressed tint** (the developer's decision of 2026-11-20, #68: the tint Radio and Checkbox have).
    Base Web's switch has none: no style in `switch/styled-components.js` reads `$isActive` or CSS's `:active`. Radio
    and Checkbox draw radio-v2's and checkbox-v2's pressed tint while a finger is held (their differences 3 and 2), so
    here the switch does too: while it is active and Base Web draws no overlay (no mouse over it), the track and the
    knob each take Base Web's `getOverlayColor`'s `pressedColor` (`utils/get-shared-styles.js`, the function radio-v2's
    and checkbox-v2's style functions take theirs from, whose comment names the switch among its users), which is
    `pressedOverlayAlpha`, as an `inset 0 0 0 999px` overlay over the fill, as Base Web's hover overlay is drawn. Why:
    one look under a finger across Metered's three v2 toggles, and touch feedback on a mobile-first library, where a
    held finger on Base Web's switch shows nothing. The trigger is the checkbox's box's: `:is-active` without
    `:is-hovered`, so a held finger and a held Space or Enter draw it, a mouse over the switch never does (pressed, it
    keeps the hover overlay, as radio-v2's inner disc and checkbox-v2's box keep theirs), and disabled draws none.
    Where: Base Web's switch has no backplate, the plate Radio's and Checkbox's `:active` tints, so the tint goes on
    the overlay the track and the knob already draw for the hover, with no part or template added. It is the one token
    on both parts, on or off, as Radio and Checkbox use one: on a checked track, filled `backgroundInversePrimary`, it
    doesn't show in the light theme (black on black) and is faint in the dark one, and there the knob shows it. Base Web's hover takes
    `hoverOverlayInverseAlpha` on the parts filled with an inverse colour; the press's counterpart,
    `pressedOverlayInverseAlpha`, isn't used.
