# Link

Base Web's `StyledLink` (baseui 18.2.0, `link/`), as `Metered.Controls.Link`, an Avalonia `HyperlinkButton` of one part.

<p>
<img src="../../preview/light__link-1.png" width="270" alt="Link, light">
<img src="../../preview/dark__link-1.png" width="270" alt="Link, dark">
</p>

The sample's page, drawn headless by `PreviewGallery` in Instrument Sans, the substitute for Uber Move Text
([ADR 0003](../../decisions/0003-font.md)). Its states, headless (`LinkFrames`, `METERED_FRAMES`): at rest, the keyboard's
focus, visited, a finger held on it, the animated link at rest, half swept and under the mouse, and a wrapped link.

<p>
<img src="frames/link-gallery-light.png" width="240" alt="Link states, light">
<img src="frames/link-gallery-dark.png" width="240" alt="Link states, dark">
</p>

## Which link

Read from `node_modules/baseui/link/` (`index.js`, `styled-components.js`, `index.d.ts`), its scenario
(`src/link/__tests__/link.scenario.tsx`: a `font450` block, a link and an animated one), and its documentation page and
yard config (`documentation-site/pages/components/link.mdx`, `documentation-site/components/yard/config/link.ts`), at
commit `3adb0478c96569dc4e593ab39c24f36dc59e39f5`, the 18.2.0 publish. There is no `link-v2`, the page has no deprecation
notice, and no prop is deprecated (only the `LinkProps` type is marked `@deprecated`).

Base Web's link is one styled component, `Link`, an `<a>`, wrapped as `StyledLink`, which maps `animateUnderline` to
`$isAnimateUnderline` and sets `$isFocusVisible` from `isFocusVisible(event)` when it takes the focus, until it loses it
(`LinkFocus`). Here that `<a>` is the part `Link`, a `LinkPresenter`, whose theme is `Link.StyledLink`, round the content
presenter.

## API

| Base Web | Metered |
|---|---|
| `children` | `Content`: text, or any content |
| `animateUnderline` | `AnimateUnderline` |
| `href` | `NavigateUri` (Avalonia's): a click opens it through the platform's launcher |
| the browser's `:visited` | `IsVisited` (Avalonia's): set once a launch succeeds, or by the app |
| `onClick` | `Click`, `Command` |
| `withStyle(StyledLink, {…})`, `$style` | `Overrides`: `Link` |
| `<a>`'s role | `LinkAutomationPeer`: a hyperlink, named by its text unless the app names it, invoked by its click |

## Behaviour, as Base Web's

From its style function, evaluated for each state and resolved as a browser applies the rules styletron writes
(`tools/reference/link.js`, which renders `StyledLink` and reads the order of its CSS rules):

- **The cascade:** the plain declarations, then `:hover`, `:focus`, `:visited` and `:active`, in the style object's order,
  all of one specificity, so the later wins: visited over hovered, active over all. The theme's styles are in the same
  order, as Avalonia's later style wins too.
- **The colours:** `linkText`, `linkHover` under a mouse, `linkVisited` once visited, `linkActive` while the primary
  button, a finger or a pen is down on it (moved off it, it is still active, no longer hovered, until it lifts).
- **The font:** `font350`'s family and weight (500); its size and line height `inherit`, the text's round it.
- **The underline** (`text-decoration: underline`, `text-underline-position: under`), which Base Web leaves to the
  browser, from Chromium 141.0.7390.37's source: below the baseline by the font's em-box descent
  (`core/layout/text_decoration_offset.cc`, `ComputeUnderlineOffsetForUnder` at `BottomOfEmHeight`, over
  `NormalizedTypoDescent` in `platform/fonts/simple_font_data.cc`: the OS/2 typo ascender and descender scaled to the
  size and rounded to 1/64 px), floored, and 1; a tenth of the size thick, at least 1
  (`core/paint/text_decoration_info.cc`, `ComputeDecorationThickness`); its top snapped to the nearest pixel and its
  thickness rounded down (`core/paint/decoration_line_painter.cc`). For Instrument Sans: 3 px below the baseline at 14,
  4 at 16 and 18, 5 at 24; 1 px thick up to 19 px, 2 from 20. In device pixels, as Chromium lays text out at the
  device's scale. In the text's colour (`currentColor`), under each line of it.
