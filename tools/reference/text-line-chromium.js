// Where a browser draws text on its line (#259): Base Web's type tokens, and the parts of its controls that set their text
// in one whose line is shorter than its font (LabelSmall and font250: 14 px on a 16 px line, where Instrument Sans is
// 1.22 em tall), laid out in headless Chromium with Metered's fonts: Base Web's UberMoveText as Instrument Sans and
// UberMove as Figtree (ADR 0003), at 400 to 700, as @font-face rules, so the primary font is the one Metered draws with.
//
// CSS puts a line's baseline at the primary font's ascent plus the half-leading, half the line height less the font's
// ascent and descent, negative where the line is shorter (CSS 2.2 §10.8.1); Chromium rounds the ascent and descent to
// whole pixels and floors the half-leading. Avalonia 12.1.4 clamps a shorter line with its baseline at the ascent
// (docs/avalonia-issues.md, 10). This measures what the browser does:
//
// - tokens: each of theme.typography's styles but the Mono ones (Base Web's UberMoveMono, which Metered maps to no font),
//   on a block of one line: the line's height, the baseline from its top (a zero-size inline block's top at its end), the
//   inline box's content area (a span round the text: the rounded ascent and descent), and the rows the text inks.
// - lines: four that aren't tokens, where roundings the tokens can't show would (LINES).
// - controls: each part whose text is set in LabelSmall or font250, rendered by Base Web's own component (react-dom/server
//   and styletron, its CSS as written), at each size of a control whose sizes change the token: the part's box (the
//   frame), and the rows its text inks relative to the frame's top, as drawn (`visible`) and with every box's overflow
//   visible (`ink`).
//
// The rows are read from two screenshots at a device scale of 4, with the text drawn and with it transparent (the text's
// colour alone changed): a row where any pixel differs, over the text's width, 12 px above and below its box (`top`,
// `bottom`). The text is SAMPLE: a capital, which sits on the baseline, then lower case letters with descenders, so the rows
// run from the cap height to the descenders; the capital's foot, the lowest inked row over the columns from the text's
// first inked one for the capital's advance less a pixel, is the baseline as drawn (`foot`), which glyph rasterisation and
// hinting leave where the line puts it, where the cap height and the descenders can differ by a pixel between renderers.
//
//   node tools/reference/text-line-chromium.js           print the measurements
//   node tools/reference/text-line-chromium.js --write   write tools/reference/text-line.g.json (generated: never
//                                                         hand-edit it; run this again)
//
// Needs a Chromium for playwright-core (`npx playwright-core install chromium`), or one named by METERED_CHROMIUM (its
// executable); no network: the page is blank and the fonts are the repository's. text-line.js reads the file into
// text-line.oracle.json, checking the fonts' hashes and baseui's version, so CI checks it with no browser; run this again
// after any change to baseui or to a font.
'use strict';

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider, LightTheme } = require('baseui');
const { FormControl } = require('baseui/form-control');
const { Input } = require('baseui/input');
const { Badge, HIERARCHY: BADGE_HIERARCHY } = require('baseui/badge');
const { Button, SIZE: BUTTON_SIZE } = require('baseui/button');
const { Tabs, Tab } = require('baseui/tabs-motion');
const { Radio } = require('baseui/radio-v2');
const { ProgressBar, ProgressBarRounded, StyledProgressBarRoundedText, SIZE: PROGRESS_SIZE } = require('baseui/progress-bar');
const { StatefulMenu } = require('baseui/menu');
const { Tag, SIZE: TAG_SIZE } = require('baseui/tag');
const { Select } = require('baseui/select');
const { chromium } = require('playwright-core');

const root = path.join(__dirname, '../..');
const outFile = path.join(__dirname, 'text-line.g.json');
const write = process.argv.includes('--write');
const SCALE = 4;
const SAMPLE = 'Éxgjpqy';
const WEIGHTS = [['Regular', 400], ['Medium', 500], ['SemiBold', 600], ['Bold', 700]];
const FONTS = Object.fromEntries(WEIGHTS.flatMap(([name]) => [
  [`InstrumentSans-${name}`, `fonts/InstrumentSans/InstrumentSans-${name}.ttf`],
  [`Figtree-${name}`, `fonts/Figtree/Figtree-${name}.ttf`],
]));

const read = (f) => fs.readFileSync(path.join(root, f));
const sha256 = (f) => crypto.createHash('sha256').update(read(f)).digest('hex');

const FACES = WEIGHTS.flatMap(([name, weight]) => [['UberMoveText', `InstrumentSans-${name}`, weight], ['UberMove', `Figtree-${name}`, weight]])
  .map(([family, font, weight]) => `@font-face { font-family: ${family}; font-weight: ${weight}; src: url(data:font/ttf;base64,${read(FONTS[font]).toString('base64')}); }`)
  .join('\n');

