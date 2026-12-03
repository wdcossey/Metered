// The flag font of Metered.Fonts.Flags (#236, docs/proposals/flag-emoji.md), as a .NET file-based app (#249).
//
// Twemoji Mozilla 0.7.0's country flags: its regional indicator symbols U+1F1E6 to U+1F1FF and the flags their pairs make
// (its GSUB `ccmp` ligatures), as COLRv0, subset and renamed, so it never clashes with an installed Twemoji Mozilla.
// Writes fonts/TwemojiFlags/MeteredTwemojiFlags.ttf, the one copy in the repository, and fonts/TwemojiFlags/source.json,
// what it was made from and its hash. Never edit either by hand. Needs only the .NET SDK (global.json's): no package.
//
//     dotnet run tools/fonts/flags.cs -- --source <Twemoji.Mozilla.ttf>   make it from the release's file, checked by its hash
//     dotnet run tools/fonts/flags.cs -- --download                       the same, downloading the release's file first
//     dotnet run tools/fonts/flags.cs -- --check                          offline: the committed font is the one source.json records
//     dotnet run tools/fonts/flags.cs -- --check --source <file>          and making it again gives the same bytes
//     dotnet run tools/fonts/flags.cs -- --check --download
//
// The subsetter is fontTools 4.69.1's `subset`, which made the font first (#236, through a Python script this replaces,
// with every layout feature, .notdef's outline kept, no name kept, FFTM dropped and no new timestamp), ported for exactly
// what this font holds, so it makes the same bytes: the closure over cmap, GSUB, COLR and glyf; each simple glyph decoded and written again with
// fontTools' greedy flag packing; head, hhea and maxp recalculated as fontTools does on save; hmtx's trailing advances
// folded; cmap's format 12 subtables sharing one body; OS/2's character indices and Unicode and code page bits pruned;
// CPAL's unused entries dropped and the layers renumbered; GSUB, GDEF and COLR laid out as fontTools' OTTableWriter lays
// them out; the tables in fontTools' order, padded, with the checksum adjustment. Anything else this font doesn't hold (a
// composite glyph, another lookup type, COLR v1, a CPAL v1, another table) stops it with an error rather than guessing.
// The subset is deterministic (the head table's modified time is the release's, not the run's). Plain --check needs no
// network: the tests check the packed font's hash against source.json too (Typography/FlagEmojiTests), so CI holds the
// committed font to its record without downloading anything.

#:property TargetFramework=net10.0

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

return FlagsTool.Run(args);

/// <summary>The command line, the record and the checks: what the Python script #236 used (now removed) did in its main, record and verify.</summary>
static class FlagsTool
{
    const string Font = "MeteredTwemojiFlags.ttf";
    const string RecordFile = "source.json";

    // The release, pinned by its hash: mozilla/twemoji-colr v0.7.0 (Twemoji 14.0.1's art).
    const string UpstreamName = "Twemoji Mozilla 0.7.0";
    const string UpstreamUrl = "https://github.com/mozilla/twemoji-colr/releases/download/v0.7.0/Twemoji.Mozilla.ttf";
    const string UpstreamSha256 = "6d90152ee0d29e82fe2a87793af5aa4b7ad13e6538360889e141e81ed299ee8e";
    const long UpstreamBytes = 1474284;

    // The regional indicator symbols, A to Z: the only code points kept.
    public const int First = 0x1F1E6, Last = 0x1F1FF;

    const string Family = "Metered Twemoji Flags";
    const string PostScript = "MeteredTwemojiFlags-Regular";

    // The name table's records, on both platforms the release has (Macintosh Roman and Windows English): the family
    // renamed, and the credit and the change, as CC BY 4.0 section 3(a) asks, in the font itself.
    static readonly (int Id, string Text)[] Names =
    [
        (0, "Flag art: Twemoji, Copyright 2019 Twitter, Inc and other contributors, CC BY 4.0. "
            + "Font: Twemoji Mozilla 0.7.0, Copyright 2016-2018 Mozilla Foundation, Apache 2.0."),
        (1, Family),
        (2, "Regular"),
        (3, $"{PostScript};twemoji-colr 0.7.0"),
        (4, Family),
        (5, "Version 0.7.0"),
        (6, PostScript),
        (10, "Twemoji Mozilla 0.7.0's regional indicator flags, subset to U+1F1E6-1F1FF and renamed by Metered "
             + "(Metered.Fonts.Flags). Changed from the original: every other glyph removed, the family renamed."),
        (13, "The flag art is licensed under CC BY 4.0 (Creative Commons Attribution 4.0 International); "
             + "the font's build is Mozilla's, under the Apache License 2.0."),
        (14, "https://creativecommons.org/licenses/by/4.0/legalcode"),
    ];

