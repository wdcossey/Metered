using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Platform;
using Metered.Fonts;
using Metered.Fonts.Flags;
using Metered.Sample;

namespace Metered.Tests.Typography;

/// <summary>
/// Metered.Fonts.Flags (#236, docs/proposals/flag-emoji.md): the flags' font fallback, where it is on, how it joins an
/// app's options, and what it draws, headless with Skia as FlagEmojiSpike measured it. Not Base Web's: Base Web leaves
/// the flags to the platform's emoji font (<c>iso2FlagEmoji</c>, <c>phone-input/utils.js</c>). So the expected values
/// are the font's own (its <c>cmap</c>, its <c>COLR</c> layers and <c>CPAL</c> colours, read from
/// <c>fonts/TwemojiFlags/MeteredTwemojiFlags.ttf</c> with fontTools), Unicode's (the regional indicator symbols, U+1F1E6
/// to U+1F1FF), .NET's (<see cref="OperatingSystem.IsOSPlatform"/>'s names) and Avalonia's (<see cref="FontManagerOptions"/>).
/// </summary>
public class FlagEmojiTests
{
    /// <summary>What the font's name table calls its family (<c>tools/fonts/flags.cs</c>'s <c>Family</c>).</summary>
    private const string FamilyName = "Metered Twemoji Flags";

    // South Africa and the United Kingdom, each two regional indicators; England, the black flag and tag letters.
    private const string ZA = "\U0001F1FF\U0001F1E6";
    private const string GB = "\U0001F1EC\U0001F1E7";
    private const string England = "\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F";

    // ---- The fallback: the regional indicators alone ----

    public static TheoryData<int, bool> CodePoints => new()
    {
        { 0x1F1E5, false }, // the one before A
        { 0x1F1E6, true }, // REGIONAL INDICATOR SYMBOL LETTER A
        { 0x1F1F0, true },
        { 0x1F1FF, true }, // Z
        { 0x1F200, false }, // the one after Z
        { 0x1F3F4, false }, // WAVING BLACK FLAG: England's, Scotland's and Wales's are the platform's
        { 0xE0067, false }, // TAG LATIN SMALL LETTER G
        { 0x1F600, false }, // another emoji
        { 'A', false },
        { '+', false },
    };

    [Theory]
    [MemberData(nameof(CodePoints))]
    public void The_fallback_claims_the_regional_indicators_alone(int codePoint, bool claimed)
    {
        var fallback = Assert.Single(FlagEmoji.Fallbacks);
        Assert.Equal(new FontFamily(FlagEmoji.Family), fallback.FontFamily);
        Assert.Equal(claimed, fallback.UnicodeRange.IsInRange(codePoint));
        Assert.Equal(claimed, FlagEmoji.Range.IsInRange(codePoint));
    }

    // Each call gives new objects, so an app that changes its copy changes no one else's.
    [Fact]
    public void The_fallbacks_are_new_each_time()
    {
        Assert.NotSame(FlagEmoji.Fallbacks[0], FlagEmoji.Fallbacks[0]);
    }

    // ---- What it draws ----

    // A pair falls back to the flags' font and is shaped there as one glyph, the text round it left in its own family;
    // England, whose black flag the fallback doesn't claim, goes on to whatever the platform has.
    [AvaloniaFact]
    public void A_pair_in_other_text_falls_back_to_the_flag_font_as_one_glyph()
    {
        using var _ = new FontFallbackScope(FlagEmoji.Fallbacks);
        var runs = Shape($"Phone {ZA} +27, {GB} +44, {England}", new FontFamily("UberMoveText"));

        var flags = runs.Where(r => r.Typeface == FamilyName).ToList();
        Assert.Equal(2, flags.Count);
        Assert.All(flags, flag => Assert.Equal(1, flag.Glyphs));
        Assert.Equal([ZA, GB], flags.Select(f => f.Text));
        Assert.All(runs.Where(r => r.Text.Any(char.IsAsciiLetterOrDigit)), run => Assert.Equal(TestApp.TextFamily, run.Typeface));
        Assert.DoesNotContain(runs, r => r.Typeface == FamilyName && r.Text.Contains(England[..2], StringComparison.Ordinal));
    }

