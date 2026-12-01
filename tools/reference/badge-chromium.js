// By hand: the badge oracle's placements against a browser. Base Web's own Badge, NotificationCircle and HintDot, each
// rendered as badge.js renders it (react-dom/server and styletron, their CSS as written), over an anchor box of the case's
// size in a page of the case's direction, laid out in headless Chromium; the part's rectangle in the Root measured there
// and compared with what badge.js's `place` gives for every placement over a box in badge.oracle.json. A Badge's content
// is a 40 × 10 inline block, the width the oracle gives it, and a NotificationCircle's the number 1.
//
//   node tools/reference/badge-chromium.js   print each case that differs and the count; exit 1 if any does
//
// Needs a Chromium for playwright-core (`npx playwright-core install chromium`), or one named by the environment variable
// METERED_CHROMIUM (its executable); no network: the page is blank. It writes nothing: the oracle is badge.js's, which
// CI checks with no browser; this shows that it is the browser's.
'use strict';

const path = require('path');
const React = require('react');
const { renderToStaticMarkup } = require('react-dom/server');
const { Provider } = require('styletron-react');
const { Server } = require('styletron-engine-monolithic');
const { ThemeProvider, LightTheme } = require('baseui');
const { Badge, NotificationCircle, HintDot } = require('baseui/badge');
const { chromium } = require('playwright-core');

const oracle = require(path.join(__dirname, '../../tests/Metered.Tests/Reference/badge.oracle.json'));
const COMPONENTS = { Badge, NotificationCircle, HintDot };

/** The case's component rendered over its anchor, the Root and the part marked by their overrides' props. */
function markup(c) {
  const theme = c.rtl ? { ...LightTheme, direction: 'rtl' } : LightTheme;
  const props = { placement: c.placement, horizontalOffset: c.horizontalOffset, verticalOffset: c.verticalOffset, shape: c.shape };
  if (c.component === 'Badge') props.content = React.createElement('div', { style: { display: 'inline-block', width: '40px', height: '10px' } });
  if (c.component === 'NotificationCircle') props.content = 1;
  for (const k of Object.keys(props)) if (props[k] === null || props[k] === undefined) delete props[k];
  const anchor = React.createElement('div', { style: { width: `${c.anchorSize.width}px`, height: `${c.anchorSize.height}px` } });
  const overrides = { Root: { props: { id: 'root' } }, Badge: { props: { id: 'part' } } };
  const engine = new Server();
  const warn = console.warn, error = console.error;
  console.warn = () => {};
  console.error = () => {};
  try {
    const html = renderToStaticMarkup(React.createElement(Provider, { value: engine }, React.createElement(ThemeProvider, { theme },
      React.createElement(COMPONENTS[c.component], { ...props, overrides }, anchor))));
    return `<!DOCTYPE html><html dir="${c.rtl ? 'rtl' : 'ltr'}"><head><style>${engine.getCss()}</style></head>` +
      `<body style="margin:100px">${html}</body></html>`;
  } finally {
    console.warn = warn;
    console.error = error;
  }
}

async function main() {
  const browser = await chromium.launch(process.env.METERED_CHROMIUM ? { executablePath: process.env.METERED_CHROMIUM } : {});
  let cases = 0, differ = 0;
  try {
    const page = await browser.newPage();
    for (const c of oracle.placements.filter((p) => p.anchor === 'box')) {
      await page.setContent(markup(c));
      const got = await page.evaluate(() => {
        const root = document.getElementById('root').getBoundingClientRect();
        const part = document.getElementById('part').getBoundingClientRect();
        return { x: part.left - root.left, y: part.top - root.top, width: part.width, height: part.height };
      });
      cases++;
      if (['x', 'y', 'width', 'height'].some((k) => Math.abs(got[k] - c.part[k]) > 0.01)) {
        differ++;
        console.log(`differs: ${JSON.stringify(c)} Chromium ${JSON.stringify(got)}`);
      }
    }
    console.log(`${cases} placements over a box, ${differ} differ (${browser.version()})`);
  } finally {
    await browser.close();
  }
  if (differ > 0) process.exit(1);
}

main().catch((e) => { console.error(e); process.exit(1); });
