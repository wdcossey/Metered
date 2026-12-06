// The oracle for ProgressBarRounded: what Base Web's own rounded progress bar gives (baseui/progress-bar,
// progressbar-rounded.js), for the cases the tests build, in Avalonia's units.
//
// - What it renders (sizes, colours, values): Base Web's ProgressBarRounded itself rendered (react-dom/server) with every
//   part overridden by a component that records the props progressbar-rounded.js gives it, then each part's own style
//   function evaluated with those props, and the attributes its wrappers add (the viewBox, the path's `d`) read from the
//   element each wrapper renders. The percentage, the accessible name and the ARIA values are Base Web's, with nothing
//   computed here.
// - Its motion: Base Web's own ProgressBarRounded function run frame by frame in Node under a small hooks renderer
//   (`drive`): its useState, useRef, useMemo and useEffect, its effects run after each commit as React runs them, and
//   window.requestAnimationFrame a fake that calls each frame's callbacks with that frame's time, 16 ms apart, the
//   test clock's frame (tests/Metered.Tests/Harness/Scene.cs). The progress it draws, `$pathProgress`, after each frame,
//   for sequences of changes.
// - The paths as a browser measures them: progress-bar-rounded-chromium.js's getTotalLength() and points along each
//   path in headless Chromium (progress-bar-rounded.g.json), checked against the paths Base Web gives here.
//
// Kept apart from tools/tokens/progress-bar-rounded.js, which writes the themes: the tests compare one with the other.
// Read by cases.js, which writes tests/Metered.Tests/Reference/progress-bar-rounded.oracle.json.
'use strict';

const fs = require('fs');
const path = require('path');
const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider } = require('baseui');
const { ProgressBarRounded, SIZE } = require('baseui/progress-bar');
const pb = require('baseui/progress-bar/styled-components');
const css = require('./css');
const { THEMES, evaluate } = require('./oracle');

const PARTS = {
  Root: pb.StyledProgressBarRoundedRoot,
  Svg: pb.StyledProgressBarRoundedSvg,
  TrackBackground: pb.StyledProgressBarRoundedTrackBackground,
  TrackForeground: pb.StyledProgressBarRoundedTrackForeground,
  Text: pb.StyledProgressBarRoundedText,
};

/**
 * Renders Base Web's ProgressBarRounded with these props on a theme, and returns, for each part, the props
 * progressbar-rounded.js gave it and the style its own function gives for them.
 */
function render(props, theme = THEMES.Light) {
  const seen = {};
  const overrides = {};
  for (const name of Object.keys(PARTS)) {
    // eslint-disable-next-line react/display-name
    const Capture = React.forwardRef((p, ref) => {
      if (seen[name]) throw new Error(`${name} rendered twice`);
      seen[name] = { props: p, style: evaluate(PARTS[name], theme, p) };
      return React.createElement('div', null, p.children);
    });
    overrides[name] = { component: Capture };
  }
  const engine = new Server();
  renderToStaticMarkup(React.createElement(Provider, { value: engine },
    React.createElement(ThemeProvider, { theme }, React.createElement(ProgressBarRounded, { ...props, overrides }))));
  for (const name of Object.keys(PARTS)) if (!seen[name]) throw new Error(`${name} not rendered`);
  return seen;
}

/**
 * The attributes a part's own wrapper (withWrapper in styled-components.js) gives the element it renders: the Svg's
 * viewBox and xmlns, a track's `d`. Rendered with no override, each wrapper's markup read back.
 */
function attributes(size) {
  const engine = new Server();
  const html = renderToStaticMarkup(React.createElement(Provider, { value: engine },
    React.createElement(ThemeProvider, { theme: THEMES.Light }, React.createElement(ProgressBarRounded, { progress: 0.5, size, animate: false }))));
  const svg = /<svg ([^>]*)>/.exec(html);
  const paths = [...html.matchAll(/<path ([^>]*)\/?>/g)].map((m) => m[1]);
  if (!svg || paths.length !== 2) throw new Error(`size ${size}: ${html}`);
  const attr = (s, a) => (new RegExp(`(?:^| )${a}="([^"]*)"`).exec(s) || [])[1];
  const ds = paths.map((p) => attr(p, 'd'));
  if (ds[0] !== ds[1]) throw new Error(`size ${size}: the two tracks' paths differ`);
  return { viewBox: attr(svg[1], 'viewBox').split(' ').map(Number), d: ds[0] };
}

const text = (s) => ({ fontSize: css.px(s.fontSize), fontWeight: css.fontWeight(s.fontWeight), lineHeight: css.px(s.lineHeight) });