    // At every weight and style a text has, the flag is still the flags' font's. Its one face is synthesised bold or
    // oblique for a bold or italic text, as Avalonia synthesises any font with one face (FontCollectionBase's
    // TryCreateSyntheticGlyphTypeface at 12.1.4), the platform's emoji font too.
    [AvaloniaTheory]
    [InlineData(400, FontStyle.Normal, FontSimulations.None)]
    [InlineData(500, FontStyle.Normal, FontSimulations.None)]
    [InlineData(700, FontStyle.Normal, FontSimulations.Bold)]
    [InlineData(400, FontStyle.Italic, FontSimulations.Oblique)]
    public void The_flag_is_the_flag_fonts_at_any_weight(int weight, FontStyle style, FontSimulations simulations)
    {
        using var _ = new FontFallbackScope(FlagEmoji.Fallbacks);
        var block = new TextBlock { Text = $"+27 {ZA}", FontFamily = new FontFamily("UberMoveText"), FontWeight = (FontWeight)weight, FontStyle = style };
        using var scene = new Scene(new StackPanel { Children = { block } });

        var flag = Assert.Single(Runs(block), run => run.GlyphRun.GlyphTypeface.FamilyName == FamilyName);
        Assert.Equal(1, flag.ShapedBuffer.Length);
        Assert.Equal(simulations, flag.GlyphRun.GlyphTypeface.FontSimulations);
    }

    // The package registers nothing: with no fallback in the options, as an app that never asks for it, no text draws in
    // its font.
    [AvaloniaFact]
    public void Without_the_fallback_no_text_draws_in_the_flag_font()
    {
        Assert.Null(FontFallbackScope.Current);
        var runs = Shape($"Phone {ZA} +27, {GB} +44", new FontFamily("UberMoveText"));
        Assert.DoesNotContain(runs, r => r.Typeface == FamilyName);
    }

    /// <summary>
    /// The colours of South Africa's flag, the layers of the font's <c>u1F1FF_1F1E6</c> ligature (<c>COLR</c>, version 0)
    /// in its palette (<c>CPAL</c> palette 0): red, blue, yellow and green; its black and white aren't colourful.
    /// </summary>
    public static TheoryData<uint> SouthAfrica => new() { 0xFFDE3830, 0xFF002395, 0xFFFFB611, 0xFF007A4D };

    // The flag drawn in colour, each of its colours in a band of its own: COLRv0, which Skia draws on every platform
    // (the proposal's table), drawn here by Avalonia.Headless with Skia.
    [AvaloniaTheory]
    [MemberData(nameof(SouthAfrica))]
    public void The_flag_is_drawn_in_its_colours(uint colour)
    {
        using var _ = new FontFallbackScope(FlagEmoji.Fallbacks);
        var expected = Color.FromUInt32(colour);
        var block = new TextBlock { Text = ZA, FontFamily = new FontFamily("UberMoveText"), FontSize = 96, Foreground = Brushes.Black };
        using var scene = new Scene(new Border { Background = Brushes.White, Child = block, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top }, width: 200, height: 200);
        var frame = scene.Capture();

        var matching = 0;
        for (var y = 0; y < frame.PixelSize.Height; y++)
        {
            for (var x = 0; x < frame.PixelSize.Width; x++)
            {
                var c = Frames.PixelAt(frame, x, y);
                if (Math.Abs(c.R - expected.R) <= 2 && Math.Abs(c.G - expected.G) <= 2 && Math.Abs(c.B - expected.B) <= 2) matching++;
            }
        }

        // A bound, not a measurement to match: the colours themselves are the font's (above); how many pixels each covers
        // is Skia's rasterising of the font's outlines, which has no reference beside this drawing. Measured here (Linux,
        // FreeType): the yellow edge of the green Y, the thinnest, 256; the red and the blue 1 302 and 1 303; the green
        // 1 821. A hundred is under each by more than another port's antialiasing could take, and a flag not drawn in
        // colour (two letters, or nothing) gives none, as no colour of these is in black text on white otherwise.
        Assert.True(matching >= 100, $"{matching} pixels of {expected} in the flag");
    }

