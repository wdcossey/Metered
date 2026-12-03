using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;

namespace Metered.Tests.Spikes;

/// <summary>
/// The spike of #236 (docs/proposals/flag-emoji.md): which colour font formats Avalonia 12.1.4's Skia draws, and whether
/// a <see cref="FontManagerOptions.FontFallbacks"/> entry for the flags' code points draws a flag inside text in another
/// family. By hand: runs only when <c>METERED_FLAG_FONTS</c> names a folder of <c>.ttf</c> files (downloaded by whoever
/// runs it, never into the repository), and prints what it finds; it asserts nothing about the fonts.
/// </summary>
/// <remarks>
/// Run it alone (<c>--filter FullyQualifiedName~FlagEmojiSpike</c>): the fallback is set on the app's
/// <see cref="FontManager"/>, which every test shares, while it draws, as an app's options would set it, and taken off
/// after; a test beside it that shaped text meanwhile would get the flag font.
/// Set <c>METERED_FLAG_OUT</c> to an absolute folder to keep each drawing as a PNG.
/// </remarks>
public class FlagEmojiSpike(ITestOutputHelper output)
{
    public const string FontsVariable = "METERED_FLAG_FONTS";
    public const string OutVariable = "METERED_FLAG_OUT";

    // South Africa and the United Kingdom (regional indicator pairs), England (the black flag and tag letters).
    private const string ZA = "\U0001F1FF\U0001F1E6";
    private const string GB = "\U0001F1EC\U0001F1E7";
    private const string England = "\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F";
    private const string Flags = ZA + " " + GB + " " + England;

    /// <summary>
    /// The code points a fallback claims: the regional indicators alone (what the proposal recommends), or with the black
    /// flag and the tag letters (England, Scotland and Wales too).
    /// </summary>
    public static readonly (string Name, string[] Ranges)[] Claims =
    [
        ("regional indicators", ["U+1F1E6-1F1FF"]),
        ("regional indicators, black flag, tags", ["U+1F1E6-1F1FF", "U+1F3F4", "U+E0061-E007F"]),
    ];

    [AvaloniaFact]
    public void Each_font_draws_the_flags()
    {
        if (Folder() is not { } folder) return;
        var i = 0;
        foreach (var path in Directory.GetFiles(folder, "*.ttf").Order(StringComparer.Ordinal))
        {
            if (Read(new Uri($"fonts:FlagSpike{i++}"), path) is not { } collection) continue;
            FontManager.Current.AddFontCollection(collection);
            try
            {
                var family = new FontFamily($"{collection.Key}#{collection.FamilyName}");
                var (colourful, glyphs, families) = Draw(Flags, family, Path.GetFileNameWithoutExtension(path));
                output.WriteLine($"{Path.GetFileName(path)} ({collection.FamilyName}, {new FileInfo(path).Length} bytes): " +
                                 $"{colourful} colourful pixels; {glyphs} glyphs for 3 flags and 2 spaces; drawn in {families}");
            }
            finally
            {
                FontManager.Current.RemoveFontCollection(collection.Key);
            }
        }
    }

