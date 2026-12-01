// The themes of the parts of Badge, NotificationCircle and HintDot, {Component}.Styled{Root,Positioner,Badge}, generated
// from Base Web's badge (baseui/badge/styled-components).
//
// Base Web's three components share StyledRoot and StyledPositioner, and each has its own part under the override key
// Badge: StyledBadge, StyledNotificationCircle, StyledHintDot. As the v2 controls' generators do, and with radio.js's
// theme writer, each style function is evaluated on Base Web's light theme with its colours replaced by their own names
// ('@backgroundAccent'), for every combination of the $ props it reads, so that the themes refer to the colours by token
// and read every length; written as the fewest layered state styles and checked against Base Web's for every
// combination. The $ props are the pseudoclasses each control mirrors onto its parts (Metered.Controls.BadgeBase).
//
// The Positioner's $role is the component's own, so each component's Positioner theme is its role's table. Its
// $horizontalOffset and $verticalOffset are text the style function writes in place of a side's default: here each is a
// state, :has-horizontal-offset and :has-vertical-offset (JavaScript's truth of the text), whose side is bound to the
// length the control reads from the text (HorizontalLength, VerticalLength).
'use strict';

const css = require('../reference/css');
const { evaluate } = require('../reference/oracle');
const { KNOWN } = require('../reference/badge');
const sc = require('baseui/badge/styled-components');
const { HIERARCHY, SHAPE, COLOR, PLACEMENT, ROLE } = require('baseui/badge/constants');
const { NAMED, theme: write, colour, check, font, TEXT } = require('./radio');

const kebab = (v) => v.replace(/[A-Z]/g, (c) => '-' + c.toLowerCase());

/** The $ props, each with its values (the default first, as the style functions default it) and its pseudoclass. */
const HIER = { name: 'hierarchy', values: [HIERARCHY.primary, HIERARCHY.secondary], pseudo: (v) => ':hierarchy-' + v };
const SHAPES = { name: 'shape', values: [SHAPE.rectangle, SHAPE.pill], pseudo: (v) => ':shape-' + v };
const COLORS = { name: 'color', values: [COLOR.accent, COLOR.primary, COLOR.positive, COLOR.negative, COLOR.warning], pseudo: (v) => ':color-' + v };
const HIDDEN = { name: 'hidden', values: [false, true], pseudo: () => ':hidden' };
// badge.js and notification-circle.js default the placement to topRight; hint-dot.js gives topRight, or topLeft right to left.
const ALL = [PLACEMENT.topRight, ...Object.values(PLACEMENT).filter((p) => p !== PLACEMENT.topRight)];
const PLACE = (values) => ({ name: 'placement', values, pseudo: (v) => ':placement-' + kebab(v) });
const HOFFSET = { name: 'horizontalOffset', values: [false, true], pseudo: () => ':has-horizontal-offset' };
const VOFFSET = { name: 'verticalOffset', values: [false, true], pseudo: () => ':has-vertical-offset' };

/** Text no offset is: the style function writes it as it is, so the theme binds the side it lands on. */
const H = '@horizontal', V = '@vertical';

const COMPONENTS = [
  { name: 'Badge', role: ROLE.badge, styled: sc.StyledBadge, placements: ALL },
  { name: 'NotificationCircle', role: ROLE.notificationCircle, styled: sc.StyledNotificationCircle, placements: ALL },
  { name: 'HintDot', role: ROLE.hintDot, styled: sc.StyledHintDot, placements: [PLACEMENT.topRight, PLACEMENT.topLeft] },
];

/** The declarations of a part for a combination, on the named theme: every declaration is a plain one. */
const declarations = (role) => (styled, theme, c) => {
  const $ = {
    $hierarchy: c.hierarchy, $shape: c.shape, $color: c.color, $hidden: c.hidden, $role: role, $placement: c.placement,
    $horizontalOffset: c.horizontalOffset ? H : undefined, $verticalOffset: c.verticalOffset ? V : undefined,
  };
  const s = evaluate(styled, theme, $);
  for (const [k, v] of Object.entries(s)) {
    if (v !== null && typeof v === 'object') throw new Error(`${styled.displayName}: a block this generator doesn't read: ${k}`);
  }
  return s;
};

