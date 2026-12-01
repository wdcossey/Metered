// The oracle for Badge, NotificationCircle and HintDot: what Base Web's own badge gives (baseui/badge), for the cases the
// tests build, on the real light and dark themes, in Avalonia's units. Each component is rendered (react-dom/server) with
// its three parts, Root, Positioner and Badge, overridden by a component that records the props badge.js,
// notification-circle.js and hint-dot.js give it; each part's own style function (badge/styled-components.js) is then
// evaluated with those props. Which parts render, their text, every colour, font and length, and each Positioner's
// top, right, bottom, left and transform are Base Web's, with nothing decided here.
//
// Where the Positioner goes is the browser's: it is absolutely positioned in the Root (position: relative), so its box
// is CSS 2.2's for an absolutely positioned, non-replaced element, §10.3.7 across and §10.6.4 down, in the Root's padding
// box (§10.1, item 4), the anchor's own; percentages of its width across and of its height down (§9.3.2); `translateX`
// moving it by its own width's share (CSS Transforms 1, §20); the Badge inside it, an inline-flex box, at the start of its
// line (CSS 2.2 §16.2: text-align's initial `start`). `place` below is that, and nothing else. badge-chromium.js checks
// it by hand against Base Web's components laid out in headless Chromium, every placement over a box measured there (its
// part's rectangle in the Root): the same, 445 of 445, in Chromium 158 (2026-12-01).
//
// Kept apart from tools/tokens/badge.js, which writes the themes: the tests compare one with the other. Read by cases.js,
// which writes tests/Metered.Tests/Reference/badge.oracle.json.
'use strict';

const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider } = require('baseui');
const { Badge, NotificationCircle, HintDot } = require('baseui/badge');
const sc = require('baseui/badge/styled-components');
const { HIERARCHY, SHAPE, COLOR, PLACEMENT } = require('baseui/badge/constants');
const css = require('./css');
const { THEMES, evaluate } = require('./oracle');

/** The components, their own part's styled component (the override key is Badge for all three), and their props. */
const COMPONENTS = {
  Badge: { component: Badge, styled: sc.StyledBadge },
  NotificationCircle: { component: NotificationCircle, styled: sc.StyledNotificationCircle },
  HintDot: { component: HintDot, styled: sc.StyledHintDot },
};
const PARTS = { Root: sc.StyledRoot, Positioner: sc.StyledPositioner };