    [AvaloniaFact]
    public void A_fallback_draws_the_flags_in_other_text()
    {
        if (Folder() is not { } folder) return;
        const string text = "Phone " + ZA + " +27, " + GB + " +44, " + England;
        var tokens = new FontFamily("UberMoveText");

        // The text's own antialiased edges count as colourful too: drawn without the flags, they are the baseline.
        var (baseline, _, _) = Draw("Phone  +27,  +44, ", tokens, "text-only");
        output.WriteLine($"The text without flags: {baseline} colourful pixels");
        var (before, beforeGlyphs, beforeFamilies) = Draw(text, tokens, "no-fallback");
        output.WriteLine($"No fallback: {before} colourful pixels, {beforeGlyphs} glyphs, drawn in {beforeFamilies}");

        // Avalonia reads FontManagerOptions.FontFallbacks once, into the manager's _fontFallbacks (FontManager.cs at
        // 12.1.4), and a test app's options are set before any test runs; so the spike sets that field, as an app's
        // options would, and puts it back after.
        var manager = FontManager.Current;
        var field = typeof(FontManager).GetField("_fontFallbacks", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("FontManager._fontFallbacks is gone: Avalonia changed");
        var old = field.GetValue(manager);
        foreach (var (claim, ranges) in Claims)
        {
            foreach (var path in Directory.GetFiles(folder, "*.ttf").Order(StringComparer.Ordinal))
            {
                if (Read(new Uri("fonts:FlagFallback"), path) is not { } collection) continue;
                var flags = new FontFamily($"fonts:FlagFallback#{collection.FamilyName}");
                try
                {
                    manager.AddFontCollection(collection);
                    field.SetValue(manager, (IReadOnlyList<FontFallback>)
                        [.. ranges.Select(range => new FontFallback { FontFamily = flags, UnicodeRange = UnicodeRange.Parse(range) })]);
                    var name = Path.GetFileNameWithoutExtension(path);
                    var (colourful, glyphs, families) = Draw(text, tokens, $"fallback-{ranges.Length}-{name}");
                    output.WriteLine($"Fallback to {Path.GetFileName(path)} for the {claim}: {colourful} colourful pixels, " +
                                     $"{glyphs} glyphs, drawn in {families}");
                }
                finally
                {
                    field.SetValue(manager, old);
                    manager.RemoveFontCollection(collection.Key);
                }
            }
        }
    }

    /// <summary>The font as a collection, or null (and a line saying so) if Avalonia reads no typeface from it.</summary>
    private FileFontCollection? Read(Uri key, string path)
    {
        try
        {
            return new FileFontCollection(key, path);
        }
        catch (InvalidOperationException e)
        {
            output.WriteLine($"{Path.GetFileName(path)}: {e.Message}");
            return null;
        }
    }

    private static string? Folder() =>
        Environment.GetEnvironmentVariable(FontsVariable) is { Length: > 0 } folder && Path.IsPathFullyQualified(folder) && Directory.Exists(folder)
            ? folder
            : null;

    /// <summary>Draws <paramref name="text"/> at 48 px, black on white; counts its colourful pixels, its glyphs and the families they were shaped in.</summary>
    private (int Colourful, int Glyphs, string Families) Draw(string text, FontFamily family, string name)
    {
        var block = new TextBlock { Text = text, FontFamily = family, FontSize = 48, Foreground = Brushes.Black, Margin = new Thickness(8) };
        using var scene = new Scene(new Border { Background = Brushes.White, Child = block }, width: 900, height: 120);
        var frame = scene.Capture();
        if (Environment.GetEnvironmentVariable(OutVariable) is { Length: > 0 } outFolder && Path.IsPathFullyQualified(outFolder))
        {
            Directory.CreateDirectory(outFolder);
            frame.Save(Path.Combine(outFolder, name + ".png"), PngBitmapEncoderOptions.Default);
        }

        var colourful = 0;
        for (var y = 0; y < frame.PixelSize.Height; y++)
        {
            for (var x = 0; x < frame.PixelSize.Width; x++)
            {
                var c = Frames.PixelAt(frame, x, y);
                if (Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) > 60) colourful++;
            }
        }

        var runs = block.TextLayout.TextLines.SelectMany(line => line.TextRuns).OfType<ShapedTextRun>().ToList();
        var glyphs = runs.Sum(run => run.ShapedBuffer.Length);
        var families = string.Join(", ", runs.Select(run => run.ShapedBuffer.GlyphTypeface.FamilyName).Distinct());
        return (colourful, glyphs, families);
    }

    /// <summary>One font file as a collection, read into memory.</summary>
    private sealed class FileFontCollection : FontCollectionBase
    {
        public FileFontCollection(Uri key, string path)
        {
            Key = key;
            if (!TryAddGlyphTypeface(new MemoryStream(File.ReadAllBytes(path)), out var typeface))
            {
                throw new InvalidOperationException($"Avalonia read no typeface from {Path.GetFileName(path)}");
            }

            FamilyName = typeface.FamilyName;
        }

        public override Uri Key { get; }

        public string FamilyName { get; }
    }
}
