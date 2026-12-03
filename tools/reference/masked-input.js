// The oracle for MaskedInput: what Base Web's own masked input does (baseui/input/masked-input.js), which renders its
// Input's `Input` part through react-input-mask 2.0.4, the version baseui 18.2.0 installs. Read by cases.js, which writes
// tests/Metered.Tests/Reference/masked-input.oracle.json. Its look is Input's (input.js's oracle): masked-input.js has no
// style function of its own.
//
// - What Base Web gives react-input-mask: each case renders Base Web's MaskedInput itself (react-dom/server) with
//   react-input-mask's InputElement's render replaced by one that records the props masked-input.js's MaskOverride gives
//   it: its mask and maskChar (MaskedInput's defaultProps' ' ', merged as `propsOverride.maskChar || maskChar`), and what an
//   `overrides.Input.props` adds (formatChars, alwaysShowMask, beforeMaskedValueChange). Nothing is decided here.
// - What it does: react-input-mask's own InputElement, constructed with those props, driven step by step in Node as React
//   and a browser drive it, over a fake <input>: its value and selection move as the HTML standard moves them (a value set
//   by script that differs puts the caret at its end; selectionStart past selectionEnd moves the end), the browser's own
//   edit (typed text replacing the selection, Backspace and Delete, a paste into the input react-input-mask emptied, a cut)
//   applied before react-input-mask's onChange reads it, as a browser applies it before its input event. Controlled, as
//   Base Web's scenario is (input-mask.scenario.tsx): onChange's value is the next render's `value`, and each event that
//   sets a state (onChange, BaseInput's onFocus and onBlur) is followed by a render and componentDidUpdate, as React
//   batches it. Its frames (requestAnimationFrame: its deferred setSelection, its selection-saving loop) run 16 ms apart on
//   a clock of the oracle's own, which its click's timing reads too.
// - Each step's result is what the input shows and where its selection is, after a frame.
'use strict';

const React = require('react');
const InputElement = require('react-input-mask');
const MaskedInput = require('baseui/input/masked-input').default;
const { THEMES } = require('./oracle');
const { markup: draw } = require('./input');

/** React's warning that a function component's defaultProps will go (MaskedInput has them) is Base Web's, not the case's. */
function markup(element, theme) {
  const error = console.error;
  console.error = (m, ...rest) => { if (!/Support for defaultProps will be removed/.test(String(m))) error(m, ...rest); };
  try {
    return draw(element, theme);
  } finally {
    console.error = error;
  }
}

/** The props of react-input-mask's own that a case's InputElement is given. */
const MASK_PROPS = ['mask', 'maskChar', 'formatChars', 'alwaysShowMask', 'beforeMaskedValueChange', 'value', 'disabled', 'readOnly', 'maxLength'];

/**
 * Renders Base Web's MaskedInput with these props and returns the props masked-input.js's MaskOverride gave react-input-mask:
 * those of react-input-mask's own, and whether each of the others was there.
 */
function given(props) {
  const draw0 = InputElement.prototype.render;
  let seen = null;
  InputElement.prototype.render = function record() { seen = this.props; return null; };
  try {
    markup(React.createElement(MaskedInput, props), THEMES.Light);
  } finally {
    InputElement.prototype.render = draw0;
  }
  if (!seen) throw new Error('MaskedInput rendered no react-input-mask');
  const out = {};
  for (const key of MASK_PROPS) if (key in seen) out[key] = seen[key];
  return out;
}

