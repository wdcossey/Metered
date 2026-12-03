namespace Metered.Fonts.Flags;

/// <summary>Where <see cref="FlagEmoji"/>'s fallback is on.</summary>
public enum FlagEmojiWhere
{
    /// <summary>
    /// Only where the platform's own fonts draw no flags, as a browser leaves the flags to the platform: on Windows,
    /// Linux, FreeBSD and the browser (WebAssembly), off on Android, iOS, Mac Catalyst, tvOS and macOS.
    /// </summary>
    PlatformLacksFlags,

    /// <summary>On every platform: one look everywhere, the platform's own flags replaced.</summary>
    Everywhere,

    /// <summary>Off: the options are left as they were.</summary>
    Nowhere,
}
