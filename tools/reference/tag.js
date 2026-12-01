// The oracle for Tag: what Base Web's own tag gives (baseui/tag), for the cases the tests build, on the real light and dark
// themes, in Avalonia's units. Kept apart from tools/tokens/tag.js, which writes the themes: the tests compare one with the
// other. Read by cases.js, which writes tests/Metered.Tests/Reference/tag.oracle.json.
//
// - What it renders: each case renders Base Web's Tag itself (react-dom/server) with every part overridden by a component
//   that records the props tag.js gives it, in order, and a start enhancer that records the props tag.js gives it. Which
//   parts render, their order, text, title, ARIA, tab stops and sizes are Base Web's, with nothing decided here.
// - Its look: each part's own style function, evaluated with the props tag.js gives it, resolved as a browser resolves
//   them: the root's ::before overlay under a hovering mouse (@media (hover: hover)) and while pressed, its box-shadow's
//   spread, its :focus ring. The kinds are the supported ones (constants.js's SUPPORTED_KIND): the docs page
//   (documentation-site/pages/components/tag.mdx at 3adb0478c9) deprecates the others, and so do their styles
//   (deprecated-styles.js).
// - The custom kind's colours: customOnRamp (styled-components.js), polished's tint and shade of the colour by the theme's
//   ramp units.
'use strict';

const React = require('react');
const { Tag } = require('baseui/tag');
const sc = require('baseui/tag/styled-components');
const { SUPPORTED_KIND, HIERARCHY, SIZE } = require('baseui/tag/constants');
const css = require('./css');
const { THEMES } = require('./oracle');
const { markup } = require('./input');

const PARTS = ['Root', 'StartEnhancerContainer', 'Text', 'Action', 'ActionIcon'];
const STYLED = { Root: sc.Root, StartEnhancerContainer: sc.StartEnhancerContainer, Text: sc.Text, Action: sc.Action };
/** The kinds Metered builds: the supported ones, custom apart (its colour is the app's). */
const KINDS = Object.values(SUPPORTED_KIND).filter((k) => k !== SUPPORTED_KIND.custom);
const SIZES = Object.values(SIZE);

/** The start enhancer's props, as tag.js renders it: recorded by the case's enhancer. */
let enhancerProps = null;
function Enhancer(p) {
  enhancerProps = p;
  return React.createElement('i', null, 'enhancer');
}

/** The children a case gives: a string, a number, an element, or none. */
const CHILDREN = {
  text: 'Label',
  number: 42,
  element: () => React.createElement('b', null, 'Bold'),
  none: undefined,
};

/** Renders Base Web's Tag and returns every part it rendered, in order: { part, props }, and the enhancer's props. */
function render(c, theme = THEMES.Light) {
  const seen = [];
  const overrides = {};
  for (const name of PARTS) {
    overrides[name] = {
      // eslint-disable-next-line react/display-name
      component: React.forwardRef((p, ref) => { void ref; seen.push({ part: name, props: p }); return React.createElement('div', null, p.children); }),
    };
  }
  enhancerProps = null;
  const props = { overrides };
  if (c.closeable !== undefined) props.closeable = c.closeable;
  if (c.clickable) props.onClick = () => {};
  if (c.disabled) props.disabled = true;
  if (c.kind) props.kind = c.kind;
  if (c.hierarchy) props.hierarchy = c.hierarchy;
  if (c.size) props.size = c.size;
  if (c.color !== undefined) props.color = c.color;
  if (c.noMargin) props.noMargin = true;
  if ('contentMaxWidth' in c) props.contentMaxWidth = c.contentMaxWidth;
  if (c.title !== undefined) props.title = c.title;
  if (c.enhancer) props.startEnhancer = Enhancer;
  const kids = CHILDREN[c.children ?? 'text'];
  markup(React.createElement(Tag, props, typeof kids === 'function' ? kids() : kids), theme);
  return { seen, enhancer: enhancerProps };
}

/** A part's style for the props tag.js gave it. */
function styleOf(part, theme, props) {
  const s = STYLED[part].__STYLETRON__;
  return s.reducers.reduceRight((acc, r) => r.reducer(acc, { $theme: theme, ...props }), s.getInitialStyle());
}
const flat = (s) => Object.fromEntries(Object.entries(s).filter(([, v]) => v !== undefined && (v === null || typeof v !== 'object')));
const sides = (s, prefix) => ['Left', 'Top', 'Right', 'Bottom'].map((k) => (s[prefix + k] === undefined ? 0 : css.px(s[prefix + k])));
/** A CSS colour as #AARRGGBB; the named ones tag.js writes too; null where none is declared. */
function colour(v) {
  if (v === undefined || v === null) return null;
  if (v === 'white') return '#FFFFFFFF';
  if (v === 'black') return '#FF000000';
  if (v === 'currentColor') return 'currentColor';
  return css.color(v);
}
const text = (children) => {
  if (children === undefined || children === null || typeof children === 'boolean') return '';
  if (typeof children === 'string' || typeof children === 'number') return String(children);
  return text(children.props?.children);
};

