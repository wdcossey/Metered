# Badge

Base Web's `Badge`, `NotificationCircle` and `HintDot` (baseui 18.2.0, `badge/`), as `Metered.Controls.Badge`,
`NotificationCircle` and `HintDot`: templated controls of Base Web's three parts, `Root`, `Positioner` and `Badge`.

<p>
<img src="../../preview/light__badge-1.png" width="270" alt="Badge, light">
<img src="../../preview/dark__badge-1.png" width="270" alt="Badge, dark">
</p>

The sample's page, drawn headless by `PreviewGallery` in Instrument Sans, the substitute for Uber Move Text
([ADR 0003](../../decisions/0003-font.md)); the rest of it is in [`PREVIEW.md`](../../../PREVIEW.md#badge). Each
component, headless (`BadgeFrames`, `METERED_FRAMES`): rectangles, secondary rectangles and pills in each colour,
notification circles (24 and 34 shown as `9+`), hint dots over buttons, badges placed over a box (top left, bottom edge,
right top edge), a circle at a box's top right, a hidden badge, a hint dot over text, and one right to left.

<p>
<img src="frames/badge-gallery-light.png" width="300" alt="Badge components, light">
<img src="frames/badge-gallery-dark.png" width="300" alt="Badge components, dark">
</p>

## Which badge

Read from `node_modules/baseui/badge/` (`badge.js`, `notification-circle.js`, `hint-dot.js`, `styled-components.js`,
`constants.js`, `utils.js`, `types.d.ts`), its scenarios (`src/badge/__tests__/badge.scenario.tsx`,
`inline-badge.scenario.tsx`, `notification-circle.scenario.tsx`, `hint-dot.scenario.tsx`), and its documentation page,
examples and yard config (`documentation-site/pages/components/badge.mdx`, `documentation-site/examples/badge/`,
`documentation-site/components/yard/config/badge.ts`), at commit `3adb0478c96569dc4e593ab39c24f36dc59e39f5`, the 18.2.0
publish. There is no `badge-v2`, the page has no deprecation notice, and no prop is deprecated.

The three share `StyledRoot` (the anchor's box, `position: relative; display: inline-block`) and `StyledPositioner`
(absolutely positioned in it, by a table of its `$role` and `$placement`), and each has its own part under the override
key `Badge`: `StyledBadge`, `StyledNotificationCircle`, `StyledHintDot`. With no anchor, a `Badge` or a
`NotificationCircle` renders its part alone, inline; a `HintDot` always renders its Root.

## API

| Base Web | Metered |
|---|---|
| `children` (the anchor) | `Anchor`, the XAML content (as Popover's): any content; text is text |
| `content` | `Content` (Badge, NotificationCircle): any content; text and numbers as one line of text, a number as JavaScript writes it |
| `hierarchy`, `shape` (Badge) | `Hierarchy` (`Primary`, `Secondary`), `Shape` (`Rectangle`, `Pill`) |
| `color` | `Color` (`Accent`, `Primary`, `Positive`, `Negative`, `Warning`) |
| `placement` (Badge, NotificationCircle) | `Placement`: Base Web's fourteen (`TopLeft` … `LeftBottomEdge`); a hint dot's is its direction's |
| `horizontalOffset`, `verticalOffset` | `HorizontalOffset`, `VerticalOffset`: CSS's text, as Base Web's strings (`"0"`, `"-10px"`, `"10%"`) |
| `hidden` | `IsHidden` |
| `overrides` | `Overrides`: `Root` (`BadgeRoot`), `Positioner` (`BadgePositioner`), `Badge` (`BadgeBox`) |
| `$theme.direction` | `FlowDirection` |

The parts' themes are `{Component}.Styled{Part}` (ADR 0001): `Badge.StyledRoot`, `Badge.StyledPositioner`,
`Badge.StyledBadge`, and the same for `NotificationCircle` and `HintDot`, whose part is Base Web's
`StyledNotificationCircle` and `StyledHintDot` under the key `Badge`.

## Behaviour, as Base Web's

From its components rendered with every part overridden by one that records the props it is given, and its style
functions evaluated with them (`tools/reference/badge.js`):

- **The part.** A badge 20 tall (`scale700`), its radius `radius200` (a rectangle) or `radius500` (a pill, drawn round at
  its ends as CSS scales radii that overlap), its padding `scale100` or `scale300` each side, its content at the start
  and down the middle (`inline-flex`, `align-items: center`), at its own size, content larger than the part centred over
  it and overflowing it evenly; a primary badge's text `LabelSmall`, a secondary one's
  `ParagraphSmall`, on its line where a browser puts it (`CentredLineTextBlock`, #259: `TextLineTests`). A notification circle 20 × 20, round, `LabelXSmall`, its content in its middle. A hint dot 8 × 8 in a
  4 px ring of `backgroundPrimary`, 16 across (`content-box`). The colours by hierarchy and colour, as
  `getColorStyles` gives them; a hint dot's and a circle's the primary hierarchy's.
- **The anchor.** Base Web's `getAnchorFromChildren` takes the first child React keeps (`Children.toArray` drops none and
  the booleans); a badge or a circle whose anchor is none, or what JavaScript reads as false (`!anchor`: the number 0 or
  empty text), renders its part alone, inline, as wide as its
  content: here the Root holds the part alone at its own size, the anchor isn't shown, and the Root's and the
  Positioner's overrides don't apply, as Base Web renders neither. A hint dot's Root is always there, over an empty
  anchor too.
- **The placement.** The Positioner's `top`, `right`, `bottom` and `left`, and `translateX(-50%)` for the top and bottom
  edges' middle, from `POSITION_STYLES` by role and placement: a badge's corners 16 px in, its edges 8 px over; a
  circle's 10 px over its top right, or its top left; a hint dot's 4 px over its top right. A circle or a dot given any
  other placement takes the top right's.
- **The offsets.** An offset JavaScript reads as true (empty text isn't) replaces the side its placement sets: across,
  `right` for a placement on the right (`RIGHT_PLACEMENTS`), else `left`; down, `top` for one at the top
  (`TOP_PLACEMENTS`), else `bottom`. For a circle or a dot whose placement falls back to the top right's, that can set
  both sides of an axis, as Base Web's does: the Positioner stretches between them. A hint dot over text takes
  `-14px` and `-4px` for an offset it isn't given (`hint-dot.js`).
- **Where the Positioner goes**, which Base Web leaves to the browser: CSS 2.2's absolutely positioned box in its
  containing block, the Root's padding box, here the anchor's (§10.1 item 4, §10.3.7 across, §10.6.4 down): one side
  set, that far in from it; neither, its static place (the start of a line below the anchor); both, stretched between
  them, the part at its start; percentages of the anchor's width across and its height down; `translateX` by its own
  width's share. The part at the start of the Positioner's line. Base Web's sides are the page's own whatever the
  direction (a badge's `topRight` stays at the right); right to left, Avalonia's mirror is undone for the Positioner's
  place, and a hint dot takes `topLeft`, as `hint-dot.js` does, and a stretched Positioner's part sits at its right.
  `tools/reference/badge.js` solves this in Node; `tools/reference/badge-chromium.js` checks it by hand against Base
  Web's components laid out in headless Chromium, each of the 445 placements over a box measured there: the same, every
  one, in Chromium 158 (2026-12-01).
- **Lengths** as CSS reads an offset (CSS Values and Units 4): a number with `px` or another absolute unit, in any case,
  a percentage, a zero with no unit; text that is no length, or a number with no unit, is a declaration a browser drops,
  which leaves the side `auto`.
- **A boolean renders nothing**, as React renders `{true}` and `{false}`: as content, an empty part; as an anchor, none.
- **A number over 9** in a notification circle is `9+` (`typeof content === 'number' && content > 9`): any of .NET's
  number types. Text is text, `"24"` too, as Base Web's string.
- **Hidden**: `visibility: hidden`, the part drawn as nothing and taking no pointer, keeping its place.
- **Overflow**: nothing clips; a part outside its anchor is drawn whole and takes the pointer there. A click on the part
  is the part's, not the anchor's under it: the Positioner is the anchor's sibling.

Each control mirrors its props onto its three parts as state pseudoclasses: `:hierarchy-*`, `:shape-*`, `:color-*`,
`:placement-*` (Base Web's names in kebab case), `:hidden`, `:has-horizontal-offset`, `:has-vertical-offset`. The
parts' themes are generated (`tools/tokens/badge.js`) from the style functions with each colour and typography value
replaced by its token's name, as the fewest layered state styles, checked against Base Web for every combination; an
offset's side is bound to the control's `HorizontalLength` or `VerticalLength`.

## Held by

- `Controls/BadgeTests`: what each component renders against the oracle (90 cases: the parts over a box, text, none,
  empty text, 0 and `true`; the part's text, `9+`, a boolean's nothing; the Positioner's sides), the parts and their themes, the defaults, each prop
  a state on every part, props changed while shown, an anchor given and taken away, Root and Positioner overrides only
  over an anchor (and an override set before the anchor), a hint dot right to left and over text, a click on the part
  over its anchor, content that is a control, content larger than the part centred over it, a part wider than its anchor
  and its room, the Root's and the Positioner's normal line height, the text template the part's own content's only,
  booleans, an override added while anchored, a shared overrides collection followed only while shown, a badge's place
  as the direction changes while shown, content an override stretches, every number type a number, `9+` of each, a
  number written as JavaScript writes it, CSS's lengths (24 cases) and those not read, the text's line centred down the
  part.
- `Controls/BadgeColourTests`: each component's part light and dark in every hierarchy, shape and colour (60 cases:
  fill, text colour and font, the text's, size, radius, padding, border, where its content goes, the fill and ring
  drawn); hidden (3); the theme variant switched.
- `Controls/BadgeLayoutTests`: the placements (467 cases): the Positioner's sides and translation, the part's size, and
  over a box the Positioner's and the part's place on the page, left to right and right to left.
- `Controls/BadgeFrames`: a pill's and a circle's round ends, light and dark; the part drawn and hit outside its anchor,
  for each component; the gallery (`METERED_FRAMES`).
- `Controls/BorderCornersTests`: the hint dot's ring drawn as CSS draws it, light and dark (#234): the outer curve its
  8 px radius, the inner 4. The part is a `BadgeBox`, a content presenter, which strokes its border along the middle of
  its width round its radius as an Avalonia `Border` does; on a circle that stroke, its radius clamped to the box, is
  CSS's ring, so the part was left as it is (`Repository/BorderCornerGuard` names it as the one exception,
  kept 2026-12-03 (second decisions page of 2026-12-03)).
- `Sample/BadgePageTests`: the sample's page, 3.
- `Sample/AutomationTreeTests`: the anchor taken away while UI Automation reads the tree and given back, its presenter's
  parents reaching the window before any walk (#206, [Avalonia's issues](../../avalonia-issues.md), 7).

## Known differences

1. **The part's text is one line.** Base Web's text wraps where the badge's line is narrower than it (an inline badge in a
   narrow column, an anchored one wider than its anchor less its offset), overflowing the badge's fixed height. Here
   text and numbers never wrap. Kept on the 2026-12-01 decisions page.
2. **No line boxes.** The Root is a box of the anchor's size, not an inline block on a line: no gap below it for the
   line's descent, and an inline badge isn't aligned on the baseline of text round it (the sample lays them side by
   side, centred). The Positioner is the part's own size, where Chromium's line box round an inline-flex part can be a
   fraction taller than it under a tall strut (a page font far larger than the badge's). Forced: Avalonia lays controls
   out as boxes.
3. **`visibility: hidden` is drawn as an opacity of 0 with no hit test.** An override's own `Opacity` shows a hidden
   part, where CSS's visibility would keep it hidden; UI Automation still reads its text. Forced: Avalonia has no
   visibility of its own.
4. **Lengths Metered doesn't read:** relative units (`em`, `rem`, `vw`, `vh`, …) and `calc()` in an offset are `auto`, as a
   length a browser drops, where a browser reads them. Not yet.
5. **Base Web's development warnings** (a rectangle badge at an edge, a secondary badge placed, a secondary pill, a
   circle placed elsewhere than the top, text in a circle, more than one child) aren't given. Kept on the 2026-12-01 decisions page.
6. **A place between two pixels** (a percentage of an odd length) is drawn at the nearer whole pixel by Avalonia's layout
   rounding, as Chromium snaps a box's paint. Forced.
7. **XAML's text is text:** `Content="24"` on a notification circle is the string, shown as `24`, as Base Web's string
   (`<sys:Int32>24</sys:Int32>` is the number, shown as `9+`).
8. **Not tried in a real window, nor on a phone**: built and tested headless (#189).
