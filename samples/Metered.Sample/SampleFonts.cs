using Avalonia;
using Avalonia.Media;
using Metered.Fonts;
using Metered.Fonts.Flags;

namespace Metered.Sample;

/// <summary>
/// The sample's fonts, for every head: Metered.Fonts, which maps Base Web's two families to the OFL substitutes for Uber
/// Move (docs/decisions/0003-font.md), with Instrument Sans as the default family besides; and Metered.Fonts.Flags' flag
/// emoji where the platform's fonts have none (#236), so PhoneInput's flags are flags on Windows and Linux too.
/// </summary>
public static class SampleFonts
{
    /// <summary>The app's default family, for text the tokens give none (the headings): Instrument Sans.</summary>
    public const string DefaultFamilyName = MeteredFonts.InstrumentSans;

    /// <summary>
    /// The sample's own font options, which <see cref="UseSampleFonts"/> gives Metered.Fonts: Instrument Sans as the
    /// default family, and the flags' fallback first where the platform has no flags (<see cref="FlagEmoji.With"/>).
    /// </summary>
    public static FontManagerOptions Options() =>
        FlagEmoji.With(new FontManagerOptions { DefaultFamilyName = DefaultFamilyName });

    /// <summary>
    /// The package's fonts and mapping (<c>WithMeteredFonts</c>: <c>UberMoveText</c> to Instrument Sans,
    /// <c>UberMove</c> to Figtree), with the sample's <see cref="Options"/>: one set of options, as Avalonia keeps only the
    /// last.
    /// </summary>
    public static AppBuilder UseSampleFonts(this AppBuilder builder) =>
        builder.WithMeteredFonts(Options());
}