    public static int Run(string[] args)
    {
        bool check = false, download = false;
        string? source = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--check": check = true; break;
                case "--download": download = true; break;
                case "--source" when i + 1 < args.Length: source = args[++i]; break;
                case "--source":
                    Console.Error.WriteLine("--source needs a file: --source <Twemoji.Mozilla.ttf>");
                    return 2;
                case "-h" or "--help":
                    Console.WriteLine("usage: dotnet run tools/fonts/flags.cs -- [--check] [--source <Twemoji.Mozilla.ttf> | --download]");
                    return 0;
                default:
                    Console.Error.WriteLine($"unknown argument: {args[i]} (--help)");
                    return 2;
            }
        }
        if (source is not null && download)
        {
            Console.Error.WriteLine("give --source or --download, not both");
            return 2;
        }

        try
        {
            var outDir = Path.Combine(Root(), "fonts", "TwemojiFlags");
            string fontPath = Path.Combine(outDir, Font), recordPath = Path.Combine(outDir, RecordFile);
            byte[]? Source() => source is not null ? File.ReadAllBytes(source) : download ? Download() : null;

            if (check)
            {
                var recorded = File.ReadAllText(recordPath, Encoding.UTF8);
                var committed = File.ReadAllBytes(fontPath);
                // The whole record, as this tool would write it of the committed font: its hash, and the release, tool
                // and names it now says, so a change to them without the font made again fails here too.
                if (recorded != Record(committed))
                    throw new ToolError($"fonts/TwemojiFlags/{Font} and {RecordFile} are not what this tool records: make the font again");
                var upstream = Source();
                if (upstream is null)
                {
                    Console.WriteLine($"{Font} is the font {RecordFile} records (not made again: give --source or --download)");
                    return 0;
                }
                var (data, text) = Make(upstream);
                var stale = new List<string>();
                if (!data.AsSpan().SequenceEqual(committed)) stale.Add(Font);
                if (text != recorded) stale.Add(RecordFile);
                if (stale.Count > 0) throw new ToolError("Out of date: " + string.Join(", ", stale));
                Console.WriteLine($"{Font} and {RecordFile} are what {UpstreamName} makes");
                return 0;
            }

            var bytes = Source() ?? throw new ToolError("give --source <Twemoji.Mozilla.ttf> or --download");
            var (font, record) = Make(bytes);
            Directory.CreateDirectory(outDir);
            File.WriteAllBytes(fontPath, font);
            File.WriteAllText(recordPath, record, new UTF8Encoding(false));
            Console.WriteLine($"wrote fonts/TwemojiFlags/{Font} ({font.Length} bytes) and {RecordFile}");
            return 0;
        }
        catch (ToolError e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or HttpRequestException or TaskCanceledException
                                      or OverflowException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException)
        {
            // A file or the network failing, or a font this tool can't read (a table cut short, an offset out of range):
            // said in one line, as a ToolError is, not as a crash.
            Console.Error.WriteLine($"{e.GetType().Name}: {e.Message}");
            return 1;
        }
    }

    /// <summary>The font and its record, from the release's bytes.</summary>
    public static (byte[] Font, string Record) Make(byte[] upstream)
    {
        if (Sha256(upstream) != UpstreamSha256)
            throw new ToolError($"not {UpstreamName}: its SHA-256 is {Sha256(upstream)}, not {UpstreamSha256}");
        var data = Subsetter.Subset(new SfntFont(upstream), First, Last, Names);
        Verify(new SfntFont(data));
        return (data, Record(data));
    }

    /// <summary>What source.json says of the font made of <paramref name="data"/>, as Python's json.dumps(indent=2) wrote it.</summary>
    static string Record(byte[] data) => Json.Write(
    [
        ("comment", "Written by tools/fonts/flags.cs: never edit it by hand. What the font was made from, and its hash."),
        ("upstream", new (string, object)[]
        {
            ("name", UpstreamName), ("url", UpstreamUrl), ("sha256", UpstreamSha256), ("bytes", UpstreamBytes),
        }),
        ("made", new (string, object)[]
        {
            ("tool", "tools/fonts/flags.cs"),
            ("subsetter", "fontTools 4.69.1's subset, ported (tools/fonts/flags.cs)"),
            ("codepoints", $"U+{First:X}-{Last:X}"),
            ("layoutFeatures", "all"),
            ("family", Family),
        }),
        ("font", new (string, object)[] { ("file", Font), ("sha256", Sha256(data)), ("bytes", (long)data.Length) }),
    ]) + "\n";

    /// <summary>What the font must be: COLR version 0 with its palette, no other colour format, A to Z mapped, every flag in colour.</summary>
    static void Verify(SfntFont font)
    {
        foreach (var tag in new[] { "COLR", "CPAL", "GSUB", "cmap", "glyf", "name" })
            if (!font.Has(tag)) throw new ToolError($"the subset has no {tag} table");
        foreach (var tag in new[] { "SVG ", "CBDT", "CBLC", "sbix" })
            if (font.Has(tag)) throw new ToolError($"the subset has a {tag.Trim()} table");
        var colr = Colr.Parse(font.Table("COLR"));
        if (colr.Version != 0) throw new ToolError($"the subset's COLR is version {colr.Version}, not 0");
        var codes = Cmap.Parse(font.Table("cmap")).SelectMany(t => t.Map.Keys).Distinct().Order().ToList();
        if (!codes.SequenceEqual(Enumerable.Range(First, Last - First + 1)))
            throw new ToolError("the subset maps more or less than the regional indicators");
        // Every ligature of every lookup, an Extension lookup (type 7) unwrapped, so no ligature is left unchecked.
        var ligatures = Gsub.Parse(font.Table("GSUB"), allowExtensions: true).Lookups
            .SelectMany(l => l.Subtables).SelectMany(s => s.Sets).SelectMany(s => s.Ligatures).Select(l => l.Glyph).ToList();
        if (ligatures.Count == 0) throw new ToolError("the subset has no flag ligatures");
        var coloured = colr.Bases.Select(b => b.Glyph).ToHashSet();
        var uncoloured = ligatures.Where(g => !coloured.Contains(g)).Take(5).ToList();
        if (uncoloured.Count > 0) throw new ToolError($"flags with no colour layers: glyphs {string.Join(", ", uncoloured)}");
    }

    /// <summary>The release's file, read into memory: nothing is left on disk.</summary>
    static byte[] Download()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        return client.GetByteArrayAsync(UpstreamUrl).GetAwaiter().GetResult();
    }

    static string Sha256(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>The repository's root: two folders above this file.</summary>
    static string Root() =>
        Path.GetFullPath(Path.Combine(AppContext.GetData("EntryPointFileDirectoryPath") as string
                                      ?? Path.GetDirectoryName(ThisFile())!, "..", ".."));

    static string ThisFile([CallerFilePath] string path = "") => path;
}

/// <summary>A failure the tool reports and exits 1 on, as Python's sys.exit did.</summary>
sealed class ToolError(string message) : Exception(message);

/// <summary>Python's json.dumps(value, indent=2) of nested objects of strings and integers (ASCII, as ensure_ascii writes it).</summary>
static class Json
{
    public static string Write((string Key, object Value)[] obj)
    {
        var sb = new StringBuilder();
        Object(sb, obj, 0);
        return sb.ToString();
    }

    static void Object(StringBuilder sb, (string Key, object Value)[] obj, int depth)
    {
        sb.Append('{');
        for (var i = 0; i < obj.Length; i++)
        {
            sb.Append(i == 0 ? "\n" : ",\n").Append(' ', 2 * (depth + 1));
            String(sb, obj[i].Key);
            sb.Append(": ");
            switch (obj[i].Value)
            {
                case string s: String(sb, s); break;
                case long n: sb.Append(n); break;
                case (string, object)[] o: Object(sb, o, depth + 1); break;
                default: throw new ArgumentException(obj[i].Key);
            }
        }
        sb.Append('\n').Append(' ', 2 * depth).Append('}');
    }

    static void String(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                default:
                    if (c < 0x20 || c > 0x7E) sb.Append($"\\u{(int)c:x4}");
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
    }
}

// ---- Reading ----

/// <summary>Big-endian reads.</summary>
static class Be
{
    public static int U8(ReadOnlySpan<byte> d, int o) => d[o];
    public static int U16(ReadOnlySpan<byte> d, int o) => BinaryPrimitives.ReadUInt16BigEndian(d[o..]);
    public static int I16(ReadOnlySpan<byte> d, int o) => BinaryPrimitives.ReadInt16BigEndian(d[o..]);
    public static uint U32(ReadOnlySpan<byte> d, int o) => BinaryPrimitives.ReadUInt32BigEndian(d[o..]);
    public static int Off32(ReadOnlySpan<byte> d, int o) => checked((int)U32(d, o));
    public static string Tag(ReadOnlySpan<byte> d, int o) => Encoding.ASCII.GetString(d.Slice(o, 4));
}

/// <summary>An sfnt font's tables by tag.</summary>
sealed class SfntFont
{
    readonly byte[] data;
    readonly Dictionary<string, (int Offset, int Length)> tables = new(StringComparer.Ordinal);

    public SfntFont(byte[] data)
    {
        this.data = data;
        if (data.Length < 12 || Be.U32(data, 0) != 0x00010000) throw new ToolError("not a TrueType font (sfnt version 1.0)");
        var count = Be.U16(data, 4);
        for (var i = 0; i < count; i++)
        {
            var r = 12 + 16 * i;
            int offset = Be.Off32(data, r + 8), length = Be.Off32(data, r + 12);
            if (offset + length > data.Length) throw new ToolError($"table {Be.Tag(data, r)} runs past the file's end");
            tables[Be.Tag(data, r)] = (offset, length);
        }
    }

    public IEnumerable<string> Tags => tables.Keys;
    public bool Has(string tag) => tables.ContainsKey(tag);

    public ReadOnlySpan<byte> Table(string tag) =>
        tables.TryGetValue(tag, out var t) ? data.AsSpan(t.Offset, t.Length) : throw new ToolError($"the font has no {tag} table");
}

/// <summary>A simple glyph, decoded as fontTools' Glyph.decompileCoordinates decodes it: absolute points, kept flags.</summary>
sealed class SimpleGlyph
{
    public required int[] EndPoints;
    public required byte[] Instructions;
    public required byte[] Flags;
    public required int[] X, Y;

    public int XMin => X.Min();
    public int YMin => Y.Min();
    public int XMax => X.Max();
    public int YMax => Y.Max();

    const int OnCurve = 0x01, XShort = 0x02, YShort = 0x04, Repeat = 0x08, XSame = 0x10, YSame = 0x20, OverlapSimple = 0x40, Cubic = 0x80;