/** By size and inline: the root's box, the svg's box and viewBox, the path and its stroke, the text's type. */
function layout() {
  const cases = [];
  for (const size of Object.values(SIZE)) {
    for (const inline of [false, true]) {
      const r = render({ progress: 0.5, size, inline, animate: false });
      const root = r.Root.style;
      const svg = r.Svg.style;
      const bg = r.TrackBackground.style;
      const fg = r.TrackForeground.style;
      const { viewBox, d } = attributes(size);
      cases.push({
        size, inline,
        root: { width: css.px(root.width), height: css.px(root.height), display: root.display, position: root.position, alignItems: root.alignItems, justifyContent: root.justifyContent },
        svg: { width: css.px(svg.width), height: css.px(svg.height), position: svg.position, fill: svg.fill, viewBox },
        d,
        strokeWidth: { background: css.px(bg.strokeWidth), foreground: css.px(fg.strokeWidth) },
        text: text(r.Text.style),
      });
    }
  }
  return cases;
}

/** By theme: the two tracks' strokes and the text's colour. */
function colours() {
  return Object.keys(THEMES).map((theme) => {
    const r = render({ progress: 0.5, animate: false }, THEMES[theme]);
    return {
      theme,
      trackBackground: css.color(r.TrackBackground.style.stroke),
      trackForeground: css.color(r.TrackForeground.style.stroke),
      text: css.color(r.Text.style.color),
    };
  });
}

/**
 * The values the tests build: Base Web's scenarios' and unit tests' (0.5, 0.75 named and not, named by `ariaLabel` and
 * by `aria-label`), the docs example's steps of 0.1 as JavaScript adds them (0.30000000000000004 and on), the ends,
 * values past them both ways, halves that round (JavaScript's Math.round, a half towards +∞, after roundTo's
 * toFixed(11)), and numbers JavaScript writes in its exponent form.
 */
const VALUES = [
  { progress: 0 }, { progress: 0.5 }, { progress: 0.75 }, { progress: 1 },
  { progress: 0.5, ariaLabel: 'Uploading file' }, { progress: 0.5, 'aria-label': 'Processing data' },
  { progress: 0.5, ariaLabel: 'Uploading file', 'aria-label': 'Processing data' },
  { progress: 0.1 }, { progress: 0.1 + 0.1 }, { progress: 0.1 + 0.1 + 0.1 }, { progress: 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 },
  { progress: 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 + 0.1 },
  { progress: 0.165 }, { progress: 0.495 }, { progress: 0.005 }, { progress: 0.015 }, { progress: 0.555 }, { progress: 0.994 },
  { progress: 0.995 }, { progress: 0.9999999 }, { progress: 0.004999999999 }, { progress: 0.00499999999999 },
  { progress: 1.5 }, { progress: 100 }, { progress: -0.1 }, { progress: -0.005 }, { progress: -0.015 }, { progress: -0.004 },
  { progress: -1e20 }, { progress: -1e25 }, { progress: 1e-7 },
];

function values() {
  return VALUES.map((p) => {
    const r = render({ ...p, animate: false });
    const root = r.Root.props;
    return {
      progress: p.progress,
      ariaLabel: p.ariaLabel ?? null,
      ariaLabelAttribute: p['aria-label'] ?? null,
      text: String(r.Text.props.children),
      name: root['aria-label'],
      role: root.role,
      valueNow: root['aria-valuenow'],
      valueMin: root['aria-valuemin'],
      valueMax: root['aria-valuemax'],
      live: root['aria-live'],
    };
  });
}

/**
 * Base Web's overrides scenario (progressbar-rounded-overrides.scenario.tsx): the style each part's override gives, in
 * Avalonia's units, which the tests set as overrides and expect drawn.
 */
// The scenario's colours by name: CSS Color Module Level 4's named colours (§6.1), pink #ffc0cb and red #ff0000.
const NAMED_COLOURS = { pink: '#FFC0CB', red: '#FF0000' };

function overridesScenario() {
  const r = render({ progress: 0.5, animate: false });
  return {
    progress: 0.5,
    text: String(r.Text.props.children),
    root: { width: css.px('433.33px'), height: css.px('200px') },
    svg: { width: css.px('433.33px'), height: css.px('200px') },
    trackBackground: css.color(NAMED_COLOURS.pink),
    trackForeground: css.color(NAMED_COLOURS.red),
    textColour: css.color(NAMED_COLOURS.red),
    textFontSize: css.px('48px'),
    viewBox: attributes(SIZE.medium).viewBox,
  };
}

// --- Its motion, driven ---

const FRAME_MS = 16;

/**
 * A small hooks renderer for one function component: React's own dispatcher replaced while the function runs, so
 * Base Web's ProgressBarRounded runs as written. Each update re-renders it before anything else happens (React batches
 * the updates of one task); after each render that commits, the effects whose dependencies changed run, in order, as
 * React's passive effects do; an update made while it renders or runs its effects is rendered after them. useMemo, useState, useRef and useEffect are what progressbar-rounded.js and
 * useOverrides call; any other hook fails.
 */
