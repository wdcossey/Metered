# Metered.Fonts.Flags

Country flag emoji for Avalonia apps where the platform's own fonts have none. A flag emoji is two regional indicator
symbols (U+1F1E6 to U+1F1FF) that a colour emoji font draws as one flag: Windows' Segoe UI Emoji has no flags, so 🇿🇦
is drawn there as the letters "ZA", and on Linux Avalonia's fallback can reach a font that draws the letters first. This
package gives Avalonia a font fallback for those code points alone: Twemoji's 258 country flags, as COLRv0, the one
colour font format Skia draws on every platform (182 KB). Its family is "Metered Twemoji Flags": the name keeps
"Twemoji" (kept 2026-12-03, third decisions page).

It needs Avalonia and nothing else: Metered's controls (PhoneInput's flags) are one use; any Avalonia app is another.

## Use

```csharp
using Metered.Fonts.Flags;

// With Metered.Fonts: one set of font options, through both.
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .WithMeteredFonts(FlagEmoji.With());

// Without it:
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .WithFlagEmoji();
```

Avalonia keeps only the last `FontManagerOptions` an app's builder is given, so an app's own options go through
`FlagEmoji.With(options)` (its default family, mappings and fallbacks kept, the flags' fallback first), and the result
is given once.

**Where it is on.** By default (`FlagEmojiWhere.PlatformLacksFlags`) only where the platform's fonts aren't taken to
draw flags: Windows (Segoe UI Emoji has none), the browser, and Linux and FreeBSD, where an emoji font with flags may be
installed but Avalonia's fallback can reach a font that draws the two letters first (so there it replaces an installed
emoji font's flags). Off on Android, iOS and macOS, whose own emoji fonts draw flags, as a browser
there draws them. `FlagEmojiWhere.Everywhere` draws Twemoji's flags on every platform; `FlagEmojiWhere.Nowhere` turns
it off. `FlagEmoji.IsOn()` says whether it is on here. On by default on Linux too (kept 2026-12-03, third decisions
page). Its tests run on Linux only: on Windows, the flags drawn in a real window are left to #230's hands-on check, with
no Windows test job (kept 2026-12-03, third decisions page).

In bold or italic text Avalonia draws the flag as its synthesised bold or oblique (the font has one face), as it does
any font with one face, the platform's emoji font too: a slightly heavier or slanted flag (one face, kept 2026-12-03,
third decisions page).

Only the regional indicators fall back to it: the rest of a text, its other emoji, and the subdivision flags (England,
Scotland, Wales: a black flag and tag letters) are the platform's.

## Attribution: what an app owes

The flags are **Twemoji**'s art, © Twitter, Inc and other contributors, licensed under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), built into a font by Mozilla (Twemoji Mozilla 0.7.0,
Apache 2.0) and subset by Metered. CC BY 4.0 asks whoever shares the art to credit it, link the licence and say it was
changed, and **an app that ships this package shares it**. So credit it where the app credits its other licences (an
About or licences page, or the README), for example:

> Flag emoji from Twemoji, © Twitter, Inc and other contributors, licensed under CC BY 4.0
> (https://creativecommons.org/licenses/by/4.0/); via Mozilla's Twemoji Mozilla 0.7.0, subset to the country flags by
> Metered.

The package carries, in its `licences/` folder, the licence's legal code (`cc-by-4.0.txt`), the credit and the changes
made (`twemoji-flags-notice.md`), Mozilla's notice (`twemoji-colr.txt`) and the Apache License 2.0's full text
(`apache-2.0.txt`); in Metered's repository they are in `licences/`. Neither Twitter nor Mozilla endorses this package
or any app that uses it.

Licence: `Apache-2.0 AND CC-BY-4.0`: the package's code Apache 2.0, the flags CC BY 4.0.
