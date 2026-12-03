"""The flag font of Metered.Fonts.Flags (#236, docs/proposals/flag-emoji.md).

Twemoji Mozilla 0.7.0's country flags: its regional indicator symbols U+1F1E6 to U+1F1FF and the flags their pairs make
(its GSUB `ccmp` ligatures), as COLRv0, subset with fontTools (pinned in tools/fonts/requirements.txt) and renamed, so it
never clashes with an installed Twemoji Mozilla. Writes fonts/TwemojiFlags/MeteredTwemojiFlags.ttf, the one copy in the
repository, and fonts/TwemojiFlags/source.json, what it was made from and its hash. Never edit either by hand.

    python3 tools/fonts/flags.py --source <Twemoji.Mozilla.ttf>   make it from the release's file, checked by its hash
    python3 tools/fonts/flags.py --download                       the same, downloading the release's file first
    python3 tools/fonts/flags.py --check                          offline: the committed font is the one source.json records
    python3 tools/fonts/flags.py --check --source <file>          and making it again gives the same bytes
    python3 tools/fonts/flags.py --check --download

The subset is deterministic: the same release and the same fontTools make the same bytes (the head table's modified
time is the release's, not the run's). Plain --check needs no network and no fontTools: the tests check the packed
font's hash against source.json too (Typography/FlagEmojiTests), so CI holds the committed font to its record without
downloading anything.
"""

import argparse
import hashlib
import io
import json
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "fonts" / "TwemojiFlags"
FONT = "MeteredTwemojiFlags.ttf"
RECORD = "source.json"

# The release, pinned by its hash: mozilla/twemoji-colr v0.7.0 (Twemoji 14.0.1's art).
UPSTREAM = {
    "name": "Twemoji Mozilla 0.7.0",
    "url": "https://github.com/mozilla/twemoji-colr/releases/download/v0.7.0/Twemoji.Mozilla.ttf",
    "sha256": "6d90152ee0d29e82fe2a87793af5aa4b7ad13e6538360889e141e81ed299ee8e",
    "bytes": 1474284,
}
FONTTOOLS = "4.69.1"

# The regional indicator symbols, A to Z: the only code points kept.
FIRST, LAST = 0x1F1E6, 0x1F1FF

FAMILY = "Metered Twemoji Flags"
POSTSCRIPT = "MeteredTwemojiFlags-Regular"

# The name table's records, on both platforms the release has (Macintosh Roman and Windows English): the family renamed,
# and the credit and the change, as CC BY 4.0 section 3(a) asks, in the font itself.
NAMES = {
    0: "Flag art: Twemoji, Copyright 2019 Twitter, Inc and other contributors, CC BY 4.0. "
       "Font: Twemoji Mozilla 0.7.0, Copyright 2016-2018 Mozilla Foundation, Apache 2.0.",
    1: FAMILY,
    2: "Regular",
    3: f"{POSTSCRIPT};twemoji-colr 0.7.0",
    4: FAMILY,
    5: "Version 0.7.0",
    6: POSTSCRIPT,
    10: "Twemoji Mozilla 0.7.0's regional indicator flags, subset to U+1F1E6-1F1FF and renamed by Metered "
        "(Metered.Fonts.Flags). Changed from the original: every other glyph removed, the family renamed.",
    13: "The flag art is licensed under CC BY 4.0 (Creative Commons Attribution 4.0 International); "
        "the font's build is Mozilla's, under the Apache License 2.0.",
    14: "https://creativecommons.org/licenses/by/4.0/legalcode",
}


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def make(upstream: bytes) -> tuple[bytes, str]:
    """The font and its record, from the release's bytes."""
    import fontTools
    from fontTools import subset
    from fontTools.ttLib import TTFont

    if fontTools.version != FONTTOOLS:
        sys.exit(f"fontTools {fontTools.version}, not {FONTTOOLS}: pip install -r tools/fonts/requirements.txt")
    if sha256(upstream) != UPSTREAM["sha256"]:
        sys.exit(f"not {UPSTREAM['name']}: its SHA-256 is {sha256(upstream)}, not {UPSTREAM['sha256']}")

    font = TTFont(io.BytesIO(upstream), recalcTimestamp=False)
    options = subset.Options()
    options.layout_features = ["*"]  # every feature, as the TalkJS polyfill keeps them: the flags are ccmp ligatures
    options.name_IDs = []  # the names are all written below
    options.drop_tables += ["FFTM"]  # FontForge's timestamps, which fontTools can't subset
    options.notdef_outline = True
    options.recalc_timestamp = False
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=range(FIRST, LAST + 1))
    subsetter.subset(font)

    name = font["name"]
    name.names = []
    for name_id, text in NAMES.items():
        name.setName(text, name_id, 1, 0, 0)
        name.setName(text, name_id, 3, 1, 0x409)
    font["post"].formatType = 3.0  # no glyph names: the release's are of the glyphs taken out too

    verify(font)
    out = io.BytesIO()
    font.save(out)
    data = out.getvalue()
    return data, json.dumps(record(data), indent=2) + "\n"