- **Focus takes the underline away:** `:focus { textDecoration: 'none' }`, any focus, a mouse's too (Chromium focuses a
  link on `mousedown`, as Avalonia focuses a control a mouse presses), until it leaves.
- **The ring:** on the keyboard's focus only (`$isFocusVisible`), `outline: 3px solid borderAccent`, `outline-offset:
  1px`: a band 3 px wide, 1 px outside the box, square cornered; and no app theme's focus adorner round it as well.
- **The box** of each line, which the lines and the ring follow, is an inline box's content area: the font's ascent above
  the baseline and its descent below it, each rounded to a pixel (`platform/fonts/font_metrics.cc`), whatever the line's
  height; for content that isn't text, the content's box.
- **The animated link** (`$isAnimateUnderline`): no underline; two background lines,
  `linear-gradient(transparent calc(100% - 1px), colour 1px)` each, the box's last pixel: `linkText`'s the whole width,
  and over it `linkHover`'s from the left at `background-size` 0% at rest and 100% under the mouse. A wrapped link's
  background is laid over its lines as one strip (`box-decoration-break: slice`), so the sweep crosses the first line
  before the second. Its boxes are snapped to pixels, as Blink paints a background.
- **The transitions:** the animated link's `transition-property` is `''`, which styletron writes as `transition-property:;`,
  a declaration a browser drops, leaving its initial `all`: the colour and the sweep move over `timing500` (500 ms) by
  `easeOutQuinticCurve`. The plain link's is `backgroundSize`, as styletron writes the camel-case value, which names no
  property: nothing moves, its colour changes at once. None on a first paint (`:loaded`), as CSS has none.
- **Right to left** (`$theme.direction: 'rtl'`): the lines' colours and sizes swapped, the text's colour over the hover
  colour, from 100% to 0%: the left-to-right drawing mirrored, which the generator checks; so a link whose
  `FlowDirection` is right to left sweeps from the right.
- **An `<a>`'s keys:** Enter activates it (Avalonia's button clicks on Enter); Space doesn't (a browser scrolls the page),
  and goes on to the page unhandled.
- **An `<a>`'s pointer:** a click, a mouse's or a finger's tap, clicks it; a finger or a pen that moves past the
  platform's tap size before it lifts doesn't, as a browser gives no click for a drag, and in a page that scrolls the
  drag scrolls it. It takes the pointer where its text is (Avalonia hit-tests text where it is drawn; the part draws no
  fill), and a mouse over it is one over a fragment's box, as a browser hit-tests an inline box by its fragments: not the
  room after a wrapped link's shorter last line. `:active` holds while any finger is on it. Disabled, it sees no pointer
  leave or lift, so its hover and press end; out of the tree, Avalonia ends them. The hand cursor, the browser's own
  `a:-webkit-any-link { cursor: pointer }` (Chromium's `html.css`).
- **Inline text:** a link's text wraps where its line ends (`TextWrapping` in the part's theme), and it doesn't clip: its
  underline, its line and its ring may lie outside its own box (`ClipToBounds` off: Avalonia's button clips).

The Link mirrors its states onto its part: `:hover`, `:active`, `:focus-visible`, `:animate-underline`, `:loaded`, and
`:focus` and `:visited`, which Avalonia sets on the link itself. The part's theme is generated (`tools/tokens/link.js`):
the style function evaluated with each colour and each typography value replaced by its token's name, its plain
declarations as setters, `:animate-underline` for `$isAnimateUnderline`, then a style for each of its rules in its order,
`:focus-visible` within `:focus` for `$isFocusVisible`; the generator fails on a declaration it doesn't read. The oracle
(`tools/reference/link.js`) evaluates the same function on the real light and dark themes.

## Menu's links

Base Web's Menu renders an option with an `href` as `StyledListItemAnchor` (`menu/styled-components.js`), a different
styled component: `display: block` and `color: getFontColor(props)`, with the browser's own `<a>` underline; it doesn't
use `StyledLink`. So Menu's `ListItemAnchor` keeps its own theme (`Menu.StyledListItemAnchor`), not the Link's: its colour
`menuFontDefault`, no hover, visited or active colour, no ring of its own.

## Held by

- `Controls/LinkColourTests`: 96 cases (light and dark × plain and animated × a mouse over it, focus none, a pointer's or
  the keyboard's, visited, a finger held on it), by real input: the part's text colour, font, underline, ring, the two
  lines and the sweep, and the transitions, against the oracle.
- `Controls/LinkTests`: the part and its theme's rule order against the CSS styletron writes; the hand cursor; the font
  inherited; the metrics against Chromium's at 14, 16, 18, 19.5 (where its 1/64 px rounding tells) and 24 px; the
  underline drawn there at 16, 18 and 24, its whole width; the box, and both again at a new font size; focus taking the
  underline away; the keyboard's ring drawn, and no app theme's focus adorner; a control inside it
  taking the focus leaving it unfocused; its lines following its text laid out again at the same size; the animated
  link's line, its sweep over half a second by the curve, the plain link's colour at once, no transition on a first paint,
  right to left, an app's own transform; a wrapped link's lines and the sweep across them; content that isn't text; a
  mouse's hover and a finger's none; the pointer taken on its fragments only; `:active` while the primary button is down,
  and while any finger is; a click and its focus; Enter and Space; a tap and a drag, in a page that scrolls and not, and
  two fingers; visited; disabled; shown again at rest; `AnimateUnderline`; UI Automation; an override: 42 in all.
- `Controls/LinkFrames`: the lines and the ring drawn in Base Web's colours, light and dark, and the gallery
  (`METERED_FRAMES`).
- `Sample/LinkPageTests`: the sample's page, 3; `Sample/TooltipPageTests`: the Tooltip's complex content's link, in the
  dark theme.

## Known differences

1. **A finger never hovers** (as Tabs' tab, kept on the 2026-11-28 decisions page for Tabs; kept on the 2026-12-01 decisions page). Base Web's
   `:hover` isn't inside `@media (hover: hover)`, so a phone's browser keeps it after a tap on the link until a tap
   elsewhere: the hover colour, and the animated link's sweep. Here only a mouse hovers.
2. **`:visited` is `IsVisited`.** Avalonia keeps no history: the link is visited once its own launch succeeds, or when the
   app says so, not because the address was opened elsewhere. Forced.
3. **The animated link's ring appears at once.** With `transition: all`, a browser also fades `outline-color` from its initial
   colour (`outline: none`'s) to `borderAccent` over 500 ms. Not yet.
4. **The underline is drawn under text content only**: a string, or a `TextBlock` as the content. CSS draws it under all
   the text inside an `<a>`, however deep; here other content (a panel of text blocks) has none. Not yet.
5. **Avalonia's baseline.** The underline, the lines and the ring follow the line's baseline where Avalonia's text layout
   puts it, which can be a fraction of a pixel: at 18 px on a 24 px line, 18.48 px from the line's top, where Chromium's
   is a whole 18 (its half-leading and ascent rounded). Each is snapped to pixels from there, so the underline is where
   Chromium's would be from Avalonia's glyphs, within half a pixel of where it would be on the page. Forced: Avalonia's
   text layout.
6. **Chromium on Linux and Android borrows a pixel from the ascent** when the descent rounds down
   (`AscentDescentWithHacks`, with subpixel positioning): at sizes where a quarter of the size has a fraction under a
   half, 13 px for Instrument Sans, its box is a pixel lower there. Metered rounds both as Chromium on Windows and macOS
   does. Not yet.
7. **A wrapped link's ring is one rectangle a line.** Chromium's for an inline box over several lines wasn't compared.
   Not yet.
8. **A link with no `NavigateUri` is still a link**: focusable, the hand cursor, a hyperlink to UI Automation, clicked by
   Enter. A browser's `<a>` with no `href` is none of these. Kept on the 2026-12-01 decisions page: an app acts on its `Click`.
9. **Disabled**: an `<a>` has no `disabled`; Avalonia's `IsEnabled` false takes the pointer and the keys from it and
   draws it as at rest. Enabled again under a mouse that doesn't move, it isn't hovered until the mouse moves.
10. **Space goes on to the page, but nothing scrolls it**: Avalonia's `ScrollViewer` takes no Space. Forced.
11. **The cascade's order is the style object's**, as styletron's monolithic engine writes it (`tools/reference/link.js`
    checks it) and its atomic engine on a fresh page. On baseweb.design, whose atomic engine shares its rules across the
    page, the order of the four pseudo-class rules wasn't measured.
12. **Not tried in a real window, nor on a phone**: built and tested headless (#183).