function page(body, css = '') {
  return `<!DOCTYPE html><html><head><style>${FACES}\n${css}</style></head><body style="margin:40px;background:#fff">${body}</body></html>`;
}

/** A Base Web element rendered as the page's body, its styletron CSS in the head. */
function markup(element) {
  const engine = new Server();
  const error = console.error;
  console.error = () => {}; // React's warnings about Base Web's defaultProps and keys aren't the case's.
  try {
    const html = renderToStaticMarkup(React.createElement(Provider, { value: engine },
      React.createElement(ThemeProvider, { theme: LightTheme }, element)));
    return page(`<div style="width:390px">${html}</div>`, engine.getCss());
  } finally {
    console.error = error;
  }
}

const id = (name) => ({ props: { id: name } });

/**
 * The controls' parts set in LabelSmall or font250, each a frame (the part's box the rows are read from) and the element
 * whose colour is the text's; a control whose size changes its token at each size, its token named.
 */
function controlCases() {
  const cases = [];
  const add = (name, token, element, frame = 'frame', text = frame) => cases.push({ name, token, html: markup(element), frame, text });

  // form-control/styled-components.js Label: font250.
  add('formControlLabel', 'font250', React.createElement(FormControl, { label: SAMPLE, overrides: { Label: id('frame') } },
    React.createElement(Input, { value: '', onChange() {} })));
  // badge/styled-components.js StyledBadge: LabelSmall when primary (ParagraphSmall when secondary).
  for (const hierarchy of Object.values(BADGE_HIERARCHY)) {
    add(`badge.${hierarchy}`, hierarchy === BADGE_HIERARCHY.primary ? 'LabelSmall' : 'ParagraphSmall',
      React.createElement(Badge, { content: SAMPLE, hierarchy, overrides: { Badge: id('frame') } }));
  }
  // button/styled-components.js getFontStyles: LabelXSmall, LabelSmall, LabelMedium, LabelLarge by size (mini, compact and
  // default are the deprecated names of xSmall, small and medium: the same).
  const buttonToken = { xSmall: 'LabelXSmall', small: 'LabelSmall', medium: 'LabelMedium', large: 'LabelLarge' };
  for (const size of Object.keys(buttonToken).map((k) => BUTTON_SIZE[k])) {
    add(`button.${size}`, buttonToken[size], React.createElement(Button, { size, overrides: { BaseButton: id('frame') } }, SAMPLE));
  }
  // tabs-motion/styled-components.js StyledTab: LabelSmall.
  add('tab', 'LabelSmall', React.createElement(Tabs, { activeKey: '0' },
    React.createElement(Tab, { title: SAMPLE, overrides: { Tab: id('frame') } }, 'Content')));
  // radio-v2/styled-components.js Label: LabelSmall.
  add('radio', 'LabelSmall', React.createElement(Radio, { value: 'a', overrides: { Label: id('frame') } }, SAMPLE));
  // progress-bar/styled-components.js StyledLabel: LabelSmall, LabelMedium, LabelLarge by size.
  const progressToken = { small: 'LabelSmall', medium: 'LabelMedium', large: 'LabelLarge' };
  for (const size of Object.values(PROGRESS_SIZE)) {
    add(`progressBar.${size}`, progressToken[size], React.createElement(ProgressBar, {
      value: 50, size, showLabel: true, getProgressLabel: () => SAMPLE, overrides: { Label: id('frame') },
    }));
  }
  // progress-bar/styled-components.js StyledProgressBarRoundedText: PROGRESS_BAR_ROUNDED_SIZES' LabelSmall, LabelMedium,
  // LabelLarge by size. Its children are the percentage, which no prop sets: its own styled component, given the sample.
  const roundedText = React.forwardRef((props, ref) =>
    React.createElement(StyledProgressBarRoundedText, { ...props, ref, id: 'frame' }, SAMPLE));
  for (const size of Object.values(PROGRESS_SIZE)) {
    add(`progressBarRounded.${size}`, progressToken[size], React.createElement(ProgressBarRounded, {
      progress: 0.5, size, animate: false, overrides: { Text: { component: roundedText } },
    }));
  }
  // menu/styled-components.js StyledOptgroupHeader: font250.
  add('menuOptgroupHeader', 'font250', React.createElement(StatefulMenu, {
    items: { __ungrouped: [], [SAMPLE]: [{ label: 'Option' }] }, overrides: { OptgroupHeader: id('frame') },
  }));
  // tag/styled-components.js Root: LabelSmall, LabelMedium, LabelLarge by size; the text in its Text span.
  const tagToken = { xSmall: 'LabelXSmall', small: 'LabelSmall', medium: 'LabelMedium', large: 'LabelLarge' };
  for (const size of Object.values(TAG_SIZE)) {
    add(`tag.${size}`, tagToken[size], React.createElement(Tag, { size, closeable: false, overrides: { Root: id('frame'), Text: id('text') } }, SAMPLE), 'frame', 'text');
  }
  // A multi select's value: select/multi-value.js's Tag, at its default size (small).
  add('selectTag', 'LabelSmall', React.createElement(Select, {
    multi: true, value: [{ id: 'a', label: SAMPLE }], options: [{ id: 'a', label: SAMPLE }], onChange() {},
  }), '[data-baseweb="tag"]', '[data-baseweb="tag"] span');
  return cases;
}

