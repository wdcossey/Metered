// The oracle for PhoneInput: what Base Web's own phone input gives (baseui/phone-input), for the cases the tests build, in
// Avalonia's units. Kept apart from tools/tokens/phone-input.js, which writes the themes, the country table and the
// flags: the tests compare one with the other. Read by cases.js, which writes
// tests/Metered.Tests/Reference/phone-input.oracle.json.
//
// - What it renders: each case renders Base Web's PhoneInput itself (react-dom/server). Its own parts (Root, DialCode,
//   FlagContainer and the dropdown's three columns) are overridden by a component that records the props
//   phone-input-lite.js and base-country-picker.js give it and renders its children. Its Input and its CountrySelect
//   are overridden by a component that records the props they are given, the overrides merged as Base Web merges them
//   among them, and renders Base Web's own Input and SingleSelect with every part of theirs recorded the same way,
//   keeping the component each part would have been. The dropdown is the select's popover's content, called and
//   rendered as the popover renders it once open, its menu Base Web's own StatefulMenu. Each part's declarations are its
//   component's own style functions (withStyle's included) with the override's style merged over, for the props it was
//   given: which parts render, in what order, their text, ARIA and every declaration are Base Web's, with nothing
//   decided here.
// - The countries are phone-input/constants.js's COUNTRIES, in order; the flags, the ISO codes phone-input/flags exports.
// - Where a browser draws the flag emoji (flagLayout): phone-input-flag.js's measurement in headless Chromium,
//   phone-input-flag.g.json, checked against the fonts it was made with.
'use strict';

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const React = require('react');
const { PhoneInput, PhoneInputLite, COUNTRIES, SIZE, DEFAULT_MAX_DROPDOWN_HEIGHT, DEFAULT_MAX_DROPDOWN_WIDTH } = require('baseui/phone-input');
const defaultProps = require('baseui/phone-input/default-props').default;
const flags = require('baseui/phone-input/flags');
const psc = require('baseui/phone-input/styled-components');
const { default: Flag, StyledFlag } = require('baseui/phone-input/flag');
const { iso2FlagEmoji } = require('baseui/phone-input/utils');
const { Input } = require('baseui/input');
const isc = require('baseui/input/styled-components');
const { SingleSelect } = require('baseui/select');
const ssc = require('baseui/select/styled-components');
const { StatefulMenu } = require('baseui/menu');
const msc = require('baseui/menu/styled-components');
const css = require('./css');
const { THEMES } = require('./oracle');
const { markup: draw } = require('./input');

/** React's warning that a function component's defaultProps will go is Base Web's, not the case's. */
function markup(element, theme) {
  const error = console.error;
  console.error = (m, ...rest) => { if (!/Support for defaultProps will be removed|Each child in a list/.test(String(m))) error(m, ...rest); };
  try {
    return draw(element, theme);
  } finally {
    console.error = error;
  }
}

/** The PhoneInput's own parts this oracle records, and the component each is by default. */
const OWN = {
  Root: psc.StyledPhoneInputRoot,
  DialCode: psc.StyledDialCode,
  FlagContainer: psc.StyledFlagContainer,
  CountrySelectDropdownFlagColumn: psc.StyledCountrySelectDropdownFlagColumn,
  CountrySelectDropdownNameColumn: psc.StyledCountrySelectDropdownNameColumn,
  CountrySelectDropdownDialcodeColumn: psc.StyledCountrySelectDropdownDialcodeColumn,
};

/** Base Web's Input's parts (input.js, base-input.js) and their own components. */
const INPUT = {
  Root: isc.Root, StartEnhancer: isc.StartEnhancer, InputContainer: isc.InputContainer, Before: null, Input: isc.Input,
  ClearIconContainer: isc.ClearIconContainer, ClearIcon: null, MaskToggleButton: null, After: null, EndEnhancer: isc.EndEnhancer,
};