    // ---- Where it is on ----

    public static TheoryData<FlagEmojiWhere, bool, bool> Wheres => new()
    {
        { FlagEmojiWhere.PlatformLacksFlags, false, true },
        { FlagEmojiWhere.PlatformLacksFlags, true, false },
        { FlagEmojiWhere.Everywhere, false, true },
        { FlagEmojiWhere.Everywhere, true, true },
        { FlagEmojiWhere.Nowhere, false, false },
        { FlagEmojiWhere.Nowhere, true, false },
    };

    [Theory]
    [MemberData(nameof(Wheres))]
    public void It_is_on_where_asked(FlagEmojiWhere where, bool platformHasFlags, bool on)
    {
        Assert.Equal(on, FlagEmoji.IsOn(where, platformHasFlags));
        Assert.Equal(on, FlagEmoji.With(null, FlagEmoji.IsOn(where, platformHasFlags)).FontFallbacks?.Count == 1);
    }

    /// <summary>
    /// Each platform as <see cref="OperatingSystem.IsOSPlatform"/> answers for it (.NET's <c>OperatingSystem.cs</c>: on
    /// Android to <c>ANDROID</c> and <c>LINUX</c>, on Mac Catalyst to <c>MACCATALYST</c> and <c>IOS</c>, on macOS to
    /// <c>OSX</c> and <c>MACOS</c>, on tvOS to <c>TVOS</c>), and whether its own fonts draw flags.
    /// </summary>
    public static TheoryData<string[], bool> Platforms => new()
    {
        { ["ANDROID", "LINUX"], true },
        { ["IOS"], true },
        { ["MACCATALYST", "IOS"], true },
        { ["TVOS"], true },
        { ["OSX", "MACOS"], true },
        { ["WINDOWS"], false },
        { ["LINUX"], false },
        { ["FREEBSD"], false },
        { ["BROWSER"], false },
        { ["WASI"], false },
    };

    [Theory]
    [MemberData(nameof(Platforms))]
    public void Android_iOS_and_macOS_have_flags_of_their_own_and_the_rest_not(string[] names, bool hasFlags)
    {
        Assert.Equal(hasFlags, FlagEmoji.HasFlags(name => names.Contains(name, StringComparer.OrdinalIgnoreCase)));
    }

    // The tests run on a desktop: Linux or Windows, where it's on, or macOS, where it isn't.
    [Fact]
    public void On_this_desktop_it_is_on_unless_it_is_macOS()
    {
        Assert.Equal(OperatingSystem.IsMacOS(), FlagEmoji.PlatformHasFlags);
        Assert.Equal(!OperatingSystem.IsMacOS(), FlagEmoji.IsOn());
        Assert.True(FlagEmoji.IsOn(FlagEmojiWhere.Everywhere));
        Assert.False(FlagEmoji.IsOn(FlagEmojiWhere.Nowhere));
    }

    // ---- The options ----

    // The flags' fallback first, the app's after it, its default family and mappings kept, and the app's object left as
    // it was.
    [Fact]
    public void The_apps_options_are_kept_with_the_flags_first()
    {
        var own = new List<FontFallback> { new() { FontFamily = new FontFamily("Arial"), UnicodeRange = UnicodeRange.Parse("U+0041-005A") } };
        var mappings = new Dictionary<string, FontFamily> { ["Brand"] = new("Arial") };
        var app = new FontManagerOptions { DefaultFamilyName = "Georgia", FontFallbacks = own, FontFamilyMappings = mappings };

        var options = FlagEmoji.With(app, FlagEmojiWhere.Everywhere);

        Assert.NotSame(app, options);
        Assert.Equal("Georgia", options.DefaultFamilyName);
        Assert.Same(mappings, options.FontFamilyMappings);
        Assert.Equal(2, options.FontFallbacks!.Count);
        Assert.Equal(new FontFamily(FlagEmoji.Family), options.FontFallbacks[0].FontFamily);
        Assert.Same(own[0], options.FontFallbacks[1]);
        Assert.Same(own, app.FontFallbacks);
        Assert.Single(own);
    }