    /// <summary>The glyph in <paramref name="g"/>: null for an empty one; an error for what this tool doesn't subset.</summary>
    public static SimpleGlyph? Parse(ReadOnlySpan<byte> g, int id)
    {
        if (g.Length == 0) return null;
        var contours = Be.I16(g, 0);
        if (contours < 0) throw new ToolError($"glyph {id} is a composite: this tool subsets simple glyphs only");
        if (contours == 0) throw new ToolError($"glyph {id} has no contours but has data: this tool doesn't subset that");
        var p = 10;
        var ends = new int[contours];
        for (var i = 0; i < contours; i++, p += 2) ends[i] = Be.U16(g, p);
        var instructionLength = Be.U16(g, p);
        p += 2;
        var instructions = g.Slice(p, instructionLength).ToArray();
        p += instructionLength;
        var count = ends[^1] + 1;
        var raw = new byte[count];
        for (var i = 0; i < count;)
        {
            var flag = g[p++];
            raw[i++] = flag;
            if ((flag & Repeat) != 0)
                for (int n = g[p++]; n > 0; n--) raw[i++] = flag;
        }
        int[] xs = new int[count], ys = new int[count];
        int x = 0, y = 0;
        for (var i = 0; i < count; i++)
        {
            var f = raw[i];
            if ((f & XShort) != 0) x += (f & XSame) != 0 ? g[p++] : -g[p++];
            else if ((f & XSame) == 0) { x += Be.I16(g, p); p += 2; }
            xs[i] = x;
        }
        for (var i = 0; i < count; i++)
        {
            var f = raw[i];
            if ((f & YShort) != 0) y += (f & YSame) != 0 ? g[p++] : -g[p++];
            else if ((f & YSame) == 0) { y += Be.I16(g, p); p += 2; }
            ys[i] = y;
        }
        if (raw.Any(f => (f & Cubic) != 0)) throw new ToolError($"glyph {id} has cubic flags: this tool doesn't subset those");
        var flags = raw.Select(f => (byte)(f & (OnCurve | OverlapSimple))).ToArray();
        return new SimpleGlyph { EndPoints = ends, Instructions = instructions, Flags = flags, X = xs, Y = ys };
    }

    /// <summary>The glyph's bytes as fontTools' Glyph.compile writes them: its bounds recalculated, its deltas packed greedily.</summary>
    public byte[] Compile()
    {
        var w = new ByteWriter();
        w.I16(EndPoints.Length).I16(XMin).I16(YMin).I16(XMax).I16(YMax);
        foreach (var e in EndPoints) w.U16(e);
        w.U16(Instructions.Length).Bytes(Instructions);

        // Glyph.compileDeltasGreedy, as fontTools 4.69.1 writes it (its odd repeat bookkeeping included).
        var flags = new List<byte>();
        var xs = new ByteWriter();
        var ys = new ByteWriter();
        int? last = null;
        int repeat = 0, px = 0, py = 0;
        for (var i = 0; i < Flags.Length; i++)
        {
            int flag = Flags[i], dx = X[i] - px, dy = Y[i] - py;
            px = X[i];
            py = Y[i];
            if (dx == 0) flag |= XSame;
            else if (dx is >= -255 and <= 255)
            {
                flag |= XShort;
                if (dx > 0) flag |= XSame; else dx = -dx;
                xs.U8(dx);
            }
            else xs.I16(dx);
            if (dy == 0) flag |= YSame;
            else if (dy is >= -255 and <= 255)
            {
                flag |= YShort;
                if (dy > 0) flag |= YSame; else dy = -dy;
                ys.U8(dy);
            }
            else ys.I16(dy);
            if (flag == last && repeat != 255)
            {
                repeat++;
                if (repeat == 1) flags.Add((byte)flag);
                else
                {
                    flags[^2] = (byte)(flag | Repeat);
                    flags[^1] = (byte)repeat;
                }
            }
            else
            {
                repeat = 0;
                flags.Add((byte)flag);
            }
            last = flag;
        }
        return w.Bytes([.. flags]).Bytes(xs.ToArray()).Bytes(ys.ToArray()).ToArray();
    }
}

/// <summary>A cmap subtable this tool reads: format 12's map (format 4's too, for the check), or a format it drops.</summary>
sealed record CmapSubtable(int Platform, int Encoding, int Format, long Language, Dictionary<int, int> Map)
{
    public bool IsUnicode => Platform == 0 || (Platform == 3 && Encoding is 0 or 1 or 10);
}

static class Cmap
{
    public static List<CmapSubtable> Parse(ReadOnlySpan<byte> d)
    {
        var list = new List<CmapSubtable>();
        var count = Be.U16(d, 2);
        for (var i = 0; i < count; i++)
        {
            var r = 4 + 8 * i;
            int platform = Be.U16(d, r), encoding = Be.U16(d, r + 2), o = Be.Off32(d, r + 4);
            var format = Be.U16(d, o);
            var map = new Dictionary<int, int>();
            long language;
            switch (format)
            {
                case 0:
                    language = Be.U16(d, o + 4);
                    break;
                case 4:
                {
                    language = Be.U16(d, o + 4);
                    var segments = Be.U16(d, o + 6) / 2;
                    int ends = o + 14, starts = ends + 2 * segments + 2, deltas = starts + 2 * segments, ranges = deltas + 2 * segments;
                    for (var s = 0; s < segments; s++)
                    {
                        int end = Be.U16(d, ends + 2 * s), start = Be.U16(d, starts + 2 * s);
                        int delta = Be.I16(d, deltas + 2 * s), range = Be.U16(d, ranges + 2 * s);
                        for (var c = start; c <= end && c != 0xFFFF; c++)
                        {
                            int glyph;
                            if (range == 0) glyph = (c + delta) & 0xFFFF;
                            else
                            {
                                glyph = Be.U16(d, ranges + 2 * s + range + 2 * (c - start));
                                if (glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                            }
                            if (glyph != 0) map[c] = glyph;
                        }
                    }
                    break;
                }
                case 12:
                {
                    language = Be.U32(d, o + 8);
                    var groups = Be.Off32(d, o + 12);
                    for (var g = 0; g < groups; g++)
                    {
                        var q = o + 16 + 12 * g;
                        int start = Be.Off32(d, q), end = Be.Off32(d, q + 4), glyph = Be.Off32(d, q + 8);
                        for (var c = start; c <= end; c++) map[c] = glyph + c - start;
                    }
                    break;
                }
                default:
                    throw new ToolError($"cmap subtable ({platform}, {encoding}) is format {format}: this tool reads formats 0, 4 and 12");
            }
            list.Add(new CmapSubtable(platform, encoding, format, language, map));
        }
        return list;
    }
}

/// <summary>A GSUB of ligature lookups: its scripts and features as they are, its lookups' ligatures.</summary>
sealed class Gsub
{
    public sealed record LangSys(int RequiredFeature, int[] Features);
    public sealed record Script(string Tag, LangSys? Default, List<(string Tag, LangSys LangSys)> LangSystems);
    public sealed record Feature(string Tag, int[] Lookups);
    public sealed record Ligature(int Glyph, int[] Components);
    public sealed record LigatureSet(int First, List<Ligature> Ligatures);
    public sealed record LigatureSubst(List<LigatureSet> Sets);
    public sealed record Lookup(int Flag, List<LigatureSubst> Subtables);

    public required List<Script> Scripts;
    public required List<Feature> Features;
    public required List<Lookup> Lookups;

