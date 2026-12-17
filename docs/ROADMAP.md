# Roadmap

## Scope

Base Web 18.2.0 (npm `baseui`, pinned in `package.json`), mobile first, desktop supported. The
research behind it: `docs/research.md`.

## Pilot (done, 2026-11-15)

Button and ButtonGroup, to settle the approach before the inventory:

- [x] Tokens generated from Base Web's themes (`tools/tokens/gen.js`)
- [x] Base Web's style functions as the test oracle (`tools/reference/`)
- [x] Parts, mirrored states and the overrides API (ADR 0001)
- [x] Button: kinds, sizes, shapes, loading, selected, enhancers, background-safe, fill, tap area
- [x] ButtonGroup: radio, checkbox, keyboard, padding, wrap, Root override
- [x] Spikes 1 to 5 (`docs/spikes/`)

## Next, before more controls

1. **Cost: decide whether to reduce it** (#10). Profiled 2026-11-16 (`docs/performance/README.md`):
   about 0.6 ms and 174 KB to open a Button headless, nearly half of it its parts' themes' styles,
   most of that state styles it doesn't match (31 % of the work, 45 % of the allocation), as Avalonia
   instances every style of a `ControlTheme` on every element. The mirroring itself is 9 %.
   No reduction within ADR 0001; a theme pruned by kind, size and shape (23 % of the work, 35 % of the
   allocation) or kind and state in code (at most 32 % and 45 %) would need a new ADR. On a Pixel 8 in
   Release, about 4.4 ms a Button, some seven times the headless cost (#10,
   `tools/android/README.md`); whether to cut it is the developer's decision.
2. **The sample and the real-window run**. The sample is a library
   with a page per control, shown by a desktop head (`samples/Metered.Sample`, #7) and an Android
   head built in CI (#8) and run on a Pixel 8 (`tools/android/run.ps1`, #29), and a scripted
   real-window run (`tools/real-window/drive.ps1`, #6): every page, the shell, and each control's
   input by mouse, keys and touch, on Windows. Its first run found #56. Still to come: a way in on
   macOS and Fedora.

Done since the pilot (2026-11-16):

- [x] A theme builder: `BaseTheme.CreateTheme` / `CreateDarkTheme` and `ThemeProvider` for a
      subtree, every derived key written out, the derivation read from Base Web's own functions
      (ADR 0002, `docs/theming.md`). 18.2.0's `createTheme` takes overrides only, not primitives
- [x] The cost, profiled by phase and ablation (`Spikes/StyleCostProfile`, spike 2)
- [x] A font: Instrument Sans for UberMoveText, Figtree for UberMove, chosen by measurement against
      baseweb.design (ADR 0003, `tools/reference/fonts.js`)
- [x] The fonts shipped (#9): `Metered.Fonts`, a package of its own after Avalonia.Fonts.Inter,
      with `WithMeteredFonts()` for the mapping; the tests and the sample use it. Not published
- [x] Flag emoji where the platform has none (#236, `docs/proposals/flag-emoji.md`): `Metered.Fonts.Flags`, Twemoji
      Mozilla 0.7.0's flags as COLRv0, subset to the regional indicators by `tools/fonts/flags.cs`, a font fallback on
      by default only where the platform has no flags (Windows, Linux, FreeBSD, the browser), `FlagEmoji.With()` and
      `WithFlagEmoji()`; the sample turns it on. Not published; not yet run on Windows (CI's tests are Linux's)
- [x] The sample as a library (#7): a shell that lists a page per control and
      times each to its first frame, `CatalogueTests` and a test per page, `PerformanceMonitor` (the
      Debug line) and the timing benchmark with its trend table (`docs/performance/README.md`)
- [x] The soft keyboard (#108): `KeyboardInset`, an opt-in decorator that keeps its child clear of a phone's keyboard
      and brings the focused control into view, as a browser does, which Base Web relies on; the sample's shell uses it
      (`docs/controls/KeyboardInset/`). Tested headless through a fake pane, and on the Pixel 8 on 2026-11-23 (Gboard's height changing and the focus moved
      with the keyboard up not yet)
- [x] Scroll bars (#200): `MeteredConfig.OverflowScrollbars`, one setting for the bars of the scrollers that follow it
      (the menu's list, the textarea, the sample's pages, an app's own once marked): by default a phone's overlay bar
      on Android and iOS, as Chromium draws it, and the app's theme's own bar on a desktop; `WhenScrolling`,
      `AlwaysVisible`, `AlwaysHidden` (`docs/controls/OverflowScrollbars/`). Not yet seen on a phone

The tooling (2026-11-16):

- [x] CI: build, test, the Node tools' syntax, and both `--check` runs (`.github/workflows/ci.yml`)
- [x] An Android head and its CI job (#8): `samples/Metered.Sample.Android`, the `android` job, and
      `tools/android/run.ps1`, the device run, whose self-test reads fixtures with no phone. First run
      on a Pixel 8 on 2026-11-17 (#29)
- [x] A real-window driver (#6): `tools/real-window/drive.ps1`, `helpers.ps1` and `selftest.ps1`; the
      self-test runs in CI's `generated` job (Linux) and its `real-window` job (Windows PowerShell
      5.1 and pwsh 7). Windows only
- [x] The literal-colour guard (`tests/Metered.Tests/Repository/`)
- [x] The style budget for global rules (`tests/Metered.Tests/Performance/`,
      `docs/performance/README.md`). It doesn't replace item 1: a control's own cost isn't global.
- [x] The breakage runner (`tools/breakage/run.cs`)
- [x] The discovery tests (`tests/Metered.Tests/Discovery/`)
- [x] How work runs: `docs/PROCESS.md`, `docs/agent-brief.md` and the pull request template, from the
      developer's shared ways of working

## Still to build in the harness

Left for when each is needed.

| What | Build it when |
|---|---|
| **A manual render timer**: a `ManualRenderTimer` (a frame only on a forced tick), and its harness tests. Metered's own `TestClock` (#127) already holds Avalonia's dispatcher, animation and input clocks, so `Transitions` and `Animation` run on the test's time; a frame still comes on the headless render timer's own ticks (a dispatcher timer, so on the test clock during `Scene.Advance`) and whenever the harness forces one (every `Pump`), not only when a test asks for one | The first control whose motion must match Base Web frame by frame (#13); the spinner's ring and the progress bar's animations (#53) are the first candidates |

## Inventory

By the research's grouping (`docs/research.md` §5): first the controls that
theme Avalonia's (checkbox, radio, switch, input, textarea, slider, progress bar, spinner, tabs,
tooltip, popover, menu, select), then the small new ones, then the overlays and navigation.

- [x] Checkbox (#34, #42): Base Web's checkbox-v2, the one its v1 page says replaces it; parts, overrides, the two
      label placements, indeterminate, error, the touch padding; its toggle style went to Switch (#43)
      (`docs/controls/Checkbox/`)
- [x] Radio and RadioGroup (#35): Base Web's radio-v2, the one its documentation recommends for new work; parts,
      overrides, label placement, align, description, error, the group's tab stop and arrow keys, the touch padding
      (`docs/controls/Radio/`)
- [x] Switch (#43): Base Web's `baseui/switch`, its v2 toggle; parts, overrides, the two sizes and label placements,
      the checkmark, Enter on its release (only one pressed on it, the checkbox's rule: #49), the touch padding, the
      pressed tint Radio and Checkbox have, Metered's (#68) (`docs/controls/Switch/`)
- [x] ProgressBar (#53): Base Web's `ProgressBar`; parts, overrides, sizes, intents, steps, infinite, the label and its
      accessible name, its motion tested at its end values (`docs/controls/ProgressBar/`); its value clamped as
      `RangeBase` clamps it, against Base Web (#67)
- [x] ProgressBarRounded (#61): Base Web's `ProgressBarRounded`; its five parts and overrides, sizes, the dashed path
      as a browser draws it, the percentage and its accessible name, its motion tested frame by frame against Base
      Web's own function driven in Node on the test clock (`docs/controls/ProgressBarRounded/`)
- [x] Spinner (#54): Base Web's `baseui/spinner`; its one part and overrides, `$size` and `$borderWidth` by name, sizing
      token or length as its style function reads them, `$color`, the turn (at its end values: #13), a progress bar for
      automation; its ring's drawing shared with Button's (`docs/controls/Spinner/`)
- [x] Slider (#55): Base Web's `baseui/slider` (no v2), dragged and stepped as react-range does it; one thumb or a range,
      marks, labels, parts and overrides, a touch drag that never pans the page (`docs/controls/Slider/`)
- [x] Input (#84): Base Web's `baseui/input` (no v2), on Avalonia's `TextBox`: its twelve parts and overrides, sizes,
      enhancers and adjoined, error and positive, disabled and read-only, the clear icon and Escape, a password's mask
      toggle, maxLength, the focus ring, a finger's drag the page's (#94); Base Web's three icons as paths; `BaseInput`
      and the generator's parts shared for Textarea (#85) (`docs/controls/Input/`). MaskedInput and PhoneInput are follow-ups; FormControl is #88
- [x] Textarea (#85): Base Web's `baseui/textarea` (no v2) on Input's `BaseInput`: rows, resize (a browser's grip), sizes,
      error and positive, disabled and read-only, clearable and Escape, maxLength, its parts and overrides; the text wraps,
      scrolls under its padding, and a finger's drag scrolls it, not the page, until it is at its end
      (`docs/controls/Textarea/`). On the Pixel: #90
- [x] MaskedInput (#87): Base Web's `MaskedInput` (`baseui/input/masked-input.js`), an `Input` held to a mask by
      react-input-mask 2.0.4's rules and handlers, ported (no dependency) and replayed against react-input-mask itself run
      in Node: typing, Backspace and Delete, selections, paste and cut, focus and blur, a quick press, the clear icon, an
      app's value; mask characters, rules of its own, a mask always shown, `beforeMaskedValueChange`; Android's soft
      keyboard as Avalonia's backend sends it (`docs/controls/MaskedInput/`). On the Pixel: #228
- [x] FormControl (#88): Base Web's `baseui/form-control` (no v2) round its one child: the label, the caption, the error
      and positive messages with Base Web's two icons, the label's end enhancer and the counter, disabled, what the child
      is given (`cloneElement`'s), its seven parts and overrides; the label focuses what it labels on a click or a tap,
      not a press, so a finger's drag from it scrolls the page; the label names it to UI Automation
      (`docs/controls/FormControl/`). On the Pixel: #102. Then (#105): the label also clicks what it labels (a checkbox
      toggles, a button is clicked), its hit area covers its row's margins, and a Textarea is given the error
- [x] PhoneInput (#89): Base Web's `baseui/phone-input` (no v2), `PhoneInput`, `PhoneInputLite` and `StatefulPhoneInput`
      in one, on Metered's Select (the country picker, its dropdown the select's menu) and Input (the dial code in its
      `Before`): Base Web's 241 countries and their flags, generated from baseui, the flag an emoji or by `StyledFlag` its
      picture (read when first drawn), sizes, error and positive, the state and its reducer, the overrides merged as
      `mergeOverrides` merges them, the input asking for the phone's keypad (`docs/controls/PhoneInput/`). On the Pixel and
      in a real window: #230. Flag emoji where the platform has none: `Metered.Fonts.Flags` (#236, below). Its dropdown
      makes only the rows in its view: it opens in 17 to 66 ms headless, from about 200 ms (#266)
- [x] Popover (#106): Base Web's `baseui/popover` (no v2), `Popover` and `StatefulPopover` in one, on Avalonia's
      `Popup` in the window's overlay layer: opened by a click or a hover, placed as popper.js places it (`Tether`, against
      popper.js itself run headless), the arrow, dismissed by a press or a finger's tap outside and Escape by the top layer
      (`Layers`), its entrance and exit, focus and the focus lock, content of any kind or a function of `close`, its three
      parts and overrides (`docs/controls/Popover/`). `Tether` and `Layers` are for Select (#97) and Menu (#107). On
      the Pixel (partly, 2026-11-23) and in a real window: #119; its popover over Android's navigation bar: #129, since cut to the window's safe area (headless; the phone to check). Then (#123): a finger's or a pen's tap toggles a hover popover, and
      Avalonia's back request closes the top popover that Escape would close before the shell goes back. Then (#166): hidden
      while its anchor is scrolled wholly out of its scroll viewer's view, by `AnchorOutOfViewMode` (`Hide` by default,
      `Follow` Base Web's); Tooltip, Select's dropdown and Menu's child menus too (headless; the phone to check). Then (#191):
      on Android, the Escape key Avalonia sends before the back request for Back is no Escape, so one Back closes one
      popover, child menu or dropdown and no more (headless; the emulator and the phone to check)
- [x] Tooltip (#154): Base Web's `baseui/tooltip` (no v2), `Tooltip` and `StatefulTooltip` in one, a Popover with the
      tooltip's defaults (a hover trigger, a tap toggling it, the accessibility type tooltip, a margin of 0, no focus taken)
      and its look (its body fading in place, Inner's padding and font), its parts and overrides (`docs/controls/Tooltip/`).
      On the Pixel and in a real window: #161
- [x] Link (#179): Base Web's `baseui/link` (no v2), `StyledLink` as an Avalonia `HyperlinkButton`: its colours in its
      rules' order (hover, focus, visited, active), `font350`'s family and weight with the size and line height round it,
      the underline where Chromium puts it at `text-underline-position: under` and gone while it has the focus, the
      keyboard's ring, the animated link's line and the hover colour's sweep over half a second, an `<a>`'s keys and a
      tap that clicks and a drag that doesn't, `NavigateUri` and `IsVisited`, its part and overrides
      (`docs/controls/Link/`); the Tooltip sample's complex content uses it. On the Pixel and in a real window: #183
- [x] Menu (#107): Base Web's `baseui/menu` (no v2), `StatefulMenu` and `Menu` in one: items, groups, dividers, the empty
      state, the keyboard highlight, type-ahead and scrolling as its own container and `scrollItemIntoView` do (against
      Base Web's container driven in Node), a mouse's hover and click, a finger's drag that scrolls it and a tap that
      chooses, `keyboardControlNode` and `forceHighlight` for Select (#97), links, the profile option by the `Option`
      override, nested menus in a Popover (`NestedMenus`), its parts and overrides (`docs/controls/Menu/`). On the Pixel
      and in a real window: #126. Then (#132): the focus a pointer gives the list scrolls no page round it (headless; the
      phone to check); (#184) the empty state's polite live region an element UI Automation's control view shows, in
      Select's dropdown too (headless; Narrator and TalkBack to hear it); (#210) its live setting a default, which an
      `EmptyState` override replaces, in Select's dropdown through a `StatefulMenu` override
- [x] Select (#97): Base Web's `baseui/select` (no v2), `Select` and `StatefulSelect` in one, its dropdown Metered's Popover
      round Metered's Menu: single and multi, searchable and creatable, clearable, its tags (`SelectTag`, the part of Base
      Web's Tag it uses), sizes, error and positive, loading, the search type, grouped options, its state through
      select-component.js's own handlers (against its own class driven in Node), a click or a tap that opens it and a drag
      that doesn't, a finger down outside closing it, the back request, its parts and overrides (`docs/controls/Select/`).
      On the Pixel and in a real window: #133. Its tag is a Tag since #180. Since #227 a `StatefulMenu` override's plain
      props win over the dropdown's own, and an `Option` override's nested overrides merge over its `ListItem`, as Base Web
      gives them (a plain Menu's replace the menu's)
- [x] Tabs (#155): Base Web's `baseui/tabs-motion` (its `baseui/tabs` is deprecated in its favour), `Tabs` and `StatefulTabs`
      in one: the tab list that scrolls when intrinsic (its tabs shrinking to their longest word first, as CSS's flex
      items do) and shares its room when fixed, vertical, the highlight placed on mount and moved by its transition (at its
      end values: #13), the border, the panels and `renderAll`, disabled tabs, artwork, the end enhancer, the keys as its
      own handlers give them (against Base Web's driven in Node), a tap that chooses and a sideways drag that scrolls, its
      parts and a tab's own overrides (`docs/controls/Tabs/`). On the Pixel and in a real window: #159
- [x] Tag (#180): Base Web's `baseui/tag` (no v2), its supported kinds (the deprecated ones not built), hierarchy, sizes,
      closeable and clickable, a custom colour as `customOnRamp` works it out, `contentMaxWidth`, `noMargin`, the start
      enhancer, the title, its parts and overrides; a click or a tap on it or its action, its keys, UI Automation; the
      overlay over its border and content (`docs/controls/Tag/`). Select's tag is now a Tag. `tag-group` is not built.
      On the Pixel and in a real window: #186
- [x] Badge (#181): Base Web's `baseui/badge` (no v2), `Badge`, `NotificationCircle` and `HintDot`: their colours by
      hierarchy and colour, shapes, fonts and sizes, a circle's `9+`, a hint dot's ring; placed over an anchor at
      Base Web's fourteen placements and its offsets as CSS places an absolutely positioned box (checked against a headless
      Chromium), inline with no anchor, a hint dot at the top left right to left, hidden, their three parts and overrides
      (`docs/controls/Badge/`). On the Pixel and in a real window: #189
