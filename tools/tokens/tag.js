// The themes of Tag's parts, Tag.Styled<Part>, generated from Base Web's tag (baseui/tag/styled-components) with the theme
// writer the other controls share (parts.js): each style function evaluated on a theme whose colours and radii are their
// own names, for every combination of the states the part reads, written as the fewest layered state styles and checked
// against Base Web's own. The tests' oracle (tools/reference/tag.js) checks the result against the real colours.
//
// The kinds are the supported ones (constants.js's SUPPORTED_KIND); the deprecated ones (deprecated-styles.js) aren't
// built. The Root's properties are written in groups, each by the states it reads (its colours by kind, hierarchy and
// disabled; its box by size; its border by whether the kind is custom, hierarchy, disabled, clickable, closeable and size),
// so that the eleven kinds don't multiply against the other states; each group is checked for every combination of its
// states, and what a group leaves out is checked to change nothing. The custom kind's colours are the app's colour,
// customOnRamp's tint or shade of it by the theme's ramp units, which the Tag works out (Metered.Controls.Tag) and the
// theme binds. The action icon is Base Web's own (icon/delete.js) in tag.js's viewBox, sized as tag.js sizes it.
'use strict';

const React = require('react');
const sc = require('baseui/tag/styled-components');
const { SUPPORTED_KIND, HIERARCHY, SIZE } = require('baseui/tag/constants');
const { Svg } = require('baseui/icon/styled-components');
const Delete = require('baseui/icon/delete').default;
const css = require('../reference/css');
const oracle = require('../reference/tag');
const { L, NAMED, theme: write, colour, px, check, TEXT } = require('./parts');
const { icon } = require('./input');

void React;
const r = (key) => '{DynamicResource ' + key + '}';
/** A theme group's string values by their names ('@borders.radius200'). */
const named = (group) => new Proxy(L[group], {
  get: (o, name) => (typeof name === 'string' && typeof o[name] === 'string' ? '@' + group + '.' + name : o[name]),
});
const T = { ...NAMED, borders: named('borders') };
function token(v, what) {
  if (typeof v === 'string' && /^@borders\./.test(v)) return r(v.slice(1));
  throw new Error(what + ': not a token: ' + JSON.stringify(v));
}
const cursor = (v) => ({ pointer: 'Hand', 'not-allowed': 'No', default: 'Arrow' })[v] ?? (() => { throw new Error('cursor ' + v); })();

/** A styled component's style for the props. */
function styleOf(styled, t, p) {
  const s = styled.__STYLETRON__;
  return s.reducers.reduceRight((acc, x) => x.reducer(acc, { $theme: t, ...p }), s.getInitialStyle());
}
/** The declarations of a style object: its flat ones, and the blocks named applied when on; any other block throws. */
function declarations(style, what, blocks = {}) {
  const out = {};
  for (const [k, v] of Object.entries(style)) {
    if (v !== null && typeof v === 'object') {
      if (!(k in blocks)) throw new Error(what + ': a block this generator does not read: ' + k);
    } else if (v !== null && v !== undefined) out[k] = v;
  }
  for (const [k, on] of Object.entries(blocks)) if (on && style[k]) Object.assign(out, style[k]);
  return out;
}
const RADII = ['borderTopLeftRadius', 'borderTopRightRadius', 'borderBottomRightRadius', 'borderBottomLeftRadius'];
function same(s, keys, what) {
  const v = new Set(keys.map((k) => s[k]));
  if (v.size !== 1) throw new Error(what + ': ' + keys.join(', ') + ' differ');
  return [...v][0];
}
const FONT = ['fontFamily', 'fontSize', 'fontWeight', 'lineHeight'];
const INHERITED = TEXT(true);
const sidesOf = (s, prefix) => ['Left', 'Top', 'Right', 'Bottom'].map((k) => (s[prefix + k] === undefined ? 0 : css.px(s[prefix + k]))).join(',');

// ---- The tag's states, as the Tag mirrors them onto itself and every part (tag.js's sharedProps) ----