    public static Gsub Parse(ReadOnlySpan<byte> d, bool allowExtensions = false)
    {
        if (Be.U32(d, 0) != 0x00010000) throw new ToolError($"GSUB version 0x{Be.U32(d, 0):X8}: this tool reads 1.0");
        int scriptList = Be.U16(d, 4), featureList = Be.U16(d, 6), lookupList = Be.U16(d, 8);

        var scripts = new List<Script>();
        for (int i = 0, n = Be.U16(d, scriptList); i < n; i++)
        {
            var r = scriptList + 2 + 6 * i;
            var s = scriptList + Be.U16(d, r + 4);
            var defaultOffset = Be.U16(d, s);
            var systems = new List<(string, LangSys)>();
            for (int j = 0, m = Be.U16(d, s + 2); j < m; j++)
                systems.Add((Be.Tag(d, s + 4 + 6 * j), ReadLangSys(d, s + Be.U16(d, s + 4 + 6 * j + 4))));
            scripts.Add(new Script(Be.Tag(d, r), defaultOffset == 0 ? null : ReadLangSys(d, s + defaultOffset), systems));
        }

        var features = new List<Feature>();
        for (int i = 0, n = Be.U16(d, featureList); i < n; i++)
        {
            var r = featureList + 2 + 6 * i;
            var f = featureList + Be.U16(d, r + 4);
            if (Be.U16(d, f) != 0) throw new ToolError("a GSUB feature has FeatureParams: this tool doesn't subset those");
            features.Add(new Feature(Be.Tag(d, r), Indices(d, f + 2)));
        }

        var lookups = new List<Lookup>();
        for (int i = 0, n = Be.U16(d, lookupList); i < n; i++)
        {
            var l = lookupList + Be.U16(d, lookupList + 2 + 2 * i);
            int type = Be.U16(d, l), flag = Be.U16(d, l + 2);
            if ((flag & 0x10) != 0) throw new ToolError("a GSUB lookup uses a mark filtering set: this tool doesn't subset those");
            var subtables = new List<LigatureSubst>();
            for (int j = 0, m = Be.U16(d, l + 4); j < m; j++)
            {
                var t = l + Be.U16(d, l + 6 + 2 * j);
                var subtableType = type;
                if (type == 7 && allowExtensions)
                {
                    subtableType = Be.U16(d, t + 2);
                    t += Be.Off32(d, t + 4);
                }
                if (subtableType != 4) throw new ToolError($"GSUB lookup {i} is type {subtableType}{(type == 7 ? " (in an Extension lookup)" : "")}: this tool subsets ligature lookups (type 4) only");
                subtables.Add(ReadLigatureSubst(d, t));
            }
            lookups.Add(new Lookup(flag, subtables));
        }
        return new Gsub { Scripts = scripts, Features = features, Lookups = lookups };
    }

    static LangSys ReadLangSys(ReadOnlySpan<byte> d, int o)
    {
        if (Be.U16(d, o) != 0) throw new ToolError("a GSUB LangSys has a LookupOrder: this tool doesn't read that");
        return new LangSys(Be.U16(d, o + 2), Indices(d, o + 4));
    }

    static int[] Indices(ReadOnlySpan<byte> d, int o)
    {
        var list = new int[Be.U16(d, o)];
        for (var i = 0; i < list.Length; i++) list[i] = Be.U16(d, o + 2 + 2 * i);
        return list;
    }

    static LigatureSubst ReadLigatureSubst(ReadOnlySpan<byte> d, int t)
    {
        if (Be.U16(d, t) != 1) throw new ToolError($"a LigatureSubst is format {Be.U16(d, t)}: this tool reads format 1");
        var coverage = Layout.ReadCoverage(d, t + Be.U16(d, t + 2));
        var sets = new List<LigatureSet>();
        var count = Be.U16(d, t + 4);
        if (count != coverage.Count) throw new ToolError("a LigatureSubst's coverage and its ligature sets differ in number");
        for (var i = 0; i < count; i++)
        {
            var s = t + Be.U16(d, t + 6 + 2 * i);
            var ligatures = new List<Ligature>();
            for (int j = 0, m = Be.U16(d, s); j < m; j++)
            {
                var g = s + Be.U16(d, s + 2 + 2 * j);
                var components = new int[Be.U16(d, g + 2) - 1];
                for (var k = 0; k < components.Length; k++) components[k] = Be.U16(d, g + 4 + 2 * k);
                ligatures.Add(new Ligature(Be.U16(d, g), components));
            }
            sets.Add(new LigatureSet(coverage[i], ligatures));
        }
        return new LigatureSubst(sets);
    }
}

/// <summary>A COLR's version and, for version 0, its base glyphs' layers (glyph, palette index).</summary>
sealed record Colr(int Version, List<(int Glyph, List<(int Glyph, int Palette)> Layers)> Bases)
{
    public static Colr Parse(ReadOnlySpan<byte> d)
    {
        var version = Be.U16(d, 0);
        var bases = new List<(int, List<(int, int)>)>();
        if (version != 0) return new Colr(version, bases);
        int count = Be.U16(d, 2), baseOffset = Be.Off32(d, 4), layerOffset = Be.Off32(d, 8), layerCount = Be.U16(d, 12);
        for (var i = 0; i < count; i++)
        {
            var r = baseOffset + 6 * i;
            int glyph = Be.U16(d, r), firstLayer = Be.U16(d, r + 2), layers = Be.U16(d, r + 4);
            if (firstLayer + layers > layerCount) throw new ToolError($"COLR base glyph {glyph}'s layers run past the layer records");
            var list = new List<(int, int)>();
            for (var j = firstLayer; j < firstLayer + layers; j++)
                list.Add((Be.U16(d, layerOffset + 4 * j), Be.U16(d, layerOffset + 4 * j + 2)));
            bases.Add((glyph, list));
        }
        return new Colr(version, bases);
    }
}

/// <summary>OpenType layout's shared tables: Coverage and ClassDef, read.</summary>
static class Layout
{
    public static List<int> ReadCoverage(ReadOnlySpan<byte> d, int o)
    {
        var list = new List<int>();
        switch (Be.U16(d, o))
        {
            case 1:
                for (int i = 0, n = Be.U16(d, o + 2); i < n; i++) list.Add(Be.U16(d, o + 4 + 2 * i));
                break;
            case 2:
                for (int i = 0, n = Be.U16(d, o + 2); i < n; i++)
                    for (int g = Be.U16(d, o + 4 + 6 * i), end = Be.U16(d, o + 6 + 6 * i); g <= end; g++) list.Add(g);
                break;
            default: throw new ToolError($"a Coverage is format {Be.U16(d, o)}");
        }
        return list;
    }

    public static Dictionary<int, int> ReadClassDef(ReadOnlySpan<byte> d, int o)
    {
        var map = new Dictionary<int, int>();
        switch (Be.U16(d, o))
        {
            case 1:
                for (int i = 0, start = Be.U16(d, o + 2), n = Be.U16(d, o + 4); i < n; i++) map[start + i] = Be.U16(d, o + 6 + 2 * i);
                break;
            case 2:
                for (int i = 0, n = Be.U16(d, o + 2); i < n; i++)
                    for (int g = Be.U16(d, o + 4 + 6 * i), end = Be.U16(d, o + 6 + 6 * i); g <= end; g++) map[g] = Be.U16(d, o + 8 + 6 * i);
                break;
            default: throw new ToolError($"a ClassDef is format {Be.U16(d, o)}");
        }
        return map;
    }
}

// ---- Writing ----

/// <summary>Big-endian writes.</summary>
sealed class ByteWriter
{
    readonly List<byte> bytes = [];
    public int Length => bytes.Count;
    public ByteWriter U8(int v) { bytes.Add(checked((byte)v)); return this; }
    public ByteWriter U16(int v) { checked { _ = (ushort)v; } bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); return this; }
    public ByteWriter I16(int v) { checked { _ = (short)v; } bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); return this; }
    public ByteWriter U32(uint v) { bytes.Add((byte)(v >> 24)); bytes.Add((byte)(v >> 16)); bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); return this; }
    public ByteWriter Bytes(ReadOnlySpan<byte> b) { foreach (var x in b) bytes.Add(x); return this; }
    public byte[] ToArray() => [.. bytes];

    public static byte[] Of16(int v) => new ByteWriter().U16(v).ToArray();
    public static byte[] Of32(uint v) => new ByteWriter().U32(v).ToArray();
}

/// <summary>
/// One table of an OpenType layout tree, as fontTools' OTTableWriter: its items (bytes, or an offset to another table)
/// in field order, identical subtrees shared, the tables laid out depth first, each level in reverse and the whole
/// reversed (so a parent precedes its children and the first child's subtree comes first), a Coverage last where the
/// table sorts it last, as fontTools 4.69.1's pure-Python packer does.
/// </summary>
sealed class OtTable(string name = "")
{
    sealed class Offset(OtTable table, int size)
    {
        public OtTable Table = table;
        public readonly int Size = size;
    }

    static int serial;
    readonly int id = Interlocked.Increment(ref serial);
    readonly List<object> items = [];
    public readonly string Name = name;
    public bool SortCoverageLast, DontShare;
    int pos;

