# PhoneInput

Base Web's `PhoneInput` and `StatefulPhoneInput` (baseui 18.2.0, `phone-input/`) in one, as `Metered.Controls.PhoneInput`,
a `TemplatedControl` of three parts: Metered's `Select` as the country picker and Metered's `Input` for the number, the
country's dial code in its `Before`.

<p>
<img src="../../preview/light__phoneinput-1.png" width="270" alt="PhoneInput, light">
<img src="../../preview/dark__phoneinput-1.png" width="270" alt="PhoneInput, dark">
</p>

The sample's page, drawn headless by `PreviewGallery`. Its flags are emoji, as Base Web's, drawn here by
`Metered.Fonts.Flags` (Twemoji's flags), which the sample turns on where the platform has no flags of its own (#236),
as on the Linux machine that draws the pictures; a phone draws its own.

## Which phone input

Read from `node_modules/baseui/phone-input/` (`phone-input.js`, `phone-input-lite.js`, `country-picker.js`,
`base-country-picker.js`, `stateful-phone-input.js`, `stateful-phone-input-container.js`, `styled-components.js`,
`constants.js`, `default-props.js`, `utils.js`, `flag.js`, `flags/`, `country-select-dropdown.js`, `types.d.ts`) and its
end-to-end test (`src/phone-input/__tests__/phone-input.e2e.ts`) at the 18.2.0 publish. There is no v2.

`PhoneInput` is `PhoneInputLite` with all of Base Web's 241 countries; Lite's `countries` is `Countries` here (one
control for both, and for the stateful one: kept 2026-12-03).
`CountryPicker` gives `SingleSelect` its props and overrides, and the dropdown's options are rendered by the select's own
menu: `country-select-dropdown.js`, a virtualised list, is no longer rendered by 18.2.0's PhoneInput, and is not built.
Base Web's `CountrySelect` (deprecated) is not built either.

## API

| Base Web | Metered |
|---|---|
| `country` (`{label, id, dialCode}`) | `Country`, a `PhoneInputCountry` record (`Id`, `Label`, `DialCode`); in XAML its code, `Country="GB"`. The United States by default. Set by the phone input, whatever bound it (known difference 1) |
| `text` | `Text`, set by the phone input |
| `countries` (Lite's) | `Countries`, followed as it changes: null is all of Base Web's, `PhoneInputCountries.All`, in Base Web's order; `PhoneInputCountries.Get(iso)` is `COUNTRIES[iso]` |
| `onCountryChange` | `CountryChange`, a `SelectChangeEventArgs` (the option the country chosen) |
| `onTextChange` | `TextChange`, a `PhoneInputTextChangeEventArgs` (known difference 3) |
| `stateReducer` (StatefulPhoneInput's) | `StateReducer`: (`PhoneInputStateChangeType` `TextChange` or `CountryChange`, the next `PhoneInputState`, the current) to the state kept |
| `size` | `Size`, an `InputSize`, the input's and the picker's |
| `error`, `positive` | `Error`, `Positive`, both's |
| `disabled` | `IsEnabled` |
| `required` | `Required`: the picker's alone, as Lite gives it |
| `clearable` | `Clearable`, true by default: the input's |
| `placeholder` | `Placeholder`, the input's |
| `maxDropdownHeight` | `MaxDropdownHeight`, `400px` by default, the select's |
| `maxDropdownWidth` | `MaxDropdownWidth`, `400px` by default, in pixels (known difference 4) |
| `mapIsoToLabel` | `MapIsoToLabel`, an option's name from its code |
| `aria-label`, `aria-labelledby`, `aria-describedby` | `AutomationProperties.Name`, `LabeledBy`, `HelpText` on the phone input, given to its input; unset, the name is Base Web's default, `Please enter a phone number without the country dial code.` (`PhoneInput.AriaLabelDefault`) |
| `id`, `name`, `autoComplete="tel-national"` | none (known difference 2) |
| `inputMode="tel"` | the input's `TextInputOptions.ContentType`, `Digits` (known difference 5) |
| `overrides` | `Overrides` (below) |

**Parts**, by Base Web's override keys:

- `Root`, `CountrySelect` and `Input`, the template's: a `Grid` (Base Web's flex row: the picker at its content's width,
  the input the rest), the `Select` and the `Input`.
- `FlagContainer`, a `PhoneInputFlagContainer`: the value's flag, and each option's. Its theme `PhoneInput.StyledFlagContainer`
  draws the emoji (`iso2FlagEmoji`) at its font size by size; country-picker.js's style, its margin after it by size, is
  `PhoneInput.FlagContainer`, merged over whatever theme it has. The value's flag has the size's `:size-*`, an option's
  none (Base Web's dropdown flags get no `$size`: the default's).
- `CountrySelectDropdownFlagColumn`, `CountrySelectDropdownNameColumn`, `CountrySelectDropdownDialcodeColumn`, each a
  `ContentPresenter` of an option's row (the dial code's at the row's end, its `margin-left: auto`).
- `DialCode`, `CountrySelectDropdown` and `CountrySelectDropdownListItem` go to the input and the select as overrides of
  their `Before`, `Dropdown` and `DropdownListItem`, as Base Web gives them. The dial code's theme is `PhoneInput.StyledDialCode`
  (its own `scale100` margin); Lite's style, its `scale600` margin, is `PhoneInput.DialCode`, merged over whatever component
  an app gives it.

Their themes are `PhoneInput.Styled{Part}` (`PhoneInput.Parts.g.axaml`, generated by `tools/tokens/phone-input.js` from
Base Web's style functions); what the phone input gives its select's and input's parts is `PhoneInput.CountrySelect.{Part}`
and `PhoneInput.Input.{Part}`, merged over theirs. An app's overrides merge over the phone input's own (ADR 0001); an app's
`CountrySelect` or `Input` override may hold the select's or the input's own `Overrides` in its props (a `Setter` of
`Select.OverridesProperty` or `BaseInput.OverridesProperty`), which merge over the phone input's, as Base Web's
`mergeOverrides` merges a nested `props.overrides`.

**Flags as pictures:** Base Web's `Flag` (`phone-input/flag.js`) is `Metered.Controls.Flag`, the flag's PNG at its width (16
by default) and its own aspect. `PhoneInput.StyledFlag` is Base Web's `StyledFlag` as a theme for the `FlagContainer` part,
its width by size (20, 24, 32, 40), as an app gives it in Base Web:

```xml
<b:PhoneInput Country="ZA">
  <b:PhoneInput.Overrides>
    <b:Override Part="FlagContainer" Component="{StaticResource PhoneInput.StyledFlag}" />
  </b:PhoneInput.Overrides>
</b:PhoneInput>
```

## Behaviour, as Base Web's

- **The state** (stateful-phone-input-container.js): the text and the country, `US` and `''` to start; a text change and a
  country change each go through `StateReducer`; a country change sets `COUNTRIES[option.id]`. The picker is held to the
  country kept, as Lite's controlled `value={[country]}` holds it.
- **The input** (phone-input-lite.js): its `Before` the country's dial code, `marginLeft: scale600`, centred; its `Input`
  part's left padding `scale100`; clearable by default; required never.
- **The picker** (country-picker.js, base-country-picker.js): not clearable; its root as wide as its content
  (`width: auto`) with `marginRight: scale300`; its control's padding by size (left 0, `scale0`, `scale200`, `scale400`;
  right `scale400` to `scale700`); the search input 0 wide (typing still filters, by the label); no right padding on the
  icons; the value the flag, at 20, 24, 32 or 40 px by size, on the SingleValue's line of 20, 20, 24 or 28 px: the
  emoji is taller than its line and centred on it, as CSS centres it (a negative half-leading from the primary font's
  ascent and descent), and the SingleValue's `overflow: hidden` cuts what overflows it, as a browser cuts it (#245:
  measured in headless Chromium with Metered's fonts, `tools/reference/phone-input-flag.js`; with Twemoji's flags the
  default flag loses its top 0.75 px and the large one 1.5 px, the mini and compact ones none). Avalonia clamps a line
  shorter than its font at the top instead (`docs/avalonia-issues.md`, 10), so the flag's text is a `CentredLineTextBlock`.
- **The dropdown**: as wide as `maxDropdownWidth`, at most the window's width less 10 (`calc(100vw - 10px)`), placed at
  the bottom left, no focus lock; its list at most `maxDropdownHeight`; each option a 42 px row of no padding: the flag
  (32 px, after `scale600`), the name (after `scale600`), the dial code (before `scale600`, at the row's end); no bold for
  the chosen one (`OptionContent` a fragment). It opens with the country highlighted and focused (StatefulMenu's
  `initialState`); after the search text changes, the menu's next state has the first option highlighted (its
  `stateReducer`), so `United`, Down, Down and Enter choose the United Kingdom, as the e2e test does.
- **The focus** stays where it is after a country is chosen: Lite gives the picker no `inputRef`.

## Cost

Measured headless (Release, `Avalonia.Headless` with Skia, on a development machine; not a phone's timings):

- The country table (241 records, generated into `PhoneInputCountries.g.cs`) is built on first use: under 1 ms.
- The flags: 241 PNGs, 142 KB, as resources of `Metered.Controls` (611 KB in Release with them; kept there, not a
  package of their own, 2026-12-03). None is read until a
  `Flag` of its code is measured or drawn, and each once (`Flag.ImagesRead`): a phone input that shows emoji reads none.
  All 241 read: 9 ms.
- Opening the dropdown makes only the rows in its view and half a view either side, and the country highlighted: 21 of
  the 241 at Base Web's 400 px `maxDropdownHeight` (known difference 8, #266). Base Web's renders all 241. The rows
  are made as the list scrolls to them, each themed once, and let go, with their parts, when they leave the view or the
  dropdown closes. Measured by `tests/Metered.Tests/Spikes/DropdownOpenSpike.cs` (`METERED_BENCH`, Release; each figure
  the median of 20 opens after 3, from setting the select open through its first frame and 50 ms of its entrance, the
  first open of the run apart; the range over three runs):

  | Opening the dropdown | Before #266 | After |
  |---|---:|---:|
  | PhoneInput, its flags as emoji (the platform's font) | 201 to 207 ms, 241 rows (357 to 367 ms the first time) | 48 to 66 ms, 21 rows (125 to 192 ms the first time) |
  | PhoneInput, its flags as emoji (`Metered.Fonts.Flags`' font) | 180 to 199 ms | 25 to 33 ms |
  | PhoneInput, `StyledFlag`'s images | 172 to 203 ms | 17 to 26 ms |
  | Select of the same 241 labels (every row made, as before) | 39 to 41 ms | the same (within the runs' spread) |
  | Select of 10 labels | 8 ms | 8 to 12 ms |

  Before, split with timers put in for the measurement: making the rows' templates (each row's four parts and the
  select's `OptionContent` round them) about 75 ms, measuring them about 65 ms, theming each row's parts as it was made
  (`Parts.Place` over every row made so far, so its cost grew with the square of the rows) about 60 ms within those, the
  first frame 12 ms. The emoji's font fallback was a small part: the flags' measure 14 ms with the platform's emoji font,
  3.5 ms with `Metered.Fonts.Flags`', 0.2 ms with `StyledFlag`'s images, and the whole open about the same in all three.
  After, the fallback is most of the difference between the PhoneInput's rows above: about 30 ms with the platform's
  font for 21 rows and 7 ms with `Metered.Fonts.Flags`' (Avalonia keeps no match a fallback found, so each flag shaped
  asks again); caching it is not done here. The first
  open's time is mostly the code's first run (the PhoneInput's later first opens, its code warm, are 19 to 40 ms). On the Pixel: #230.

## Known differences

1. **Controlled and stateful in one** (chosen, kept 2026-12-03): `Country` and `Text` are set by the phone input whatever bound
   them, through `StateReducer`, as Select's are (Select's known difference 1).
2. **No `id`, `name` or `autoComplete`** (forced): an Avalonia text box has no form name, no element id and no autofill
   hint for `tel-national`.
3. **`TextChange` gives the text** (forced): Base Web's `onTextChange` gets the input's DOM change event; there is none.
4. **`MaxDropdownWidth` in pixels** (chosen, kept 2026-12-03): a number, or one with `px`; any other CSS length (`50vw`,
   `calc(…)`) is dropped, as a browser drops a length it can't read, and the dropdown is the select's width.
5. **The phone's keypad** (forced): Base Web's `inputMode="tel"` is Avalonia's `TextInputContentType.Digits`, which
   Avalonia documents as the numeric keypad ("i.e. Phone number"); Avalonia has no telephone type. Headless, only the
   content type asked for is tested: which keyboard Android shows, and whether it has `+`, is #230.
6. **The flags** (not a difference: as a browser; kept 2026-12-03): emoji, drawn by the platform's emoji font; on Windows,
   whose emoji font has no flags, the two letters, as a browser on Windows shows them. An app that wants flags there
   adds `Metered.Fonts.Flags` (#236, decided from [`docs/proposals/flag-emoji.md`](../../proposals/flag-emoji.md)):
   Twemoji's flags as a font fallback for the regional indicators, on by default only where the platform has no flags
   (Windows, Linux, the browser), and the credit to Twemoji (CC BY 4.0) the app's to give; PhoneInput itself doesn't
   depend on it. The sample turns it on. Not yet seen on a device or in a real window on Windows: #230, the hands-on
   check they are left to, with no Windows test job (kept 2026-12-03, third decisions page).
7. **Overrides** (forced, ADR 0001): an override is a theme for the part's element; `CountrySelectContainer` is the
   deprecated CountrySelect's and is not built.
8. **Only the countries in the dropdown's view are made** (chosen, as built, #266): Base Web's menu renders an `li` for
   each of the 241 countries. Here the dropdown makes the rows in its list's view and half a view either side, and the
   highlighted one, as the list scrolls, and lets go of each that leaves (the menu's known difference 19); a row not yet
   made is laid out as tall as the rows made are on average, which is exact here, every row being one height. Made:
   about 200 ms headless to open, all 241 rows; now 17 to 66 ms, 21 rows (Cost). Base Web's own older
   `country-select-dropdown.js` virtualised the same list (react-virtualized's `List`, `rowHeight: 42`), which 18.2.0's
   PhoneInput no longer renders. What stays as Base Web's: the list's scroll range, the country highlighted in the middle
   of the view as it opens, the keys and `scrollItemIntoView`, type-ahead, the search, the e2e sequence, a click or a tap
   on a country, and each row's parts and styles once made. What differs: UI Automation lists only the options made,
   where Base Web's listbox has all 241 (a screen reader's count of them, and moving by its own commands past those made,
   need the list scrolled first: the highlight's keys scroll it); and an override reaches an option's parts as they are
   made. Tried headless (`PhoneInputTests`, and Menu's and Select's sequences run with it, below); a screen reader on it
   is #230's.

## Tests

`tests/Metered.Tests/Controls/PhoneInputTests.cs`, every value from `Reference/phone-input.oracle.json`
(`tools/reference/phone-input.js`: Base Web's PhoneInput rendered with each part of its input and select recorded, its
dropdown rendered, its countries, its flags, StyledFlag's widths): the countries and flags, the defaults, each of 15
cases (the select's and the input's props, the parts' styles, the row), the dropdown in five (the menu's state, the
popover's placement, the container's and the list's sizes, the options' parts), the e2e sequence, a click, a tap, typing,
the clear icon, the reducer, binding both ways, props changed while shown, an app's overrides merged over the phone input's
(nested too), StyledFlag at each size, the Flag on its own, UI Automation, the rows made once, and only those in the
dropdown's view and half a view either side, on opening (at the list's middle and at its top) and as it scrolls, the
highlighted one wherever it is set, and no row for an option a search relabels out of the view (#266: against the scene's own geometry,
as Base Web has no such rows; the scroll range and the centring are Base Web's).
`PhoneInputFlagTests.cs` (#245), against `flagLayout` (`tools/reference/phone-input-flag.js`: Base Web's PhoneInput in
headless Chromium at a device scale of 4 with Metered's fonts, `phone-input-flag.g.json`): at each size the value's
boxes, the flag's baseline and the rows its glyph inks, as drawn and with nothing clipping, and a dropdown option's, at a
render scaling of 4, with the flags' font and with a copy of it whose ascent and descent are larger than the primary
font's. The sample's page:
`tests/Metered.Tests/Sample/PhoneInputPageTests.cs`.

## Follow-ups

- #230: on the Pixel and in a real window (the keypad, the flags, the dropdown's opening, a screen reader).
