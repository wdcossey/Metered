// The oracle for Link: what Base Web's own link gives (baseui/link), for the cases the tests build, in Avalonia's
// units. Base Web's link is one styled component, `Link` (link/styled-components.js), an <a>, wrapped as `StyledLink`
// (link/index.js), which gives it `$isAnimateUnderline` from `animateUnderline` and `$isFocusVisible` from its focus.
// Each case evaluates that style function on the light or dark theme (and on a right-to-left one) and resolves it for
// one state of CSS's pseudo-classes, as a browser applies the rules styletron writes: a pseudo-class rule over the
// plain declarations, and among the pseudo-class rules (all of one specificity) the later in the stylesheet, which is
// the style object's own order. `StyledLink` itself is rendered (react-dom/server, styletron's engine) to check the
// element, its props and that order. Kept apart from tools/tokens/link.js, which writes the theme: the tests compare
// one with the other. Read by cases.js, which writes tests/Metered.Tests/Reference/link.oracle.json.
'use strict';

const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider } = require('baseui');
const { StyledLink } = require('baseui/link');
const { Link } = require('baseui/link/styled-components');
const css = require('./css');
const { THEMES, evaluate } = require('./oracle');

/** The pseudo-classes the style function writes, in its order, and the state each needs. */
const PSEUDO = { ':hover': 'hover', ':focus': 'focus', ':visited': 'visited', ':active': 'active' };

/** The declarations the oracle reads; any other fails it, so a later baseui can't add one unseen. */
const KNOWN = ['color', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight', 'transitionProperty', 'transitionDuration',
  'transitionTimingFunction', 'position', 'textDecoration', 'textUnderlinePosition', 'willChange', 'backgroundSize',
  'backgroundRepeat', 'backgroundImage', 'outline', 'outlineOffset'];

/** The style function's object for these props. */
function style(theme, animate, focusVisible) {
  return evaluate(Link, theme, { $isAnimateUnderline: animate, $isFocusVisible: focusVisible });
}

/** The pseudo-class rules in the order styletron writes them: the style object's. */
function order(s) {
  return Object.keys(s).filter((k) => typeof s[k] === 'object' && s[k] !== null);
}

/**
 * The declarations a browser applies for a state ({ hover, focus, visited, active }): the plain ones, then each
 * pseudo-class rule whose state holds, in order. A declaration whose value is null, undefined or '' is one styletron
 * writes as nothing or a browser drops (`transition-property:;`), so the property keeps its initial value.
 */
function resolve(s, state) {
  const out = {};
  const take = (block) => {
    for (const [k, v] of Object.entries(block)) {
      if (typeof v === 'object' && v !== null) continue;
      if (!KNOWN.includes(k)) throw new Error(`Link: a declaration the oracle doesn't read: ${k}`);
      if (v === null || v === undefined || v === '') delete out[k];
      else out[k] = v;
    }
  };
  take(s);
  for (const pseudo of order(s)) {
    if (!(pseudo in PSEUDO)) throw new Error(`Link: a rule the oracle doesn't read: ${pseudo}`);
    if (state[PSEUDO[pseudo]]) take(s[pseudo]);
  }
  return out;
}

