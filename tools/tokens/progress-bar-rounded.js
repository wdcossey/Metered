// The themes of ProgressBarRounded's parts, ProgressBarRounded.Styled<Part>, generated from Base Web's rounded progress
// bar (baseui/progress-bar/styled-components: StyledProgressBarRounded*, and PROGRESS_BAR_ROUNDED_SIZES through them).
//
// As progress-bar.js does, with radio.js's theme writer: each style function is evaluated on Base Web's light theme with
// its colours replaced by their own names ('@borderAccent'), for every combination of the bar's states (its size and
// `inline`), so that the themes refer to the colours by token and read every length; written as the fewest layered
// state styles and checked against Base Web's for every combination.
//
// Two of the parts are wrapped (withWrapper): the Svg's wrapper gives its element a viewBox and each track's its path's
// `d`, by size. They are attributes, not styles, which an override's props may replace as Base Web's may: the themes
// set them by size too (ViewBox, Data), read from the elements Base Web's own component renders.
//
// The foreground's dash (stroke-dasharray and stroke-dashoffset) is Base Web's inline style, from the path's length
// and the progress drawn: the ProgressBarRounded sets it on the element, where no theme or override reaches, as an
// inline style outranks every rule.
'use strict';

const { evaluate } = require('../reference/oracle');
const { attributes } = require('../reference/progress-bar-rounded');
const pb = require('baseui/progress-bar/styled-components');
const { SIZE } = require('baseui/progress-bar/constants');
const { NAMED, theme: write, colour, px, check, font } = require('./radio');

/** The bar's states: its size and Base Web's `inline`, which the ProgressBarRounded mirrors onto every part. */
const AXES = [
  { name: 'size', values: [SIZE.medium, SIZE.small, SIZE.large], pseudo: (v) => `:size-${v}` },
  { name: 'inline', values: [false, true], pseudo: () => ':inline' },
];

/**
 * progressbar-rounded.js's props for a combination: `$size` to every part, `$inline` to the Root, and to the
 * TrackForeground `$visible`, which is false only on the first render, before the path's element exists to be
 * measured; Metered's exists from the start (its first frame is Base Web's second).
 */
const props = (c) => ({ $size: c.size, $inline: c.inline, $visible: true, $pathLength: 0, $pathProgress: 0 });

/** The declarations a browser applies to the part in that combination. */
function declarations(styled, t, c) {
  const style = evaluate(styled, t, props(c));
  for (const [k, v] of Object.entries(style)) {
    if (v !== null && typeof v === 'object') throw new Error(`${styled.displayName}: a block this generator doesn't read: ${k}`);
  }
  return style;
}

/** The Root's flex box centres its children, which Avalonia sets on each child: the Svg's and the Text's alignment. */
function centred(c) {
  const s = declarations(pb.StyledProgressBarRoundedRoot, NAMED, c);
  if (s.alignItems !== 'center' || s.justifyContent !== 'center') throw new Error('Root: children not centred');
  return { HorizontalAlignment: 'Center', VerticalAlignment: 'Center' };
}

/** A track's stroke: its colour, width and path, by size. */
function track(s, c, what, known = []) {
  check(s, what, ['stroke', 'strokeWidth', ...known]);
  return { Stroke: colour(s.stroke, what), StrokeThickness: px(s.strokeWidth), Data: attributes(c.size).d };
}

