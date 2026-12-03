# MaskedInput

Base Web's `MaskedInput` (baseui 18.2.0, `input/masked-input.js`), as `Metered.Controls.MaskedInput`: an `Input`
([`docs/controls/Input`](../Input/README.md)) whose text is held to a mask, with react-input-mask 2.0.4's rules and
handlers ported into Metered (no new dependency; its MIT notice is in `licenses/react-input-mask.txt`, packed).

<p>
<img src="../../preview/light__maskedinput-1.png" width="270" alt="MaskedInput, light">
<img src="../../preview/dark__maskedinput-2.png" width="270" alt="MaskedInput, dark, scrolled">
</p>

The sample's page, drawn headless by `PreviewGallery`: the documentation's phone number with its value under it and
the documentation's accessibility note, the scenario's date, another mask character, none, a mask always shown,
letters, rules of its own and a clearable one.

## Which masked input

Read from `node_modules/baseui/input/` (`masked-input.js`, `input.js`, `base-input.js`, `types.d.ts`), the scenario
(`src/input/__tests__/input-mask.scenario.tsx`: `mask="9999/99/99"`, a controlled value of `20000101`, auto focus), the
documentation's page and example (`documentation-site/pages/components/input.mdx`, `examples/input/mask.tsx`:
`<MaskedInput placeholder="Phone number" mask="(999) 999-9999" />`), and `node_modules/react-input-mask/` 2.0.4
(`lib/react-input-mask.development.js`: its utilities and `InputElement`), the version baseui 18.2.0 depends on.

`masked-input.js` renders Base Web's `Input` with its `Input` part's component set to `MaskOverride`, which wraps
react-input-mask's `InputElement` round the styled input. So `MaskedInput` derives from `Input`: its look, its twelve
parts, states, overrides, enhancers, the clear icon, the password toggle and the touch menu are Input's, unchanged, and
it takes Input's theme. Its props reach react-input-mask as Base Web gives them: `mask`, and `maskChar` merged as
`overrides.Input.props.maskChar || maskChar` with a space by default (masked-input.js's defaultProps; react-input-mask's
own default is `_`).

## API

| Base Web | Metered |
|---|---|
| `mask` | `Mask`: `9` a digit, `a` a letter, `*` either (or `FormatChars`' own), any other character a literal, `\` before one a literal too. None, or empty, masks nothing |
| `maskChar` (`' '`) | `MaskChar`, `" "` (`MaskedInput.DefaultMaskChar`); null or empty shows none, so the value ends where its typing ends |
| `overrides.Input.props.formatChars` | `FormatChars`, an `IReadOnlyDictionary<char, string>` of a mask character and the regular expression (ECMAScript) a character typed there must match; null is react-input-mask's own |
| `overrides.Input.props.alwaysShowMask` | `AlwaysShowMask`: the empty mask shows while the input is empty and unfocused too |
| `overrides.Input.props.beforeMaskedValueChange` | `BeforeMaskedValueChange`, a `MaskedInputBeforeChange(newState, oldState, userInput, config)` returning the `MaskedInputState` (value and selection) the input shows |
| `value`, `onChange` | `Text`, `TextChanged`: an app's value is formatted as react-input-mask's `componentDidUpdate` formats a new `value` (`20000101` shows `2000/01/01`) |
| everything else | Input's ([its API](../Input/README.md#api)) |

## Behaviour, as Base Web's

react-input-mask's own rules, ported function by function (`InputMask`: `parseMask`, `formatValue`, `clearRange`,
`insertString`, `getInsertStringLength`, `processChange` and the rest), and its handlers (`MaskedInput`), each applied
after the text box has applied an edit as a browser applies it:

