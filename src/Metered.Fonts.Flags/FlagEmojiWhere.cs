namespace Metered.Fonts.Flags;

/// <summary>Where <see cref="FlagEmoji"/>'s fallback is on.</summary>
public enum FlagEmojiWhere
{
    /// <summary>
    /// Only where the platform's fonts aren't taken to draw flags (<see cref="FlagEmoji.PlatformHasFlags"/>), as a browser
    /// leaves the flags to the platform: on Windows, Linux, FreeBSD and the browser (WebAssembly), off on Android, iOS,
    /// Mac Catalyst, tvOS and macOS. On Linux this replaces an installed emoji font's flags, which Avalonia's fallback
    /// may not reach.
    /// </summary>
    PlatformLacksFlags,

    /// <summary>On every platform: one look everywhere, the platform's own flags replaced.</summary>
    Everywhere,

    /// <summary>Off: the options are left as they were.</summary>
    Nowhere,
}