// The beforeMaskedValueChange functions the cases use, by name. The tests write the same in C#.
const BEFORE = {
  // react-input-mask's README's example (a ZIP code whose dash stays only when typed), reading the old state's value where
  // the README reads its component's state.
  zip(newState, oldState, userInput) {
    let { value, selection } = newState;
    let cursor = selection ? selection.start : null;
    if (value.endsWith('-') && userInput !== '-' && !oldState.value.endsWith('-')) {
      if (cursor === value.length) {
        cursor--;
        selection = { start: cursor, end: cursor };
      }
      value = value.slice(0, -1);
    }
    return { value, selection };
  },
  // Changes nothing: its calls are recorded, to show when react-input-mask calls it and with what.
  log(newState) {
    return { value: newState.value, selection: newState.selection };
  },
  // A unit after the value, with no mask character: the value is longer than the mask (react-input-mask's slices clamp).
  kg(newState) {
    const value = newState.value.replace(/ kg$/, '');
    return { value: value ? `${value} kg` : value, selection: newState.selection };
  },
};

const selectionOf = (s) => (s && s.start !== null && s.start !== undefined ? [s.start, s.end] : null);

/** A fake <input type="text">: its value and selection as the HTML standard moves them. */
function inputNode() {
  let value = '';
  let start = 0;
  let end = 0;
  const node = {
    nodeName: 'INPUT',
    matches: () => false,
    get value() { return value; },
    // The value's setter: a new value puts the caret at its end, unselecting what was selected.
    set value(v) {
      v = String(v);
      if (v === value) return;
      value = v;
      start = end = v.length;
    },
    get selectionStart() { return start; },
    set selectionStart(v) { start = Math.min(Math.max(0, v), value.length); if (end < start) end = start; },
    get selectionEnd() { return end; },
    set selectionEnd(v) { end = Math.min(Math.max(0, v), value.length); if (start > end) start = end; },
    /** The browser's own edit, before its input event: the value and the caret it leaves. */
    edit(v, caret) { value = v; start = end = caret; },
  };
  return node;
}