const KINDS = [SUPPORTED_KIND.gray, ...Object.values(SUPPORTED_KIND).filter((k) => k !== SUPPORTED_KIND.gray)];
const SIZES = [SIZE.small, SIZE.xSmall, SIZE.medium, SIZE.large];
const sizePseudo = (v) => ':size-' + v.toLowerCase();
const AX = {
  kind: { name: 'kind', values: KINDS, pseudo: (v) => ':kind-' + v },
  // The border reads only whether the kind is custom: checked below to be the same for every other kind.
  custom: { name: 'kind', values: [SUPPORTED_KIND.gray, SUPPORTED_KIND.custom], pseudo: (v) => ':kind-' + v },
  hierarchy: { name: 'hierarchy', values: [HIERARCHY.secondary, HIERARCHY.primary], pseudo: (v) => ':hierarchy-' + v },
  size: { name: 'size', values: SIZES, pseudo: sizePseudo },
  disabled: { name: 'disabled', values: [false, true], pseudo: () => ':disabled' },
  clickable: { name: 'clickable', values: [false, true], pseudo: () => ':clickable' },
  closeable: { name: 'closeable', values: [false, true], pseudo: () => ':closeable' },
  noMargin: { name: 'noMargin', values: [false, true], pseudo: () => ':no-margin' },
  maxWidth: { name: 'maxWidth', values: [false, true], pseudo: () => ':has-content-max-width' },
  focusVisible: { name: 'focusVisible', values: [false, true], pseudo: () => ':focus-visible' },
  // The root's own CSS states: a mouse over it (@media (hover: hover)), and pressed.
  hover: { name: 'hover', values: [false, true], pseudo: () => ':hover' },
  active: { name: 'active', values: [false, true], pseudo: () => ':active' },
};

/** The custom kind's colour, a name the converters know: the Tag works it out (customOnRamp) and the theme binds it. */
const CUSTOM = '@custom';
/** tag.js's sharedProps for a combination; a state the combination leaves out at its default. */
const props = (c) => ({
  $clickable: !!c.clickable, $closeable: !!c.closeable, $color: CUSTOM, $disabled: !!c.disabled, $isFocused: false, $isHovered: false,
  $kind: c.kind ?? SUPPORTED_KIND.gray, $hierarchy: c.hierarchy ?? HIERARCHY.secondary, $isFocusVisible: !!c.focusVisible,
  $size: c.size ?? SIZE.small, $noMargin: !!c.noMargin, $contentMaxWidth: c.maxWidth ? '@bound' : undefined,
});

/** The root's declarations for a combination: its own, its ::before overlay for the mouse and the press, its :focus ring. */
function root(c) {
  const s = styleOf(sc.Root, T, props(c));
  const media = s['@media (hover: hover)'] || {};
  const d = declarations(s, 'Root', { '::before': false, '@media (hover: hover)': false, ':active::before': false, ':focus': true });
  // The overlay (::before, positioned over the content) over the border box: the hover's (a mouse's) under the press's.
  let overlay = s['::before'] ? s['::before'].backgroundColor : 'none';
  let spread = null;
  if (c.hover && media[':hover::before']) { overlay = media[':hover::before'].backgroundColor; spread = media[':hover::before'].boxShadow; }
  if (c.active && s[':active::before']) { overlay = s[':active::before'].backgroundColor; spread = s[':active::before'].boxShadow; }
  // The overlay's box-shadow spreads it over the border, as wide as the border: TagRoot draws it over the border box.
  if (spread !== null && spread !== '0 0 0 ' + (d.borderTopWidth === 0 ? 0 : d.borderTopWidth) + ' ' + overlay) throw new Error('Root overlay spread ' + spread);
  return { ...d, overlay };
}

/** The custom kind's three colours, bound to what the Tag works out for its state. */
const BOUND = { color: 'CustomForeground', backgroundColor: 'CustomBackground', borderTopColor: 'CustomBorderBrush' };
function custom(v, key, what) {
  if (v === CUSTOM) return '{Binding $parent[b:Tag].' + BOUND[key] + '}';
  if (v === undefined || v === null) return '{x:Null}';
  return colour(v, what);
}