/** Base Web's Select's parts (select-component.js, dropdown.js) and their own components. */
const SELECT = {
  Popover: null, Root: ssc.StyledRoot, ControlContainer: ssc.StyledControlContainer, ValueContainer: ssc.StyledValueContainer,
  SingleValue: ssc.StyledSingleValue, InputContainer: ssc.StyledInputContainer, Input: ssc.StyledInput, Placeholder: ssc.StyledPlaceholder,
  IconsContainer: ssc.StyledIconsContainer, SelectArrow: null, ClearIcon: null, LoadingIndicator: null,
  DropdownContainer: ssc.StyledDropdownContainer, Dropdown: ssc.StyledDropdown, DropdownListItem: ssc.StyledDropdownListItem,
  OptionContent: ssc.StyledOptionContent, StatefulMenu: null,
};

/**
 * The style function a component draws with: a styled component's own; base-country-picker.js's DropdownListItem, a wrapper
 * round StyledCountrySelectDropdownListItem, its element's.
 */
function styledOf(component, fallback) {
  if (component && component.__STYLETRON__) return component;
  if (component && component.displayName === 'DropdownListItem') return psc.StyledCountrySelectDropdownListItemElement;
  return fallback && fallback.__STYLETRON__ ? fallback : null;
}

/** A styled component's style for its props, an override's $style merged over (Base Web's mergeOverride of style). */
function styleOf(styled, theme, props) {
  if (!styled) return {};
  const s = styled.__STYLETRON__;
  let style = s.reducers.reduceRight((acc, r) => r.reducer(acc, { $theme: theme, ...props }), s.getInitialStyle());
  const extra = typeof props.$style === 'function' ? props.$style({ $theme: theme, ...props }) : props.$style;
  if (extra) style = merge(style, extra);
  return style;
}
const merge = (a, b) => {
  const out = { ...a };
  for (const [k, v] of Object.entries(b)) out[k] = v && typeof v === 'object' && a[k] && typeof a[k] === 'object' ? merge(a[k], v) : v;
  return out;
};
const flat = (s) => Object.fromEntries(Object.entries(s).filter(([, v]) => v === null || typeof v !== 'object'));

/** The text of a part's children: a string, a fragment's, an element's. */
function text(children) {
  if (children === undefined || children === null || typeof children === 'boolean') return '';
  if (typeof children === 'string' || typeof children === 'number') return String(children);
  if (Array.isArray(children)) return children.map(text).join('');
  if (children.type === React.Fragment) return text(children.props.children);
  return text(children.props?.children);
}

/**
 * Overrides with each part's component a recorder: it records the part's name, its props and the component it would have
 * been (the override's, or the part's own), and renders the original, or a div round its children where that is a
 * styled component (its children are what matter) or there is none.
 */
function recorded(seen, prefix, overrides, defaults, extra = {}) {
  const out = { ...overrides };
  for (const name of Object.keys(defaults)) {
    const o = overrides?.[name] || {};
    const original = o.component || defaults[name];
    // eslint-disable-next-line react/display-name
    const component = React.forwardRef((p, ref) => {
      // mergeOverrides (helpers/overrides.js) calls a component override with no props to see whether it is a style
      // function: that call is no render.
      if (p === undefined) return null;
      seen.push({ part: prefix + name, props: p, styled: styledOf(original, defaults[name]), original });
      void ref;
      if (extra[name]) return extra[name](p, original);
      if (original && !original.__STYLETRON__ && original.displayName !== 'DropdownListItem') return React.createElement(original, p);
      return React.createElement('div', null, p.children);
    });
    out[name] = { ...o, component };
  }
  return out;
}

/**
 * Renders Base Web's PhoneInput with these props: every part it rendered, in order ({ part, props, styled }), the
 * dropdown's after it (from the popover's content, as the popover renders it once open). The Input's parts are
 * `Input.<Part>`, the select's `CountrySelect.<Part>`.
 */
