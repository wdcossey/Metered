using System.Reflection;
using Avalonia.Media;

namespace Metered.Tests.Typography;

/// <summary>
/// Font fallbacks as an app's options would set them, for a test's body, and the test app's own put back when disposed.
/// Avalonia reads <see cref="FontManagerOptions.FontFallbacks"/> once, into its manager's private <c>_fontFallbacks</c>
/// (<c>FontManager.cs</c> at 12.1.4), and the test app's options are set before any test runs (<see cref="TestApp"/>
/// gives none); so this sets that field, as FlagEmojiSpike does. The manager caches no match a fallback made: each text
/// shaped meanwhile asks it again. Use it only in a body that runs on the UI thread without yielding, so no other test
/// shapes text with it on.
/// </summary>
internal sealed class FontFallbackScope : IDisposable
{
    private static readonly FieldInfo Field =
        typeof(FontManager).GetField("_fontFallbacks", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("FontManager._fontFallbacks is gone: Avalonia changed");

    private readonly object? _old;

    public FontFallbackScope(IReadOnlyList<FontFallback>? fallbacks)
    {
        _old = Field.GetValue(FontManager.Current);
        Field.SetValue(FontManager.Current, fallbacks);
    }

    /// <summary>The fallbacks the manager has now.</summary>
    public static IReadOnlyList<FontFallback>? Current => (IReadOnlyList<FontFallback>?)Field.GetValue(FontManager.Current);

    public void Dispose() => Field.SetValue(FontManager.Current, _old);
}