/** The Root's groups: its properties by the states each reads. */
const ROOT_GROUPS = [
  {
    // Colours: colorMap[kind][disabled | primary | secondary].
    axes: [AX.kind, AX.hierarchy, AX.disabled],
    convert(s) {
      const what = 'Root colours';
      const border = s.borderTopColor === undefined ? null : same(s, ['borderLeftColor', 'borderRightColor', 'borderTopColor', 'borderBottomColor'], what);
      return {
        [INHERITED.Foreground]: custom(s.color, 'color', what), Background: custom(s.backgroundColor, 'backgroundColor', what),
        BorderBrush: custom(border, 'borderTopColor', what),
      };
    },
  },
  {
    // The box and the type by size.
    axes: [AX.size],
    convert(s) {
      const what = 'Root box';
      const name = Object.keys(L.typography).find((t) => /^Label/.test(t) && FONT.every((k) => L.typography[t][k] === s[k]));
      if (!name) throw new Error(what + ': no Label token');
      return {
        Height: px(s.height), Padding: sidesOf(s, 'padding'), CornerRadius: token(same(s, RADII, what), what),
        [INHERITED.FontFamily]: r('typography.' + name + '.fontFamily'), [INHERITED.FontSize]: r('typography.' + name + '.fontSize'),
        [INHERITED.FontWeight]: r('typography.' + name + '.fontWeight'), [INHERITED.LineHeight]: r('typography.' + name + '.lineHeight'),
      };
    },
  },
  { axes: [AX.noMargin], convert: (s) => ({ Margin: sidesOf(s, 'margin') }) },
  {
    // The border's width: shown while actionable (custom: while secondary or disabled), its width by size.
    axes: [AX.custom, AX.hierarchy, AX.disabled, AX.clickable, AX.closeable, AX.size],
    convert: (s) => ({ BorderThickness: String(css.px(same(s, ['borderLeftWidth', 'borderRightWidth', 'borderTopWidth', 'borderBottomWidth'], 'Root border'))) }),
  },
  { axes: [AX.disabled, AX.clickable], convert: (s) => ({ Cursor: cursor(s.cursor) }) },
  {
    // The overlay: transparent while actionable, the hover's and the press's colours; none otherwise.
    axes: [AX.disabled, AX.clickable, AX.closeable, AX.hover, AX.active],
    convert: (s) => ({ Overlay: s.overlay === 'none' ? '{x:Null}' : colour(s.overlay, 'Root overlay') }),
  },
  {
    // The focus ring: '0 0 0 3px @x', a ring outside the border box, round its radius: CSS's outline here.
    axes: [AX.disabled, AX.clickable, AX.closeable, AX.focusVisible],
    convert(s) {
      const shadow = s.boxShadow;
      if (shadow === undefined || shadow === 'none') return { OutlineBrush: '{x:Null}', OutlineThickness: '0' };
      const m = /^0 0 0 (\S+) (@\w+)$/.exec(shadow);
      if (!m) throw new Error('Root focus ' + shadow);
      return { OutlineBrush: colour(m[2], 'Root focus'), OutlineThickness: px(m[1]) };
    },
  },
];

/** The Root's setters no state changes: inline-flex's place in its parent's line, and its outline's offset (a box-shadow's: none). */
const ROOT_FIXED = { VerticalAlignment: 'Center', HorizontalAlignment: 'Left', OutlineOffset: '0' };

const ROOT_KNOWN = [...FONT, 'alignItems', 'color', 'backgroundColor', 'borderLeftColor', 'borderRightColor', 'borderTopColor', 'borderBottomColor',
  'borderLeftStyle', 'borderRightStyle', 'borderTopStyle', 'borderBottomStyle', 'borderLeftWidth', 'borderRightWidth', 'borderTopWidth',
  'borderBottomWidth', ...RADII, 'boxSizing', 'cursor', 'display', 'height', 'justifyContent', 'marginTop', 'marginBottom', 'marginLeft',
  'marginRight', 'paddingTop', 'paddingBottom', 'paddingLeft', 'paddingRight', 'outline', 'position', 'overlay', 'boxShadow'];

