// The theme of Link's part, Link.StyledLink, generated from Base Web's link (baseui/link/styled-components).
//
// Base Web's link is one styled component, an <a>, whose style function reads two props: $isAnimateUnderline and
// $isFocusVisible. Its rules are the plain declarations and four pseudo-class rules, :hover, :focus, :visited and
// :active, which styletron writes in that order, each of one specificity, so the later wins (tools/reference/link.js
// checks the order in the CSS styletron writes). Avalonia's styles in a ControlTheme do the same: the later matching
// style wins. So the theme is the plain declarations as setters, a style for $isAnimateUnderline
// (:animate-underline), then a style for each pseudo-class rule in Base Web's order, and :focus-visible inside :focus
// for $isFocusVisible. The Link mirrors each state onto its part (Metered.Controls.Link). The style function is
// evaluated on Base Web's light theme with each colour replaced by its own name (radio.js's NAMED) and each typography
// value by its token's, so the theme refers to them by token.
'use strict';

const css = require('../reference/css');
const { evaluate } = require('../reference/oracle');
const { KNOWN, PSEUDO, order } = require('../reference/link');
const { Link } = require('baseui/link/styled-components');
const { L, NAMED, colour, check } = require('./radio');

/** The light theme's typography with each value its token's name: '#font350.fontFamily'. */
const TYPED = {
  ...NAMED,
  typography: new Proxy(L.typography, {
    get: (t, name) => (typeof t[name] === 'object'
      ? Object.fromEntries(Object.keys(t[name]).map((k) => [k, `#${name}.${k}`])) : undefined),
  }),
};

const style = (animate, focusVisible, theme = TYPED) => {
  const s = evaluate(Link, theme, { $isAnimateUnderline: animate, $isFocusVisible: focusVisible });
  check(s, 'Link', [...KNOWN, ...Object.keys(PSEUDO)]);
  for (const p of order(s)) check(s[p], `Link ${p}`, KNOWN);
  return s;
};

/** A typography token's value by name: '#font350.fontFamily' to its resource. */
function typed(v, what) {
  const m = /^#(\w+)\.(fontFamily|fontWeight)$/.exec(v);
  if (!m) throw new Error(`${what}: not a typography token: ${JSON.stringify(v)}`);
  return `{DynamicResource typography.${m[1]}.${m[2]}}`;
}

/** CSS's two background lines, `linear-gradient(transparent calc(100% - 1px), <colour> 1px)` each: [upper, lower]. */
function lines(image) {
  const line = 'linear-gradient\\(transparent calc\\(100% - 1px\\), (@\\w+) 1px\\)';
  const m = new RegExp(`^${line}, ${line}$`).exec(image);
  if (!m) throw new Error(`Link: background image ${image}`);
  return [m[1], m[2]];
}

/** '0% 100%, 100% 100%' to the upper layer's share of the width; the lower one is the whole width. */
function sweep(size) {
  const m = /^(\d+)% 100%, 100% 100%$/.exec(size);
  if (!m) throw new Error(`Link: background size ${size}`);
  return String(Number(m[1]) / 100);
}

/**
 * One rule's declarations as the part's setters, in the theme's order. Those a setter doesn't carry are checked:
 * the font's size and line height are inherited (Avalonia's text properties inherit), `text-underline-position:
 * under` is how LinkPresenter places the underline, `position` and `will-change` change nothing drawn, and the
 * transition is the :loaded style's (transitions()).
 */
