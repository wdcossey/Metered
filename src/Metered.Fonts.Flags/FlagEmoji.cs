using Avalonia.Media;

namespace Metered.Fonts.Flags;

/// <summary>
/// Country flag emoji where the platform has none (#236). A flag emoji is two regional indicator symbols, U+1F1E6 to
/// U+1F1FF, which a colour emoji font draws as one flag; Windows' Segoe UI Emoji has no flags, and on Linux Avalonia's
/// fallback can reach a font that draws the two letters first. This package's font, Twemoji Mozilla 0.7.0's flags as
/// COLRv0 (<c>licenses/twemoji-flags-notice.md</c>), is given to Avalonia as a <see cref="FontFallback"/> for those code
/// points alone, which Avalonia's <see cref="FontManager"/> tries before any other font for a code point the text's own
/// font lacks: the pair falls back to it and is shaped there as one flag, the rest of the text left as it was.
/// </summary>
/// <remarks>
/// The flags are Twemoji's, CC BY 4.0: an app that ships this package credits them (the package's README).
/// </remarks>
public static class FlagEmoji
{
    /// <summary>
    /// The font's family, in the package's assets: no font collection to register. A property, not a constant, so an app
    /// built against one version of the package follows the font if a later one moves it.
    /// </summary>
    public static string Family { get; } = Assets + "#Metered Twemoji Flags";

    /// <summary>Where the font is in the assembly.</summary>
    internal const string Assets = "avares://Metered.Fonts.Flags/Assets";

    /// <summary>The code points the fallback claims: the regional indicator symbols, U+1F1E6 to U+1F1FF.</summary>
    public static UnicodeRange Range { get; } = new(0x1F1E6, 0x1F1FF);

    /// <summary>The fallback, the regional indicators to <see cref="Family"/>: new objects each time, an app's to change.</summary>
    public static IReadOnlyList<FontFallback> Fallbacks =>
        [new FontFallback { FontFamily = new FontFamily(Family), UnicodeRange = Range }];

    /// <summary>
    /// Whether this platform's own fonts are taken to draw flags: Android, iOS, Mac Catalyst, tvOS and macOS (Noto Color
    /// Emoji, Apple Color Emoji). Not Windows, whose Segoe UI Emoji has none; nor the browser, where Skia sees no system
    /// font; nor Linux and FreeBSD, where an emoji font with flags may be installed but Avalonia's fallback can reach a font
    /// that draws the two letters first (measured with Noto Color Emoji installed: docs/proposals/flag-emoji.md), and the
    /// order isn't the app's to fix. Read from the platform's name: Avalonia offers no way to ask its font manager whether
    /// its fallback shapes a pair as one flag before the options are read.
    /// </summary>
    public static bool PlatformHasFlags { get; } = HasFlags(OperatingSystem.IsOSPlatform);

    /// <summary>Whether the fallback is on for <paramref name="where"/>, on this platform.</summary>
    public static bool IsOn(FlagEmojiWhere where = FlagEmojiWhere.PlatformLacksFlags) => IsOn(where, PlatformHasFlags);

    /// <summary>
    /// <paramref name="options"/> with the fallback put first, as new options, the app's left as they were: its default
    /// family and its mappings kept, and its own fallbacks after the flags'. Off (<paramref name="where"/>), or with the
    /// flags' fallback already in them, the same values with nothing added. Combines with Metered.Fonts: <c>WithMeteredFonts(FlagEmoji.With())</c>.
    /// </summary>
    /// <remarks>
    /// Avalonia takes fallbacks only from <see cref="FontManagerOptions"/>, and keeps only the last options an
    /// <c>AppBuilder</c> is given: so an app with options of its own, or another package's (Metered.Fonts'
    /// <c>WithMeteredFonts</c>), passes them through this method and gives the result once.
    /// </remarks>
    public static FontManagerOptions With(FontManagerOptions? options = null, FlagEmojiWhere where = FlagEmojiWhere.PlatformLacksFlags) =>
        With(options, IsOn(where));

    internal static FontManagerOptions With(FontManagerOptions? options, bool on) =>
        new()
        {
            DefaultFamilyName = options?.DefaultFamilyName,
            FontFamilyMappings = options?.FontFamilyMappings,
            FontFallbacks = on && !HasFlagFallback(options?.FontFallbacks)
                ? [.. Fallbacks, .. options?.FontFallbacks ?? []]
                : options?.FontFallbacks,
        };

    /// <summary>Whether <paramref name="fallbacks"/> already hold the flags' (options passed through <see cref="With(FontManagerOptions?, FlagEmojiWhere)"/> twice).</summary>
    private static bool HasFlagFallback(IReadOnlyList<FontFallback>? fallbacks) =>
        fallbacks?.Any(f => f.FontFamily == new FontFamily(Family) && f.UnicodeRange == Range) == true;

    internal static bool IsOn(FlagEmojiWhere where, bool platformHasFlags) => where switch
    {
        FlagEmojiWhere.PlatformLacksFlags => !platformHasFlags,
        FlagEmojiWhere.Everywhere => true,
        FlagEmojiWhere.Nowhere => false,
        _ => throw new ArgumentOutOfRangeException(nameof(where), where, null),
    };

    /// <summary>
    /// Whether the platform, as <see cref="OperatingSystem.IsOSPlatform"/> answers for it, draws flags of its own. Each is
    /// asked by its own name: Android also answers to <c>LINUX</c>, and Mac Catalyst to <c>IOS</c>.
    /// </summary>
    internal static bool HasFlags(Func<string, bool> isOSPlatform) =>
        isOSPlatform("ANDROID") || isOSPlatform("IOS") || isOSPlatform("MACCATALYST") || isOSPlatform("TVOS") || isOSPlatform("MACOS");
}