function render(props, theme = THEMES.Light) {
  const seen = [];
  const select = { current: null };
  const own = recorded(seen, '', props.overrides || {}, OWN);
  const overrides = {
    ...own,
    // eslint-disable-next-line react/display-name
    Input: { component: React.forwardRef((p, ref) => {
      void ref;
      seen.push({ part: 'Input', props: p });
      return React.createElement(Input, { ...p, overrides: recorded(seen, 'Input.', p.overrides, INPUT) });
    }) },
    // eslint-disable-next-line react/display-name
    CountrySelect: { component: React.forwardRef((p, ref) => {
      void ref;
      const entry = { part: 'CountrySelect', props: p };
      seen.push(entry);
      select.current = entry;
      const o = recorded(seen, 'CountrySelect.', p.overrides, SELECT, {
        // The menu: Base Web's own, its parts recorded (its List the select's Dropdown, its ListItem the DropdownListItem).
        StatefulMenu: (mp) => React.createElement(StatefulMenu, mp),
        // The popover renders its anchor; its content is rendered below, as it is once open.
        Popover: (pp) => React.createElement('div', null, pp.children),
      });
      return React.createElement(SingleSelect, { ...p, overrides: o });
    }) },
  };
  markup(React.createElement(props.countries ? PhoneInputLite : PhoneInput, { ...props, overrides }), theme);
  if (props.dropdown) {
    const popover = seen.find((x) => x.part === 'CountrySelect.Popover');
    markup(popover.props.content(), theme);
  }
  return seen;
}

/** A part's declarations, flat, for the props it was given. */
const decl = (x, theme = THEMES.Light) => flat(styleOf(x.styled, theme, x.props));
const px = (v) => (v === undefined || v === null || v === 'auto' ? v ?? null : css.px(v));
// A side's length; CSS's auto (the dial code column's margin) as null.
const sides = (s, prefix) => ['Left', 'Top', 'Right', 'Bottom'].map((k) => (s[prefix + k] === 'auto' ? null : css.px(s[prefix + k] ?? 0)));

/** The declarations the tests read of each part, by name. */
function partStyle(x) {
  const s = decl(x);
  const box = { display: s.display ?? null, alignItems: s.alignItems ?? null, margin: sides(s, 'margin'), padding: sides(s, 'padding') };
  switch (x.part) {
    case 'Root': return { display: s.display ?? null };
    case 'DialCode': return { ...box, text: text(x.props.children) };
    case 'FlagContainer': return { fontSize: css.px(s.fontSize), margin: sides(s, 'margin'), size: x.props.$size ?? null, iso: x.props.$iso, dataIso: x.props['data-iso'], text: text(x.props.children) };
    case 'CountrySelectDropdownFlagColumn': return box;
    case 'CountrySelectDropdownNameColumn': return { ...box, text: text(x.props.children) };
    case 'CountrySelectDropdownDialcodeColumn': return { ...box, marginLeftAuto: s.marginLeft === 'auto', text: text(x.props.children) };
    case 'CountrySelect.Root': return { width: s.width ?? null, display: s.display ?? null, margin: sides(s, 'margin') };
    case 'CountrySelect.ControlContainer': return { padding: sides(s, 'padding') };
    case 'CountrySelect.Input': return { width: px(s.width) };
    case 'CountrySelect.IconsContainer': return { padding: sides(s, 'padding') };
    case 'CountrySelect.SingleValue': return { display: s.display ?? null, alignItems: s.alignItems ?? null };
    case 'CountrySelect.DropdownContainer': return { width: s.width ?? null, maxWidth: s.maxWidth ?? null };
    case 'CountrySelect.Dropdown': return { maxHeight: s.maxHeight ?? null, padding: sides(s, 'padding'), height: s.height ?? null };
    case 'CountrySelect.DropdownListItem': return { ...box, height: px(s.height), iso: x.props.item?.id ?? null, role: x.props.role ?? null, highlighted: !!x.props.$isHighlighted };
    case 'CountrySelect.OptionContent': return { component: x.original?.name || x.original?.displayName || null };
    case 'Input.Input': return { padding: sides(s, 'padding') };
    default: return null;
  }
}

