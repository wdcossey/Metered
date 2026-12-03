# Proposal: flag emoji where the platform has none (#236)

Status: **decided 2026-12-03, built** (#236): `Metered.Fonts.Flags` (`src/Metered.Fonts.Flags/`), Twemoji Mozilla
0.7.0's flags as COLRv0, the regional indicators only, on only where the platform lacks flags, and the sample turns it
on. Built as recommended below, but the subset was made by `tools/fonts/flags.py` with fontTools (not a Node tool: the
HarfBuzz subsetter npm ships, harfbuzzjs 1.6.4, drops the `COLR` and `CPAL` tables; since #249 it is made by
`tools/fonts/flags.cs`, a .NET file-based app that ports fontTools 4.69.1's subset of this font and makes the same
bytes) and the family is named
"Metered Twemoji Flags". Its tests run on CI's Linux runner only, so the Windows column below is still read from Skia's
source, not run (a Windows test job is a CI change, not made: Windows is left to #230's hands-on check, kept
2026-12-03, third decisions page; so are the family's name keeping "Twemoji", on by default on Linux, bold and italic
synthesised from the one face, and the narrow port of fontTools over HarfBuzz). Its notices are in the repository's
`licenses/` since that page (`cc-by-4.0.txt`, `twemoji-flags-notice.md`, `twemoji-colr.txt`, and `apache-2.0.txt`, the
Apache License 2.0's full text), packed in the package's `licenses/`; the paths under "Licence files" below are the
proposal's. Not published: publishing to NuGet is a separate
go-ahead. The measurements below were made
before, from fonts downloaded outside the repository; the spike (`tests/Metered.Tests/Spikes/FlagEmojiSpike.cs`) runs
only by hand.

## The problem

Base Web draws a country's flag as an emoji (`iso2FlagEmoji`, `phone-input/utils.js`): two regional indicator symbols,
U+1F1E6 to U+1F1FF, which the platform's emoji font draws as one flag. So does Metered's PhoneInput (#89,
`docs/controls/PhoneInput/README.md`, known difference 6). Where the platform's font has no flags, the pair is drawn
as two letters:

- **Windows.** Segoe UI Emoji has no flags, and a browser on Windows shows the two letters. Chromium does not plan to
  add them there ([Chromium issue 1209677](https://bugs.chromium.org/p/chromium/issues/detail?id=1209677#c5), as
  quoted by the polyfill below).
- **Linux, measured here.** The headless test machine has Noto Color Emoji (its COLRv1 cut) installed, and still
  Avalonia 12.1.4's fallback for U+1F1FF picks the first font that has the code point, Adwaita Mono, which draws each
  letter in a dotted box. The black flag and tag sequence for England, which Adwaita Mono lacks, goes on to Noto Color
  Emoji and is drawn as a flag. (The spike's "no fallback" line, below.)
- **Android, iOS, macOS** have flag emoji in their system fonts (Noto Color Emoji, Apple Color Emoji). Whether
  Avalonia's fallback reaches them on a device is part of #230.

## The candidates

Every font below draws all of Base Web's 241 countries (checked: each pair of `PhoneInputCountries.g.cs` is a ligature
in its `GSUB`).

| Font, version | Where | Licence of the art and the font | Formats shipped | Flags |
|---|---|---|---|---|
| **Noto Color Emoji** 2.051 | [googlefonts/noto-emoji](https://github.com/googlefonts/noto-emoji/tree/v2.051/fonts) at tag `v2.051` | [OFL 1.1](https://github.com/googlefonts/noto-emoji/blob/v2.051/fonts/LICENSE) for the fonts, no Reserved Font Name. The flag pictures come from Wikipedia and are public domain or exempt ([region-flags/LICENSE](https://github.com/googlefonts/noto-emoji/blob/v2.051/third_party/region-flags/LICENSE)) | CBDT/CBLC (`NotoColorEmoji.ttf`, and a ready `NotoColorEmoji-flagsonly.ttf`), COLRv1 (`Noto-COLRv1.ttf`). No COLRv0 | 259 pairs, 4 tag sequences (the flags-only file: none) |
| **Twemoji Mozilla** 0.7.0 (Twemoji 14.0.1's art) | [mozilla/twemoji-colr](https://github.com/mozilla/twemoji-colr/releases/tag/v0.7.0), release `v0.7.0` | Art: [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/legalcode), Twitter's Twemoji. The font's build code: Apache 2.0, Mozilla ([LICENSE.md](https://github.com/mozilla/twemoji-colr/blob/v0.7.0/LICENSE.md)) | COLRv0 | 258 pairs, 4 tag sequences |
| **OpenMoji** 17.0.0 | [hfg-gmuend/openmoji](https://github.com/hfg-gmuend/openmoji/releases/tag/17.0.0), `openmoji-font.zip` | Art: [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/legalcode) ([README, License](https://github.com/hfg-gmuend/openmoji/blob/17.0.0/README.md#license)) | COLRv0, COLRv1, CBDT, sbix, SVG (and COLR with SVG) | 259 pairs, 45 tag sequences |

Also looked at, not candidates: Twemoji's maintained fork ([jdecked/twemoji](https://github.com/jdecked/twemoji)
17.0.3, art CC BY 4.0) ships SVG and PNG, no font: a font of its flags would be built with a tool such as
[nanoemoji](https://github.com/googlefonts/nanoemoji), which is how a newer Twemoji Mozilla would come about. The
TalkJS [country-flag-emoji-polyfill](https://github.com/talkjs/country-flag-emoji-polyfill) is the same idea for
browsers on Windows: its "Twemoji Country Flags" is a `pyftsubset` of Twemoji Mozilla to the regional indicators, the
black flag and the tags, 77 kB as WOFF2 (its `build/make-font.sh`). Segoe UI Emoji and Apple Color Emoji can't be
redistributed. Microsoft's Fluent Emoji (MIT) has no country flags.

### What each licence asks of a package and of an app

- **OFL 1.1 (Noto).** "Original or Modified Versions of the Font Software may be bundled, redistributed and/or sold
  with any software, provided that each copy contains the above copyright notice and this license" (condition 2); but
  not "sold by itself" (condition 1). A subset is a Modified Version; with no Reserved Font Name it may keep its name.
  Nothing is asked of an app beyond shipping the licence with the font, which the package does, as `Metered.Fonts`
  does today.
- **CC BY 4.0 (Twemoji's art).** Share and adapt for any purpose, if the licensor is credited, the licence linked, and
  changes indicated (§3(a)); no added restrictions. A subset is an adaptation: the package says so. The credit has to
  reach whoever sees the work, so it is a duty every app that ships the package takes on. Twemoji's own guidance makes
  that light: "a mention in a project README or an 'About' section ... In mobile applications, a common place would be
  in the Settings/About section" ([jdecked/twemoji README, Attribution Requirements](https://github.com/jdecked/twemoji/blob/v17.0.3/README.md#attribution-requirements)).
- **CC BY-SA 4.0 (OpenMoji).** As CC BY, and an adaptation must be shared under the same licence (§3(b)). A subset of
  the font is an adaptation, so the package's font is CC BY-SA; an app that only bundles it unchanged is a collection,
  but whether an app's own drawing that composes the glyphs is an adaptation is a question to keep away from apps.
  OpenMoji also asks for its credit line in an app's About.
- **NuGet.** nuget.org "only accepts license expressions that are approved by the Open Source Initiative or the Free
  Software Foundation" ([nuspec reference, license](https://learn.microsoft.com/en-us/nuget/reference/nuspec#license)).
  On the [SPDX license list](https://github.com/spdx/license-list-data/blob/main/json/licenses.json), `OFL-1.1`,
  `Apache-2.0` and `MIT` are both; `CC-BY-4.0` and `CC-BY-SA-4.0` are FSF libre, not OSI approved, so an expression such
  as `Apache-2.0 AND CC-BY-4.0` is accepted.

## What Avalonia 12.1.4's Skia draws

Avalonia 12.1.4 uses SkiaSharp 3.119.4 (`Avalonia.Skia`'s nuspec) and HarfBuzzSharp 8.3.1.3; SkiaSharp 3.119.4 is
Skia milestone 119 ([mono/skia at `7dbfc07`](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/include/core/SkMilestone.h),
the `externals/skia` of SkiaSharp `v3.119.4`). Which port draws a glyph depends on the platform
([SkiaSharp's native builds](https://github.com/mono/SkiaSharp/tree/v3.119.4/native)): FreeType, bundled, on Linux and
Android; DirectWrite on Windows (the GDI font manager is off); CoreText on macOS and iOS.

| Format | Linux (measured) | Android | Windows | macOS, iOS |
|---|---|---|---|---|
| COLRv0 | **yes** | yes: the same FreeType port | yes: `TranslateColorGlyphRun`, Windows 8.1 and later | yes: CoreText, macOS 10.13 and iOS 11 and later |
| COLRv1 | **yes** | yes: the same port | only where Skia was compiled with the Windows 11 SDK and the system has `IDWriteFontFace7` (Windows 11) | no: CoreText has no COLRv1 |
| CBDT/CBLC | **yes** | yes: the same port | by `DWRITE_GLYPH_IMAGE_FORMATS_PNG`, Windows 10 1607 and later, when DirectWrite calls the font a colour font | no |
| sbix | **yes** | yes: the same port | as CBDT | yes: Apple Color Emoji's own format |
| SVG | **no**: nothing drawn at all | no: the same port | no: Skia asks for an SVG decoder factory SkiaSharp doesn't set | not by Skia; by CoreText, untested |

The Linux column is the spike's: Avalonia.Headless with Skia, on Linux. The others are read from Skia's
source at that commit, not run:
[`SkFontHost_FreeType.cpp`](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/src/ports/SkFontHost_FreeType.cpp)
(COLRv1 under `TT_SUPPORT_COLRV1`; SVG only with `FT_CONFIG_OPTION_SVG` and a decoder factory),
[`SkScalerContext_win_dw.cpp`](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/src/ports/SkScalerContext_win_dw.cpp)
(`generateMetrics` tries COLRv1, COLR, SVG, then PNG, only when `fIsColorFont`; the COLRv1 paint reader under
`NTDDI_WIN11_ZN`),
[`SkScalerContext_mac_ct.cpp`](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/src/ports/SkScalerContext_mac_ct.cpp)
(colour glyphs drawn by CoreText). What CoreText and DirectWrite draw is what Safari and Chromium on them draw:
[caniuse, COLRv0](https://caniuse.com/colr) (Safari 11 on macOS 10.13 and iOS 11; Windows 8.1 and later) and
[COLRv1](https://caniuse.com/colr-v1) (no Safari).

**COLRv0 is the one format drawn everywhere.** CBDT is not drawn on Apple's platforms, COLRv1 not on Apple's nor on
Windows 10, SVG nowhere through SkiaSharp. A fallback font in a format a platform can't draw is worse than none: on
Linux the SVG font claimed the flags and drew nothing.

## The size of a flags-only subset

Subset with fontTools 4.69.1 (`pyftsubset`, every layout feature kept, as the polyfill does). Avalonia 12.1.4 reads no
WOFF2 (ADR 0003), so the package would carry the TTF; NuGet's zip compresses it about as `gzip -9` does.

| Font | Format | Whole font | Regional indicators only: TTF / gzip | With the black flag and tags: TTF |
|---|---|---|---|---|
| Twemoji Mozilla 0.7.0 | COLRv0 | 1.47 MB | **181 KB / 106 KB** | 183 KB |
| OpenMoji 17.0.0 | COLRv0 | 2.68 MB | 148 KB / 79 KB | 187 KB |
| OpenMoji 17.0.0 | COLRv1 | 2.40 MB | | 168 KB |
| OpenMoji 17.0.0 | CBDT / sbix | 6.70 MB | | 214 KB |
| Noto Color Emoji 2.051 | CBDT (136 px pictures) | 10.7 MB | 874 KB / 816 KB | 887 KB (Noto's own flags-only file: 873 KB) |
| Noto Color Emoji 2.051 | COLRv1 (waved flags, 17 359 glyphs) | 4.99 MB | 1.98 MB / 1.05 MB | 2.03 MB |

For scale: the eight faces of `Metered.Fonts` are 578 KB; PhoneInput's 241 flag PNGs in `Metered.Controls` 142 KB.

## The spike

`FlagEmojiSpike` (by hand: `METERED_FLAG_FONTS` names a folder of `.ttf` files; `METERED_FLAG_OUT` keeps the drawings)
draws ZA, GB and England at 48 px in each font, then draws "Phone 🇿🇦 +27, 🇬🇧 +44, 🏴󠁧󠁢󠁥󠁮󠁧󠁿" in Base Web's
`UberMoveText` (Instrument Sans) with each font as a `FontManagerOptions.FontFallbacks` entry, twice: for the regional
indicators U+1F1E6–1F1FF alone (what this proposal recommends), and for those with the black flag U+1F3F4 and the tags
U+E0061–E007F. It counts the drawing's colourful pixels (the text's own antialiased edges alone give 1 204) and its
glyphs. Run on 2026-12-03, on Linux:

- With no fallback: drawn in Instrument Sans, Adwaita Mono (ZA and GB as boxed letters) and Noto Color Emoji
  (England); 23 glyphs, 2 775 colourful pixels.
- With each COLRv0, COLRv1, CBDT and sbix font as the fallback for the regional indicators alone: 21 glyphs, ZA and GB
  each one glyph (the pair shaped together as a ligature in the fallback font, the rest of the text still Instrument
  Sans), both drawn in colour (4 078 colourful pixels for Twemoji's subset, 4 958 for Noto's CBDT); England left to the
  platform, here Noto Color Emoji. Claiming the black flag and the tags too draws England in the fallback font as well
  (4 023 for Twemoji's).
- With the SVG-only OpenMoji: the flags take up their room and nothing is drawn (1 202 colourful pixels with all three
  claimed, the text's alone; drawn on its own, the font gives none).
- Noto's own flags-only file has no tag sequences: England went on to the system's font either way.

So the mechanism works as a package would use it: Avalonia's `FontManager.TryMatchCharacter` tries `FontFallbacks`
before anything else (`FontManager.cs` at 12.1.4: "A fallback is fullfilled before anything else when the font manager
tries to match a specific codepoint", `FontManagerOptions.cs`), only for a code point the run's own font lacks, and
a regional indicator pair falls back to one font and is shaped there as one flag.

Not tried: Windows, macOS, iOS or Android. Windows is where it matters: the package's own tests, run on CI's Windows runner, would measure it before any release (see the recommendation).

## How an app turns it on

Avalonia takes fallbacks only from `FontManagerOptions`, and keeps only the last options an `AppBuilder` is given
(`WithMeteredFonts`' remarks). So the package gives its fallback as data an app adds to its options, as well as an
`AppBuilder` extension for an app with no other options:

```csharp
// The package: no dependency but Avalonia.
public static class FlagEmoji
{
    // The fallback, U+1F1E6-1F1FF to avares://<package>/Assets#<family>: no collection to register.
    public static IReadOnlyList<FontFallback> Fallbacks { get; }

    // options with the fallback put first, everything else kept; by default only where the platform lacks flags.
    public static FontManagerOptions With(FontManagerOptions? options = null, FlagEmojiWhere where = FlagEmojiWhere.PlatformLacksFlags);
}

public static AppBuilder WithFlagEmoji(this AppBuilder builder, FontManagerOptions? options = null,
    FlagEmojiWhere where = FlagEmojiWhere.PlatformLacksFlags);

// An app on Metered: one set of options.
AppBuilder.Configure<App>().UsePlatformDetect().WithMeteredFonts(FlagEmoji.With());
```

`WithMeteredFonts` already keeps an app's `FontFallbacks`, so it needs no change.

**Which code points.** Only the regional indicators, U+1F1E6–1F1FF. Claiming U+1F3F4 (the black flag) too would bring
England, Scotland and Wales, which none of Base Web's 241 countries is, at the cost of splitting the pirate flag
(U+1F3F4 U+200D U+2620) between two fonts; the tag letters are useless without it. The subset then needs only the
regional indicators: 181 KB for Twemoji's.

**Where.** A fallback is tried before the platform's fonts, so wherever it is on it replaces the platform's flags.
Base Web leaves the flags to the platform, and a browser draws the platform's, so the faithful default is on only where
the platform has none: **Windows, and Linux and FreeBSD** (whose fallback order isn't the app's to fix, as measured
above), and **the browser** (WebAssembly: Skia there sees no system font). Off on Android, iOS and macOS, so a phone
draws its own flags, as Chrome or Safari on it would. `FlagEmojiWhere.Everywhere` for an app that wants one look on
every platform, `Nowhere` to turn it off in a build. The platform is read from `OperatingSystem`; asking the platform's
font manager whether its fallback shapes a pair as one glyph would be better, but Avalonia's `IFontManagerImpl` is not
public in 12, and options are read before any font is.

## Could it stand alone

Yes. It needs Avalonia and a font, nothing of Metered or Base Web: any Avalonia app on Windows that shows a country's
flag has the same problem. Two names fit:

- `Metered.Fonts.Flags`: in Metered's family, beside `Metered.Fonts`, versioned and released with it, and found by
  Metered's users; an app outside Metered can take it, but the name doesn't say so.
- A name of its own, for example `FlagEmoji.Avalonia`, in its own repository or this one: easier to find for other
  apps, but a second product to release. (An `Avalonia.*` ID is the Avalonia team's prefix and isn't ours to take.)

## Recommendation

**`Metered.Fonts.Flags`: Twemoji Mozilla 0.7.0's flags as COLRv0, subset to U+1F1E6–1F1FF.**

- **Why Twemoji.** COLRv0 is the only format every platform's Skia draws, and only Twemoji and OpenMoji ship it.
  Twemoji's CC BY 4.0 asks for a credit; OpenMoji's CC BY-SA 4.0 adds share-alike, which a library shouldn't hand on to
  every app. Noto's OFL is the easiest licence, but Noto ships no COLRv0: its CBDT is not drawn on Apple's platforms,
  its COLRv1 not on Windows 10, and either is five to eleven times the size. Twemoji's flags are also the ones the
  browser polyfill and Firefox (which ships Twemoji Mozilla on Windows) draw.
- **Size.** One TTF of 181 KB (106 KB compressed in the package), 258 flags, every one of Base Web's 241 countries.
- **Licence files.** `fonts/TwemojiFlags/LICENSE-CC-BY-4.0.txt` (the licence's legal code), `fonts/TwemojiFlags/NOTICE.md`
  (the credit: "Flag emoji from Twemoji, © Twitter, Inc. and other contributors, CC BY 4.0, via Mozilla's
  twemoji-colr 0.7.0 (Apache 2.0); subset to the regional indicator flags and renamed by Metered"), and
  `LICENSE-twemoji-colr.txt` (Mozilla's Apache 2.0 notice), packed as `Metered.Fonts` packs `OFL.txt`; the package's own
  code under the repository's Apache 2.0. `PackageLicenseExpression`: `Apache-2.0 AND CC-BY-4.0`. The package's README
  tells an app it must credit Twemoji where it credits its other licences (an About page). CI's `build-test` job
  checks the files are in the package, as it does for `Metered.Fonts`.
- **How it is made.** A generator under `tools/` downloads the pinned release by its SHA-256, subsets it with fontTools
  and renames the family (so it never clashes with an installed Twemoji Mozilla), and writes the TTF to `fonts/`, the one
  copy, with its source and hash recorded; `--check` regenerates and compares. Its tests run on CI's Linux and Windows
  runners, so the Windows column above is measured there before release, not assumed.
- **Off where the platform has flags** (Android, iOS, macOS), on elsewhere; `Everywhere` and `Nowhere` for an app.
- **Not a dependency of `Metered.Controls`.** PhoneInput stays as Base Web's: emoji by default, the platform's. An app
  opts in with `FlagEmoji.With()`; the sample takes it on Windows and Linux so its pictures show flags.

The alternative worth weighing: **a COLRv0 font built from the public-domain flags Noto uses**
(`third_party/region-flags/svg`, compiled with nanoemoji). No credit to hand on, flat flags as Wikipedia draws them, but
a font Metered builds and maintains itself, of a size not measured here.

## For the developer to decide (decided 2026-12-03)

Decided: 1, `Metered.Fonts.Flags`; 2, Twemoji; 3, only where the platform lacks flags, an app able to force
everywhere or nowhere; 4, yes. Publishing stays a separate go-ahead.


1. A new package at all, and which: `Metered.Fonts.Flags` (recommended), a name of its own, or none (PhoneInput's
   `StyledFlag` pictures, already built, are the way to flags everywhere today).
2. Twemoji (CC BY 4.0, a credit every app must give) or a font built from Noto's public-domain flags (no credit, more
   work), or Noto's CBDT (OFL, 874 KB, not drawn on Apple's platforms, which have their own flags anyway).
3. On only where the platform lacks flags (recommended, as a browser), or everywhere by default.
4. Whether the sample turns it on, so `PREVIEW.md`'s PhoneInput pictures show flags.

## Sources

Fonts and art, each read at the version named: [googlefonts/noto-emoji `v2.051`](https://github.com/googlefonts/noto-emoji/tree/v2.051)
(`fonts/`, `fonts/LICENSE`, `README.md`, `third_party/region-flags/LICENSE`);
[mozilla/twemoji-colr `v0.7.0`](https://github.com/mozilla/twemoji-colr/tree/v0.7.0) (`LICENSE.md`,
`twe-svg.zip.version.txt`: Twemoji 14.0.1); [jdecked/twemoji `v17.0.3`](https://github.com/jdecked/twemoji/tree/v17.0.3)
(`LICENSE-GRAPHICS`, `README.md`); [hfg-gmuend/openmoji `17.0.0`](https://github.com/hfg-gmuend/openmoji/tree/17.0.0)
(`README.md`, the font release); [talkjs/country-flag-emoji-polyfill](https://github.com/talkjs/country-flag-emoji-polyfill)
(`build/make-font.sh`, `LICENSE.md`, `README.md`). Licences: [SIL OFL 1.1](https://openfontlicense.org/open-font-license-official-text/),
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/legalcode), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/legalcode).
Rendering: Avalonia [`12.1.4`](https://github.com/AvaloniaUI/Avalonia/tree/12.1.4) (`src/Avalonia.Base/Media/FontManager.cs`,
`FontManagerOptions.cs`, `FontFallback.cs`); [SkiaSharp `v3.119.4`](https://github.com/mono/SkiaSharp/tree/v3.119.4)
(`native/*/build.cake`, `externals/skia`); Skia at [mono/skia `7dbfc07`](https://github.com/mono/skia/tree/7dbfc07dd33181f84e0958afb7ee805c6c769f0b)
(`src/ports/`). Packaging: [nuspec reference](https://learn.microsoft.com/en-us/nuget/reference/nuspec#license),
[SPDX license list](https://spdx.org/licenses/). Subsetting: [fontTools](https://github.com/fonttools/fonttools) 4.69.1.
