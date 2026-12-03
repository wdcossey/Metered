// Where a browser draws Base Web's PhoneInput's flag emoji, and how much of it shows (#245): Base Web's own PhoneInput
// (react-dom/server and styletron, its CSS as written) laid out in headless Chromium, at each size with the default
// country, and its dropdown's first option. The flag is an emoji (iso2FlagEmoji, phone-input/utils.js) in
// StyledFlagContainer, a span whose font size is the size's sizing (scale700 to scale1000) inside the select's
// SingleValue (its line height the size's font's, height 100%, ellipsisText's overflow: hidden), so its glyph is taller
// than its line. The fonts are Metered's: Base Web's UberMoveText as Instrument Sans (ADR 0003), and the regional
// indicators from Metered.Fonts.Flags' font (fonts/TwemojiFlags), as @font-face rules, so the primary font and the
// flag's glyphs are the ones Metered draws with.
//
// For each, in CSS pixels from the ValueContainer's (or the option's) top left: the boxes, the flag's baseline (a zero-size
// inline block's top at its end, from the flag's top), and the rows its glyph inks, read from a screenshot at a device scale of 4 over the flag's
// width (a pixel that isn't grey, or is dark), once as drawn (`visible`) and once with every box's overflow visible
// (`ink`): what the browser cuts is the difference.
//
//   node tools/reference/phone-input-flag.js           print the measurements
//   node tools/reference/phone-input-flag.js --write   write tools/reference/phone-input-flag.g.json (generated: never
//                                                       hand-edit it; run this again)
//
// Needs a Chromium for playwright-core (`npx playwright-core install chromium`), or one named by METERED_CHROMIUM (its
// executable); no network: the page is blank and the fonts are the repository's. phone-input.js reads the file into
// phone-input.oracle.json, checking the fonts' hashes, so CI checks it with no browser; run this again after any change
// to baseui or to either font.
'use strict';

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider, LightTheme } = require('baseui');
const { PhoneInput, COUNTRIES, SIZE } = require('baseui/phone-input');
const { chromium } = require('playwright-core');

const root = path.join(__dirname, '../..');
const outFile = path.join(__dirname, 'phone-input-flag.g.json');
const write = process.argv.includes('--write');
const FONTS = { primary: 'fonts/InstrumentSans/InstrumentSans-Regular.ttf', flags: 'fonts/TwemojiFlags/MeteredTwemojiFlags.ttf' };
const SCALE = 4;

const read = (f) => fs.readFileSync(path.join(root, f));
const sha256 = (f) => crypto.createHash('sha256').update(read(f)).digest('hex');

/**
 * Base Web's PhoneInput at a size with a country, its ValueContainer and SingleValue marked by their overrides' props, the
 * flag by its own; with the dropdown, the select's popover's content rendered after it, as the popover renders it once open.
 */
function markup(size, iso, dropdown) {
  const engine = new Server();
  const error = console.error;
  console.error = () => {}; // React's warnings about Base Web's defaultProps and keys aren't the case's.
  try {
    const popover = (pp) => React.createElement('div', null, pp.children,
      dropdown ? React.createElement('div', { id: 'dropdown', style: { width: '400px' } }, pp.content()) : null);
    const overrides = {
      CountrySelect: { props: { overrides: {
        ValueContainer: { props: { id: 'value-container' } },
        SingleValue: { props: { id: 'single-value' } },
        Popover: { component: popover },
      } } },
    };
    const html = renderToStaticMarkup(React.createElement(Provider, { value: engine }, React.createElement(ThemeProvider, { theme: LightTheme },
      React.createElement(PhoneInput, { size, country: COUNTRIES[iso], text: '', onTextChange() {}, onCountryChange() {}, overrides }))));
    const face = (file, extra = '') => `@font-face { font-family: UberMoveText; src: url(data:font/ttf;base64,${read(file).toString('base64')});${extra} }`;
    return '<!DOCTYPE html><html><head><style>' +
      face(FONTS.primary) + face(FONTS.flags, ' unicode-range: U+1F1E6-1F1FF;') +
      `${engine.getCss()}</style></head><body style="margin:40px;background:#fff">${html}</body></html>`;
  } finally {
    console.error = error;
  }
}

