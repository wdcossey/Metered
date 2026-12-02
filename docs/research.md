# Base Web (Uber) for Avalonia: research notes

> **A record, kept as written** (2026-11-13 to 2026-11-16, before the repository's first commit), with local paths
> and a personal address taken out. What Metered is now is in `CLAUDE.md`, `docs/ROADMAP.md` and `docs/decisions/`;
> where they differ from this, they win. The README's **Components** table is the current inventory (§5 here was the
> first).

Research done 2026-11-13. It covers what is publicly available for building an Avalonia component
library that faithfully reproduces Uber's Base design system, in the same way as Cornflower (Windows
Phone 8.1) and Avonic (Ionic md).

## 1. Which "Base UI"

- **Uber's library is Base Web.** It is on npm as **`baseui`** and on GitHub as `uber/baseweb`. Base is
  the design language and Base Web is its React implementation. This research is about this one.
- **MUI's "Base UI"** (`@base-ui/react`, formerly `@base-ui-components/react`) is an unrelated headless
  React library. Avoid the name clash in our own naming and docs.

## 2. What's public and what isn't

| Source | Access | Value to us |
|---|---|---|
| npm `baseui` **18.2.0** (2026-09-04, 3.6 MB unpacked) | Public, MIT | **The primary reference.** It ships compiled JS plus `.d.ts` files for every component, theme and token. Works like Avonic's `@ionic/core` + `@ionic/docs` |
| GitHub `uber/baseweb` (last pushed 2026-09-25) | Public, MIT | Original TS source; per-component `__tests__/*.scenario.tsx` (the visual cases), `*.e2e.ts`, `*.stories.tsx`; the docs site source (`documentation-site/`); the Ladle config (`.ladle/`) |
| [baseweb.design](https://baseweb.design), [/ladle](https://baseweb.design/ladle) | Public | Docs, guides (overrides, theming) and a live component catalogue of the same scenarios |
| Figma Community: Uber's **"Base Gallery"** | See §2.1 | Design-side reference only; the code is the more precise source |
| base.uber.com (the Base design docs, built by `uber/base-design-docs` from a private Figma project) | **Login only** | Not available to us; skip it |

**Maintenance:** Uber says Base Web is "mature". The code is developed in Uber's internal monorepo and
mirrored to GitHub. Issues are closed, public PRs are rarely merged, and releases can break without
notice (`0.0.0-next-<sha>` builds, with occasional stable majors). The API is not a moving target, but we
should **pin one version** (18.2.0) and treat later versions as a deliberate re-baseline.

### 2.1 Figma

- Base Web's own blog post ("Get the Base Components", `documentation-site/pages/blog/base-figma-community`)
  says: go to <https://www.figma.com/@uber>, open **"Base Gallery"**, and **Duplicate** it. It also says the
  library itself is not published as a team library.
- **Confirmed in Chrome, 2026-11-15:** **❖ Base Gallery** —
  <https://www.figma.com/community/file/805195278314519508>. By "Uber and Jeff Jura"; 7.9k likes, 164k
  users; **last updated "3 years ago"** (about 2023); **licensed CC BY 4.0** (not MIT, so using its
  assets needs attribution); links to base.uber.com. Two pages: *Cover* and
  *❖ Base Components*, the latter a single canvas of component frames grouped by section
  (*Messaging*, *Navigation*, …).
- Automated fetches (curl, headless Chromium) get 403 from figma.com; only a real browser loads it.
- Login: the community page and its preview load without an account. **Duplicating** the file needs a
  (free) Figma account, and so does inspecting it properly (Dev Mode, exact values), reading it
  through Figma's REST API (personal access token), or reading it through the Figma plugin for Claude
  (installed 2026-11-15; it needs authenticating first).
- About 2023 means it predates 18.x. The code has moved on since (`checkbox-v2`, `radio-v2`, new colour
  tokens). Where the two disagree, **the code wins**; Figma is a cross-check.

## 3. Licence and attribution

- `baseui` is **MIT** (© Uber Technologies, Inc.). We can port token values and behaviour, and keep
  Uber's copyright notice in the theme package. This is like Avonic with Ionic, and simpler than
  Cornflower, which can't ship any Microsoft file.
- **Uber Move on the reference side:** baseweb.design itself loads Uber Move as web fonts (UberMove 600,
  UberMoveText 400/500/600, UberMoveMono 400, checked 2026-11-15). So a reference rig that renders
  baseweb.design shows the real typeface, which we can **measure** (metrics, widths) to choose a
  substitute, though we can't ship it.
- **Fonts are the catch:** `primaryFontFamily` is `UberMoveText, system-ui, "Helvetica Neue", Helvetica,
  Arial, sans-serif` and `secondaryFontFamily` is `UberMove, …`. **Uber Move is proprietary**, isn't in
  the package and can't ship. We'd substitute an OFL font chosen by metrics, as Cornflower did with
  Selawik. Measure the candidates against what Base's own fallback stack renders.
- Base's icons (`baseui/icon`, about 40 glyphs: chevrons, check, alert, search, show/hide, …) are MIT
  SVGs. We can port them, or map them onto Cornflower's Lucide control.
- Trademark: add the same "not affiliated with or endorsed by Uber" wording that both repos already use.

## 4. Theme architecture → Avalonia

`Theme` (`styles/types.d.ts`) = `animation, borders, breakpoints, colors, direction, grid, icons,
lighting, mediaQuery, sizing, typography, zIndex`. The values are plain data in `themes/` and `tokens/`:

| Base | Where | Avalonia mapping |
|---|---|---|
| **Primitive colours**, about 268 (`gray50…900`, `red/…/blue…`, `*Dark` sets, deprecated `platinum*`…) | `tokens/color-primitive-tokens.js` | `Color` resources, `Tokens/Primitives.axaml` |
| **Foundation**: `primaryA/B`, `accent`, `negative`, `warning`, `positive` (light: black/white/blue600; dark: gray900Dark/gray50Dark/blue400Dark) | `themes/*/color-foundation-tokens.js` | The `ThemeVariant` root: Light/Dark dictionaries, like Cornflower's `Colors.axaml` |
| **Semantic**, about 170 (`backgroundPrimary`, `contentSecondary`, `borderOpaque`, `brand*`, `backgroundStateDisabled`, …) | `color-semantic-tokens.js` | Brushes under the **same keys** (Avonic's "one resource per CSS variable" rule) |
| **Component**, about 350 (`buttonPrimaryFill`, `tag*` alone is about 130, `input*`, `calendar*`, `toast*`, …) | `color-component-tokens.js` | Per-control brush keys that templates bind by `DynamicResource` |
| **Sizing** `scale0` 2px … `scale4800` 192px | `themes/shared/sizing.js` | `x:Double` / `Thickness` resources |
| **Borders** `border100…600` (1px, black at 0.04…0.24), `radius100…500`, per-family radii (`buttonBorderRadius` 8, `inputBorderRadius` 8, `popoverBorderRadius` 8, `surfaceBorderRadius` 0, `tagBorderRadius` 24, `checkboxBorderRadius` 0), `useRoundedCorners` | `borders.js` | `CornerRadius` and `BoxShadows`/brush resources; `useRoundedCorners` becomes a theme option |
| **Lighting** `shadow400…700`, `shallow/deep Above/Below` (CSS box-shadow), `overlay0…600` (inset 1000px tints = state layers) | `lighting.js` | `BoxShadows` resources; the "overlay" insets become a tint layer in the template (Avalonia `BoxShadow` supports `inset`, but a tint `Border` is cheaper) |
| **Animation** `timing0…1000`, `easeOut/easeIn/…Curve` (cubic-bezier) | `animation.js` | `TimeSpan` and `Easing` resources; reuse Avonic's `CubicBezierEasing` |
| **Typography**: the ramp (`font100…1450` and the named `ParagraphXSmall…DisplayLarge`, `Heading*`, `Label*`, `Mono*`) | `shared/typography.js`, `move-theme/typography.js` | TextBlock `ControlTheme`s under Base's names, like Cornflower's type ramp |
| Breakpoints, media queries, `grid`, `layout-grid` | `breakpoints.js`, `grid.js` | Small, but needs a container-width helper (Avonic's grid has one) |
| `zIndex`, `direction` (RTL) | — | Avalonia's `FlowDirection`; overlays decide stacking order |
| **Move theme** (`LightThemeMove`, `DarkThemeMove`) | `themes/move-theme/` | Only a typography variant, for the Uber Move font. Skip it or fold it in |

The tokens are importable data, so a generator in the style of Cornflower's `tools/tokens/gen.py` can
`require()` the npm package (installed outside `src/`, as Avonic does with `node_modules`) and write the
`.axaml` files plus the test expectations. No hand copying.

### 4.1 Overrides (the part with no direct Avalonia equivalent)

Base Web's selling point is its **overrides API**. Each component is built from named styled parts
(`BaseButton`, `StartEnhancer`, `LoadingSpinner`, …), and every part can be restyled or replaced through
`overrides={{ Part: { style, props, component } }}`. Styles are computed in JS from `$`-prefixed state
props (`$kind`, `$size`, `$shape`, `$isFocusVisible`, `$disabled`, …). See
`button/styled-components.js`: `getColorStyles`, `getDimensionStyles`, `getShapeStyles`, … .

Proposed mapping:

- **Named parts → `PART_`/named template parts.** Use Base's part names, so that an override in Base
  translates to a `/template/ #StartEnhancer` style.
- **`$` state props → pseudoclasses or classes** (`:kind-secondary`, `:size-compact`, `:shape-pill`,
  `:loading`, `:focus-visible`), or styled properties that the theme's selectors read.
- **`style` overrides → Avalonia `Style` selectors** in the app. **`component` overrides → a
  `ControlTheme` derived with `BasedOn`.** Write this mapping up as an ADR before the first control.

## 5. Component inventory (baseui 18.2.0, 88 top-level folders)

Grouped by how they map onto Avalonia. "Theme" means an Avalonia control exists with the same shape;
"new" means we write a control.

- **Theme Avalonia's**: button, checkbox (+ `checkbox-v2`), radio (+ `radio-v2`), switch, input,
  textarea, slider, progress-bar, spinner, tabs / tabs-motion, tooltip, popover (Flyout), menu,
  select / combobox (ComboBox / AutoCompleteBox), datepicker / timepicker (Calendar / pickers),
  link (HyperlinkButton), table-semantic (DataGrid?), tree-view (TreeView), drawer (SplitView?),
  pagination.
- **New, small**: avatar, badge, tag / tag-group, divider, skeleton, card, tile, banner, system-banner,
  notification, heading / typography, aspect-ratio-box, block / flex-grid / layout-grid,
  breadcrumbs, rating, progress-steps, stepper, segmented-control, button-group, button-dock,
  button-timed, sliding-button, pin-code, phone-input, payment-card, message-card, map-marker,
  file-uploader(-basic), list, accordion, form-control, helper.
- **New, larger and overlay-heavy**: modal, sheet, toast / snackbar, layer (Base's portal: our overlay
  layer), app-nav-bar, header-navigation, side-navigation, bottom-navigation, mobile-header,
  page-control, dnd-list, data-table, table-grid, timezonepicker.
- **Not controls**: a11y, helpers, locale, styles, themes, tokens, types, utils, icon, overrides.

Base Web is **desktop-web first** (Cornflower and Avonic are both mobile first). It ships some
mobile components (sheet, bottom-navigation, mobile-header, button-dock, page-control,
sliding-button), but most of the library assumes a pointer and hover. Decide the target before the
roadmap.

## 6. A reference rig like Avonic's `tools/ionic-ref`

Everything needed for "measured, not remembered" is public:

1. Install `baseui@18.2.0` + `react` + `styletron-react` in a tools folder (outside `src/`).
2. Render each component's **`__tests__/*.scenario.tsx`** from the GitHub source. Button alone has 16
   (sizes, shapes, kinds, enhancers, loading, min-hit-area, RTL, background-safe, …), and these are
   exactly the visual cases Uber's own VRT runs. Render them in headless Chromium (Playwright, which
   Avonic already uses) to get screenshots, boxes and computed styles, then compare against our
   Avalonia.Headless frames pixel by pixel, the same way as the other two projects.
3. Generate the API checklist from the **`.d.ts` files** (props and the overrides' part names), the
   equivalent of Avonic's `tools/ionic-api.js` and Cornflower's `winrt-api checklist`.
4. Render with the **fallback font** on both sides (or with our chosen substitute), so that text
   measurements line up. Uber Move isn't available to either side.

## 7. Decisions so far (2026-11-15)

| Question | Decision |
|---|---|
| Phase | **Research only** for now; no code |
| Working name | **BaseUI** (provisional; it clashes with MUI's Base UI, to revisit) |
| Repo | `github.com/wdcossey/Metered` (first created under the working name, moved and renamed 2026-11-16) |
| Name | **Metered** (decided 2026-11-16, replacing the working name BaseUI): a taxi meter, no Uber or Base mark in it; NuGet IDs `Metered`, `Metered.Controls`, `Metered.Themes` were free that day |
| Figma | Start **without** it. The user has an account and can duplicate "Base Gallery" later |
| Overrides | **Faithful reproduction**: the overrides API is part of what we reproduce (see §8) |

| Target | **Mobile first** (desktop supported), as in Cornflower and Avonic |

On desktop vs mobile in Base Web 18.2.0 itself: **it's mostly the same components**, not desktop
variants. Breakpoints are `small` 320, `medium` 600, `large` 1136, and only three components read them:
`app-nav-bar` (which switches to a mobile menu), `block` and `snackbar`. Hover styling (30 components)
is a pseudoclass (`:pointerover`). Button's `minHitArea` (`tap`/`click`) is the only explicit
touch/pointer switch. A few components only make sense on desktop (`data-table`, `table-grid`,
`header-navigation`, `side-navigation`, `timezonepicker`) and a few are mobile ones (`sheet`,
`bottom-navigation`, `mobile-header`, `button-dock`, `page-control`, `sliding-button`).

**The popover-based components on a phone** (headless Chromium, Pixel 7 profile, 412 px wide,
baseweb.design 18.2.0, 2026-11-15): **Base Web has no mobile adaptation.** Select opens its usual
dropdown popover under the field (328 px wide, matching the field), not a native picker or a sheet.
The Datepicker's calendar popover is a fixed **416 px**, wider than the 412 px viewport, so it runs off
the right edge. The popover menu is the same small anchored popover as on desktop. For a mobile-first
port, decide per control: faithful (as Base renders it, clipping included) or a documented
mobile extension, the way Cornflower's ADR 0004 handles larger screens.

Still open:

1. **Version pin**: 18.2.0 (latest stable) is the obvious choice.
2. **Font substitute**: decide after a metrics comparison.

## 8. Reproducing the overrides API faithfully

### 8.1 What Base Web's overrides are (from `guides/understanding-overrides.mdx`, `helpers/overrides.d.ts`)

- Each component is a tree of **named subcomponents**. Button has `Root`, `BaseButton`, `StartEnhancer`,
  `EndEnhancer`, `LoadingSpinner`, `LoadingSpinnerContainer`, `StartEnhancerButtonContentContainer`.
  Across 68 components there are **518 named parts**. The largest are datepicker (35), select (23),
  menu (23), map-marker (23) and phone-input (21). Each part is also exported as `Styled<Part>`.
- The **`overrides` prop** takes `{ [Part]: { style, props, component } }` per instance:
  - `style`: an object, or a **function of `$theme` and the part's `$` state props**. These are deep
    merged over the default style. Button's state props: `$kind, $size, $shape, $widthType,
    $minHitArea, $colors, $isLoading, $isSelected, $disabled, $isFocusVisible, $isFocused,
    $isHovered, $isPressed, $backgroundSafe, $as`.
  - `props`: spread onto the part (an object, or a function).
  - `component`: replaces the part entirely. The replacement receives the same props and can wrap the
    `Styled<Part>` it replaced.
  - A bare component in place of the object is shorthand for `{ component }`.
- **Nested overrides**: when a part is itself a Base Web component (for example, Select's `Tag`), the
  part's `props.overrides` carries that component's own overrides, to any depth:
  `Select > overrides > Tag > props > overrides > Text`.
- **Merging** (`mergeOverrides`): a parent's `component` replaces the child's; `style` and `props` deep
  merge, and function forms are composed.
- **Theme**: `createTheme(overrides)` / `createDarkTheme` deep merge onto the light or dark primitives.
  `ThemeProvider` scopes a theme to a subtree, and `BaseProvider` = ThemeProvider + LayersManager (the
  root of the popup layer).
- Enums are string constants: `KIND` (primary, secondary, tertiary, danger×3), `SIZE` (mini, compact,
  default, large, plus the newer xSmall, small, medium), `SHAPE` (default, rectangular, rounded, pill,
  circle, square, round), `WIDTH_TYPE` (hug, fill), `MIN_HIT_AREA` (tap, click).

### 8.2 Proposed Avalonia equivalent (a design sketch to test with spikes, not settled)

| Base Web | Avalonia |
|---|---|
| Named subcomponent `Foo` | A named template part `#Foo` (Base's name, no `PART_` prefix, so a Base override reads the same), its own element type where it has behaviour |
| `Styled<Foo>` | A keyed `ControlTheme` (`StyledFoo`) for the part, so a replacement can be "BasedOn" the original, just as a Base `component` wraps `Styled<Foo>` |
| `$` state props | Public styled properties + **pseudoclasses on the control**, mirrored onto the part (`:kind-secondary`, `:size-compact`, `:shape-pill`, `:loading`, `:selected`, `:focus-visible`, `:background-safe`) |
| `style` object | A per-instance `Style` on `/template/ #Foo` |
| `style` function of `$props` | The same `Style` with pseudoclass selectors, plus `DynamicResource` for `$theme` |
| `props` | Setters on the part (Avalonia setters can set any property) |
| `component` | Replace the part's `ControlTheme`/template, via a per-instance override entry |
| **Single per-instance API** | A faithful `Overrides` property on every control: a collection of `Override { Part, Style, Props, Component }`, with Base's names. A behaviour applies it when the template is applied (the same `TemplateParts` pattern Cornflower already uses) |
| Nested overrides | Fall out naturally: a part that is a BaseUI control has its own `Overrides`, reachable through the entry's `Props` |
| `mergeOverrides` | Order of application: theme default < app styles < instance `Overrides`; Component replaces, Style/Props merge |
| `createTheme(overrides)`, `createDarkTheme` | Light/Dark `ThemeVariant` dictionaries; a builder (C#) that deep merges an override dictionary over the primitives and **recomputes the derived layers** |
| `ThemeProvider` (a subtree theme) | Resources on any container / `ThemeVariantScope` |
| `BaseProvider` / `LayersManager` | The theme's root + an overlay layer per TopLevel (Avonic's `OverlayLayer` pattern) |
| Stateful vs controlled (`StatefulSelect`, `stateReducer`) | Avalonia controls are stateful with two-way binding. Mirror `stateReducer` as an event that can rewrite a state change; decide whether `Stateful*` names exist at all |

### 8.3 Questions for spikes (Avalonia 12.1.4)

1. **Derived token layers.** Base's semantic colours derive from the foundation ones (`backgroundAccent`
   follows `accent`). In Avalonia this means a brush resource whose `Color` is a `DynamicResource`
   to another key, overridable from a subtree. Does that resolve and update per scope? If not, the
   theme builder has to generate whole dictionaries.
2. **Per-instance part styles.** What does a `Style` on `/template/ #Foo` cost per instance
   (Cornflower's and Avonic's style budgets), compared with a behaviour that sets values directly?
3. **Replacing a part's template** after the template is applied, without re-templating the whole
   control.
4. **Pseudoclass explosion.** Are about 15 state pseudoclasses per control a problem for selector
   matching? Measure them with the existing `StyleCostBenchmark` approach.
5. **Shadows and state overlays.** Base draws hover/press as an inset `overlay100…600` box-shadow, and
   elevation as stacked shadows. Compare `BoxShadows` with a tint `Border` for pixel fidelity and cost.

## Sources

- npm: <https://www.npmjs.com/package/baseui>, tarball `baseui-18.2.0.tgz` inspected locally
- GitHub: <https://github.com/uber/baseweb> (README; `documentation-site/pages/blog/base-figma-community`;
  `documentation-site/pages/blog/open-source-engagement`; `src/*/__tests__`)
- <https://github.com/uber/base-design-docs> (how the private base.uber.com docs are built from Figma)
- <https://baseweb.design>, <https://baseweb.design/ladle>
- Uber's announcement: <https://eng.uber.com/introducing-base-web>
- On the name clash with MUI's Base UI: <https://www.untitledui.com/blog/untitled-ui-vs-base-ui>

## 9. Pilot (2026-11-15/16): Metered

Button and ButtonGroup, built to test this research. Not committed yet. Results:

- **Base Web's own style functions are the oracle.** `require('baseui/button/styled-components')`
  exposes each part's style function (styletron's reducer). Called with a theme and `$` props, it
  gives the exact style object. `tools/reference/` resolves it per interaction state and converts
  to Avalonia units. 308 colour cases, 40 layout cases and 112 spinner cases all match.
- **Cascade measured on baseweb.design:** `:active` beats `:hover`, which beats `:focus-visible`.
- **Overrides work as designed in §8.2**, with two corrections found by the tests (ADR 0001 in the
  pilot):
  - a part's look must live only in its own `Styled{Part}` theme;
  - an override's plain setters must become a trigger style to beat the default's state styles,
    because of Avalonia's style priority.
  The merge is now a cached copy, so the app's theme is never mutated.
- **Spikes:**
  1. A derived brush follows its foundation app-wide, but not in a subtree.
  2. Opening a button costs about 1 to 1.5 ms headless.
  3. A part's theme can be swapped at run time; its element type can't.
  4. About 15 state pseudoclasses resolve correctly.
  5. `BoxShadows` draw Base's overlays and rings pixel for pixel, once the button stops clipping to its bounds.
- **Other Avalonia findings:**
  - Hit-testing stops at a parent's bounds, so `minHitArea="tap"` widens the button's own bounds after layout.
  - Avalonia transitions a control's first styled value, so the background transition starts only once the button has loaded.
