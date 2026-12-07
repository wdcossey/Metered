# ProgressBarRounded

Base Web's `ProgressBarRounded` (baseui 18.2.0, `progress-bar/progressbar-rounded.js`), as
`Metered.Controls.ProgressBarRounded`, a `TemplatedControl`: a rounded rectangle stroked round its edge as far as the
progress goes, the percentage inside.

<p>
<img src="../../preview/light__progressbar-2.png" width="270" alt="The ProgressBar page's rounded bars, light">
<img src="../../preview/dark__progressbar-2.png" width="270" alt="The ProgressBar page's rounded bars, dark">
</p>

The sample's ProgressBar page, at its rounded bars, drawn headless by `PreviewGallery` in Instrument Sans, the
substitute for Uber Move Text ([ADR 0003](../../decisions/0003-font.md)).

## Which component

Read from `node_modules/baseui/progress-bar/` (`progressbar-rounded.js`, `styled-components.js`'s five
`StyledProgressBarRounded*` parts and `PROGRESS_BAR_ROUNDED_SIZES`, `types.d.ts`), its scenarios and unit tests
(`progressbar-rounded.scenario.tsx`, `progressbar-rounded-animated.scenario.tsx`,
`progressbar-rounded-overrides.scenario.tsx`, `progressbar-rounded.test.tsx`), and its documentation page and example
(`documentation-site/pages/components/progress-bar.mdx`, "Progress bar rounded"; `examples/progress-bar/rounded.tsx`)
at commit `3adb0478c96569dc4e593ab39c24f36dc59e39f5`, the 18.2.0 publish. The page has no deprecation notice and the
package no v2. Base Web documents it on the progress bar's page, so the sample shows it there too.

Not on `RangeBase`, as `ProgressBar` is: Base Web's `progress` is a number from 0 to 1 that nothing clamps, with no
minimum or maximum of its own, so it is a `double` property, and the automation peer reports Base Web's range itself.

## API