    // Off, the app's options are copied with nothing added; with none, the options are the platform's but for the flags.
    [Fact]
    public void Off_nothing_is_added_and_with_no_options_only_the_flags()
    {
        var own = new List<FontFallback>();
        var off = FlagEmoji.With(new FontManagerOptions { DefaultFamilyName = "Georgia", FontFallbacks = own }, FlagEmojiWhere.Nowhere);
        Assert.Equal("Georgia", off.DefaultFamilyName);
        Assert.Same(own, off.FontFallbacks);

        var alone = FlagEmoji.With(where: FlagEmojiWhere.Everywhere);
        Assert.Null(alone.DefaultFamilyName);
        Assert.Null(alone.FontFamilyMappings);
        Assert.Equal(new FontFamily(FlagEmoji.Family), Assert.Single(alone.FontFallbacks!).FontFamily);

        Assert.Null(FlagEmoji.With(where: FlagEmojiWhere.Nowhere).FontFallbacks);
    }

    // Options that already went through it keep one flags' fallback: WithFlagEmoji(FlagEmoji.With(options)) adds none.
    [Fact]
    public void Twice_through_it_the_flags_are_there_once()
    {
        var own = new FontFallback { FontFamily = new FontFamily("Arial") };
        var once = FlagEmoji.With(new FontManagerOptions { FontFallbacks = [own] }, FlagEmojiWhere.Everywhere);
        var twice = FlagEmoji.With(once, FlagEmojiWhere.Everywhere);

        Assert.Same(once.FontFallbacks, twice.FontFallbacks);
        Assert.Equal(2, twice.FontFallbacks!.Count);
        Assert.Same(own, twice.FontFallbacks[1]);
    }

    // With Metered.Fonts: its mapping copy keeps the flags' fallback, and the flags keep its mappings, whichever goes
    // inside the other.
    [Fact]
    public void It_combines_with_Metered_Fonts_either_way()
    {
        var app = new FontManagerOptions { DefaultFamilyName = MeteredFonts.InstrumentSans };

        foreach (var options in new[]
                 {
                     MeteredFonts.WithMappings(FlagEmoji.With(app, FlagEmojiWhere.Everywhere)),
                     FlagEmoji.With(MeteredFonts.WithMappings(app), FlagEmojiWhere.Everywhere),
                 })
        {
            Assert.Equal(MeteredFonts.InstrumentSans, options.DefaultFamilyName);
            Assert.Equal(new FontFamily(MeteredFonts.InstrumentSans), options.FontFamilyMappings!["UberMoveText"]);
            Assert.Equal(new FontFamily(MeteredFonts.Figtree), options.FontFamilyMappings["UberMove"]);
            Assert.Equal(new FontFamily(FlagEmoji.Family), Assert.Single(options.FontFallbacks!).FontFamily);
        }
    }

    // What each builder extension gives Avalonia, read where With holds it (FontPackageTests' way, by reflection).
    [AvaloniaFact]
    public void The_extensions_bind_the_flags_with_the_apps_options()
    {
        var app = new FontManagerOptions { DefaultFamilyName = MeteredFonts.Figtree };

        var flagsAlone = Bound(AppBuilder.Configure<Application>().WithFlagEmoji(app, FlagEmojiWhere.Everywhere));
        Assert.Equal(MeteredFonts.Figtree, flagsAlone.DefaultFamilyName);
        Assert.Equal(new FontFamily(FlagEmoji.Family), Assert.Single(flagsAlone.FontFallbacks!).FontFamily);

        var both = Bound(AppBuilder.Configure<Application>().WithMeteredFonts(FlagEmoji.With(app, FlagEmojiWhere.Everywhere)));
        Assert.Equal(MeteredFonts.Figtree, both.DefaultFamilyName);
        Assert.Equal(new FontFamily(MeteredFonts.InstrumentSans), both.FontFamilyMappings!["UberMoveText"]);
        Assert.Equal(new FontFamily(FlagEmoji.Family), Assert.Single(both.FontFallbacks!).FontFamily);

        var off = Bound(AppBuilder.Configure<Application>().WithFlagEmoji(app, FlagEmojiWhere.Nowhere));
        Assert.Null(off.FontFallbacks);
    }