/** Every combination of every state: what each group leaves out changes nothing it writes. */
function checkGroups() {
  const all = [AX.kind, AX.hierarchy, AX.size, AX.disabled, AX.clickable, AX.closeable, AX.noMargin, AX.focusVisible, AX.hover, AX.active];
  const at = (c, axes) => Object.fromEntries(axes.map((a) => [a.name, c[a.name]]));
  const combos = (list, i = 0, c = {}) => (i === list.length ? [{ ...c }] : list[i].values.flatMap((v) => combos(list, i + 1, { ...c, [list[i].name]: v })));
  for (const c of combos(all)) {
    const s = root(c);
    check(s, 'Root', ROOT_KNOWN);
    if (s.display !== 'inline-flex' || s.alignItems !== 'center' || s.boxSizing !== 'border-box' || s.justifyContent !== 'space-between') throw new Error('Root box');
    for (const g of ROOT_GROUPS) {
      const own = { ...at(c, g.axes) };
      // The border's group reads the kind as custom or not: any other kind as gray.
      if (g.axes.includes(AX.custom) && own.kind !== SUPPORTED_KIND.custom) own.kind = SUPPORTED_KIND.gray;
      const want = JSON.stringify(g.convert(s, c));
      const got = JSON.stringify(g.convert(root(own), own));
      if (want !== got) throw new Error('Root: a state its group leaves out changes it: ' + JSON.stringify(c) + ' ' + want + ' vs ' + got);
    }
  }
}

const viewBox = '5,5,13.186,13.186';
const DELETE = icon(Delete);
/** tag.js's actionSize by size, read from Base Web's Tag rendered: the action icon's and the start enhancer's. */
const ACTION_SIZES = Object.fromEntries(SIZES.map((size) => [size, oracle.render({ size, enhancer: true }).enhancer.size]));
for (const size of SIZES) {
  if (oracle.render({ size }).seen.find((x) => x.part === 'ActionIcon').props.size !== ACTION_SIZES[size]) throw new Error('action size ' + size);
}
/** An icon's box: icon/styled-components.js's Svg at a size. */
function svg(size, what) {
  const s = declarations(styleOf(Svg, T, { $size: size }), what);
  check(s, what, ['display', 'fill', 'color', 'height', 'width']);
  if (s.display !== 'inline-block' || s.fill !== 'currentColor' || s.width !== s.height) throw new Error(what + ' svg');
  return { Width: px(s.width), Height: px(s.height) };
}

/** The props tag.js gives the StartEnhancerContainer, read from Base Web's Tag rendered: no $ prop, at every size. */
function startEnhancerProps() {
  const given = SIZES.map((size) => oracle.render({ size, enhancer: true }).seen.find((x) => x.part === 'StartEnhancerContainer').props);
  for (const p of given) {
    const own = Object.keys(p).filter((k) => k.startsWith('$') && p[k] !== undefined);
    if (own.length) throw new Error('StartEnhancerContainer given ' + own.join(', '));
  }
  return {};
}