// ---- What it renders ----

/** Each case: the parts in order, the root's ARIA and tab stop, the text's title, the icon's and the enhancer's sizes. */
function structure() {
  const out = [];
  const cases = [];
  for (const closeable of [true, false]) {
    for (const clickable of [false, true]) {
      for (const disabled of [false, true]) {
        for (const children of Object.keys(CHILDREN)) cases.push({ closeable, clickable, disabled, children });
      }
    }
  }
  cases.push({ closeable: true, title: 'A title', children: 'text' }, { closeable: false, title: 'A title', children: 'element' });
  for (const size of SIZES) cases.push({ size, enhancer: true, children: 'text' }, { size, enhancer: true, closeable: false, disabled: true, children: 'text' });
  for (const c of cases) {
    const { seen, enhancer } = render(c);
    const p = (name) => seen.find((x) => x.part === name)?.props;
    const root = p('Root');
    out.push({
      closeable: c.closeable ?? true, clickable: !!c.clickable, disabled: !!c.disabled, children: c.children, title: c.title ?? null,
      size: c.size ?? 'small', enhancer: !!c.enhancer,
      parts: seen.map((x) => x.part),
      text: text(p('Text').children),
      textTitle: p('Text').title ?? null,
      root: {
        role: root.role ?? null, tabIndex: root.tabIndex ?? null, ariaLabel: root['aria-label'] ?? null,
        ariaDisabled: root['aria-disabled'] ?? null, clickable: root.$clickable, closeable: root.$closeable,
      },
      action: p('Action') ? { ariaHidden: p('Action')['aria-hidden'], role: p('Action').role } : null,
      startEnhancerContainer: p('StartEnhancerContainer') ? { ariaHidden: p('StartEnhancerContainer')['aria-hidden'], role: p('StartEnhancerContainer').role } : null,
      actionIconSize: p('ActionIcon')?.size ?? null,
      enhancerSize: enhancer?.size ?? null,
    });
  }
  return out;
}

// ---- Its look ----

/** The root resolved for its states: its own declarations, the overlay a hovering mouse and a press give, the focus ring. */
function rootLook(theme, rootProps) {
  const s = styleOf('Root', theme, rootProps);
  const f = flat(s);
  const hover = s['@media (hover: hover)']?.[':hover::before'] ?? null;
  const active = s[':active::before'] ?? null;
  const focusVisible = styleOf('Root', theme, { ...rootProps, $isFocusVisible: true })[':focus'] ?? {};
  const ring = focusVisible.boxShadow && focusVisible.boxShadow !== 'none' ? /^0 0 0 (\S+) (.+)$/.exec(focusVisible.boxShadow) : null;
  const spread = (b) => (b ? css.px(/^0 0 0 (\S+) /.exec(b.boxShadow)[1]) : null);
  return {
    foreground: colour(f.color), background: colour(f.backgroundColor),
    // CSS's border-color unset is currentColor.
    border: f.borderTopColor === undefined || f.borderTopColor === null ? 'currentColor' : colour(f.borderTopColor),
    borderWidth: css.px(f.borderTopWidth ?? 0),
    hover: hover ? colour(hover.backgroundColor) : null, hoverSpread: spread(hover),
    active: active ? colour(active.backgroundColor) : null, activeSpread: spread(active),
    // The ::before at rest: transparent, while the tag is actionable.
    overlayAtRest: s['::before'] ? colour(s['::before'].backgroundColor) : null,
    focusRing: ring ? { width: css.px(ring[1]), colour: colour(ring[2]) } : null,
    cursor: f.cursor,
  };
}

/** Each kind but custom, by hierarchy, disabled, clickable and closeable, light and dark. */
function colours() {
  const out = [];
  for (const theme of Object.keys(THEMES)) {
    for (const kind of KINDS) {
      for (const hierarchy of [HIERARCHY.secondary, HIERARCHY.primary]) {
        for (const disabled of [false, true]) {
          for (const clickable of [false, true]) {
            for (const closeable of [true, false]) {
              const { seen } = render({ kind, hierarchy, disabled, clickable, closeable }, THEMES[theme]);
              const root = seen.find((x) => x.part === 'Root').props;
              const action = seen.find((x) => x.part === 'Action')?.props;
              out.push({
                theme, kind, hierarchy, disabled, clickable, closeable,
                ...rootLook(THEMES[theme], root),
                actionCursor: action ? flat(styleOf('Action', THEMES[theme], action)).cursor : null,
              });
            }
          }
        }
      }
    }
  }
  return out;
}

/** The colours the custom kind's tests give: the scenario's, the docs example's, one with alpha (0.4, 102 of 255 exactly, as an Avalonia colour holds it). */
const CUSTOM_COLOURS = ['#26c6da', '#4327F1', 'rgba(255, 87, 34, 0.4)'];