/** The cases whose parts the tests check: Base Web's scenarios (phone-input.scenario.tsx, its sizes and states). */
const CASES = [
  ...['mini', 'compact', 'default', 'large'].map((size) => ({ case: size, size })),
  { case: 'positive', positive: true },
  { case: 'error', error: true },
  { case: 'disabled', disabled: true },
  { case: 'a country and a text', country: 'GB', text: '7700 900123' },
  { case: 'a placeholder, required, not clearable', placeholder: '(201) 555-0123', required: true, clearable: false },
  { case: 'named', 'aria-label': 'Mobile', id: 'phone', name: 'tel' },
  { case: 'the dropdown', dropdown: true },
  { case: 'the dropdown, large, a country', dropdown: true, size: 'large', country: 'ZW' },
  { case: 'the dropdown, mapIsoToLabel', dropdown: true, mapIsoToLabel: 'emoji' },
  // phone-input-lite.scenario.tsx: PhoneInputLite with seven countries, Afghanistan chosen.
  { case: 'PhoneInputLite, seven countries', dropdown: true, country: 'AF', countries: ['AF', 'AL', 'DZ', 'AS', 'AD', 'AO', 'AI'] },
  { case: 'the dropdown, a max height and width', dropdown: true, maxDropdownHeight: '100px', maxDropdownWidth: '250px' },
];

/** The options of a dropdown the oracle keeps: the first three, the highlighted one, the last. */
function kept(items, country) {
  const at = items.findIndex((x) => x.iso === country);
  return [...new Set([0, 1, 2, at, items.length - 1])].filter((i) => i >= 0).sort((a, b) => a - b);
}

function caseOf(c) {
  const p = { overrides: {} };
  for (const k of ['size', 'positive', 'error', 'disabled', 'text', 'placeholder', 'required', 'clearable', 'aria-label', 'id', 'name',
    'maxDropdownHeight', 'maxDropdownWidth', 'dropdown']) if (c[k] !== undefined) p[k] = c[k];
  if (c.country) p.country = COUNTRIES[c.country];
  if (c.countries) p.countries = Object.fromEntries(c.countries.map((id) => [id, COUNTRIES[id]]));
  if (c.mapIsoToLabel === 'emoji') p.mapIsoToLabel = (iso) => iso2FlagEmoji(iso);
  const seen = render(p);
  const country = (c.country && COUNTRIES[c.country]) || defaultProps.country;

  const input = seen.find((x) => x.part === 'Input').props;
  const sel = seen.find((x) => x.part === 'CountrySelect').props;
  const pop = seen.find((x) => x.part === 'CountrySelect.Popover').props;
  const menu = seen.find((x) => x.part === 'CountrySelect.StatefulMenu')?.props;

  // The parts in the anchor, in order (the dropdown's apart); the select's and the input's own that this oracle names.
  const dropdownStart = seen.findIndex((x) => x.part === 'CountrySelect.DropdownContainer');
  const anchor = dropdownStart === -1 ? seen : seen.slice(0, dropdownStart);
  const styles = {};
  for (const x of anchor) {
    const s = partStyle(x);
    if (s && !(x.part in styles)) styles[x.part] = s;
  }

  const out = {
    ...c,
    country: country.id,
    parts: anchor.map((x) => x.part),
    styles,
    input: {
      ariaLabel: input['aria-label'] ?? null, autoComplete: input.autoComplete, inputMode: input.inputMode, type: input.type,
      value: input.value, clearable: !!input.clearable, placeholder: input.placeholder ?? null, size: input.size, error: !!input.error,
      positive: !!input.positive, disabled: !!input.disabled, required: !!input.required, id: input.id ?? null, name: input.name ?? null,
    },
    select: {
      ariaLabel: sel['aria-label'], clearable: sel.clearable, searchable: sel.searchable ?? null, size: sel.size, error: !!sel.error,
      positive: !!sel.positive, required: !!sel.required, disabled: !!sel.disabled, value: sel.value.map((v) => v.id),
      options: sel.options.length, maxDropdownHeight: sel.maxDropdownHeight,
    },
    popover: { placement: pop.placement, focusLock: pop.focusLock },
  };

  if (c.dropdown) {
    const dropdown = seen.slice(dropdownStart);
    const items = [];
    for (const x of dropdown) {
      if (x.part === 'CountrySelect.DropdownListItem') items.push({ iso: x.props.item.id, parts: [] });
      if (items.length) items[items.length - 1].parts.push(x);
    }
    out.menu = { highlightedIndex: menu.initialState.highlightedIndex, isFocused: menu.initialState.isFocused, items: items.length };
    out.dropdown = {
      container: partStyle(dropdown.find((x) => x.part === 'CountrySelect.DropdownContainer')),
      list: partStyle(dropdown.find((x) => x.part === 'CountrySelect.Dropdown')),
      options: kept(items, country.id).map((i) => ({
        index: i,
        parts: items[i].parts.map((x) => x.part),
        styles: Object.fromEntries(items[i].parts.map((x) => [x.part, partStyle(x)]).filter(([, s]) => s)),
      })),
    };
  }
  return out;
}