/** The tokens, each a block of one line in it, a span round its text, and a zero-size inline block at its end. */
function tokenCases(t = LightTheme.typography) {
  const names = Object.keys(t).filter((k) => t[k].fontSize && !k.startsWith('Mono'));
  return names.map((name) => {
    const s = t[name];
    const style = `font-family:${s.fontFamily.replace(/"/g, '&quot;')};font-size:${s.fontSize};font-weight:${s.fontWeight};line-height:${s.lineHeight};white-space:nowrap;width:max-content`;
    return {
      name, token: name, frame: '#frame', text: '#frame', fontFamily: s.fontFamily,
      html: page(`<div id="frame" style="${style}"><span id="span">${SAMPLE}</span><i id="marker" style="display:inline-block;width:0;height:0"></i></div>`),
    };
  });
}

/**
 * Lines that aren't Base Web's tokens, where a rounding the tokens can't show would: UberMoveText (Instrument Sans) at 500
 * on a 16 px line at 21, 25, 29 and 33 px, where the descent rounds down (a quarter of an em, a quarter past a pixel), so
 * the unrounded half-leading is floored a pixel lower at 25 and 33; and where Chromium on Linux would borrow a pixel from
 * the ascent under subpixel positioning, which headless Chromium doesn't.
 */
const LINES = Object.fromEntries([21, 25, 29, 33].map((px) => [`size${px}on16`,
  { fontFamily: LightTheme.typography.LabelSmall.fontFamily, fontSize: `${px}px`, fontWeight: 500, lineHeight: '16px' }]));

/**
 * The rows that change when the text's colour is made transparent, over the text's box, in page pixels: { top, bottom },
 * and the foot of the first glyph's (SAMPLE's capital, which sits on the baseline), over the columns from the text's first
 * inked one for its advance less a pixel: the baseline as drawn (`foot`).
 */
async function inked(page, textSelector, box, advance) {
  // 12 px above and below: more than any of these lines' text overflows them.
  const clip = { x: Math.floor(box.x), y: Math.floor(box.y - 12), width: Math.ceil(box.width) + 1, height: Math.ceil(box.height + 24) };
  const drawn = await page.screenshot({ clip });
  const style = await page.addStyleTag({ content: `${textSelector}, ${textSelector} * { color: transparent !important; }` });
  const blank = await page.screenshot({ clip });
  await style.evaluate((e) => e.remove());
  const rows = await page.evaluate(async ([a, b, span]) => {
    const pixels = async (src) => {
      const img = new Image();
      img.src = src;
      await img.decode();
      const c = document.createElement('canvas');
      c.width = img.width;
      c.height = img.height;
      const g = c.getContext('2d');
      g.drawImage(img, 0, 0);
      return { width: c.width, height: c.height, data: g.getImageData(0, 0, c.width, c.height).data };
    };
    const p = await pixels(a), q = await pixels(b);
    const inks = (x, y) => {
      const i = (y * p.width + x) * 4;
      return Math.abs(p.data[i] - q.data[i]) > 24 || Math.abs(p.data[i + 1] - q.data[i + 1]) > 24 || Math.abs(p.data[i + 2] - q.data[i + 2]) > 24;
    };
    let top = null, bottom = null, foot = null, from = p.width;
    for (let y = 0; y < p.height; y++) {
      for (let x = 0; x < p.width; x++) {
        if (inks(x, y)) {
          if (top === null) top = y;
          bottom = y + 1;
          from = Math.min(from, x);
          break;
        }
      }
    }
    for (let y = 0; y < p.height; y++) {
      for (let x = from; x < Math.min(p.width, from + span); x++) {
        if (inks(x, y)) {
          foot = y + 1;
          break;
        }
      }
    }
    return { top, bottom, foot };
  }, ['data:image/png;base64,' + drawn.toString('base64'), 'data:image/png;base64,' + blank.toString('base64'),
    Math.floor((advance - 1) * SCALE)]);
  if (rows.top === null || rows.foot === null) throw new Error(`no text drawn in ${textSelector}: are the fonts loaded?`);
  return { top: clip.y + rows.top / SCALE, bottom: clip.y + rows.bottom / SCALE, foot: clip.y + rows.foot / SCALE };
}

