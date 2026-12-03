using Avalonia.Media;
using Metered.Fonts.Flags;

// In Avalonia's namespace, as Avalonia.Fonts.Inter's WithInterFont and Metered.Fonts' WithMeteredFonts are.
namespace Avalonia;

/// <summary>The package's <see cref="AppBuilder"/> extension, for an app with no other font options.</summary>
public static class FlagEmojiAppBuilderExtensions
{
    /// <summary>
    /// Gives Avalonia <paramref name="options"/> with the flags' fallback put first (<see cref="FlagEmoji.With"/>): by
    /// default only where the platform's fonts draw no flags. Call it once.
    /// </summary>
    /// <remarks>
    /// Avalonia keeps only the last <see cref="FontManagerOptions"/> an <see cref="AppBuilder"/> is given, so this and
    /// Metered.Fonts' <c>WithMeteredFonts</c> drop each other's: an app with both gives one set,
    /// <c>.WithMeteredFonts(FlagEmoji.With(options))</c>, and never calls this as well.
    /// </remarks>
    /// <param name="builder">The app's builder.</param>
    /// <param name="options">The app's own font options, if it has any, all kept.</param>
    /// <param name="where">Where the fallback is on.</param>
    public static AppBuilder WithFlagEmoji(this AppBuilder builder, FontManagerOptions? options = null,
        FlagEmojiWhere where = FlagEmojiWhere.PlatformLacksFlags) =>
        builder.With(FlagEmoji.With(options, where));
}