- Typed text (a key, or a soft keyboard's commit) lands at the next position that accepts it, past the literals; a
  character no position accepts is dropped; a literal typed where it stands is passed over.
- Backspace and Delete clear a position to the mask character, and move the caret back past the literals.
- A selection typed over or deleted; a paste (react-input-mask's `onPaste`, the browser's input event after it) and a
  cut through the clipboard.
- The focus shows the empty mask and puts the caret at its first empty position (react-input-mask's `onFocus`); the
  blur empties it again unless it shows always or holds something (`onBlur`). A filled one keeps its value, and the caret
  is where react-input-mask leaves it (at the start, after a Tab).
- A press that focuses it, released within 200 ms and 10 px (or 300 ms and 5 px), puts the caret at the first empty
  position, as its `onMouseDown`'s `setCursorToEnd`; a slower press leaves the caret where it lands.
- The caret is set at once and again a frame later, as its deferred `setSelection`, for the platforms that move the
  caret after an edit: Avalonia's Android backend sets the text input client's selection after it sends a commit, and
  the frame puts the mask's caret back.
- The clear icon and Escape clear it through the mask (`onChange` with an empty value), so a focused one shows the empty
  mask again.
- A new mask reformats the value; read-only and disabled ones are formatted but take no edit.

A soft keyboard's composition (preedit) is shown by the text box and isn't in `Text`: the mask takes what the keyboard
commits, as Chrome on Android gives react-input-mask the committed text.

Base Web's documentation warns (input.mdx): masking can lead to accessibility problems. Screen readers read the input's
value on focus and change, and a masked value may make visual sense but sound strange read aloud; it suggests
formatting the value on a blur instead where that will do. Metered's masked input is read as Base Web's is: UI
Automation's value is `Text`, the mask characters and literals in it.

## Held by

- `Controls/MaskedInputBehaviourTests`: 48 sequences of react-input-mask's own `InputElement`, given the props Base Web's
  MaskedInput gives it and driven step by step in Node (`MaskedInputOracle`), replayed with real input: Tab and a
  script's focus, a press held for a time, typed text, Backspace and Delete, a selection, a paste and a cut, Escape and
  the clear icon, an app's value, a new mask, the blur; after each step and a frame the value, the focus and (while
  focused) the selection and caret are react-input-mask's, and `beforeMaskedValueChange`'s calls are its own. The
  sequences: the scenario, the phone number (typed, letters rejected, literals typed, Backspace and Delete in the middle,
  a selection replaced and deleted, pastes, a cut, Tab into it filled and part filled, quick and slow presses, the clear
  steps, an app's value), a parent that keeps only the digits (an app's view model bound both ways), masks changed (and
  the caret moved back to the new filled length), mask characters (`_`, another, empty, none: filled, pasted, a mask ending in a literal), letters,
  alphanumerics, escaped literals, a prefix, a card number, rules of its own, a mask always shown, the README's ZIP code
  `beforeMaskedValueChange` and its calls, a unit after the value with no mask character, no mask, maxlength the mask's length, read-only.
- `Controls/MaskedInputTests`: Base Web's defaults (against the oracle's); Input's parts and look; a
  `BeforeMaskedValueChange` answering with no value (read as empty) and the read-only config it is given; no mask as a
  plain input; a paste in the frame of its selection; a paste in a text box in an enhancer left to it; a rule that
  won't compile matching nothing; pasted text cut where a plain input's is; a finger's tap as a quick press, a slow press; its own menu taking the focus and closing; Android's soft
  keyboard: commits and deletions sent as Avalonia.Android 12.1.4's `TextEditBuffer` sends them, each matching the same
  text typed, and a composition leaving `Text` alone.
- `Sample/MaskedInputPageTests`: the sample's page: its place, its inputs within a phone's width, the documentation's
  example and the scenario as set, the phone number's value said as it is typed.

The oracle (`tools/reference/masked-input.js`) renders Base Web's own MaskedInput (react-dom/server) with
react-input-mask's `render` recording the props it is given, then constructs react-input-mask's own `InputElement` with
them and drives its handlers against an input element that follows the HTML standard's value and selection rules as
Chromium applies them (the value setter moves the caret to the end, a keyboard's focus selects all, a script's restores
the selection, a mouse press focuses before it places the caret), its frames 16 ms apart.

## Known differences

1. **react-input-mask's props are the masked input's own properties** (kept 2026-12-03). Base Web passes `formatChars`, `alwaysShowMask`
   and `beforeMaskedValueChange` through `overrides.Input.props`; an Avalonia override is a theme for a part (ADR 0001),
   so they are `FormatChars`, `AlwaysShowMask` and `BeforeMaskedValueChange`, beside `Mask` and `MaskChar`.
2. **An `Input` override restyles the field and keeps the mask.** In Base Web an `Input` override's `component`
   replaces `MaskOverride`, dropping the mask; an Avalonia override never renders another element (ADR 0001).
3. **No `:-webkit-autofill`.** react-input-mask reads a browser's autofill from that pseudoclass or from a change the
   selection couldn't make; Avalonia has no autofill, so only the second test is kept (a change while it hasn't focus,
   or one that moved the caret to the end where the selection before couldn't).
4. **The selection before an edit is saved a frame after it changes** (kept 2026-12-03), where react-input-mask's loop saves it every
   frame while it has focus. It is the same selection whenever an edit comes a frame or more after the last change, as a
   person's do; a selection set and an edit in the same frame (Android's backend does so) read as react-input-mask's
   loop would have read them, the selection before the frame.
5. **A blurred input's selection isn't kept.** A browser keeps it and Avalonia's text box collapses it; neither draws
   one, and a script's focus afterwards (kRestore) puts the caret at the mask's first empty position either way, so the
   tests compare the selection only while it has focus.
6. **Its own menu taking the focus is no blur.** A browser's context menu doesn't take an input's focus; Avalonia's
   (`Input.ContextFlyout`, and on a phone `TouchMenu`) does, so the masked input keeps its mask while its own menu is
   open, and blurs when the menu closes with the focus elsewhere.
7. **Under a soft keyboard, tested headless only.** Its commits, deletions and composition are sent as Avalonia.Android
   12.1.4's `TextEditBuffer` sends them; a real keyboard (Gboard) on the Pixel is #228.
8. **Transitions start after load**, as Input's (its known difference 7).