const PARTS = [
  ...ROOT_GROUPS.map((g, i) => ({
    part: 'Root', type: 'b:TagRoot', axes: g.axes, group: i,
    styled: (t, c) => root(c),
    convert: (s, c) => g.convert(s, c),
  })),
  {
    // tag.js's StartEnhancerContainer: a flex box round the enhancer, centred, its padding after it. tag.js gives it none of
    // its sharedProps, so its $size is its default (small) whatever the tag's: its padding is the same at every size.
    part: 'StartEnhancerContainer', type: 'ContentPresenter', axes: [],
    fixed: { VerticalAlignment: 'Center' },
    styled: () => declarations(styleOf(sc.StartEnhancerContainer, T, startEnhancerProps()), 'StartEnhancerContainer'),
    convert(s) {
      check(s, 'StartEnhancerContainer', ['alignItems', 'display', 'paddingRight']);
      if (s.display !== 'flex' || s.alignItems !== 'center') throw new Error('StartEnhancerContainer box');
      return { Padding: '0,0,' + px(s.paddingRight) + ',0' };
    },
  },
  {
    // tag.js's Text span round its children, any content: a presenter, its text on one line cut with an ellipsis.
    part: 'Text', type: 'ContentPresenter', axes: [AX.maxWidth],
    fixed: { [INHERITED.TextTrimming]: 'CharacterEllipsis', [INHERITED.TextWrapping]: 'NoWrap', VerticalAlignment: 'Center' },
    // tag.js gives it $contentMaxWidth and the title alone.
    styled: (t, c) => declarations(styleOf(sc.Text, T, { $contentMaxWidth: c.maxWidth ? '@bound' : undefined }), 'Text'),
    convert(s) {
      check(s, 'Text', ['overflow', 'whiteSpace', 'textOverflow', 'maxWidth', 'order']);
      if (s.textOverflow !== 'ellipsis' || s.whiteSpace !== 'nowrap' || s.overflow !== 'hidden' || s.order !== 0) throw new Error('Text box');
      // contentMaxWidth, when given (truthy, as `$contentMaxWidth || scale3200` reads it): the Tag's, infinity for Base Web's null.
      return { MaxWidth: s.maxWidth === '@bound' ? '{Binding $parent[b:Tag].ActualContentMaxWidth}' : px(s.maxWidth) };
    },
  },
  {
    // tag.js's Action span: a flex box round the icon, centred in the row, its margin before it.
    part: 'Action', type: 'Border', axes: [AX.size, AX.disabled],
    fixed: { VerticalAlignment: 'Center', Background: 'Transparent' },
    styled: (t, c) => declarations(styleOf(sc.Action, T, props(c)), 'Action'),
    convert(s) {
      const what = 'Action';
      check(s, what, ['alignItems', 'borderBottomRightRadius', 'borderTopRightRadius', 'cursor', 'display', 'marginLeft', 'outline',
        'transitionProperty', 'transitionDuration', 'transitionTimingFunction']);
      if (s.display !== 'flex' || s.alignItems !== 'center') throw new Error(what + ' box');
      // transitionDuration 'background-color' is no time: CSS drops the transition.
      if (s.transitionDuration !== 'background-color') throw new Error(what + ' transition');
      // Its corners at the end, round a transparent box: nothing drawn, so the radius isn't written.
      token(same(s, ['borderBottomRightRadius', 'borderTopRightRadius'], what), what);
      return { Margin: px(s.marginLeft) + ',0,0,0', Cursor: cursor(s.cursor) };
    },
  },
  {
    part: 'ActionIcon', type: 'b:InputIcon', axes: [AX.size],
    fixed: { VerticalAlignment: 'Center', Data: DELETE.data, ViewBox: viewBox },
    styled: (t, c) => svg(ACTION_SIZES[c.size], 'ActionIcon'),
    convert: (s) => ({ Width: s.Width, Height: s.Height }),
  },
];

const DESCRIBE = {
  Root: 'the tag: its colours by kind, hierarchy and disabled; its box and type by size; its margin; its border while it is actionable (custom: while secondary or disabled); its cursor; the overlay under a hovering mouse and while pressed, over its border and content; its ring on keyboard focus.',
  StartEnhancerContainer: 'the start enhancer\'s box, its padding after it.',
  Text: 'the tag\'s label on one line, cut with an ellipsis at its maximum width.',
  Action: 'the remove action\'s box, its margin before it.',
  ActionIcon: 'Base Web\'s delete icon, in tag.js\'s viewBox, sized by the tag\'s size.',
};

