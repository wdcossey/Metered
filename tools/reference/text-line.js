// text-line.oracle.json (#259): where a browser draws text on its line, from text-line-chromium.js's measurement in headless
// Chromium with Metered's fonts (text-line.g.json), checked against the fonts and the baseui it was made with, so CI checks
// it with no browser. Each of Base Web's type tokens on a line of its own (its baseline and the rows its text inks), and
// the parts of Base Web's controls whose text is set in LabelSmall or font250, a line shorter than its font (their boxes
// and the rows their text inks).
'use strict';

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

function oracle(version) {
  const file = path.join(__dirname, 'text-line.g.json');
  const g = JSON.parse(fs.readFileSync(file, 'utf8'));
  for (const { file: font, sha256 } of Object.values(g.fonts)) {
    const now = crypto.createHash('sha256').update(fs.readFileSync(path.join(__dirname, '../..', font))).digest('hex');
    if (now !== sha256) throw new Error(`text-line.g.json is stale (${font} changed): run node tools/reference/text-line-chromium.js --write`);
  }
  if (g.baseui !== version) throw new Error('text-line.g.json is stale (baseui changed): run node tools/reference/text-line-chromium.js --write');
  return { baseui: version, chromium: g.chromium, scale: g.scale, sample: g.sample, tokens: g.tokens, lines: g.lines, controls: g.controls };
}

module.exports = { oracle };