/** The custom kind with each colour (and none), by hierarchy, disabled, clickable and closeable, light and dark. */
function custom() {
  const out = [];
  for (const theme of Object.keys(THEMES)) {
    for (const color of [...CUSTOM_COLOURS, null]) {
      for (const hierarchy of [HIERARCHY.secondary, HIERARCHY.primary]) {
        for (const disabled of [false, true]) {
          for (const clickable of [false, true]) {
            for (const closeable of [true, false]) {
              const c = { kind: SUPPORTED_KIND.custom, hierarchy, disabled, clickable, closeable };
              if (color !== null) c.color = color;
              const { seen } = render(c, THEMES[theme]);
              out.push({ theme, color: color === null ? null : css.color(color), hierarchy, disabled, clickable, closeable, ...rootLook(THEMES[theme], seen.find((x) => x.part === 'Root').props) });
            }
          }
        }
      }
    }
  }
  return out;
}

/** customOnRamp itself, for each colour and unit; and the themes' ramp units it is given. */
function ramp() {
  const UNITS = ['0', '50', '100', '200', '300', '400', '500', '600', '700', '800', '1000'];
  const values = [];
  for (const color of [...CUSTOM_COLOURS, '#000000', '#FFFFFF', '#808080']) {
    for (const unit of UNITS) values.push({ color: css.color(color), unit, value: colour(sc.customOnRamp(color, unit)) });
  }
  for (const unit of UNITS) values.push({ color: null, unit, value: colour(sc.customOnRamp(undefined, unit)) });
  const units = Object.keys(THEMES).map((theme) => ({
    theme,
    ...Object.fromEntries(['tagFontDisabledRampUnit', 'tagSolidDisabledRampUnit', 'tagSolidFontRampUnit', 'tagSolidRampUnit',
      'tagOutlinedFontRampUnit', 'tagOutlinedRampUnit'].map((k) => [k, THEMES[theme].colors[k]])),
  }));
  return { values, units };
}

// ---- Layout ----

/** Each size, closeable or not, with a start enhancer or not, with its margin or not: the parts' boxes and fonts. */
function layout() {
  const t = THEMES.Light;
  const out = [];
  for (const size of SIZES) {
    for (const closeable of [true, false]) {
      for (const enhancer of [false, true]) {
        for (const noMargin of [false, true]) {
          const { seen, enhancer: given } = render({ size, closeable, enhancer, noMargin }, t);
          const p = (name) => seen.find((x) => x.part === name)?.props;
          const r = flat(styleOf('Root', t, p('Root')));
          const tx = flat(styleOf('Text', t, p('Text')));
          const a = p('Action') ? flat(styleOf('Action', t, p('Action'))) : null;
          const e = p('StartEnhancerContainer') ? flat(styleOf('StartEnhancerContainer', t, p('StartEnhancerContainer'))) : null;
          if (r.display !== 'inline-flex' || r.alignItems !== 'center' || r.boxSizing !== 'border-box') throw new Error('Root box');
          out.push({
            size, closeable, enhancer, noMargin,
            height: css.px(r.height), margin: sides(r, 'margin'), padding: sides(r, 'padding'), border: css.px(r.borderTopWidth ?? 0),
            radius: css.px(r.borderTopLeftRadius),
            font: { fontSize: css.px(r.fontSize), fontWeight: css.fontWeight(r.fontWeight), lineHeight: css.px(r.lineHeight) },
            textMaxWidth: css.px(tx.maxWidth),
            action: a ? { marginLeft: css.px(a.marginLeft), radius: css.px(a.borderTopRightRadius), iconSize: p('ActionIcon').size } : null,
            enhancerContainer: e ? { paddingRight: css.px(e.paddingRight), size: given.size } : null,
          });
        }
      }
    }
  }
  return out;
}

/**
 * The text's maxWidth for contentMaxWidth unset, null ('auto': none), lengths, and 0, which `$contentMaxWidth || scale3200`
 * reads as unset.
 */
function contentMaxWidth() {
  const t = THEMES.Light;
  return [{ given: 'unset' }, { given: null }, { given: '200px' }, { given: '40px' }, { given: 0 }].map((c) => {
    const { seen } = render(c.given === 'unset' ? {} : { contentMaxWidth: c.given }, t);
    const m = flat(styleOf('Text', t, seen.find((x) => x.part === 'Text').props)).maxWidth;
    return { given: c.given, maxWidth: m === 'auto' ? null : css.px(m) };
  });
}

function oracle(version) {
  return {
    baseui: version,
    kinds: KINDS,
    structure: structure(),
    colours: colours(),
    custom: custom(),
    ramp: ramp(),
    layout: layout(),
    contentMaxWidth: contentMaxWidth(),
    // tag.js's ModifiedViewBoxDeleteIcon: Base Web's Delete in this viewBox.
    actionIconViewBox: '5 5 13.186 13.186',
  };
}

module.exports = { oracle, render, styleOf, KINDS, SIZES, CUSTOM_COLOURS };