const sel = (s) => (/^[#[]/.test(s) || s.includes(' ') ? s : `#${s}`);

async function measure(page, c) {
  await page.setContent(c.html);
  const faces = await page.evaluate(async () => {
    await document.fonts.ready;
    return [...document.fonts].map((f) => `${f.family} ${f.weight} ${f.status}`);
  });
  const frameSel = sel(c.frame), textSel = sel(c.text);
  const g = await page.evaluate(({ frameSel, textSel, sample }) => {
    const rect = (e) => { const r = e.getBoundingClientRect(); return { x: r.left, y: r.top, width: r.width, height: r.height }; };
    const frame = document.querySelector(frameSel), text = document.querySelector(textSel);
    const s = getComputedStyle(text);
    const marker = document.getElementById('marker'), span = document.getElementById('span');
    // The first glyph: the first character of the text node that holds the sample.
    const walker = document.createTreeWalker(text, NodeFilter.SHOW_TEXT);
    let node = walker.nextNode();
    while (node && !node.data.includes(sample)) node = walker.nextNode();
    const range = document.createRange();
    range.setStart(node, node.data.indexOf(sample));
    range.setEnd(node, node.data.indexOf(sample) + 1);
    const first = range.getBoundingClientRect();
    return {
      advance: first.width,
      frame: rect(frame), text: rect(text), fontFamily: s.fontFamily, fontSize: parseFloat(s.fontSize), fontWeight: s.fontWeight,
      lineHeight: parseFloat(s.lineHeight),
      baseline: marker ? marker.getBoundingClientRect().top - frame.getBoundingClientRect().top : undefined,
      contentArea: span ? span.getBoundingClientRect().height : undefined,
    };
  }, { frameSel, textSel, sample: SAMPLE });
  // The face the text is set in loaded, or it would be drawn in whatever font the machine has.
  const family = g.fontFamily.startsWith('UberMove,') ? 'UberMove' : 'UberMoveText';
  const weight = String(Math.min(700, Math.max(400, Math.round(Number(g.fontWeight) / 100) * 100)));
  if (!faces.includes(`${family} ${weight} loaded`)) throw new Error(`${c.name}: ${family} ${weight} didn't load: ${faces.join(', ')}`);
  const visible = await inked(page, textSel, g.text, g.advance);
  await page.addStyleTag({ content: '* { overflow: visible !important }' });
  const ink = await inked(page, textSel, g.text, g.advance);
  const f = g.frame;
  const rows = (r) => ({ top: r.top - f.y, bottom: r.bottom - f.y, foot: r.foot - f.y });
  return {
    token: c.token, fontSize: g.fontSize, fontWeight: Number(g.fontWeight), lineHeight: g.lineHeight,
    frame: { width: f.width, height: f.height },
    text: { x: g.text.x - f.x, y: g.text.y - f.y, width: g.text.width, height: g.text.height },
    ...(g.baseline !== undefined ? { baseline: g.baseline, contentArea: g.contentArea } : {}),
    ink: rows(ink), visible: rows(visible),
  };
}

async function main() {
  const browser = await chromium.launch(process.env.METERED_CHROMIUM ? { executablePath: process.env.METERED_CHROMIUM } : {});
  const out = {
    baseui: require('baseui/package.json').version,
    chromium: browser.version(),
    fonts: Object.fromEntries(Object.entries(FONTS).map(([k, f]) => [k, { file: f, sha256: sha256(f) }])),
    scale: SCALE,
    sample: SAMPLE,
  };
  try {
    const page = await browser.newPage({ deviceScaleFactor: SCALE, viewport: { width: 600, height: 400 } });
    out.tokens = {};
    for (const c of tokenCases()) out.tokens[c.name] = await measure(page, c);
    out.lines = {};
    for (const c of tokenCases(LINES)) out.lines[c.name] = { fontFamily: c.fontFamily, ...(await measure(page, c)) };
    out.controls = {};
    for (const c of controlCases()) out.controls[c.name] = await measure(page, c);
  } finally {
    await browser.close();
  }
  if (write) {
    fs.writeFileSync(outFile, JSON.stringify(out, null, 1) + '\n');
    console.log('wrote ' + path.relative(root, outFile));
  } else {
    console.log(JSON.stringify(out, null, 1));
  }
}

main().catch((e) => { console.error(e); process.exit(1); });
