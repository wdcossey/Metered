// The paths of Base Web's ProgressBarRounded as a browser measures them (#61): each size's path, as Base Web's own
// component renders it (progress-bar-rounded.js's `attributes`), put in an <svg> in headless Chromium, and its
// getTotalLength(), the length Base Web's component reads on mount for its dash (progressbar-rounded.js), with the
// point getPointAtLength() gives at every 40th of it, in the viewBox's units. The tests hold Metered's length against
// the browser's and its dash's end against the points.
//
//   node tools/reference/progress-bar-rounded-chromium.js           print the measurements
//   node tools/reference/progress-bar-rounded-chromium.js --write   write tools/reference/progress-bar-rounded.g.json
//                                                                    (generated: never hand-edit it; run this again)
//
// Needs a Chromium for playwright-core (`npx playwright-core install chromium`), or one named by METERED_CHROMIUM (its
// executable); no network: the page is blank. progress-bar-rounded.js reads the file into
// progress-bar-rounded.oracle.json, checking each path against Base Web's, so CI checks it with no browser; run this
// again after any change to baseui.
'use strict';

const fs = require('fs');
const path = require('path');
const { SIZE } = require('baseui/progress-bar');
const { chromium } = require('playwright-core');
const { attributes } = require('./progress-bar-rounded');

const root = path.join(__dirname, '../..');
const outFile = path.join(__dirname, 'progress-bar-rounded.g.json');
const write = process.argv.includes('--write');
const STEPS = 40;

async function main() {
  const browser = await chromium.launch(process.env.METERED_CHROMIUM ? { executablePath: process.env.METERED_CHROMIUM } : {});
  const out = { baseui: require('baseui/package.json').version, chromium: browser.version(), steps: STEPS, paths: [] };
  try {
    const page = await browser.newPage();
    for (const size of [SIZE.small, SIZE.medium, SIZE.large]) {
      const { viewBox, d } = attributes(size);
      await page.setContent(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="${viewBox.join(' ')}" width="${viewBox[2]}" height="${viewBox[3]}"><path id="p" d="${d}" /></svg>`);
      const measured = await page.evaluate((steps) => {
        const p = document.getElementById('p');
        const length = p.getTotalLength();
        const points = [];
        for (let i = 0; i <= steps; i++) {
          const at = p.getPointAtLength((length * i) / steps);
          points.push([at.x, at.y]);
        }
        return { length, points };
      }, STEPS);
      out.paths.push({ size, d, ...measured });
    }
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