const px = (v) => String(css.px(v));

/** CSS's visibility: hidden draws nothing and takes no pointer, keeping its place; `inherit`, the default, is drawn. */
function visibility(v, what) {
  if (v === 'hidden') return { Opacity: '0', IsHitTestVisible: 'False' };
  if (v === 'inherit') return { Opacity: '1', IsHitTestVisible: 'True' };
  throw new Error(`${what}: visibility ${v}`);
}

/** line-height: initial, CSS's `normal`: a text's own line height, Avalonia's NaN, for the anchor and the Positioner's line. */
function normalLine(s, what) {
  if (s.lineHeight !== 'initial') throw new Error(`${what}: line-height ${s.lineHeight}`);
  return { 'TextBlock.LineHeight': 'NaN' };
}

/** A side as a BadgeLength: CSS's text, `auto` for none, or the binding to the control's length for an offset. */
function side(v, component, what) {
  if (v === undefined) return 'auto';
  if (v === H) return `{Binding $parent[b:${component}].HorizontalLength}`;
  if (v === V) return `{Binding $parent[b:${component}].VerticalLength}`;
  if (!/^-?\d+(px|%)$/.test(v)) throw new Error(`${what}: a side this generator doesn't read: ${v}`);
  return v;
}

function parts(c) {
  const dec = declarations(c.role);
  const root = {
    part: 'Root', type: 'b:BadgeRoot', styled: sc.StyledRoot, axes: [],
    convert(s) {
      check(s, 'Root', KNOWN.Root);
      // position: relative, display: inline-block: the anchor's own box, which the Positioner is placed in (BadgeRoot).
      if (s.position !== 'relative' || s.display !== 'inline-block') throw new Error('Root box');
      return normalLine(s, 'Root');
    },
  };
  const positioner = {
    part: 'Positioner', type: 'b:BadgePositioner', styled: sc.StyledPositioner, axes: [PLACE(c.placements), HOFFSET, VOFFSET],
    convert(s) {
      check(s, 'Positioner', KNOWN.Positioner);
      if (s.position !== 'absolute') throw new Error('Positioner position ' + s.position);
      const t = s.transform === undefined ? '0' : (/^translateX\((-?\d+(?:px|%))\)$/.exec(s.transform) || [])[1];
      if (t === undefined) throw new Error('Positioner transform ' + s.transform);
      return {
        Top: side(s.top, c.name, 'top'), Right: side(s.right, c.name, 'right'), Bottom: side(s.bottom, c.name, 'bottom'),
        Left: side(s.left, c.name, 'left'), TranslateX: t, ...normalLine(s, 'Positioner'),
      };
    },
  };
  const n = TEXT(false);
  const badge = {
    Badge: {
      part: 'Badge', type: 'b:BadgeBox', styled: c.styled, axes: [HIER, SHAPES, COLORS, HIDDEN],
      // display: inline-flex, align-items: center: its content at the start of its row (no justify-content), centred down.
      fixed: { HorizontalContentAlignment: 'Left', VerticalContentAlignment: 'Center' },
      convert(s) {
        check(s, 'Badge', KNOWN.Badge);
        if (s.boxSizing !== 'border-box' || s.display !== 'inline-flex' || s.alignItems !== 'center') throw new Error('Badge box');
        return {
          ...visibility(s.visibility, 'Badge'),
          // border-box: the height is the whole box's, its padding inside it.
          Height: px(s.height), CornerRadius: px(s.borderRadius), Padding: `${px(s.paddingLeft)},0,${px(s.paddingRight)},0`,
          [n.Foreground]: colour(s.color, 'Badge'), Background: colour(s.backgroundColor, 'Badge'), ...font(s, 'Badge', n),
        };
      },
    },
    NotificationCircle: {
      part: 'Badge', type: 'b:BadgeBox', styled: c.styled, axes: [COLORS, HIDDEN],
      convert(s) {
        check(s, 'NotificationCircle', KNOWN.NotificationCircle);
        if (s.display !== 'inline-flex' || s.alignItems !== 'center' || s.justifyContent !== 'center') throw new Error('NotificationCircle box');
        // No box-sizing and no padding or border: its width and height are its box's.
        return {
          ...visibility(s.visibility, 'NotificationCircle'),
          HorizontalContentAlignment: 'Center', VerticalContentAlignment: 'Center',
          Width: px(s.width), Height: px(s.height), CornerRadius: px(s.borderRadius),
          [n.Foreground]: colour(s.color, 'NotificationCircle'), Background: colour(s.backgroundColor, 'NotificationCircle'), ...font(s, 'NotificationCircle', n),
        };
      },
    },
    HintDot: {
      part: 'Badge', type: 'b:BadgeBox', styled: c.styled, axes: [COLORS, HIDDEN],
      convert(s) {
        check(s, 'HintDot', KNOWN.HintDot);
        if (s.boxSizing !== 'content-box' || s.width !== s.height) throw new Error('HintDot box');
        const m = /^(\d+px) solid (@\w+)$/.exec(s.border);
        if (!m) throw new Error('HintDot border ' + s.border);
        // content-box: Avalonia's width and height are the border box's, the border's twice wider.
        const whole = css.px(s.width) + 2 * css.px(m[1]);
        if (s.borderRadius !== '50%') throw new Error('HintDot radius ' + s.borderRadius);
        return {
          ...visibility(s.visibility, 'HintDot'),
          Width: String(whole), Height: String(whole), CornerRadius: String(whole / 2),
          BorderThickness: px(m[1]), BorderBrush: colour(m[2], 'HintDot border'),
          [n.Foreground]: colour(s.color, 'HintDot'), Background: colour(s.backgroundColor, 'HintDot'),
        };
      },
    },
  }[c.name];
  return [
    { ...root, decl: dec },
    { ...positioner, decl: dec },
    { ...badge, decl: dec },
  ];
}