    // The sample turns it on (#236's decision 4), so its pictures show flags where the platform has none.
    [Fact]
    public void The_sample_turns_it_on()
    {
        var options = SampleFonts.Options();
        Assert.Equal(SampleFonts.DefaultFamilyName, options.DefaultFamilyName);
        if (FlagEmoji.IsOn())
            Assert.Equal(new FontFamily(FlagEmoji.Family), Assert.Single(options.FontFallbacks!).FontFamily);
        else
            Assert.Null(options.FontFallbacks);
    }

    // ---- The package ----

    // Its one asset is the font, the bytes tools/fonts/flags.cs makes and fonts/TwemojiFlags/source.json records.
    [AvaloniaFact]
    public void The_package_carries_the_one_font_source_json_records()
    {
        var paths = AssetLoader.GetAssets(new Uri("avares://Metered.Fonts.Flags/", UriKind.Absolute), null)
            .Select(uri => uri.AbsolutePath)
            .Where(path => !path.StartsWith("/!", StringComparison.Ordinal))
            .ToList();
        Assert.Equal([new Uri(FlagEmoji.Assets, UriKind.Absolute).AbsolutePath + "/MeteredTwemojiFlags.ttf"], paths);

        using var record = JsonDocument.Parse(typeof(FlagEmojiTests).Assembly.GetManifestResourceStream("Metered.Tests.TwemojiFlags.source.json")
                                              ?? throw new InvalidOperationException("source.json isn't embedded"));
        var font = record.RootElement.GetProperty("font");
        using var stream = AssetLoader.Open(new Uri(FlagEmoji.Assets + "/MeteredTwemojiFlags.ttf"));
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        Assert.Equal(font.GetProperty("bytes").GetInt64(), bytes.Length);
        Assert.Equal(font.GetProperty("sha256").GetString(), Convert.ToHexStringLower(SHA256.HashData(bytes.ToArray())));
    }

    // Its family is the new name, at one face, and it maps the regional indicators and nothing else (its cmap).
    [AvaloniaTheory]
    [MemberData(nameof(CodePoints))]
    public void The_font_maps_the_regional_indicators_alone(int codePoint, bool mapped)
    {
        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(FlagEmoji.Family), out var face));
        Assert.Equal(FamilyName, face.FamilyName);
        Assert.Equal(mapped, face.CharacterToGlyphMap.TryGetGlyph(codePoint, out _));
    }

    /// <summary>Each shaped run of <paramref name="text"/> in <paramref name="family"/>: its text, glyphs and face's family.</summary>
    private static List<(string Text, int Glyphs, string Typeface)> Shape(string text, FontFamily family)
    {
        var block = new TextBlock { Text = text, FontFamily = family, FontSize = 24 };
        using var scene = new Scene(new StackPanel { Children = { block } });
        return [.. Runs(block).Select(run => (run.Text.ToString(), run.ShapedBuffer.Length, run.GlyphRun.GlyphTypeface.FamilyName))];
    }

    private static IEnumerable<ShapedTextRun> Runs(TextBlock block) =>
        block.TextLayout.TextLines.SelectMany(line => line.TextRuns).OfType<ShapedTextRun>();

    /// <summary>The options an <see cref="AppBuilder"/> will bind, from the one closure its <c>With</c> left (FontPackageTests).</summary>
    private static FontManagerOptions Bound(AppBuilder builder)
    {
        var field = typeof(AppBuilder).GetField("_optionsInitializers", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.True(field is not null, "AppBuilder no longer has _optionsInitializers, where With keeps the options");
        var closure = Assert.Single(Assert.IsAssignableFrom<Delegate>(field.GetValue(builder)).GetInvocationList()).Target;
        Assert.True(closure is not null, "With's initialiser no longer closes over the options");
        var captured = Assert.Single(closure.GetType().GetFields(), f => f.FieldType == typeof(FontManagerOptions));
        return Assert.IsType<FontManagerOptions>(captured.GetValue(closure));
    }
}