/** The rows a flag's glyph inks over its box's width, from a screenshot, in page pixels: { top, bottom }. */
async function inked(page, box) {
  // 12 px above and below: more than a glyph overflows its line here, less than the next option's flag is from it.
  const clip = { x: box.x, y: box.y - 12, width: box.width, height: box.height + 24 };
  const png = await page.screenshot({ clip });
  const rows = await page.evaluate(async (src) => {
    const img = new Image();
    img.src = src;
    await img.decode();
    const c = document.createElement('canvas');
    c.width = img.width;
    c.height = img.height;
    const g = c.getContext('2d');
    g.drawImage(img, 0, 0);
    const d = g.getImageData(0, 0, c.width, c.height).data;
    let top = null, bottom = null;
    for (let y = 0; y < c.height; y++) {
      for (let x = 0; x < c.width; x++) {
        const i = (y * c.width + x) * 4;
        if (Math.abs(d[i] - d[i + 1]) > 12 || Math.abs(d[i + 1] - d[i + 2]) > 12 || d[i] < 200) {
          if (top === null) top = y;
          bottom = y + 1;
          break;
        }
      }
    }
    return { top, bottom };
  }, 'data:image/png;base64,' + png.toString('base64'));
  if (rows.top === null) throw new Error('no flag drawn: is the flags\' font loaded?');
  return { top: clip.y + rows.top / SCALE, bottom: clip.y + rows.bottom / SCALE };
}

/** The flag's box, baseline and ink relative to its frame's top left (the ValueContainer, or the option's list item). */
async function measure(page, flagSelector, frameOf) {
  const geometry = await page.evaluate(({ flagSelector, frameOf }) => {
    const flag = document.querySelector(flagSelector);
    const frame = frameOf === 'li' ? flag.closest('li') : document.getElementById(frameOf);
    const rect = (e) => { const r = e.getBoundingClientRect(); return { x: r.left, y: r.top, width: r.width, height: r.height }; };
    const marker = document.createElement('i');
    marker.style.cssText = 'display:inline-block;width:0;height:0';
    flag.appendChild(marker);
    // Read from the flag's top, which the marker leaves where it is (the line's top is its tallest ascent above the
    // baseline, and the marker has none), though it can grow the line below (a line shorter than the font's descent).
    const fromTop = marker.getBoundingClientRect().top - flag.getBoundingClientRect().top;
    marker.remove();
    const baseline = flag.getBoundingClientRect().top + fromTop;
    const s = getComputedStyle(flag);
    return { frame: rect(frame), flag: rect(flag), singleValue: frameOf === 'li' ? null : rect(document.getElementById('single-value')),
      baseline, fontSize: s.fontSize, lineHeight: s.lineHeight };
  }, { flagSelector, frameOf });
  const visible = await inked(page, geometry.flag);
  await page.addStyleTag({ content: '* { overflow: visible !important }' });
  const ink = await inked(page, geometry.flag);
  const f = geometry.frame;
  const box = (r) => r && { x: r.x - f.x, y: r.y - f.y, width: r.width, height: r.height };
  const rows = (r) => ({ top: r.top - f.y, bottom: r.bottom - f.y });
  return {
    frame: { width: f.width, height: f.height },
    ...(geometry.singleValue ? { singleValue: box(geometry.singleValue) } : {}),
    flag: box(geometry.flag), fontSize: parseFloat(geometry.fontSize), lineHeight: parseFloat(geometry.lineHeight),
    baseline: geometry.baseline - f.y, ink: rows(ink), visible: rows(visible),
  };
}

async function main() {
  const browser = await chromium.launch(process.env.METERED_CHROMIUM ? { executablePath: process.env.METERED_CHROMIUM } : {});
  const out = {
    baseui: require('baseui/package.json').version,
    chromium: browser.version(),
    fonts: Object.fromEntries(Object.entries(FONTS).map(([k, f]) => [k, { file: f, sha256: sha256(f) }])),
    scale: SCALE,
    country: 'US',
    value: {},
    option: null,
  };
  try {
    const page = await browser.newPage({ deviceScaleFactor: SCALE, viewport: { width: 600, height: 400 } });
    const load = async (html) => {
      await page.setContent(html);
      await page.evaluate(() => document.fonts.ready);
    };
    for (const size of Object.values(SIZE)) {
      await load(markup(size, out.country, false));
      out.value[size] = await measure(page, '#single-value [data-iso]', 'value-container');
    }
    // The dropdown's first option, Afghanistan, with it as the country so it is the row in view; its flag has no $size.
    await load(markup(SIZE.default, 'AF', true));
    out.option = { iso: 'AF', ...(await measure(page, '#dropdown [data-iso="AF"]', 'li')) };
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