/** The custom kind's colour state, as getColorStateFromProps chooses it: the Tag works out its colours from this. */
function checkCustom() {
  // customOnRamp's units by state, as customColorStates reads them: the Tag's own table (Metered.Controls.Tag).
  const states = {
    disabled: ['tagFontDisabledRampUnit', null, 'tagSolidDisabledRampUnit'],
    primary: ['tagSolidFontRampUnit', 'tagSolidRampUnit', null],
    secondary: ['tagOutlinedFontRampUnit', null, 'tagOutlinedRampUnit'],
  };
  // A theme whose ramp units are all different, so that each colour tells which unit it was given.
  const UNITS = { tagFontDisabledRampUnit: '50', tagSolidDisabledRampUnit: '100', tagSolidFontRampUnit: '200', tagSolidRampUnit: '300',
    tagOutlinedFontRampUnit: '500', tagOutlinedRampUnit: '600' };
  const distinct = { ...L, colors: { ...L.colors, ...UNITS } };
  for (const [state, units] of Object.entries(states)) {
    const s = styleOf(sc.Root, distinct, { $kind: 'custom', $color: '#123456', $disabled: state === 'disabled', $hierarchy: state === 'primary' ? 'primary' : 'secondary' });
    const want = units.map((u) => (u === null ? undefined : sc.customOnRamp('#123456', UNITS[u])));
    const got = [s.color, s.backgroundColor, s.borderTopColor];
    for (let i = 0; i < 3; i++) if ((want[i] ?? null) !== (got[i] ?? null)) throw new Error('custom ' + state + ' ' + i + ': ' + got[i] + ' vs ' + want[i]);
  }
}

function file(version) {
  checkGroups();
  checkCustom();
  const themes = [];
  // The Root's groups in one theme: their setters first, then their state styles (disjoint properties, so the order of the
  // groups doesn't matter, and each group's own order is kept).
  const roots = PARTS.filter((p) => p.part === 'Root').map((p) => write(p, p.axes, (styled, t, c) => p.styled(t, c), { layered: true }));
  const rootFixed = Object.entries(ROOT_FIXED).map(([k, v]) => '    <Setter Property="' + k + '" Value="' + v + '" />');
  const plain = [...rootFixed, ...roots.flatMap((x) => x.plain)];
  if (new Set(plain).size !== plain.length) throw new Error('Root: a setter twice');
  themes.push('  <!-- Root: ' + DESCRIBE.Root + ' -->\n  <ControlTheme x:Key="Tag.StyledRoot" TargetType="b:TagRoot">\n'
    + [...plain, ...roots.flatMap((x) => x.blocks)].join('\n') + '\n  </ControlTheme>');
  for (const p of PARTS.filter((x) => x.part !== 'Root')) {
    const { plain: ps, blocks } = write(p, p.axes, (styled, t, c) => p.styled(t, c), { layered: true });
    themes.push('  <!-- ' + p.part + ': ' + DESCRIBE[p.part] + ' -->\n  <ControlTheme x:Key="Tag.Styled' + p.part + '" TargetType="' + p.type + '">\n'
      + [...ps, ...blocks].join('\n') + '\n  </ControlTheme>');
  }
  return '<!--\n  Generated by tools/tokens/gen.js (tools/tokens/tag.js) from baseui ' + version + '\n  (© Uber Technologies, Inc., MIT). Do not edit.\n'
    + '  The themes of Tag\'s parts, Tag.Styled<Part>, from Base Web\'s tag: each part\'s look by the state pseudoclasses the\n'
    + '  Tag mirrors onto it (Metered.Controls.Tag), the colours and radii by token, the lengths read from Base Web\'s own\n'
    + '  style functions, the custom kind\'s colours bound to the Tag\'s, the icon Base Web\'s own (icon/delete.js).\n-->\n'
    + '<ResourceDictionary xmlns="https://github.com/avaloniaui"\n                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"\n                    xmlns:b="https://github.com/wdcossey/Metered">\n'
    + themes.join('\n') + '\n</ResourceDictionary>\n';
}

module.exports = { file, PARTS, ACTION_SIZES, KINDS, SIZES };
