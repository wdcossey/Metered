# Third-party licences

Each third-party notice Metered carries, once. Metered's own code is under the Apache License 2.0
([`LICENSE`](../LICENSE)); these cover what it takes from others. Each package packs the ones it needs into a
`licences/` folder of its own, under the same names. CI's `build-test` job packs Metered.Fonts, Metered.Controls and
Metered.Fonts.Flags and fails if one of theirs is missing (Metered.Themes, which carries only `baseweb.txt`, isn't packed
there).

| File | What it covers | Packed in |
|---|---|---|
| `baseweb.txt` | Base Web (`baseui` 18.2.0), MIT, © Uber Technologies, Inc.: the design, the tokens, the ported style functions, the font families' names | Metered.Themes, Metered.Controls, Metered.Fonts |
| `flagkit.txt` | FlagKit, MIT, © 2016 Bowtie AB: PhoneInput's flag pictures, through Base Web | Metered.Controls |
| `react-input-mask.txt` | react-input-mask 2.0.4, MIT, © 2016 Nikita Lobachev: MaskedInput's rules, ported | Metered.Controls |
| `ofl-instrument-sans.txt` | Instrument Sans, SIL Open Font License 1.1: the UberMoveText substitute | Metered.Fonts |
| `ofl-figtree.txt` | Figtree, SIL Open Font License 1.1: the UberMove substitute | Metered.Fonts |
| `twemoji-flags-notice.md` | The flag font's credit and what Metered changed (Twemoji's art, Mozilla's font) | Metered.Fonts.Flags |
| `cc-by-4.0.txt` | Creative Commons Attribution 4.0 International's legal code: Twemoji's art | Metered.Fonts.Flags |
| `twemoji-colr.txt` | Mozilla's twemoji-colr notice (Twemoji Mozilla 0.7.0, the font), Apache 2.0 | Metered.Fonts.Flags |
| `apache-2.0.txt` | The Apache License 2.0's full text, from apache.org, as Mozilla's notice names it | Metered.Fonts.Flags |