const PARTS = [
  {
    part: 'Root', type: 'Panel', styled: pb.StyledProgressBarRoundedRoot,
    convert(s, c) {
      check(s, 'Root', ['width', 'height', 'position', 'display', 'alignItems', 'justifyContent']);
      // position: relative, for the Svg placed over it. display: flex, or inline-flex with `inline`: Avalonia has no
      // inline formatting context, so the box is the same either way (the ProgressBarRounded's own alignment places it
      // at the start of its parent, as a block of a width of its own is placed).
      if (s.position !== 'relative') throw new Error(`Root position ${s.position}`);
      if (s.display !== (c.inline ? 'inline-flex' : 'flex')) throw new Error(`Root display ${s.display}`);
      return { Width: px(s.width), Height: px(s.height) };
    },
  },
  {
    part: 'Svg', type: 'b:ProgressBarRoundedSvg', styled: pb.StyledProgressBarRoundedSvg,
    // svg:not(:root) { overflow: hidden }, the user agent's style sheet (SVG 2, §15.6.1): a stroke past the box is cut.
    fixed: { ClipToBounds: 'True' },
    convert(s, c) {
      check(s, 'Svg', ['width', 'height', 'position', 'fill']);
      // position: absolute with no offsets: its static position, which a flex container places as it would its only
      // item (CSS Flexbox §4.1): centred, as the Text. fill: none, inherited by the paths: a track draws no fill.
      if (s.position !== 'absolute' || s.fill !== 'none') throw new Error(`Svg ${s.position} ${s.fill}`);
      const [x, y, w, h] = attributes(c.size).viewBox;
      return { Width: px(s.width), Height: px(s.height), ...centred(c), ViewBox: `${x},${y},${w},${h}` };
    },
  },
  {
    part: 'TrackBackground', type: 'b:ProgressBarRoundedTrack', styled: pb.StyledProgressBarRoundedTrackBackground,
    convert: (s, c) => track(s, c, 'TrackBackground'),
  },
  {
    part: 'TrackForeground', type: 'b:ProgressBarRoundedTrack', styled: pb.StyledProgressBarRoundedTrackForeground,
    convert(s, c) {
      if (s.visibility !== 'visible') throw new Error(`TrackForeground visibility ${s.visibility}`);
      const { visibility, ...rest } = s;
      return track(rest, c, 'TrackForeground');
    },
  },
  {
    part: 'Text', type: 'TextBlock', styled: pb.StyledProgressBarRoundedText,
    convert(s, c) {
      check(s, 'Text', ['color', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight']);
      return {
        ...centred(c),
        Foreground: colour(s.color, 'Text'),
        ...font(s, 'Text', { FontFamily: 'FontFamily', FontSize: 'FontSize', FontWeight: 'FontWeight', LineHeight: 'LineHeight' }),
      };
    },
  },
];

const DESCRIBE = {
  Root: 'the box, the size\'s width and height, the Svg and the Text centred in it.',
  Svg: 'the drawing: the size\'s viewBox scaled into its box, centred, as SVG\'s xMidYMid meet; cut at its box.',
  TrackBackground: 'the track: the size\'s rounded rectangle, stroked.',
  TrackForeground: 'the progress: the same path, stroked over it, dashed by the ProgressBarRounded to the length drawn.',
  Text: 'the percentage, centred.',
};

function file(version) {
  const themes = PARTS.map((p) => {
    const { plain, blocks } = write(p, AXES, declarations, { layered: true });
    return `  <!-- ${p.part}: ${DESCRIBE[p.part]} -->
  <ControlTheme x:Key="ProgressBarRounded.Styled${p.part}" TargetType="${p.type}">
${[plain.join('\n'), ...blocks].join('\n')}
  </ControlTheme>`;
  });

  return `<!--
  Generated by tools/tokens/gen.js (tools/tokens/progress-bar-rounded.js) from baseui ${version}
  (© Uber Technologies, Inc., MIT). Do not edit.
  The themes of ProgressBarRounded's parts, ProgressBarRounded.Styled<Part>, from Base Web's rounded progress
  bar: each part's look by the state pseudoclasses the ProgressBarRounded mirrors onto it
  (Metered.Controls.ProgressBarRounded), the colours by token, the lengths and the paths read from Base Web's own
  style functions and the elements its wrappers render.
-->
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:b="https://github.com/wdcossey/Metered">
${themes.join('\n')}
</ResourceDictionary>
`;
}

module.exports = { file };