function mount(Component, initialProps) {
  const internals = React.__SECRET_INTERNALS_DO_NOT_USE_OR_YOU_WILL_BE_FIRED;
  const hooks = [];
  let props = initialProps;
  let index = 0;
  let dirty = false;
  // Rendering or running effects: an update then waits for the loop in flush, as React's waits for its commit.
  let busy = false;
  let last = null;
  const pending = [];
  const changed = (a, b) => !a || !b || a.length !== b.length || a.some((x, i) => !Object.is(x, b[i]));
  const dispatcher = new Proxy({
    useMemo(f, deps) {
      const i = index++;
      if (!hooks[i] || changed(hooks[i].deps, deps)) hooks[i] = { value: f(), deps };
      return hooks[i].value;
    },
    useState(init) {
      const i = index++;
      if (!hooks[i]) {
        const h = { value: typeof init === 'function' ? init() : init };
        h.set = (v) => {
          const next = typeof v === 'function' ? v(h.value) : v;
          if (Object.is(next, h.value)) return;
          h.value = next;
          dirty = true;
          if (!busy) flush();
        };
        hooks[i] = h;
      }
      return [hooks[i].value, hooks[i].set];
    },
    useRef(init) {
      const i = index++;
      if (!hooks[i]) hooks[i] = { current: init };
      return hooks[i];
    },
    useEffect(f, deps) {
      const i = index++;
      if (!hooks[i] || changed(hooks[i].deps, deps)) {
        pending.push(() => {
          if (hooks[i] && typeof hooks[i].cleanup === 'function') hooks[i].cleanup();
          // Its dependencies are recorded before it runs, so a render its own update makes doesn't run it again.
          hooks[i] = { deps };
          hooks[i].cleanup = f();
        });
      } else pending.push(() => {});
    },
  }, {
    get(target, name) {
      if (name in target) return target[name];
      throw new Error(`the hooks renderer has no ${String(name)}`);
    },
  });

  function renderOnce() {
    const before = internals.ReactCurrentDispatcher.current;
    internals.ReactCurrentDispatcher.current = dispatcher;
    try {
      index = 0;
      pending.length = 0;
      last = Component(props);
    } finally {
      internals.ReactCurrentDispatcher.current = before;
    }
  }

  /** Renders, then runs the effects, again while an update is pending: an update made in either waits for the next turn. */
  function flush() {
    busy = true;
    try {
      do {
        dirty = false;
        renderOnce();
        const effects = pending.splice(0);
        for (const e of effects) e();
      } while (dirty);
    } finally {
      busy = false;
    }
  }

  flush();
  return {
    get element() { return last; },
    setProps(next) { props = { ...props, ...next }; flush(); },
  };
}

/** The element the component rendered for a part, found by its override's component in the tree it returned. */
function find(element, type) {
  if (!element || typeof element !== 'object') return null;
  if (element.type === type) return element;
  for (const child of React.Children.toArray(element.props?.children)) {
    const f = find(child, type);
    if (f) return f;
  }
  return null;
}

/**
 * Base Web's ProgressBarRounded, mounted with `start` and moved on frame by frame: before frame k, the changes of
 * props due at k; then each callback window.requestAnimationFrame was given, called with the frame's time. Returns
 * the drawn progress ($pathProgress, the TrackForeground's) once mounted and after each frame.
 */
function drive({ start, changes = [], frames }) {
  const TrackForeground = () => null;
  let callbacks = new Map();
  let id = 0;
  const saved = global.window;
  global.window = {
    requestAnimationFrame(cb) { callbacks.set(++id, cb); return id; },
    cancelAnimationFrame(i) { callbacks.delete(i); },
  };
  try {
    const bar = mount(ProgressBarRounded, { ...start, overrides: { TrackForeground: { component: TrackForeground } } });
    const drawn = () => find(bar.element, TrackForeground).props.$pathProgress;
    const mounted = drawn();
    const out = [];
    // A frame's time: the first frame after mounting is at 16 ms, and so on, as a browser's frames come.
    for (let k = 1; k <= frames; k++) {
      for (const c of changes.filter((x) => x.before === k)) bar.setProps(c.props);
      const due = callbacks;
      callbacks = new Map();
      for (const cb of due.values()) cb(k * FRAME_MS);
      out.push(drawn());
    }
    return { mounted, frames: out, pending: callbacks.size };
  } finally {
    global.window = saved;
  }
}