const DESCRIBE = {
  Root: 'the anchor\'s box, which the Positioner is placed in (BadgeRoot): position: relative, display: inline-block.',
  Positioner: 'where the part goes over the anchor: its top, right, bottom and left by the placement, an offset in place of one, and the centring of the edges\' middle.',
  Badge: 'the badge itself: its colours, its font, its size, radius and padding; hidden, drawn as nothing in its place.',
};

/** One part's theme; a part whose style reads no prop is its plain setters. */
function themeOf(c, p) {
  if (p.axes.length === 0) {
    const s = p.decl(p.styled, NAMED, {});
    const plain = Object.entries({ ...(p.fixed || {}), ...p.convert(s) }).map(([k, v]) => `    <Setter Property="${k}" Value="${v}" />`);
    return { plain, blocks: [] };
  }
  return write(p, p.axes, p.decl, { layered: true });
}

function file(version) {
  const themes = COMPONENTS.flatMap((c) => parts(c).map((p) => {
    const { plain, blocks } = themeOf(c, p);
    const body = [plain.join('\n'), ...blocks].filter((x) => x.length);
    return `  <!-- ${c.name} ${p.part}: ${DESCRIBE[p.part]} -->\n  <ControlTheme x:Key="${c.name}.Styled${p.part}" TargetType="${p.type}">\n${body.join('\n')}\n  </ControlTheme>`;
  }));

  return `<!--
  Generated by tools/tokens/gen.js (tools/tokens/badge.js) from baseui ${version}
  (© Uber Technologies, Inc., MIT). Do not edit.
  The themes of the parts of Badge, NotificationCircle and HintDot, {Component}.Styled{Root,Positioner,Badge}, from
  Base Web's badge: each part's look and place by the state pseudoclasses the control mirrors onto it
  (Metered.Controls.BadgeBase), the colours and the fonts by token, the lengths read from Base Web's own style functions.
-->
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:b="https://github.com/wdcossey/Metered">
${themes.join('\n')}
</ResourceDictionary>
`;
}

module.exports = { file, COMPONENTS };