function setters(block, what) {
  const out = [];
  for (const [k, v] of Object.entries(block)) {
    if (typeof v === 'object' && v !== null) continue;
    switch (k) {
      case 'color': out.push(['Foreground', colour(v, what)]); break;
      case 'fontFamily': out.push(['FontFamily', typed(v, what)]); break;
      case 'fontWeight': out.push(['FontWeight', typed(v, what)]); break;
      case 'fontSize': case 'lineHeight':
        if (v !== 'inherit') throw new Error(`${what}: ${k} ${v}`);
        break;
      case 'textDecoration':
        out.push(['IsUnderlined', { underline: 'True', none: 'False' }[v] ?? (() => { throw new Error(`${what}: text-decoration ${v}`); })()]);
        break;
      case 'textUnderlinePosition': if (v !== 'under') throw new Error(`${what}: text-underline-position ${v}`); break;
      case 'position': if (v !== null && v !== 'relative') throw new Error(`${what}: position ${v}`); break;
      case 'willChange': if (v !== 'background-size') throw new Error(`${what}: will-change ${v}`); break;
      case 'backgroundRepeat': if (v !== 'no-repeat') throw new Error(`${what}: background-repeat ${v}`); break;
      case 'backgroundImage':
        if (v === 'none') out.push(['SweepBrush', '{x:Null}'], ['LineBrush', '{x:Null}']);
        else {
          const [upper, lower] = lines(v);
          out.push(['SweepBrush', colour(upper, what)], ['LineBrush', colour(lower, what)]);
        }
        break;
      case 'backgroundSize': out.push(['Sweep', sweep(v)]); break;
      case 'outline':
        if (v === 'none') out.push(['OutlineBrush', '{x:Null}'], ['OutlineThickness', '0']);
        else {
          const m = /^(\d+px) solid (@\w+)$/.exec(v);
          if (!m) throw new Error(`${what}: outline ${v}`);
          out.push(['OutlineBrush', colour(m[2], what)], ['OutlineThickness', String(css.px(m[1]))]);
        }
        break;
      case 'outlineOffset': out.push(['OutlineOffset', String(css.px(v))]); break;
      case 'transitionProperty': case 'transitionDuration': case 'transitionTimingFunction': break;
      default: throw new Error(`${what}: ${k}`);
    }
  }
  return out;
}

const key = (list) => list.map(([p, v]) => `${p}=${v}`).join(';');
/** The setters of `b` that `a` doesn't have, or has with another value. */
const delta = (a, b) => b.filter(([p, v]) => !a.some(([q, w]) => q === p && w === v));

const block = (selector, list, comment) => {
  const lines = list.map(([p, v]) => `      <Setter Property="${p}" Value="${v}" />`).join('\n');
  return `${comment ? `    <!-- ${comment} -->\n` : ''}    <Style Selector="${selector}">\n${lines}\n    </Style>`;
};

/**
 * The transition: `transition-property: backgroundSize` on the plain link, which names no property (styletron writes
 * the camel-case value as it is), so nothing moves; `''` on the animated one, a declaration a browser drops, leaving
 * its initial `all`: the colour and the sweep move over `timing500` by `easeOutQuinticCurve`. Only once loaded, as
 * CSS doesn't transition a first paint.
 */
function transitions() {
  const plain = style(false, false, L), animated = style(true, false, L);
  if (plain.transitionProperty !== 'backgroundSize') throw new Error(`Link: plain transition-property ${plain.transitionProperty}`);
  if (animated.transitionProperty !== '') throw new Error(`Link: animated transition-property ${JSON.stringify(animated.transitionProperty)}`);
  const span = new Date(css.seconds(animated.transitionDuration) * 1000).toISOString().substr(11, 12);
  const easing = css.cubicBezier(animated.transitionTimingFunction).join(',');
  const t = (type, prop) => `          <${type} Property="${prop}" Duration="${span}" Easing="${easing}" />`;
  return `    <!-- The animated link's transition-property is '', which a browser drops for its initial all: the colour and the
         sweep move. The plain link's names no property (backgroundSize), so nothing moves. Not on a first paint. -->
    <Style Selector="^:animate-underline:loaded">
      <Setter Property="Transitions">
        <Transitions>
${t('BrushTransition', 'Foreground')}
${t('DoubleTransition', 'Sweep')}
        </Transitions>
      </Setter>
    </Style>`;
}