/**
 * The sequences: Base Web's scenarios (mounted at 0.5 with no animation; the animated scenario's steps of 0.165 every
 * 500 ms; the docs example's 0.1 every second), mounting at a value (its animation from 0), at 0 (250 ms, the
 * shortest), an increase and a decrease (250 ms), a change in the middle of an animation, from the progress it has
 * drawn, `animate` false (set at once, and an animation left running when it is turned off), past 1 and below 0.
 */
/**
 * A scenario's timer: `count` changes, each `delta` added to the last as JavaScript adds them, every `ms`, the first at
 * once (the animated scenario's tick runs on mount) or after `ms` (the docs example's setInterval); each before the first
 * frame after its time.
 */
function steps(delta, ms, count, now) {
  const out = [];
  let progress = 0;
  for (let n = 0; n < count; n++) {
    progress += delta;
    const at = (now ? n : n + 1) * ms;
    out.push({ before: Math.floor(at / FRAME_MS) + 1, props: { progress } });
  }
  return out;
}

const SEQUENCES = [
  { name: 'mount at 0.5, no animation', start: { progress: 0.5, animate: false }, frames: 4 },
  { name: 'mount at 0.5', start: { progress: 0.5 }, frames: 36 },
  { name: 'mount at 0', start: { progress: 0 }, frames: 20 },
  { name: 'mount at 1', start: { progress: 1 }, frames: 66 },
  { name: 'mount at 0.1', start: { progress: 0.1 }, frames: 20 },
  { name: 'the animated scenario', start: { progress: 0 }, frames: 240, changes: steps(0.5 * 0.33, 500, 7, true) },
  { name: 'the docs example', start: { progress: 0 }, frames: 215, changes: steps(0.1, 1000, 3, false) },
  { name: 'an increase', start: { progress: 0.2 }, frames: 60, changes: [{ before: 20, props: { progress: 0.6 } }] },
  { name: 'a decrease', start: { progress: 0.8 }, frames: 80, changes: [{ before: 60, props: { progress: 0.3 } }] },
  { name: 'a change in the middle', start: { progress: 0 }, frames: 90, changes: [{ before: 20, props: { progress: 0.4 } }, { before: 30, props: { progress: 0.9 } }] },
  { name: 'a decrease in the middle', start: { progress: 0.9 }, frames: 50, changes: [{ before: 20, props: { progress: 0.1 } }] },
  { name: 'no animation, changed', start: { progress: 0.2, animate: false }, frames: 6, changes: [{ before: 3, props: { progress: 0.7 } }] },
  { name: 'animation turned off while it runs', start: { progress: 0.8 }, frames: 60, changes: [{ before: 10, props: { animate: false } }, { before: 12, props: { progress: 0.1 } }] },
  { name: 'animation turned off, then a change', start: { progress: 0.3 }, frames: 40, changes: [{ before: 30, props: { animate: false } }, { before: 32, props: { progress: 0.6 } }] },
  { name: 'past 1', start: { progress: 0.5 }, frames: 120, changes: [{ before: 40, props: { progress: 1.5 } }] },
  { name: 'below 0', start: { progress: 0.5 }, frames: 60, changes: [{ before: 40, props: { progress: -0.5 } }] },
  { name: 'past 1, no animation', start: { progress: 1.5, animate: false }, frames: 3 },
];

function motion() {
  return {
    frameMs: FRAME_MS,
    sequences: SEQUENCES.map((s) => {
      const r = drive(s);
      if (r.pending) throw new Error(`${s.name}: still animating after ${s.frames} frames`);
      return { name: s.name, start: { progress: s.start.progress, animate: s.start.animate ?? true }, changes: s.changes ?? [], frames: s.frames, mounted: r.mounted, drawn: r.frames };
    }),
  };
}

/**
 * The paths as headless Chromium measures them (progress-bar-rounded-chromium.js, progress-bar-rounded.g.json), each
 * checked to be the path Base Web gives its size here.
 */
function chromium() {
  const file = path.join(__dirname, 'progress-bar-rounded.g.json');
  const g = JSON.parse(fs.readFileSync(file, 'utf8'));
  if (g.baseui !== require('baseui/package.json').version) throw new Error('progress-bar-rounded.g.json is stale (baseui changed): run node tools/reference/progress-bar-rounded-chromium.js --write');
  for (const p of g.paths) {
    if (attributes(p.size).d !== p.d) throw new Error(`progress-bar-rounded.g.json is stale (the ${p.size} path changed): run node tools/reference/progress-bar-rounded-chromium.js --write`);
  }
  return { chromium: g.chromium, paths: g.paths };
}

function oracle(version) {
  return { baseui: version, layout: layout(), colours: colours(), values: values(), overrides: overridesScenario(), motion: motion(), paths: chromium() };
}

module.exports = { oracle, render, drive, attributes, SEQUENCES };