    public OtTable U16(int v) { items.Add(ByteWriter.Of16(v)); return this; }
    public OtTable U32(uint v) { items.Add(ByteWriter.Of32(v)); return this; }
    public OtTable Bytes(byte[] b) { items.Add(b); return this; }
    public OtTable Tag(string tag) { items.Add(Encoding.ASCII.GetBytes(tag)); return this; }
    public OtTable Link(OtTable? table, int size = 2)
    {
        if (table is null) items.Add(size == 2 ? ByteWriter.Of16(0) : ByteWriter.Of32(0));
        else items.Add(new Offset(table, size));
        return this;
    }

    int DataLength => items.Sum(i => i is Offset o ? o.Size : ((byte[])i).Length);

    string Key => string.Join("|", items.Select(i => i is Offset o ? $"@{o.Size}:{o.Table.id}" : Convert.ToHexString((byte[])i)));

    /// <summary>OTTableWriter._doneWriting: each subtree replaced by the first equal one met, unless this table doesn't share.</summary>
    void Intern(Dictionary<string, OtTable> interned)
    {
        foreach (var item in items)
        {
            if (item is not Offset o) continue;
            o.Table.Intern(interned);
            if (!DontShare)
            {
                if (interned.TryGetValue(o.Table.Key, out var same)) o.Table = same;
                else interned[o.Table.Key] = o.Table;
            }
        }
    }

    /// <summary>OTTableWriter._gatherTables.</summary>
    void Gather(List<OtTable> tables, HashSet<OtTable> done)
    {
        done.Add(this);
        var coverageLast = false;
        if (SortCoverageLast)
        {
            var coverage = items.OfType<Offset>().FirstOrDefault(o => o.Table.Name == "Coverage")
                           ?? throw new ToolError($"{Name} sorts its Coverage last but has none");
            coverageLast = true;
            if (!done.Contains(coverage.Table)) coverage.Table.Gather(tables, done);
        }
        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (items[i] is not Offset o) continue;
            if (coverageLast && i == 1 && o.Table.Name == "Coverage") continue;
            if (!done.Contains(o.Table)) o.Table.Gather(tables, done);
        }
        tables.Add(this);
    }

    /// <summary>OTTableWriter.getAllData: the tree's bytes.</summary>
    public byte[] Compile()
    {
        Intern([]);
        var tables = new List<OtTable>();
        Gather(tables, []);
        tables.Reverse();
        var p = 0;
        foreach (var t in tables)
        {
            t.pos = p;
            p += t.DataLength;
        }
        var w = new ByteWriter();
        foreach (var t in tables)
        {
            foreach (var item in t.items)
            {
                if (item is not Offset o) { w.Bytes((byte[])item); continue; }
                var offset = o.Table.pos - t.pos;
                if (o.Size == 2)
                {
                    if (offset is < 0 or > 0xFFFF) throw new ToolError($"an offset from {t.Name} overflows 16 bits: this tool doesn't split subtables");
                    w.U16(offset);
                }
                else w.U32(checked((uint)offset));
            }
        }
        return w.ToArray();
    }
}

/// <summary>fontTools 4.69.1's subset of this font, with the options that made the font (layout_features '*', name_IDs [], FFTM dropped, notdef_outline, no new timestamp), then the names written and the font saved.</summary>
static class Subsetter
{
    // What this tool knows how to subset: the release's tables. FFTM, FontForge's timestamps, is dropped, as fontTools was told to drop it.
    static readonly string[] Known = ["COLR", "CPAL", "FFTM", "GDEF", "GSUB", "OS/2", "cmap", "cvt ", "gasp", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "post"];
    static readonly string[] Dropped = ["FFTM"];

    // fontTools' ttLib TTFOrder: the order the tables are written in; the rest follow in tag order.
    static readonly string[] TtfOrder = ["head", "hhea", "maxp", "OS/2", "hmtx", "LTSH", "VDMX", "hdmx", "cmap", "fpgm", "prep", "cvt ", "loca", "glyf", "kern", "name", "post", "gasp", "PCLT"];