/** Drives react-input-mask's InputElement through a case's steps. */
function drive(c) {
  const baseProps = { mask: c.mask };
  if ('maskChar' in c) baseProps.maskChar = c.maskChar;
  if ('value' in c) baseProps.value = c.value;
  if (c.disabled) baseProps.disabled = true;
  if (c.readOnly) baseProps.readOnly = true;
  if (c.maxLength) baseProps.maxLength = c.maxLength;
  const inputProps = {};
  if (c.formatChars) inputProps.formatChars = c.formatChars;
  if (c.alwaysShowMask) inputProps.alwaysShowMask = true;
  const calls = [];
  if (c.before) {
    const fn = BEFORE[c.before];
    inputProps.beforeMaskedValueChange = (n, o, userInput, config) => {
      const result = fn(n, o, userInput, config);
      calls.push({
        newValue: n.value, newSelection: selectionOf(n.selection), oldValue: o.value ?? null,
        oldSelection: selectionOf(o.selection), userInput: userInput ?? null,
        config: { mask: config.mask, maskChar: config.maskChar ?? null, permanents: config.permanents, alwaysShowMask: config.alwaysShowMask },
      });
      return result;
    };
  }
  if (Object.keys(inputProps).length) baseProps.overrides = { Input: { props: inputProps } };
  const rendered = given(baseProps);

  // The window, document and clock react-input-mask reads, here alone: the other oracles render with none.
  let now = 0;
  let nextFrame = 1;
  const frames = new Map();
  const listeners = [];
  const saved = { window: global.window, document: global.document, Date: global.Date };
  const RealDate = global.Date;
  global.window = {
    requestAnimationFrame: (cb) => { const id = nextFrame++; frames.set(id, cb); return id; },
    cancelAnimationFrame: (id) => { frames.delete(id); },
  };
  global.document = {
    addEventListener: (type, handler) => listeners.push({ type, handler }),
    removeEventListener: (type, handler) => { const i = listeners.findIndex((l) => l.type === type && l.handler === handler); if (i >= 0) listeners.splice(i, 1); },
  };
  global.Date = class extends RealDate { constructor(...a) { if (a.length) super(...a); else super(now); } };

  /** One frame: the callbacks asked for before it, not those they ask for, nor those cancelled meanwhile. */
  const frame = () => {
    now += 16;
    const due = [...frames.keys()];
    for (const id of due) {
      const cb = frames.get(id);
      if (!cb) continue;
      frames.delete(id);
      cb(now);
    }
  };

  try {
    const node = inputNode();
    let state = { value: rendered.value };
    let rerender = false;
    const props = {
      ...rendered,
      // A parent that keeps what it is given (the scenario's), or one that keeps only its digits (`parent: 'digits'`).
      onChange: () => {
        if ('value' in rendered) state = { value: c.parent === 'digits' ? node.value.replace(/\D/g, '') : node.value };
        rerender = true;
      },
      // BaseInput's onFocus and onBlur, which set its isFocused state.
      onFocus: () => { rerender = true; },
      onBlur: () => { rerender = true; },
    };
    const el = new InputElement(props);
    el.props = props;
    el.getInputDOMNode = () => node;
    el.forceUpdate = () => {};
    // React renders the input with InputElement's value (render's changedProps.value), or an uncontrolled one's own.
    node.value = el.value;
    el.componentDidMount();
    // The calls a step makes: not those of the render that recorded the props, nor the constructor's.
    calls.length = 0;

    /** React's render after a state was set: InputElement's value given to the input, then componentDidUpdate. */
    const update = (next) => {
      el.props = { ...el.props, ...(next ?? {}), ...('value' in rendered ? { value: state.value } : {}) };
      // render's value: InputElement's own while it masks (its maskOptions, before componentDidUpdate parses the new
      // props), the props' otherwise (MaskOverride's input given its value).
      const shown = el.maskOptions.mask ? el.value : el.props.value;
      if ('value' in rendered && node.value !== shown) node.value = shown;
      el.componentDidUpdate();
    };
    const settle = () => {
      if (rerender) { rerender = false; update(); }
    };
    const event = () => ({ defaultPrevented: false, target: node });
    const editable = () => !el.props.disabled && !el.props.readOnly && Boolean(el.maskOptions.mask);
    // The input event: react-input-mask's onChange while it masks, the app's own (MaskOverride's onChange) otherwise.
    const input = (v, caret) => { node.edit(v, caret); if (editable()) el.onChange(event()); else el.props.onChange(event()); settle(); };
    const record = () => ({ value: node.value, selection: [node.selectionStart, node.selectionEnd], focused: el.focused });

    frame();
    const initial = record();
    const results = [];
    for (const step of c.steps) {
      const v = node.value;
      const s = node.selectionStart;
      const e = node.selectionEnd;
      switch (step.op) {
        case 'focus':
          // Chromium selects a text field's whole value when the keyboard focuses it, and restores its selection when a
          // script does (HTMLInputElement::UpdateSelectionOnFocus, kReset and kRestore).
          if (step.how === 'tab' && v.length) { node.selectionStart = 0; node.selectionEnd = v.length; }
          el.onFocus(event());
          settle();
          break;
        case 'click': {
          if (el.focused) { node.selectionStart = node.selectionEnd = step.at; break; }
          if (editable()) el.onMouseDown({ clientX: 0, clientY: 0 });
          // The press focuses the input, then puts the caret where it is (Chromium's mouse press: focus, then selection).
          el.onFocus(event());
          settle();
          node.selectionStart = node.selectionEnd = step.at;
          for (let t = 0; t < (step.hold ?? 0); t += 16) frame();
          now += (step.hold ?? 0) % 16;
          for (const l of listeners.filter((x) => x.type === 'mouseup')) l.handler({ clientX: 0, clientY: 0 });
          break;
        }
        case 'blur':
          el.onBlur(event());
          settle();
          break;
        case 'select':
          node.selectionStart = step.start;
          node.selectionEnd = step.end;
          break;
        case 'type':
          // A keystroke a character, a frame apart.
          for (let i = 0; i < step.text.length; i++) {
            if (i) frame();
            if (el.props.readOnly || el.props.disabled) continue;
            const a = node.selectionStart;
            const b = node.selectionEnd;
            const w = node.value;
            // The HTML standard's maxlength: an insertion that would pass it is cut, here to nothing, and no input event.
            if (el.props.maxLength && w.length - (b - a) + 1 > el.props.maxLength) continue;
            input(w.slice(0, a) + step.text[i] + w.slice(b), a + 1);
          }
          break;
        case 'backspace':
          if (el.props.readOnly || el.props.disabled) break;
          // Nothing deleted, no input event.
          if (s !== e) input(v.slice(0, s) + v.slice(e), s);
          else if (s > 0) input(v.slice(0, s - 1) + v.slice(s), s - 1);
          break;
        case 'delete':
          if (el.props.readOnly || el.props.disabled) break;
          if (s !== e) input(v.slice(0, s) + v.slice(e), s);
          else if (s < v.length) input(v.slice(0, s) + v.slice(s + 1), s);
          break;
        case 'cut':
          if (s !== e) input(v.slice(0, s) + v.slice(e), s);
          break;
        case 'paste': {
          if (el.props.readOnly || el.props.disabled) break;
          // react-input-mask's onPaste empties the input; the browser then inserts the text into it.
          if (editable()) el.onPaste(event());
          const w = node.value;
          const a = node.selectionStart;
          const b = node.selectionEnd;
          input(w.slice(0, a) + step.text + w.slice(b), a + step.text.length);
          break;
        }
        case 'clear':
          // base-input.js's clearValue: the input's value set to '' by its native setter, then an input event. The clear
          // icon's press focuses the icon first (tabIndex 0), and its click focuses the input again after.
          if (step.how === 'icon' && el.focused) { el.onBlur(event()); settle(); }
          node.value = '';
          if (editable()) el.onChange(event()); else el.props.onChange(event());
          settle();
          if (step.how === 'icon') { el.onFocus(event()); settle(); }
          break;
        case 'value':
          state = { value: step.value };
          update();
          break;
        case 'mask':
          update({ mask: step.mask });
          break;
        default:
          throw new Error(`unknown step ${step.op}`);
      }
      frame();
      results.push(record());
    }
    // react-input-mask keeps its own value only while it masks.
    if (el.maskOptions.mask && el.value !== node.value) throw new Error(`${c.name}: InputElement's value ${el.value} isn't the input's ${node.value}`);
    return { given: named(rendered, c), initial, results, calls };
  } finally {
    global.window = saved.window;
    global.document = saved.document;
    global.Date = saved.Date;
    if (saved.window === undefined) delete global.window;
    if (saved.document === undefined) delete global.document;
  }
}