| Base Web | Metered |
|---|---|
| `progress` | `Progress`, 0 by default; not clamped, as Base Web's isn't |
| `size` (`SIZE.small`, `.medium`, `.large`) | `Size` (`ProgressBarSize`, the progress bar's), medium by default |
| `animate` | `Animate`, true by default |
| `inline` | `Inline`: `:inline` on the bar and its parts, and no layout of its own (known difference 1) |
| `overrides` | `Overrides`: `Root`, `Svg`, `TrackBackground`, `TrackForeground`, `Text` |
| `ariaLabel`, `aria-label` | Avalonia's `AutomationProperties.Name` |

## Behaviour, as Base Web's

- The box: 64 × 26, 78 × 36 or 95 × 48 by size (`PROGRESS_BAR_ROUNDED_SIZES`), at the start of its line.
- The drawing (`Svg`, `ProgressBarRoundedSvg`): the size's `viewBox`, `0 0 width height`, scaled into its box as SVG's
  default `xMidYMid meet` scales it, centred over the box (its static position in Base Web's centring flex box), cut at
  its box as the user agent's `svg:not(:root) { overflow: hidden }` cuts it.
- The track (`TrackBackground`) and the progress (`TrackForeground`), each a `ProgressBarRoundedTrack`: the size's path,
  a rounded rectangle from the middle of its top edge round clockwise and a fiftieth past its start, stroked 2, 4 or 8
  wide in `backgroundTertiary` and `borderAccent`, no fill, SVG's butt ends; the stroke scales with the drawing.
- The progress is dashed as Base Web's inline style dashes it: `stroke-dasharray` the path's length and
  `stroke-dashoffset` that length times one less the progress drawn, so a progress of 0.5 draws the first half of the
  path. As an inline style, no theme or override reaches it.
- The percentage (`Text`): `LabelSmall`, `LabelMedium` or `LabelLarge` by size, `contentPrimary`, centred in the box.
  Base Web's `roundTo(Math.min(progress * 100, 100))` with JavaScript's rounding (`toFixed(11)`, then a half up) and
  numbers: 0.165 is "17%", 0.995 "100%", 1.5 "100%", −0.1 "-10%", −0.005 "0%".
- The motion, Base Web's effect ported (`StartAnimation`): when the bar is loaded (Base Web's mount, from its first
  state, 0) and each time `Progress` changes, the progress drawn goes from where it is to the new one in a straight line
  over `max(1000 × Δ, 250)` ms, a frame at a time (`TopLevel.RequestAnimationFrame`, the browser's
  `requestAnimationFrame`), clamped to 0 to 1; its first frame draws where it started, and the last frame drawn is the
  first past the duration, so it ends a little past the progress (0.5 from 0 ends at 0.512 at 16 ms frames), as Base
  Web's does. A change while it moves starts again from what it has drawn. Without `Animate` the progress is drawn at
  once and unclamped (1.5 draws the second half of the path, the dash's next period, as SVG's dash does), and, as Base
  Web's, nothing already moving is stopped: it goes on, and draws over it. `Animate` is read when the progress changes.
- A bar that isn't shown draws nothing; shown again, it moves from 0 again, as Base Web's mounted again.
- The accessible name: the app's, or Base Web's "50% complete". Its role is a progress bar, its range read only: the
  value the progress as given, 0 to 1. A polite live region (`aria-live="polite"`), whose name's change and value's are
  raised as the progress moves them. Its percentage is raw to UI Automation, as `role="progressbar"`'s children are
  presentational (WAI-ARIA 1.2), so it isn't read twice. Not focusable, nothing to press.

## Motion

**Tested frame by frame against Base Web's own function.** `tools/reference/progress-bar-rounded.js` runs Base Web's
`ProgressBarRounded` itself in Node under a small hooks renderer (React's dispatcher replaced while it renders: its
`useState`, `useRef`, `useMemo` and `useEffect`, the effects run after each commit), with `window.requestAnimationFrame`
a fake that calls each frame's callbacks 16 ms apart, the test clock's frame (#127), and records the progress it draws,
`$pathProgress`, after each frame, for 17 sequences: Base Web's scenarios (the three sizes at 0.5 with no animation, the
animated scenario's steps of 0.165 every 500 ms) and docs example (0.1 a second, as JavaScript adds it), mounting at 0,
0.1, 0.5 and 1, an increase, a decrease (250 ms), changes in the middle, `animate` false, turned off while it moves and
then a change, past 1 and below 0. `ProgressBarRoundedTests` mounts the bar on the test clock and compares each frame.

## Held by

- `Controls/ProgressBarRoundedTests`: the parts' boxes, strokes and type for each size, block and inline (6); the
  path for each size against Chromium's `getTotalLength()` and its points along it (3); the length read again when the
  size changes, and with a transform of its own; right to left drawn as Base Web's; the colours light and dark (2); 31 progresses (the percentage, the name, the role, the range, the live
  setting); the name's and the value's changes; the dash drawn along Chromium's points in 8 cases, among them 0, 1,
  past 1 and below 0; the motion, 17 sequences frame by frame; shown again; Base Web's overrides scenario, drawn; the
  dash out of an override's reach; an override and the state on every part (5); the defaults; and the gallery
  (`METERED_FRAMES`): 82 in all.
- `Sample/ProgressBarPageTests`: the rounded bars on the ProgressBar page, the scenario's three and the docs example's
  button.

The part themes are generated (`tools/tokens/progress-bar-rounded.js`): the style functions evaluated on Base Web's
theme with each colour replaced by its own name, for every size and `inline`, written by `parts.js`'s layered writer,
which checks its state styles reproduce Base Web's; the view box and the paths are read from the elements Base Web's
own wrappers render. The oracle (`tools/reference/progress-bar-rounded.js`) renders Base Web's own `ProgressBarRounded`
(react-dom's server renderer) with every part overridden by a component that records its props, and evaluates each
part's style function with them on the real light and dark themes; it drives the motion as above; and it reads
`progress-bar-rounded.g.json`, the paths as headless Chromium 141 measures them, which
`tools/reference/progress-bar-rounded-chromium.js` writes by hand, checking each path is still Base Web's.

## Known differences

1. **`Inline` changes no layout.** Base Web's `inline` makes the root `inline-flex` where it is otherwise `flex`, so
   it sits on a line of text, at its baseline. Avalonia has no inline formatting context: the box is placed by its
   parent either way. The bar and its parts take `:inline`, which a theme or an override may read.
2. **The progress is drawn from the first frame.** Base Web hides it (`$visible`) until the path's element exists to be
   measured, on its first render; Metered's element exists before it is drawn, so its first frame is Base Web's second.
3. **The path's length is read again whenever the path is replaced** (a new `Data`, as a size change gives).
   A geometry edited in place isn't followed. Base Web reads `getTotalLength()` once, on mount: a
   size changed afterwards keeps the old length as the dash, so the new path is dashed wrongly (a medium bar made large
   draws a gap at 100 %). Metered reads the path it draws each time it changes. Its length is the arc length, as a
   browser's `getTotalLength()` (Chromium's: 151.98, 185.07 and 220.18 by size): Avalonia's `ContourLength` is Skia's
   measure at the path's own size, which follows the curves to within half a unit (184.44 for the medium path), so it
   is measured at a thousand times the size, with any transform of the path's own.
4. **The first frame after a change while it moves comes at once.** A browser's next frame after a change is the next
   vsync, a frame after the last. Avalonia draws a frame asked for outside one at once, then goes on at its timer's next
   tick, so the first step after such a change can be shorter than a frame (15 ms where it would be 16, headless). And
   React paints a frame's progress a frame later (the update it makes in `requestAnimationFrame` renders after the
   frame); Metered draws it in the frame that computes it. Both are within a frame; the tests make each change just
   before a frame, so the frames compared are Base Web's.
5. **Layout rounding**: a fractional box (the overrides scenario's 433.33 wide) is laid out to a whole pixel (434),
   where a browser keeps the fraction; the drawing is scaled by the smaller ratio either way.
6. **Text on its line** (#259): the Text part is a `CentredLineTextBlock`, so the small bar's `LabelSmall` (14 px on 16,
   a line shorter than its font) is centred on its line as CSS centres it, where Avalonia would clamp it at the top
   ([Avalonia's own issues, 10](../../avalonia-issues.md)); at each size its baseline is Chromium's and its glyphs within a
   pixel of it (`TextLineTests`). An override's theme of `TextBlock` still reaches it.
7. **Right to left**: a browser never mirrors an SVG for `rtl`, so the drawing keeps `FlowDirection` left to right
   (set in the template, out of an override's reach) and the progress runs clockwise in a right-to-left window too;
   the box and the text are placed by Avalonia's right to left, which a centred box and text don't show.
8. **Fonts**: Base Web's stack starts with Uber Move, which can't ship ([ADR 0003](../../decisions/0003-font.md)).