    public static byte[] Subset(SfntFont font, int first, int last, (int Id, string Text)[] names)
    {
        var unknown = font.Tags.Except(Known).ToList();
        if (unknown.Count > 0) throw new ToolError($"the font has tables this tool doesn't subset: {string.Join(", ", unknown)}");
        foreach (var tag in Known.Except(Dropped))
            if (!font.Has(tag)) throw new ToolError($"the font has no {tag} table");
        // The OS/2 bits below hold for these code points alone (the Enclosed Alphanumeric Supplement, which no OS/2
        // Unicode range bit but 57's, "Non-Plane 0", covers in the OpenType 1.7 list fontTools reads).
        if (first < 0x1F100 || last > 0x1F1FF) throw new ToolError("this tool keeps code points in U+1F100-1F1FF only");

        var head = font.Table("head").ToArray();
        var hhea = font.Table("hhea").ToArray();
        var maxp = font.Table("maxp").ToArray();
        var numGlyphs = Be.U16(maxp, 4);
        if (Be.U32(maxp, 0) != 0x00010000) throw new ToolError("maxp isn't version 1.0");

        // ---- The closure: cmap, then GSUB, then COLR, then glyf (Subsetter._closure_glyphs) ----
        var requested = Enumerable.Range(first, last - first + 1).ToHashSet();
        var cmaps = Cmap.Parse(font.Table("cmap"));
        var glyphs = new HashSet<int>();
        foreach (var t in cmaps.Where(t => t.IsUnicode))
            foreach (var (code, glyph) in t.Map)
                if (requested.Contains(code)) glyphs.Add(glyph);
        var mapped = cmaps.Where(t => t.IsUnicode).SelectMany(t => t.Map.Keys).Where(requested.Contains).ToHashSet();
        if (mapped.Count != requested.Count) throw new ToolError("the font doesn't map every regional indicator");
        glyphs.Add(0); // .notdef

        var gsub = Gsub.Parse(font.Table("GSUB"));
        var featureLookups = gsub.Features.SelectMany(f => f.Lookups).Distinct().Order().ToList();
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var i in featureLookups)
                foreach (var set in gsub.Lookups[i].Subtables.SelectMany(s => s.Sets).Where(s => glyphs.Contains(s.First)))
                    foreach (var lig in set.Ligatures.Where(l => l.Components.All(glyphs.Contains)))
                        grew |= glyphs.Add(lig.Glyph);
        }
        var gsubed = glyphs.ToHashSet();

        var colr = Colr.Parse(font.Table("COLR"));
        if (colr.Version != 0) throw new ToolError($"the font's COLR is version {colr.Version}: this tool subsets version 0");
        if (colr.Bases.Select(b => b.Glyph).Distinct().Count() != colr.Bases.Count) throw new ToolError("COLR lists a base glyph twice");
        var layersOf = colr.Bases.ToDictionary(b => b.Glyph, b => b.Layers);
        for (var decompose = glyphs.ToList(); decompose.Count > 0;)
        {
            var layers = decompose.SelectMany(g => layersOf.TryGetValue(g, out var l) ? l.Select(x => x.Glyph) : []).ToHashSet();
            layers.ExceptWith(glyphs);
            glyphs.UnionWith(layers);
            decompose = [.. layers];
        }

        var loca = ReadLoca(font, head, numGlyphs);
        var glyf = font.Table("glyf");
        var outlines = new Dictionary<int, SimpleGlyph?>();
        foreach (var g in glyphs.Order())
        {
            if (g >= numGlyphs) throw new ToolError($"glyph {g} is past the font's {numGlyphs} glyphs");
            outlines[g] = SimpleGlyph.Parse(glyf[loca[g]..loca[g + 1]], g); // a composite stops here: glyf's closure has nothing to add
        }

        var order = glyphs.Order().ToList();
        var newId = order.Select((g, i) => (g, i)).ToDictionary(x => x.g, x => x.i);

        // ---- The tables ----
        var tables = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        // glyf and loca (table__g_l_y_f.compile with padding 1, table__l_o_c_a.compile).
        var data = order.Select(g => outlines[g]?.Compile() ?? []).ToList();
        var total = data.Sum(d => d.Length);
        var odd = data.Count(d => d.Length % 2 == 1);
        if (total < 0x20000 && odd > 0 && total + odd < 0x20000)
            data = [.. data.Select(d => d.Length % 2 == 1 ? d.Append((byte)0).ToArray() : d)];
        var locations = new List<int> { 0 };
        foreach (var d in data) locations.Add(locations[^1] + d.Length);
        tables["glyf"] = [.. data.SelectMany(d => d)];
        var shortLoca = locations[^1] < 0x20000 && locations.All(l => l % 2 == 0);
        var locaWriter = new ByteWriter();
        foreach (var l in locations)
            if (shortLoca) locaWriter.U16(l / 2); else locaWriter.U32((uint)l);
        tables["loca"] = locaWriter.ToArray();

        // hmtx (its last advances folded into one) and hhea's numberOfHMetrics.
        var metrics = ReadHmtx(font, hhea, numGlyphs);
        var kept = order.Select(g => metrics[g]).ToList();
        var numberOfMetrics = kept.Count;
        while (numberOfMetrics > 1 && kept[numberOfMetrics - 2].Advance == kept[^1].Advance) numberOfMetrics--;
        var hmtx = new ByteWriter();
        for (var i = 0; i < kept.Count; i++)
        {
            if (i < numberOfMetrics) hmtx.U16(kept[i].Advance);
            hmtx.I16(kept[i].Lsb);
        }
        tables["hmtx"] = hmtx.ToArray();

        // maxp.recalc: the points and contours, and head's bounding box and flag bit 1.
        var outlined = order.Where(g => outlines[g] is not null).Select(g => (Id: g, Glyph: outlines[g]!)).ToList();
        int maxPoints = 0, maxContours = 0;
        foreach (var (_, g) in outlined)
        {
            maxPoints = Math.Max(maxPoints, g.X.Length);
            maxContours = Math.Max(maxContours, g.EndPoints.Length);
        }
        Put16(maxp, 4, order.Count);
        Put16(maxp, 6, maxPoints);
        Put16(maxp, 8, maxContours);
        Put16(maxp, 10, 0); // maxCompositePoints
        Put16(maxp, 12, 0); // maxCompositeContours
        Put16(maxp, 28, 0); // maxComponentElements
        Put16(maxp, 30, 0); // maxComponentDepth
        tables["maxp"] = maxp;

        Put32(head, 8, 0); // checkSumAdjustment, written last
        if (outlined.Count == 0) { PutI16(head, 36, 0); PutI16(head, 38, 0); PutI16(head, 40, 0); PutI16(head, 42, 0); }
        else
        {
            PutI16(head, 36, outlined.Min(x => x.Glyph.XMin));
            PutI16(head, 38, outlined.Min(x => x.Glyph.YMin));
            PutI16(head, 40, outlined.Max(x => x.Glyph.XMax));
            PutI16(head, 42, outlined.Max(x => x.Glyph.YMax));
        }
        Put16(head, 16, outlined.All(x => metrics[x.Id].Lsb == x.Glyph.XMin) ? Be.U16(head, 16) | 0x2 : Be.U16(head, 16) & ~0x2);
        Put16(head, 50, shortLoca ? 0 : 1);
        tables["head"] = head;

        // hhea.recalc.
        Put16(hhea, 10, kept.Max(m => m.Advance));
        if (outlined.Count == 0) { PutI16(hhea, 12, 0); PutI16(hhea, 14, 0); PutI16(hhea, 16, 0); }
        else
        {
            PutI16(hhea, 12, outlined.Min(x => metrics[x.Id].Lsb));
            PutI16(hhea, 14, outlined.Min(x => metrics[x.Id].Advance - metrics[x.Id].Lsb - (x.Glyph.XMax - x.Glyph.XMin)));
            PutI16(hhea, 16, outlined.Max(x => metrics[x.Id].Lsb + (x.Glyph.XMax - x.Glyph.XMin)));
        }
        Put16(hhea, 34, numberOfMetrics);
        tables["hhea"] = hhea;

        // cmap: the Unicode subtables that keep a mapping (format 0 dropped; format 4 keeps none of these code points).
        var cmapTables = new List<(int Platform, int Encoding, long Language, byte[] Body)>();
        foreach (var t in cmaps.Where(t => t.Format != 0))
        {
            if (!t.IsUnicode) throw new ToolError($"cmap subtable ({t.Platform}, {t.Encoding}) isn't Unicode: this tool doesn't subset that");
            var map = t.Map.Where(kv => requested.Contains(kv.Key)).OrderBy(kv => kv.Key).Select(kv => (Code: kv.Key, Glyph: newId[kv.Value])).ToList();
            if (map.Count == 0) continue;
            if (t.Format != 12) throw new ToolError($"cmap subtable ({t.Platform}, {t.Encoding}) is format {t.Format} and maps a regional indicator");
            cmapTables.Add((t.Platform, t.Encoding, t.Language, Format12(map, t.Language)));
        }
        cmapTables.Sort((a, b) => (a.Platform, a.Encoding, a.Language).CompareTo((b.Platform, b.Encoding, b.Language)));
        var cmap = new ByteWriter().U16(0).U16(cmapTables.Count);
        var bodies = new List<byte[]>();
        var bodyOffset = new Dictionary<string, int>();
        var next = 4 + 8 * cmapTables.Count;
        foreach (var t in cmapTables)
        {
            var key = Convert.ToHexString(t.Body);
            if (!bodyOffset.TryGetValue(key, out var offset))
            {
                offset = bodyOffset[key] = next;
                next += t.Body.Length;
                bodies.Add(t.Body);
            }
            cmap.U16(t.Platform).U16(t.Encoding).U32((uint)offset);
        }
        foreach (var b in bodies) cmap.Bytes(b);
        tables["cmap"] = cmap.ToArray();

        // OS/2: the first and last characters, the Unicode bits that still have a character, and the code page bits
        // (none of the kept characters sets one, so Latin 1's alone, as fontTools falls back to).
        var os2 = font.Table("OS/2").ToArray();
        if (Be.U16(os2, 0) < 1) throw new ToolError("OS/2 is version 0: this tool writes version 1 or later");
        Put16(os2, 64, Math.Min(0xFFFF, first));
        Put16(os2, 66, Math.Min(0xFFFF, last));
        var range2 = Be.U32(os2, 46) & (1u << (57 - 32));
        Put32(os2, 42, 0);
        Put32(os2, 46, range2);
        Put32(os2, 50, 0);
        Put32(os2, 54, 0);
        Put32(os2, 78, 1);
        Put32(os2, 82, 0);
        tables["OS/2"] = os2;

        // post: version 3, no glyph names (the release's are of the glyphs taken out too).
        var post = font.Table("post")[..32].ToArray();
        Put32(post, 0, 0x00030000);
        tables["post"] = post;

        tables["cvt "] = font.Table("cvt ").ToArray();
        tables["gasp"] = font.Table("gasp").ToArray();
        tables["name"] = Name(names);

        // COLR v0 and CPAL: the kept base glyphs' layers, their palette entries renumbered in order, 0xFFFF kept.
        var bases = colr.Bases.Where(b => glyphs.Contains(b.Glyph)).OrderBy(b => newId[b.Glyph]).ToList();
        var used = bases.SelectMany(b => b.Layers).Select(l => l.Palette).Where(p => p != 0xFFFF).Distinct().Order().ToList();
        var newPalette = used.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        var colrBases = new OtTable("BaseGlyphRecordArray");
        var colrLayers = new OtTable("LayerRecordArray");
        var layerCount = 0;
        foreach (var (glyph, layers) in bases)
        {
            colrBases.U16(newId[glyph]).U16(layerCount).U16(layers.Count);
            foreach (var (layer, palette) in layers)
                colrLayers.U16(newId[layer]).U16(palette == 0xFFFF ? 0xFFFF : newPalette[palette]);
            layerCount += layers.Count;
        }
        if (bases.Count == 0) throw new ToolError("the subset keeps no colour glyph");
        tables["COLR"] = new OtTable("COLR").U16(0).U16(bases.Count).Link(colrBases, 4).Link(colrLayers, 4).U16(layerCount).Compile();
        tables["CPAL"] = Cpal(font.Table("CPAL"), used);

        // GDEF: the glyph classes of the glyphs GSUB's closure kept.
        tables["GDEF"] = Gdef(font.Table("GDEF"), gsubed, newId);

        // GSUB: every feature kept; each ligature whose glyphs are all kept.
        tables["GSUB"] = GsubTable(gsub, glyphs, newId);

        return Sfnt(tables);
    }

    static int[] ReadLoca(SfntFont font, byte[] head, int numGlyphs)
    {
        var loca = font.Table("loca");
        var longOffsets = Be.I16(head, 50) == 1;
        var offsets = new int[numGlyphs + 1];
        for (var i = 0; i <= numGlyphs; i++) offsets[i] = longOffsets ? Be.Off32(loca, 4 * i) : 2 * Be.U16(loca, 2 * i);
        return offsets;
    }

    static (int Advance, int Lsb)[] ReadHmtx(SfntFont font, byte[] hhea, int numGlyphs)
    {
        var hmtx = font.Table("hmtx");
        var count = Be.U16(hhea, 34);
        var metrics = new (int, int)[numGlyphs];
        for (var i = 0; i < numGlyphs; i++)
            metrics[i] = i < count ? (Be.U16(hmtx, 4 * i), Be.I16(hmtx, 4 * i + 2)) : (Be.U16(hmtx, 4 * (count - 1)), Be.I16(hmtx, 4 * count + 2 * (i - count)));
        return metrics;
    }

    /// <summary>cmap_format_12.compile: runs of consecutive code points on consecutive glyphs.</summary>
    static byte[] Format12(List<(int Code, int Glyph)> map, long language)
    {
        var groups = new List<(int Start, int End, int Glyph)>();
        foreach (var (code, glyph) in map)
        {
            if (groups.Count > 0 && groups[^1].End + 1 == code && groups[^1].Glyph + (code - groups[^1].Start) == glyph)
                groups[^1] = (groups[^1].Start, code, groups[^1].Glyph);
            else groups.Add((code, code, glyph));
        }
        var w = new ByteWriter().U16(12).U16(0).U32((uint)(16 + 12 * groups.Count)).U32((uint)language).U32((uint)groups.Count);
        foreach (var (start, end, glyph) in groups) w.U32((uint)start).U32((uint)end).U32((uint)glyph);
        return w.ToArray();
    }

    /// <summary>table__n_a_m_e.compile of the records on Macintosh Roman (1, 0, 0) and Windows English (3, 1, 0x409).</summary>
    static byte[] Name((int Id, string Text)[] names)
    {
        var records = new List<(int Platform, int Encoding, int Language, int Id, byte[] Text)>();
        foreach (var (id, text) in names)
        {
            if (text.Any(c => c > 0x7E || c < 0x20)) throw new ToolError($"name {id} isn't printable ASCII: write its Mac Roman encoding first");
            records.Add((1, 0, 0, id, Encoding.ASCII.GetBytes(text)));
            records.Add((3, 1, 0x409, id, Encoding.BigEndianUnicode.GetBytes(text)));
        }
        records.Sort((a, b) => (a.Platform, a.Encoding, a.Language, a.Id).CompareTo((b.Platform, b.Encoding, b.Language, b.Id)));
        var w = new ByteWriter().U16(0).U16(records.Count).U16(6 + 12 * records.Count);
        var strings = new ByteWriter();
        var done = new Dictionary<string, int>();
        foreach (var r in records)
        {
            var key = Convert.ToHexString(r.Text);
            if (!done.TryGetValue(key, out var offset))
            {
                offset = done[key] = strings.Length;
                strings.Bytes(r.Text);
            }
            w.U16(r.Platform).U16(r.Encoding).U16(r.Language).U16(r.Id).U16(r.Text.Length).U16(offset);
        }
        return w.Bytes(strings.ToArray()).ToArray();
    }

    /// <summary>CPAL v0, its palettes cut to the entries the kept layers use (prune_post_subset), then table_C_P_A_L_.compile.</summary>
    static byte[] Cpal(ReadOnlySpan<byte> d, List<int> used)
    {
        if (Be.U16(d, 0) != 0) throw new ToolError($"CPAL is version {Be.U16(d, 0)}: this tool subsets version 0");
        int entries = Be.U16(d, 2), palettes = Be.U16(d, 4), records = Be.Off32(d, 8);
        if (used.Count > 0 && used[^1] >= entries) throw new ToolError("a COLR layer uses a palette entry CPAL hasn't");
        var pool = new ByteWriter();
        var indices = new ByteWriter();
        var seen = new Dictionary<string, int>();
        for (var p = 0; p < palettes; p++)
        {
            var first = Be.U16(d, 12 + 2 * p);
            var palette = new ByteWriter();
            foreach (var e in used) palette.Bytes(d.Slice(records + 4 * (first + e), 4));
            var bytes = palette.ToArray();
            var key = Convert.ToHexString(bytes);
            if (!seen.TryGetValue(key, out var index))
            {
                index = seen[key] = pool.Length / 4;
                pool.Bytes(bytes);
            }
            indices.U16(index);
        }
        var header = new ByteWriter().U16(0).U16(used.Count).U16(palettes).U16(pool.Length / 4).U32((uint)(12 + indices.Length));
        return header.Bytes(indices.ToArray()).Bytes(pool.ToArray()).ToArray();
    }

    /// <summary>GDEF 1.0 with its GlyphClassDef alone, subset to <paramref name="glyphs"/> and written as ClassDef.preWrite chooses.</summary>
    static byte[] Gdef(ReadOnlySpan<byte> d, HashSet<int> glyphs, Dictionary<int, int> newId)
    {
        if (Be.U32(d, 0) != 0x00010000) throw new ToolError($"GDEF version 0x{Be.U32(d, 0):X8}: this tool subsets 1.0");
        // An AttachList or LigCaretList of no glyphs, and a MarkAttachClassDef of none, are dropped (GDEF's
        // prune_post_subset), as the release's empty LigCaretList is; one that holds anything this tool doesn't subset.
        int attachList = Be.U16(d, 6), ligCaretList = Be.U16(d, 8), markAttach = Be.U16(d, 10);
        if ((attachList != 0 && Be.U16(d, attachList + 2) != 0) || (ligCaretList != 0 && Be.U16(d, ligCaretList + 2) != 0)
            || (markAttach != 0 && Layout.ReadClassDef(d, markAttach).Any(kv => kv.Value != 0 && glyphs.Contains(kv.Key))))
            throw new ToolError("GDEF has an AttachList, LigCaretList or MarkAttachClassDef that keeps a glyph: this tool subsets its GlyphClassDef alone");
        var classOffset = Be.U16(d, 4);
        OtTable? classDef = null;
        if (classOffset != 0)
        {
            var classes = Layout.ReadClassDef(d, classOffset)
                .Where(kv => glyphs.Contains(kv.Key) && kv.Value != 0)
                .Select(kv => (Glyph: newId[kv.Key], Class: kv.Value)).OrderBy(x => x.Glyph).ToList();
            if (classes.Count > 0) classDef = ClassDef(classes);
        }
        if (classDef is null) throw new ToolError("the subset's GDEF is empty: fontTools would drop it, and this tool doesn't");
        return new OtTable("GDEF").U32(0x00010000).Link(classDef).U16(0).U16(0).U16(0).Compile();
    }

    /// <summary>ClassDef.preWrite: ranges (format 2) unless the array (format 1) is smaller.</summary>
    static OtTable ClassDef(List<(int Glyph, int Class)> classes)
    {
        var ranges = new List<(int Class, int Start, int End)>();
        foreach (var (glyph, cls) in classes)
        {
            if (ranges.Count > 0 && ranges[^1].End + 1 == glyph && ranges[^1].Class == cls) ranges[^1] = (cls, ranges[^1].Start, glyph);
            else ranges.Add((cls, glyph, glyph));
        }
        var table = new OtTable("ClassDef");
        if (ranges.Count == 0) return table.U16(2).U16(0);
        int start = ranges[0].Start, count = ranges[^1].End - start + 1;
        if (4 + ranges.Count * 6 < 6 + count * 2)
        {
            table.U16(2).U16(ranges.Count);
            foreach (var (cls, s, e) in ranges) table.U16(s).U16(e).U16(cls);
            return table;
        }
        var values = new int[count];
        foreach (var (cls, s, e) in ranges)
            for (var g = s; g <= e; g++) values[g - start] = cls;
        table.U16(1).U16(start).U16(count);
        foreach (var v in values) table.U16(v);
        return table;
    }

    /// <summary>Coverage.preWrite: ranges (format 2) when fewer than a third as many as the glyphs.</summary>
    static OtTable Coverage(List<int> glyphs)
    {
        var table = new OtTable("Coverage");
        var ranges = new List<(int Start, int End, int Index)>();
        for (var i = 0; i < glyphs.Count; i++)
        {
            if (ranges.Count > 0 && ranges[^1].End + 1 == glyphs[i]) ranges[^1] = (ranges[^1].Start, glyphs[i], ranges[^1].Index);
            else ranges.Add((glyphs[i], glyphs[i], i));
        }
        if (glyphs.Count > 0 && ranges.Count * 3 < glyphs.Count)
        {
            table.U16(2).U16(ranges.Count);
            foreach (var (s, e, index) in ranges) table.U16(s).U16(e).U16(index);
            return table;
        }
        table.U16(1).U16(glyphs.Count);
        foreach (var g in glyphs) table.U16(g);
        return table;
    }

    /// <summary>GSUB subset (every feature kept) and written as fontTools writes it.</summary>
    static byte[] GsubTable(Gsub gsub, HashSet<int> glyphs, Dictionary<int, int> newId)
    {
        var lookups = gsub.Lookups.Select(l => l with
        {
            Subtables = [.. l.Subtables
                .Select(s => new Gsub.LigatureSubst([.. s.Sets
                    .Where(set => glyphs.Contains(set.First))
                    .Select(set => set with { Ligatures = [.. set.Ligatures.Where(lig => glyphs.Contains(lig.Glyph) && lig.Components.All(glyphs.Contains))] })
                    .Where(set => set.Ligatures.Count > 0)]))
                .Where(s => s.Sets.Count > 0)],
        }).ToList();
        // fontTools would prune the lookups, features and scripts this leaves empty, renumbering them; this font keeps
        // them all, and this tool writes nothing it can't keep byte for byte.
        if (lookups.Any(l => l.Subtables.Count == 0) || lookups.Count != gsub.Features.SelectMany(f => f.Lookups).Distinct().Count()
            || gsub.Features.Any(f => f.Lookups.Length == 0))
            throw new ToolError("the subset leaves a GSUB lookup or feature empty, or one unused: this tool doesn't prune those");
        // fontTools' remove_redundant_langsys drops a LangSys that repeats its script's default; this font has none.
        if (gsub.Scripts.Any(s => s.Default is not null && s.LangSystems.Any(l => l.LangSys.RequiredFeature == s.Default.RequiredFeature
                                                                                   && l.LangSys.Features.SequenceEqual(s.Default.Features))))
            throw new ToolError("a GSUB LangSys repeats its script's default: fontTools would drop it, and this tool doesn't");

        OtTable LangSys(Gsub.LangSys l)
        {
            var t = new OtTable("LangSys").U16(0).U16(l.RequiredFeature).U16(l.Features.Length);
            foreach (var f in l.Features) t.U16(f);
            return t;
        }

        var scriptList = new OtTable("ScriptList").U16(gsub.Scripts.Count);
        foreach (var s in gsub.Scripts)
        {
            var script = new OtTable("Script").Link(s.Default is null ? null : LangSys(s.Default)).U16(s.LangSystems.Count);
            foreach (var (tag, l) in s.LangSystems) script.Tag(tag).Link(LangSys(l));
            scriptList.Tag(s.Tag).Link(script);
        }

        var featureList = new OtTable("FeatureList").U16(gsub.Features.Count);
        foreach (var f in gsub.Features)
        {
            var feature = new OtTable("Feature").U16(0).U16(f.Lookups.Length);
            foreach (var l in f.Lookups) feature.U16(l);
            featureList.Tag(f.Tag).Link(feature);
        }

        var lookupList = new OtTable("LookupList").U16(lookups.Count);
        foreach (var l in lookups)
        {
            var lookup = new OtTable("Lookup").U16(4).U16(l.Flag).U16(l.Subtables.Count);
            foreach (var s in l.Subtables)
            {
                var sets = s.Sets.Select(set => (Glyph: newId[set.First], set.Ligatures)).OrderBy(x => x.Glyph).ToList();
                var subst = new OtTable("LigatureSubst") { SortCoverageLast = true }
                    .U16(1).Link(Coverage([.. sets.Select(x => x.Glyph)])).U16(sets.Count);
                foreach (var (_, ligatures) in sets)
                {
                    var set = new OtTable("LigatureSet").U16(ligatures.Count);
                    foreach (var lig in ligatures)
                    {
                        var ligature = new OtTable("Ligature").U16(newId[lig.Glyph]).U16(lig.Components.Length + 1);
                        foreach (var c in lig.Components) ligature.U16(newId[c]);
                        set.Link(ligature);
                    }
                    subst.Link(set);
                }
                lookup.Link(subst);
            }
            lookupList.Link(lookup);
        }

        return new OtTable("GSUB") { DontShare = true }.U32(0x00010000).Link(scriptList).Link(featureList).Link(lookupList).Compile();
    }

    /// <summary>The font file as fontTools' SFNTWriter writes it: tables in TTF order, padded to 4, the directory by tag, the checksum adjustment.</summary>
    static byte[] Sfnt(Dictionary<string, byte[]> tables)
    {
        var sorted = tables.Keys.Order(StringComparer.Ordinal).ToList();
        var order = TtfOrder.Where(sorted.Contains).Concat(sorted.Where(t => !TtfOrder.Contains(t))).ToList();
        var n = tables.Count;
        var exponent = (int)Math.Floor(Math.Log2(n));
        int searchRange = (1 << exponent) * 16, rangeShift = Math.Max(0, n * 16 - searchRange);

        var offsets = new Dictionary<string, int>();
        var body = new ByteWriter();
        var start = 12 + 16 * n;
        foreach (var tag in order)
        {
            offsets[tag] = start + body.Length;
            body.Bytes(tables[tag]);
            while (body.Length % 4 != 0) body.U8(0);
        }

        var directory = new ByteWriter().U32(0x00010000).U16(n).U16(searchRange).U16(exponent).U16(rangeShift);
        uint sum = 0;
        foreach (var tag in sorted)
        {
            var checksum = Checksum(tables[tag]);
            sum += checksum;
            directory.Bytes(Encoding.ASCII.GetBytes(tag)).U32(checksum).U32((uint)offsets[tag]).U32((uint)tables[tag].Length);
        }
        var head = directory.ToArray();
        sum += Checksum(head);

        var file = new ByteWriter().Bytes(head).Bytes(body.ToArray()).ToArray();
        Put32(file, offsets["head"] + 8, 0xB1B0AFBA - sum);
        return file;
    }

    static uint Checksum(byte[] data)
    {
        uint sum = 0;
        for (var i = 0; i < data.Length; i += 4)
        {
            uint word = 0;
            for (var j = 0; j < 4; j++) word = (word << 8) | (i + j < data.Length ? data[i + j] : 0u);
            sum += word;
        }
        return sum;
    }

    static void Put16(byte[] d, int o, int v) => BinaryPrimitives.WriteUInt16BigEndian(d.AsSpan(o), checked((ushort)v));
    static void PutI16(byte[] d, int o, int v) => BinaryPrimitives.WriteInt16BigEndian(d.AsSpan(o), checked((short)v));
    static void Put32(byte[] d, int o, uint v) => BinaryPrimitives.WriteUInt32BigEndian(d.AsSpan(o), v);
}