const PHONE = '(999) 999-9999';
const DATE = '9999/99/99';

/**
 * The cases: a mask and its props, then steps. Each case is replayed on Metered's MaskedInput with real keys, its value
 * and selection compared after each step.
 */
const CASES = [
  // Base Web's scenario (input-mask.scenario.tsx): a date, its value given.
  { name: 'scenario', mask: DATE, value: '20000101', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 9, end: 9 }, { op: 'backspace' }, { op: 'type', text: '5' },
    { op: 'select', start: 4, end: 4 }, { op: 'backspace' }, { op: 'type', text: '7' }, { op: 'blur' }] },
  // The docs' example: a phone number, Base Web's maskChar ' ', typed from empty.
  { name: 'phone-typed', mask: PHONE, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '4155550123' }, { op: 'type', text: '9' }, { op: 'blur' }] },
  { name: 'phone-letters-rejected', mask: PHONE, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: 'a1b2 c3' }, { op: 'type', text: '(' }, { op: 'type', text: ')' }] },
  { name: 'phone-blur-empty', mask: PHONE, value: '', steps: [
    { op: 'focus', how: 'tab' }, { op: 'blur' }, { op: 'focus', how: 'script' }, { op: 'type', text: '1' }, { op: 'backspace' },
    { op: 'blur' }] },
  // Typing over the literals: the caret skips them, a literal typed where it stands is taken.
  { name: 'phone-literals-typed', mask: PHONE, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '(415) 555-0123' }] },
  { name: 'phone-backspace-middle', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 6, end: 6 }, { op: 'backspace' }, { op: 'backspace' },
    { op: 'backspace' }, { op: 'type', text: '9' }, { op: 'select', start: 1, end: 1 }, { op: 'backspace' }] },
  { name: 'phone-delete-middle', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 4, end: 4 }, { op: 'delete' }, { op: 'delete' }, { op: 'delete' },
    { op: 'select', start: 13, end: 13 }, { op: 'delete' }, { op: 'select', start: 14, end: 14 }, { op: 'delete' }] },
  // A parent that keeps only the digits of the value it is given: each render formats them again.
  { name: 'parent-digits-typed', mask: PHONE, value: '', parent: 'digits', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '4155' }, { op: 'backspace' }, { op: 'blur' }] },
  { name: 'parent-digits-delete', mask: PHONE, value: '4155550123', parent: 'digits', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 4, end: 4 }, { op: 'delete' }, { op: 'select', start: 9, end: 9 },
    { op: 'backspace' }] },
  { name: 'phone-selection-replaced', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 1, end: 4 }, { op: 'type', text: '6' }, { op: 'select', start: 6, end: 14 },
    { op: 'type', text: '78' }, { op: 'select', start: 0, end: 14 }, { op: 'backspace' }] },
  { name: 'phone-selection-deleted', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 2, end: 11 }, { op: 'delete' }, { op: 'select', start: 0, end: 14 },
    { op: 'delete' }] },
  { name: 'phone-paste', mask: PHONE, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'paste', text: '415-555-0123' }, { op: 'blur' }] },
  { name: 'phone-paste-middle', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 6, end: 6 }, { op: 'paste', text: '99' }, { op: 'select', start: 1, end: 9 },
    { op: 'paste', text: 'x7y8' }, { op: 'select', start: 13, end: 13 }, { op: 'paste', text: '123' }] },
  { name: 'phone-cut', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 1, end: 5 }, { op: 'cut' }, { op: 'type', text: '2' }] },
  // The focus: by Tab (its whole value selected), by script, by a quick click and a slow one.
  { name: 'phone-focus-tab-filled', mask: PHONE, value: '4155550123', steps: [{ op: 'focus', how: 'tab' }, { op: 'type', text: '7' }] },
  { name: 'phone-focus-tab-part', mask: PHONE, value: '415', steps: [{ op: 'focus', how: 'tab' }, { op: 'type', text: '7' }] },
  { name: 'phone-click-quick', mask: PHONE, value: '415', steps: [{ op: 'click', at: 12, hold: 100 }, { op: 'type', text: '5' }] },
  { name: 'phone-click-slow', mask: PHONE, value: '415', steps: [{ op: 'click', at: 12, hold: 400 }, { op: 'type', text: '5' }] },
  { name: 'phone-click-filled', mask: PHONE, value: '4155550123', steps: [{ op: 'click', at: 7, hold: 100 }, { op: 'type', text: '5' }] },
  { name: 'phone-click-filled-slow', mask: PHONE, value: '4155550123', steps: [{ op: 'click', at: 3, hold: 400 }] },
  { name: 'phone-click-empty', mask: PHONE, value: '', steps: [{ op: 'click', at: 10, hold: 100 }, { op: 'type', text: '5' }] },
  // The clear icon and Escape: an input event with an empty value.
  { name: 'phone-clear-escape', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 5, end: 5 }, { op: 'clear', how: 'escape' }, { op: 'type', text: '1' },
    { op: 'select', start: 14, end: 14 }, { op: 'clear', how: 'escape' }, { op: 'blur' }] },
  { name: 'phone-clear-icon', mask: PHONE, value: '4155550123', steps: [
    { op: 'clear', how: 'icon' }, { op: 'type', text: '2' }, { op: 'blur' }, { op: 'clear', how: 'icon' }, { op: 'blur' }] },
  // The app's value, and a new mask.
  { name: 'phone-value-set', mask: PHONE, value: '', steps: [
    { op: 'value', value: '4155550123' }, { op: 'value', value: '41a' }, { op: 'focus', how: 'script' }, { op: 'value', value: '' },
    { op: 'blur' }, { op: 'value', value: '' }] },
  { name: 'mask-changed', mask: PHONE, value: '4155550123', steps: [
    { op: 'mask', mask: DATE }, { op: 'focus', how: 'script' }, { op: 'mask', mask: '999-999' }, { op: 'type', text: '8' },
    { op: 'mask', mask: '' }, { op: 'type', text: 'x' }, { op: 'mask', mask: PHONE }] },
  // A new mask whose filled length falls short of the caret, inside the value: the caret moved back to it.
  { name: 'mask-changed-caret', mask: PHONE, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'mask', mask: '9999 9999 9999' }, { op: 'type', text: '7' }] },
  // react-input-mask's own default maskChar is never Base Web's: '_' given, a custom one, null (none).
  { name: 'maskchar-underscore', mask: PHONE, maskChar: '_', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '415' }, { op: 'select', start: 2, end: 2 }, { op: 'backspace' }, { op: 'blur' }] },
  { name: 'maskchar-custom', mask: '+1 (999) 999 99 99', maskChar: '#', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '1#2' }, { op: 'paste', text: '345' }, { op: 'select', start: 5, end: 8 },
    { op: 'delete' }] },
  { name: 'maskchar-empty-string', mask: DATE, maskChar: '', value: '', steps: [{ op: 'focus', how: 'script' }, { op: 'type', text: '20' }] },
  { name: 'maskchar-null', mask: PHONE, maskChar: null, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '4155' }, { op: 'backspace' }, { op: 'backspace' }, { op: 'type', text: '9' },
    { op: 'select', start: 2, end: 2 }, { op: 'type', text: '7' }, { op: 'select', start: 1, end: 3 }, { op: 'delete' }, { op: 'blur' }] },
  { name: 'maskchar-null-filled', mask: PHONE, maskChar: null, value: '4155550123', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 7, end: 7 }, { op: 'backspace' }, { op: 'type', text: '8' },
    { op: 'select', start: 0, end: 0 }, { op: 'type', text: '2' }, { op: 'select', start: 13, end: 13 }, { op: 'delete' }] },
  // No mask character and a mask that ends in a literal: the filled length stops before it.
  { name: 'maskchar-null-mask-changed', mask: '9999', maskChar: null, value: '1234', steps: [
    { op: 'focus', how: 'script' }, { op: 'mask', mask: '999)' }, { op: 'backspace' }] },
  { name: 'maskchar-null-paste', mask: '+7 (999) 999-99-99', maskChar: null, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'paste', text: '9161234567' }, { op: 'select', start: 4, end: 4 }, { op: 'paste', text: '8' }] },
  // The rules: a, *, escaped literals, a prefix.
  { name: 'letters', mask: 'aaa-999', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: 'ab1c2d34' }, { op: 'select', start: 1, end: 1 }, { op: 'type', text: '9Z' }] },
  { name: 'alphanumeric', mask: '****-****', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: 'a1-B2_c3D4e' }, { op: 'select', start: 3, end: 6 }, { op: 'backspace' }] },
  { name: 'escaped-literals', mask: '\\9\\a-99', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '12' }, { op: 'select', start: 0, end: 0 }, { op: 'type', text: '9a3' },
    { op: 'blur' }] },
  { name: 'prefix', mask: 'ID: 999', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'select', start: 0, end: 0 }, { op: 'type', text: '1' }, { op: 'select', start: 1, end: 1 },
    { op: 'backspace' }, { op: 'type', text: 'ID: 23' }, { op: 'select', start: 0, end: 7 }, { op: 'delete' }] },
  { name: 'card', mask: '9999 9999 9999 9999', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'paste', text: '4242 4242 4242 4242' }, { op: 'select', start: 4, end: 4 }, { op: 'delete' },
    { op: 'backspace' }] },
  // A rule of its own (formatChars), alwaysShowMask.
  { name: 'format-chars', mask: '#H:M9', formatChars: { '#': '[0-2]', H: '[0-9]', M: '[0-5]', 9: '[0-9]' }, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '3' }, { op: 'type', text: '27' }, { op: 'type', text: '9' }, { op: 'type', text: '59' }] },
  { name: 'always-show-mask', mask: PHONE, maskChar: '_', alwaysShowMask: true, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '1' }, { op: 'backspace' }, { op: 'blur' }, { op: 'value', value: '' },
    { op: 'clear', how: 'icon' }, { op: 'blur' }] },
  { name: 'always-show-mask-default-char', mask: DATE, alwaysShowMask: true, value: '19991231', steps: [
    { op: 'focus', how: 'tab' }, { op: 'delete' }, { op: 'blur' }] },
  // beforeMaskedValueChange: react-input-mask's README's ZIP code, and its calls.
  { name: 'before-zip', mask: '99999-9999', maskChar: null, before: 'zip', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '94103' }, { op: 'type', text: '-' }, { op: 'type', text: '12' },
    { op: 'backspace' }, { op: 'backspace' }, { op: 'backspace' }] },
  { name: 'before-kg', mask: '999', maskChar: null, before: 'kg', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '12' }, { op: 'select', start: 5, end: 5 }, { op: 'backspace' },
    { op: 'type', text: '7' }] },
  // No mask: react-input-mask leaves the input to the browser.
  { name: 'no-mask', mask: '', value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: 'ab1 (' }, { op: 'backspace' }, { op: 'blur' }] },
  { name: 'before-calls', mask: '99-99', maskChar: '_', before: 'log', value: '1', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '2' }, { op: 'paste', text: '34' }, { op: 'select', start: 1, end: 1 },
    { op: 'backspace' }, { op: 'value', value: '9' }, { op: 'blur' }, { op: 'focus', how: 'script' }, { op: 'select', start: 0, end: 5 },
    { op: 'delete' }, { op: 'blur' }] },
  // Read-only: the empty mask on focus, no edit.
  // maxlength the mask's length: a full value takes no typed character, as a browser cuts the insertion.
  { name: 'maxlength', mask: PHONE, maxLength: 14, value: '', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '4' }, { op: 'select', start: 1, end: 2 }, { op: 'type', text: '4' }] },
  { name: 'read-only', mask: PHONE, readOnly: true, value: '415', steps: [
    { op: 'focus', how: 'script' }, { op: 'type', text: '5' }, { op: 'backspace' }, { op: 'blur' }] },
  { name: 'read-only-empty', mask: PHONE, readOnly: true, value: '', steps: [{ op: 'focus', how: 'script' }, { op: 'blur' }] },
];

function oracle(version) {
  return {
    baseui: version,
    reactInputMask: require('react-input-mask/package.json').version,
    defaults: named(given({}), {}),
    cases: CASES.map((c) => ({ ...c, ...drive(c) })),
  };
}

/** What MaskedInput gave react-input-mask, its function by the case's name for it. */
function named(props, c) {
  const out = { ...props };
  if (typeof out.beforeMaskedValueChange === 'function') out.beforeMaskedValueChange = c.before;
  if (!('maskChar' in out)) out.maskChar = 'undefined';
  return out;
}

module.exports = { oracle, given, drive, CASES };