/** CSS's `linear-gradient(transparent calc(100% - 1px), <colour> 1px)`: a line of 1 px at the foot of the box. */
function lines(image) {
  if (image === 'none') return null;
  const m = /^linear-gradient\(transparent calc\(100% - 1px\), (#[0-9a-fA-F]{6}) 1px\), linear-gradient\(transparent calc\(100% - 1px\), (#[0-9a-fA-F]{6}) 1px\)$/.exec(image);
  if (!m) throw new Error(`Link: a background image the oracle doesn't read: ${image}`);
  return [css.color(m[1]), css.color(m[2])];
}

/** '0% 100%, 100% 100%' to [0, 1]: each layer's width, as a share of the box. Every layer is the box's full height. */
function sizes(value) {
  return value.split(',').map((layer) => {
    const m = /^\s*(\d+)% 100%\s*$/.exec(layer);
    if (!m) throw new Error(`Link: a background size the oracle doesn't read: ${value}`);
    return Number(m[1]) / 100;
  });
}

/**
 * The two background lines as layers: the lower one the whole width, and over it the upper one from the box's left
 * edge (`background-position`'s initial 0% 0%) at its share of the width. Left to right the upper one is the hover
 * colour; right to left the text's, and the hover colour is what it leaves uncovered at the right.
 */
function underline(r) {
  const layers = lines(r.backgroundImage);
  if (!layers) return null;
  if (r.backgroundRepeat !== 'no-repeat') throw new Error(`Link: background-repeat ${r.backgroundRepeat}`);
  const [upperShare, lowerShare] = sizes(r.backgroundSize);
  if (lowerShare !== 1) throw new Error('Link: the lower line isn\'t the full width');
  return { upper: layers[0], lower: layers[1], upperShare };
}

/** The CSS properties the style function writes, by their CSS names: what a transition could move. */
const PROPERTIES = KNOWN.map((k) => k.replace(/[A-Z]/g, (c) => '-' + c.toLowerCase()));

/**
 * `transition-property` as a browser takes it: '' is dropped, leaving its initial `all`; a name that is no property
 * (`backgroundSize`, as styletron writes the camel-case value) transitions nothing.
 */
function transition(r) {
  const property = r.transitionProperty ?? 'all';
  const properties = property === 'all' ? ['all'] : property.split(',').map((p) => p.trim()).filter((p) => PROPERTIES.includes(p));
  return { properties, seconds: css.seconds(r.transitionDuration), easing: css.cubicBezier(r.transitionTimingFunction) };
}

/** The outline a browser draws: none, or its width, colour and offset. */
function outline(r) {
  if (r.outline === undefined || r.outline === 'none') return null;
  const m = /^(\d+)px solid (#[0-9a-fA-F]{6})$/.exec(r.outline);
  if (!m) throw new Error(`Link: an outline the oracle doesn't read: ${r.outline}`);
  return { thickness: Number(m[1]), colour: css.color(m[2]), offset: css.px(r.outlineOffset) };
}

/** Every state a pointer, the keyboard and a visit can put a link in: focus is none, a pointer's or the keyboard's. */
function states() {
  const out = [];
  for (const focus of ['none', 'pointer', 'keyboard']) {
    for (const hover of [false, true]) {
      for (const visited of [false, true]) {
        for (const active of [false, true]) out.push({ hover, focus, visited, active });
      }
    }
  }
  return out;
}

const name = (st) => [st.hover && 'hover', st.focus !== 'none' && `focus(${st.focus})`, st.visited && 'visited', st.active && 'active']
  .filter(Boolean).join(' ') || 'rest';

/** One case: the theme, the props and the state, and what Base Web draws. */
function resolved(themeName, theme, animate, st) {
  const s = style(theme, animate, st.focus === 'keyboard');
  const r = resolve(s, { hover: st.hover, focus: st.focus !== 'none', visited: st.visited, active: st.active });
  if (r.fontSize !== 'inherit' || r.lineHeight !== 'inherit') throw new Error('Link: the font\'s size or line height isn\'t inherited');
  if (r.textUnderlinePosition !== 'under') throw new Error(`Link: text-underline-position ${r.textUnderlinePosition}`);
  return {
    theme: themeName, animateUnderline: animate, state: name(st), ...st,
    foreground: css.color(r.color),
    font: { family: css.fontFamily(r.fontFamily), weight: css.fontWeight(r.fontWeight) },
    underlined: { underline: true, none: false }[r.textDecoration] ?? (() => { throw new Error(`text-decoration ${r.textDecoration}`); })(),
    outline: outline(r),
    lines: underline(r),
    transition: transition(r),
  };
}

/** StyledLink rendered: its element and attributes, and the order of the CSS rules styletron writes. */
function rendered() {
  const out = [];
  for (const animateUnderline of [false, true]) {
    const engine = new Server();
    const html = renderToStaticMarkup(React.createElement(Provider, { value: engine },
      React.createElement(ThemeProvider, { theme: THEMES.Light },
        React.createElement(StyledLink, { href: 'https://example.com', animateUnderline }, 'Link'))));
    const m = /^<a data-baseweb="link" href="https:\/\/example.com" class="([\w-]+)">Link<\/a>$/.exec(html);
    if (!m) throw new Error(`StyledLink renders ${html}`);
    const rules = [...engine.getCss().matchAll(/\.([\w-]+)(:[a-z-]+)?\{/g)].map((x) => x[2] ?? '');
    const expected = ['', ...order(style(THEMES.Light, animateUnderline, false))];
    if (rules.join() !== expected.join()) throw new Error(`styletron writes ${rules.join()} for ${expected.join()}`);
    out.push({ animateUnderline, element: 'a', dataBaseweb: 'link', rules });
  }
  return out;
}

function oracle(version) {
  const cases = [];
  for (const [themeName, theme] of Object.entries(THEMES)) {
    for (const animate of [false, true]) {
      for (const st of states()) cases.push(resolved(themeName, theme, animate, st));
    }
  }
  // direction: 'rtl' on the light theme, for the background lines: what the upper layer is and how wide.
  const rtlTheme = { ...THEMES.Light, direction: 'rtl' };
  const rtl = [];
  for (const animate of [false, true]) {
    for (const hover of [false, true]) {
      const c = resolved('Light', rtlTheme, animate, { hover, focus: 'none', visited: false, active: false });
      rtl.push({ animateUnderline: animate, hover, lines: c.lines });
    }
  }
  return { baseui: version, rendered: rendered(), cases, rtl };
}

module.exports = { oracle, style, resolve, order, KNOWN, PSEUDO };
