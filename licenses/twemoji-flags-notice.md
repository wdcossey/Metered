# Metered Twemoji Flags: notice

`MeteredTwemojiFlags.ttf`, the font of Metered.Fonts.Flags (`fonts/TwemojiFlags/` in Metered's repository), is the
country flags of Twemoji Mozilla 0.7.0, the font Mozilla builds of Twemoji's art.

- **The art:** Twemoji, Copyright 2019 Twitter, Inc and other contributors (<https://github.com/twitter/twemoji>, its
  art 14.0.1), licensed under the Creative Commons Attribution 4.0 International licence (CC BY 4.0):
  <https://creativecommons.org/licenses/by/4.0/>. Its legal code is `cc-by-4.0.txt`, beside this file.
- **The font:** Twemoji Mozilla 0.7.0, from Mozilla's twemoji-colr, Copyright 2016-2018 Mozilla Foundation, under the
  Apache License 2.0 (<https://github.com/mozilla/twemoji-colr/releases/tag/v0.7.0>, `Twemoji.Mozilla.ttf`, SHA-256
  `6d90152ee0d29e82fe2a87793af5aa4b7ad13e6538360889e141e81ed299ee8e`). Its licence file is `twemoji-colr.txt`, beside
  this file, and the Apache License 2.0's full text is `apache-2.0.txt`, beside it too.

**Changed from the original, by Metered:** subset, as fontTools 4.69.1 subsets it, to the regional indicator symbols
U+1F1E6 to U+1F1FF and the 258 flags their pairs make, every other glyph removed; the family renamed from "Twemoji
Mozilla" to "Metered Twemoji Flags", its name table rewritten with this credit, and its glyph names dropped. The flags'
drawings are unchanged. `tools/fonts/flags.cs` makes it from the release's file, and `fonts/TwemojiFlags/source.json`
records both hashes.

Neither Twitter nor Mozilla endorses Metered or any app that uses this font.

## What an app owes

CC BY 4.0 asks whoever shares the art to credit it, link the licence and say it was changed. An app that ships
`Metered.Fonts.Flags` shares it, so it gives the credit where it credits its other licences (an About or licences page,
or its README), for example:

> Flag emoji from Twemoji, Copyright 2019 Twitter, Inc and other contributors, licensed under CC BY 4.0
> (https://creativecommons.org/licenses/by/4.0/); via Mozilla's Twemoji Mozilla 0.7.0, subset to the country flags by
> Metered.