/**
 * Right to left (`$theme.direction === 'rtl'`) swaps the lines' colours and their sizes: the text's colour over the
 * hover colour, shrinking from the whole width to none. That is the left-to-right drawing mirrored, which Avalonia
 * does for an element whose FlowDirection is RightToLeft: checked here, so the theme needs nothing for it.
 */
function mirrored() {
  for (const hover of [false, true]) {
    const ltr = evaluate(Link, NAMED, { $isAnimateUnderline: true, $isFocusVisible: false });
    const rtl = evaluate(Link, { ...NAMED, direction: 'rtl' }, { $isAnimateUnderline: true, $isFocusVisible: false });
    const size = (s) => Number(sweep(hover ? s[':hover'].backgroundSize : s.backgroundSize));
    const [lu, ll] = lines(ltr.backgroundImage), [ru, rl] = lines(rtl.backgroundImage);
    if (lu !== rl || ll !== ru || size(ltr) !== 1 - size(rtl)) throw new Error('Link: right to left isn\'t the mirror of left to right');
  }
}

function file(version) {
  mirrored();
  const base = setters(style(false, false), 'Link');
  const animate = delta(base, setters(style(true, false), 'Link animated'));
  const rules = [];
  for (const pseudo of order(style(false, false))) {
    const plain = setters(style(false, false)[pseudo], pseudo);
    if (key(plain) !== key(setters(style(true, false)[pseudo], pseudo))) throw new Error(`Link ${pseudo}: differs by $isAnimateUnderline`);
    rules.push(block(`^${pseudo}`, plain, `${pseudo}: Base Web's rule, in its order.`));
    const visible = delta(plain, setters(style(false, true)[pseudo], pseudo));
    if (visible.length) rules.push(block(`^${pseudo}:focus-visible`, visible, `${pseudo} with $isFocusVisible: focused by the keyboard.`));
  }
  for (const pseudo of order(style(false, false))) {
    if (pseudo !== ':focus' && key(setters(style(false, true)[pseudo], pseudo)) !== key(setters(style(false, false)[pseudo], pseudo))) {
      throw new Error(`Link ${pseudo}: differs by $isFocusVisible`);
    }
  }
  if (key(delta(base, setters(style(false, true), 'Link'))) !== '') throw new Error('Link: $isFocusVisible changes the plain declarations');

  return `<!--
  Generated by tools/tokens/gen.js (tools/tokens/link.js) from baseui ${version}
  (© Uber Technologies, Inc., MIT). Do not edit.
  The theme of Link's part, Link.StyledLink, from Base Web's link: its plain declarations, :animate-underline for
  $isAnimateUnderline, and its :hover, :focus, :visited and :active rules in Base Web's order, the later winning as in
  CSS, by the states the Link mirrors onto its part (Metered.Controls.Link); the colours and the font by token.
-->
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:b="https://github.com/wdcossey/Metered">
  <!-- Link: the <a>. Its font's size and line height are inherited, as Base Web's 'inherit'. -->
  <ControlTheme x:Key="Link.StyledLink" TargetType="b:LinkPresenter">
    <!-- The browser's own a:-webkit-any-link { cursor: pointer } (Chromium's html.css); its box takes the pointer. -->
    <Setter Property="Cursor" Value="Hand" />
    <Setter Property="Background" Value="Transparent" />
    <!-- An inline box's text wraps where its line ends, as a browser's does. -->
    <Setter Property="TextWrapping" Value="Wrap" />
${base.map(([p, v]) => `    <Setter Property="${p}" Value="${v}" />`).join('\n')}
${block('^:animate-underline', animate, '$isAnimateUnderline: no underline; the two lines at the foot of its box.')}
${transitions()}
${rules.join('\n')}
  </ControlTheme>
</ResourceDictionary>
`;
}

module.exports = { file };