/**
 * Where a browser draws the flag emoji and how much of it shows (#245): phone-input-flag.js's measurement of Base Web's
 * PhoneInput in headless Chromium with Metered's fonts (phone-input-flag.g.json), checked against the fonts it was made with.
 */
function flagLayout() {
  const file = path.join(__dirname, 'phone-input-flag.g.json');
  const g = JSON.parse(fs.readFileSync(file, 'utf8'));
  for (const { file: font, sha256 } of Object.values(g.fonts)) {
    const now = crypto.createHash('sha256').update(fs.readFileSync(path.join(__dirname, '../..', font))).digest('hex');
    if (now !== sha256) throw new Error(`phone-input-flag.g.json is stale (${font} changed): run node tools/reference/phone-input-flag.js --write`);
  }
  if (g.baseui !== require('baseui/package.json').version) throw new Error('phone-input-flag.g.json is stale (baseui changed): run node tools/reference/phone-input-flag.js --write');
  return { chromium: g.chromium, country: g.country, value: g.value, option: g.option, tall: g.tall };
}

function oracle(version) {
  const cases = CASES.map(caseOf);
  return {
    baseui: version,
    defaults: {
      ariaLabel: defaultProps['aria-label'], clearable: defaultProps.clearable, country: defaultProps.country,
      maxDropdownHeight: DEFAULT_MAX_DROPDOWN_HEIGHT, maxDropdownWidth: DEFAULT_MAX_DROPDOWN_WIDTH, size: defaultProps.size,
      text: defaultProps.text, sizes: Object.values(SIZE),
    },
    countries: Object.values(COUNTRIES).map((c) => ({ id: c.id, label: c.label, dialCode: c.dialCode, emoji: iso2FlagEmoji(c.id) })),
    flags: Object.keys(flags).filter((k) => /^Flag[A-Z]{2}$/.test(k)).map((k) => k.slice(4)).sort(),
    styledFlag: Object.fromEntries(Object.values(SIZE).map((size) => [size, css.px(flat(styleOf(StyledFlag, THEMES.Light, { $size: size })).width)])),
    // Base Web's Flag rendered with no width: its <img>'s width, its alt.
    flag: (() => {
      const html = markup(React.createElement(Flag, { iso: 'GB' }), THEMES.Light);
      return { width: css.px(html.match(/width="([^"]+)"/)[1]), alt: html.match(/alt="([^"]+)"/)[1] };
    })(),
    flagLayout: flagLayout(),
    cases,
  };
}

module.exports = { oracle, render, styleOf };