def record(data: bytes) -> dict:
    """What source.json says of the font made of `data`: the release, how it was made, the font's hash."""
    return {
        "comment": "Written by tools/fonts/flags.py: never edit it by hand. What the font was made from, and its hash.",
        "upstream": UPSTREAM,
        "made": {
            "tool": "tools/fonts/flags.py",
            "subsetter": f"fontTools {FONTTOOLS}",
            "codepoints": f"U+{FIRST:X}-{LAST:X}",
            "layoutFeatures": "all",
            "family": FAMILY,
        },
        "font": {"file": FONT, "sha256": sha256(data), "bytes": len(data)},
    }


def verify(font) -> None:
    """What the font must be: COLR version 0 with its palette, no other colour format, A to Z mapped, every flag in colour."""
    for tag in ("COLR", "CPAL", "GSUB", "cmap", "glyf", "name"):
        if tag not in font:
            sys.exit(f"the subset has no {tag} table")
    for tag in ("SVG ", "CBDT", "CBLC", "sbix"):
        if tag in font:
            sys.exit(f"the subset has a {tag.strip()} table")
    colr = font["COLR"]
    if colr.version != 0:
        sys.exit(f"the subset's COLR is version {colr.version}, not 0")
    cmap = font.getBestCmap()
    if sorted(cmap) != list(range(FIRST, LAST + 1)):
        sys.exit("the subset maps more or less than the regional indicators")
    # An Extension lookup (type 7) holds its subtable inside it: unwrapped, so no ligature is left unchecked.
    subtables = [
        getattr(table, "ExtSubTable", table)
        for lookup in font["GSUB"].table.LookupList.Lookup
        for table in lookup.SubTable
    ]
    ligatures = [lig.LigGlyph for table in subtables for ligs in getattr(table, "ligatures", {}).values() for lig in ligs]
    if not ligatures:
        sys.exit("the subset has no flag ligatures")
    uncoloured = [g for g in ligatures if g not in colr.ColorLayers]
    if uncoloured:
        sys.exit(f"flags with no colour layers: {uncoloured[:5]}")


def download() -> bytes:
    """The release's file, read into memory: nothing is left on disk."""
    with urllib.request.urlopen(UPSTREAM["url"], timeout=120) as response:
        return response.read()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--check", action="store_true", help="fail unless the committed font is what its record says")
    upstream = parser.add_mutually_exclusive_group()
    upstream.add_argument("--source", type=Path, help="the release's Twemoji.Mozilla.ttf")
    upstream.add_argument("--download", action="store_true", help="download the release's file")
    args = parser.parse_args()

    def source() -> bytes | None:
        return args.source.read_bytes() if args.source else download() if args.download else None

    font_path, record_path = OUT_DIR / FONT, OUT_DIR / RECORD
    if args.check:
        recorded = record_path.read_text(encoding="utf-8")
        committed = font_path.read_bytes()
        # The whole record, as this script would write it of the committed font: its hash, and the release, tool and
        # names the script now says, so a change to them without the font made again fails here too.
        if recorded != json.dumps(record(committed), indent=2) + "\n":
            sys.exit(f"fonts/TwemojiFlags/{FONT} and {RECORD} are not what this script records: make the font again")
        upstream_bytes = source()
        if upstream_bytes is None:
            print(f"{FONT} is the font {RECORD} records (not made again: give --source or --download)")
            return
        data, text = make(upstream_bytes)
        stale = [n for n, same in ((FONT, data == committed), (RECORD, text == record_path.read_text(encoding="utf-8"))) if not same]
        if stale:
            sys.exit("Out of date: " + ", ".join(stale))
        print(f"{FONT} and {RECORD} are what {UPSTREAM['name']} makes")
        return

    upstream_bytes = source()
    if upstream_bytes is None:
        sys.exit("give --source <Twemoji.Mozilla.ttf> or --download")
    data, text = make(upstream_bytes)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    font_path.write_bytes(data)
    record_path.write_text(text, encoding="utf-8", newline="\n")
    print(f"wrote fonts/TwemojiFlags/{FONT} ({len(data)} bytes) and {RECORD}")


if __name__ == "__main__":
    main()