/** The declarations a part's style function may have; any other fails the oracle, so a later baseui can't add one unseen. */
const KNOWN = {
  Root: ['position', 'display', 'lineHeight'],
  Positioner: ['top', 'right', 'bottom', 'left', 'transform', 'position', 'lineHeight'],
  Badge: ['visibility', 'boxSizing', 'height', 'borderRadius', 'paddingRight', 'paddingLeft', 'display', 'alignItems', 'color',
    'backgroundColor', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight'],
  NotificationCircle: ['visibility', 'height', 'width', 'borderRadius', 'display', 'alignItems', 'justifyContent', 'color',
    'backgroundColor', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight'],
  HintDot: ['visibility', 'backgroundColor', 'boxSizing', 'height', 'width', 'borderRadius', 'border', 'color'],
};

function check(s, what, known) {
  for (const [k, v] of Object.entries(s)) {
    if (!known.includes(k)) throw new Error(`${what}: a declaration the oracle doesn't read: ${k}`);
    if (v !== null && typeof v === 'object') throw new Error(`${what}: a block the oracle doesn't read: ${k}`);
  }
  return s;
}

/**
 * Renders one of Base Web's components with these props and children, in a theme. Returns its markup, rendered as it
 * is, and the props each part was given, from a second render with every part overridden by a component that records
 * them: a part not rendered is missing. Base Web's development warnings for a misused placement (badge.js,
 * notification-circle.js) are its own; the cases misuse them on purpose, as its scenarios do.
 */
function render(name, props, children, theme = THEMES.Light) {
  const { component } = COMPONENTS[name];
  const draw = (extra) => renderToStaticMarkup(React.createElement(Provider, { value: new Server() },
    React.createElement(ThemeProvider, { theme }, React.createElement(component, { ...props, ...extra }, children))));
  const seen = {};
  const overrides = {};
  for (const part of ['Root', 'Positioner', 'Badge']) {
    overrides[part] = { component: (p) => { (seen[part] ||= []).push(p); return React.createElement('div', { 'data-part': part }, p.children); } };
  }
  const warn = console.warn, error = console.error;
  console.warn = () => {};
  console.error = () => {};
  let html, parts;
  try {
    html = draw({});
    parts = draw({ overrides });
  } finally {
    console.warn = warn;
    console.error = error;
  }
  for (const [part, list] of Object.entries(seen)) {
    if (list.length !== 1) throw new Error(`${name} ${part}: rendered ${list.length} times`);
    seen[part] = list[0];
  }
  return { html, parts, props: seen };
}

/** A part's own style function with the $ props it was given. */
function styleOf(name, part, given, theme) {
  const $ = Object.fromEntries(Object.entries(given).filter(([k]) => k.startsWith('$')));
  const styled = part === 'Badge' ? COMPONENTS[name].styled : PARTS[part];
  return check(evaluate(styled, theme, $), `${name} ${part}`, KNOWN[part === 'Badge' ? name : part]);
}

const typography = (s) => ({
  family: css.fontFamily(s.fontFamily), size: css.px(s.fontSize), weight: css.fontWeight(s.fontWeight), lineHeight: css.px(s.lineHeight),
});

/** CSS's `border: 4px solid <colour>`: its width and colour. */
function border(v) {
  const m = /^(\d+)px solid (#[0-9a-fA-F]{6})$/.exec(v);
  if (!m) throw new Error(`a border the oracle doesn't read: ${v}`);
  return { width: Number(m[1]), colour: css.color(m[2]) };
}

/** A border radius in pixels, for a box of that height: `50%` is half of it (a square's). */
function radius(v, height) {
  if (/^\d+%$/.test(v)) return (height * parseFloat(v)) / 100;
  return css.px(v);
}

/** The part each component draws, light and dark, in every hierarchy, shape and colour Base Web has, and hidden. */
function looks() {
  const out = [];
  for (const [themeName, theme] of Object.entries(THEMES)) {
    for (const hierarchy of Object.values(HIERARCHY)) {
      for (const shape of Object.values(SHAPE)) {
        for (const color of Object.values(COLOR)) {
          const { props } = render('Badge', { content: 'Badge', hierarchy, shape, color }, undefined, theme);
          const s = styleOf('Badge', 'Badge', props.Badge, theme);
          if (s.boxSizing !== 'border-box' || s.display !== 'inline-flex' || s.alignItems !== 'center' || s.visibility !== 'inherit') {
            throw new Error('Badge box');
          }
          out.push({
            component: 'Badge', theme: themeName, hierarchy, shape, color,
            background: css.color(s.backgroundColor), foreground: css.color(s.color), font: typography(s),
            width: null, height: css.px(s.height), radius: radius(s.borderRadius, css.px(s.height)),
            padding: { left: css.px(s.paddingLeft), right: css.px(s.paddingRight) }, justify: 'flex-start', border: null,
          });
        }
      }
    }
    for (const color of Object.values(COLOR)) {
      const { props } = render('NotificationCircle', { content: 5, color }, undefined, theme);
      const s = styleOf('NotificationCircle', 'Badge', props.Badge, theme);
      if (s.display !== 'inline-flex' || s.alignItems !== 'center' || s.visibility !== 'inherit') throw new Error('NotificationCircle box');
      out.push({
        component: 'NotificationCircle', theme: themeName, hierarchy: null, shape: null, color,
        background: css.color(s.backgroundColor), foreground: css.color(s.color), font: typography(s),
        width: css.px(s.width), height: css.px(s.height), radius: radius(s.borderRadius, css.px(s.height)),
        padding: { left: 0, right: 0 }, justify: s.justifyContent, border: null,
      });
    }
    for (const color of Object.values(COLOR)) {
      const { props } = render('HintDot', { color }, undefined, theme);
      const s = styleOf('HintDot', 'Badge', props.Badge, theme);
      if (s.boxSizing !== 'content-box' || s.visibility !== 'inherit') throw new Error('HintDot box');
      const b = border(s.border);
      // content-box: the border lies outside the width and height.
      const side = css.px(s.height) + 2 * b.width;
      if (css.px(s.width) !== css.px(s.height)) throw new Error('HintDot isn\'t square');
      out.push({
        component: 'HintDot', theme: themeName, hierarchy: null, shape: null, color,
        background: css.color(s.backgroundColor), foreground: css.color(s.color), font: null,
        width: side, height: side, radius: radius(s.borderRadius, side),
        padding: { left: 0, right: 0 }, justify: null, border: b,
      });
    }
  }
  return out;
}

/** `$hidden`: CSS's visibility for each component, hidden and not. */
function visibility() {
  const out = [];
  for (const name of Object.keys(COMPONENTS)) {
    for (const hidden of [false, true]) {
      const { props } = render(name, { content: 1, hidden }, React.createElement('div'));
      out.push({ component: name, hidden, visibility: styleOf(name, 'Badge', props.Badge, THEMES.Light).visibility });
    }
  }
  return out;
}

/** The anchors the cases give: a block, text, none, JavaScript's other falsy children, and true, which React drops. */
const ANCHORS = {
  box: () => React.createElement('div', { 'data-anchor': '' }),
  text: () => 'This is some text',
  none: () => undefined,
  empty: () => '',
  zero: () => 0,
  true: () => true,
};

const order0 = (parts) => [...parts.matchAll(/data-part="(\w+)"/g)];

/**
 * What each component renders, as markup: the parts in order (by the overriding render), the anchor, and the text of
 * the Badge part. Base Web renders a Badge or a NotificationCircle with no anchor (`!anchor`: none, '' or 0) as the part
 * alone; a HintDot always in a Root, with the anchor's default offsets when it is text.
 */
function rendered() {
  const out = [];
  const content = { Badge: ['Badge', 'New', 0, false], NotificationCircle: [5, 9, 10, 24, 9.5, -3, 0, '24', 2.5, true], HintDot: [undefined] };
  for (const [name, list] of Object.entries(content)) {
    for (const value of list) {
      for (const anchor of Object.keys(ANCHORS)) {
        const props = value === undefined ? {} : { content: value };
        const { html, parts, props: given } = render(name, props, ANCHORS[anchor]());
        // The overriding render's parts are the plain render's elements: a div for each, the anchor between Root and Positioner.
        if ((html.match(/<div class=/g) || []).length !== order0(parts).length) throw new Error(`${name}: the parts aren't the markup's`);
        const order = [...parts.matchAll(/data-part="(\w+)"/g)].map((m) => m[1]);
        const text = /<div data-part="Badge">([^<]*)<\/div>/.exec(parts);
        const positioner = given.Positioner ? styleOf(name, 'Positioner', given.Positioner, THEMES.Light) : null;
        out.push({
          component: name,
          content: value === undefined ? null : { kind: typeof value, value: String(value) },
          anchor,
          parts: order,
          text: text ? text[1] : null,
          offsets: positioner ? { top: positioner.top ?? null, right: positioner.right ?? null, bottom: positioner.bottom ?? null, left: positioner.left ?? null } : null,
        });
      }
    }
  }
  return out;
}

/** CSS's absolute lengths in pixels (CSS Values and Units 4, §6.2): 1in is 96px. */
const ABSOLUTE = { px: 1, in: 96, cm: 96 / 2.54, mm: 96 / 25.4, q: 96 / 101.6, pt: 96 / 72, pc: 16 };

/**
 * A length as CSS reads an offset (CSS Values and Units 4, §5 and §6): a number with an absolute unit (in any case), a
 * percentage, or a zero with no unit; `auto` for none, and for text that is none of these and no length at all, a
 * declaration a browser drops. Base Web writes the offset text as it is given. A relative unit (em, rem, vw, …) and
 * calc() are lengths a browser reads that Metered doesn't (its README): no case gives one.
 */
function length(v) {
  if (v === undefined || v === null) return { kind: 'auto', value: 0 };
  const s = String(v).trim();
  const number = '([+-]?(?:\\d+(?:\\.\\d+)?|\\.\\d+)(?:[eE][+-]?\\d+)?)';
  let m = new RegExp(`^${number}([a-z]+)$`, 'i').exec(s);
  if (m && ABSOLUTE[m[2].toLowerCase()] !== undefined) return { kind: 'px', value: Number(m[1]) * ABSOLUTE[m[2].toLowerCase()] };
  if (m) throw new Error(`a length the oracle doesn't read: ${s}`);
  m = new RegExp(`^${number}%$`).exec(s);
  if (m) return { kind: 'percent', value: Number(m[1]) };
  m = new RegExp(`^${number}$`).exec(s);
  if (m && Number(m[1]) === 0) return { kind: 'px', value: 0 };
  return { kind: 'auto', value: 0 };
}

/** `translateX(<length>)`, or none. */
function translate(v) {
  if (v === undefined) return { kind: 'px', value: 0 };
  const m = /^translateX\((.+)\)$/.exec(v);
  if (!m) throw new Error(`a transform the oracle doesn't read: ${v}`);
  const l = length(m[1]);
  if (l.kind === 'auto') throw new Error(`a transform the oracle doesn't read: ${v}`);
  return l;
}

/** A length as the tests write it: `16px`, `10%` or `auto`. */
const text = (l) => (l.kind === 'auto' ? 'auto' : `${l.value}${l.kind === 'px' ? 'px' : '%'}`);

const of = (l, whole) => (l.kind === 'percent' ? (whole * l.value) / 100 : l.value);

/**
 * Where the Positioner and the part in it go in the Root: CSS 2.2 §10.3.7 and §10.6.4 for an absolutely positioned,
 * non-replaced box with no margin, border or padding, whose content, the part, is `w` × `h` (its shrink-to-fit width,
 * as the part doesn't wrap). The containing block is the Root's padding box, `W` × `H`, the anchor's. A side left `auto`
 * with its opposite `auto` too takes the static position: the start of the line (the left, or the right right to left)
 * across, and below the anchor, a block, down. Both set, the box stretches between them; less than nothing, it is
 * nothing wide or tall and the end side (the start's opposite) is ignored. `translateX` moves it by its own width's share.
 * The part is at the start of the Positioner's line: its left, or its right right to left.
 */
function place(d, W, H, w, h, rtl) {
  const top = length(d.top), right = length(d.right), bottom = length(d.bottom), left = length(d.left);
  let x, width, y, height;
  const auto = (l) => l.kind === 'auto';
  if (auto(left) && auto(right)) { width = w; x = rtl ? W - w : 0; }
  else if (auto(right)) { width = w; x = of(left, W); }
  else if (auto(left)) { width = w; x = W - of(right, W) - w; }
  else {
    width = W - of(left, W) - of(right, W);
    if (width < 0) { width = 0; x = rtl ? W - of(right, W) : of(left, W); } else x = of(left, W);
  }
  if (auto(top) && auto(bottom)) { height = h; y = H; }
  else if (auto(bottom)) { height = h; y = of(top, H); }
  else if (auto(top)) { height = h; y = H - of(bottom, H) - h; }
  else { height = Math.max(0, H - of(top, H) - of(bottom, H)); y = of(top, H); }
  x += of(translate(d.transform), width);
  return { positioner: { x, y, width, height }, part: { x: x + (rtl ? width - w : 0), y, width: w, height: h } };
}

/**
 * The offsets the cases give, as [horizontalOffset, verticalOffset]: unset; the scenarios' (badge.scenario.tsx's 0 and 0,
 * 0 and -10px, 10% and 10%, the default and 30px; hint-dot.scenario.tsx's 2px; hint-dot.js's -14px); empty text, which
 * JavaScript reads as unset; text a browser drops (no length, and a number with no unit); absolute units; and sides
 * further in than the anchor is wide or tall, which leave a stretched Positioner nothing wide or tall.
 */
const OFFSETS = [[undefined, undefined], ['0', '0'], ['0', '-10px'], ['10%', '10%'], [undefined, '30px'], ['2px', '2px'],
  ['-14px', undefined], ['', ''], ['abc', '10'], ['0.5in', '6pt'], ['200px', '120px']];

/** The anchors' sizes: badge.scenario.tsx's Box, notification-circle.scenario.tsx's, and a button's for the hint dot. */
const BOXES = { Badge: [220, 140], NotificationCircle: [150, 100], HintDot: [120, 48] };

/** The part's own size in a case: its style function's, a Badge's width its padding round content this wide. */
const CONTENT_WIDTH = 40;

function partSize(name, given, theme) {
  const s = styleOf(name, 'Badge', given, theme);
  if (name === 'Badge') return { w: css.px(s.paddingLeft) + CONTENT_WIDTH + css.px(s.paddingRight), h: css.px(s.height) };
  if (name === 'NotificationCircle') return { w: css.px(s.width), h: css.px(s.height) };
  const b = border(s.border);
  return { w: css.px(s.width) + 2 * b.width, h: css.px(s.height) + 2 * b.width };
}

function placements() {
  const out = [];
  const add = (name, placement, [horizontalOffset, verticalOffset], anchor, rtl, shape) => {
    const theme = rtl ? { ...THEMES.Light, direction: 'rtl' } : THEMES.Light;
    const props = { content: name === 'HintDot' ? undefined : 1, placement, horizontalOffset, verticalOffset, shape };
    for (const k of Object.keys(props)) if (props[k] === undefined) delete props[k];
    const { props: given } = render(name, props, ANCHORS[anchor](), theme);
    const p = styleOf(name, 'Positioner', given.Positioner, theme);
    if (p.position !== 'absolute' || p.lineHeight !== 'initial') throw new Error('Positioner box');
    const r = styleOf(name, 'Root', given.Root, theme);
    if (r.position !== 'relative' || r.display !== 'inline-block' || r.lineHeight !== 'initial') throw new Error('Root box');
    const resolved = Object.fromEntries(['top', 'right', 'bottom', 'left'].map((k) => [k, text(length(p[k]))]));
    const { w, h } = partSize(name, given.Badge, theme);
    const [W, H] = BOXES[name];
    const box = anchor === 'box' ? place(p, W, H, w, h, rtl) : null;
    out.push({
      component: name, placement: placement ?? null, shape: shape ?? null, horizontalOffset: horizontalOffset ?? null,
      verticalOffset: verticalOffset ?? null, anchor, rtl, ...resolved, translateX: text(translate(p.transform)),
      anchorSize: anchor === 'box' ? { width: W, height: H } : null, partSize: { width: w, height: h },
      positioner: box ? box.positioner : null, part: box ? box.part : null,
    });
  };
  for (const name of ['Badge', 'NotificationCircle']) {
    for (const placement of Object.values(PLACEMENT)) {
      for (const offsets of OFFSETS) add(name, placement, offsets, 'box', false);
      for (const offsets of [OFFSETS[0], OFFSETS[1], OFFSETS[3], OFFSETS[10]]) add(name, placement, offsets, 'box', true);
    }
  }
  // A pill's padding, at one placement of each kind: the part's width moves a right-hand or centred badge.
  for (const placement of [PLACEMENT.topRight, PLACEMENT.topEdge, PLACEMENT.bottomLeft]) add('Badge', placement, OFFSETS[0], 'box', false, SHAPE.pill);
  for (const offsets of OFFSETS) {
    for (const anchor of ['box', 'text']) {
      for (const rtl of [false, true]) add('HintDot', undefined, offsets, anchor, rtl);
    }
  }
  return out;
}

function oracle(version) {
  return { baseui: version, looks: looks(), visibility: visibility(), rendered: rendered(), placements: placements() };
}

module.exports = { oracle, render, styleOf, length, place, KNOWN, COMPONENTS };
