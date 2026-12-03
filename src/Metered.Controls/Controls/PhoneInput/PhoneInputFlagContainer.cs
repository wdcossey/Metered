using Avalonia;
using Avalonia.Controls.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Metered.Controls;

/// <summary>
/// The element of a PhoneInput's <c>FlagContainer</c> part, Base Web's <c>StyledFlagContainer</c> (<c>phone-input/styled-components.js</c>):
/// a country's flag, by default its emoji (<c>iso2FlagEmoji</c>, <c>phone-input/utils.js</c>), drawn by the font as a
/// browser draws it. <see cref="Iso"/> is Base Web's <c>$iso</c>, which an override's component reads: the theme
/// <c>PhoneInput.StyledFlag</c> draws Base Web's <see cref="Flag"/> image in its place, as Base Web's own example does
/// (<c>flag-overrides.tsx</c>).
/// </summary>
/// <remarks>Its states: <c>:size-*</c>, the select's size, on the value's flag only, which Base Web gives <c>$size</c>; a dropdown
/// option's has none, so its theme's default.</remarks>
[PseudoClasses(":size-mini", ":size-compact", ":size-default", ":size-large")]
public class PhoneInputFlagContainer : TemplatedControl
{
    // utils.js: the offset between an uppercase ASCII letter and its regional indicator symbol.
    private const int Offset = 127397;

    public static readonly StyledProperty<string?> IsoProperty =
        AvaloniaProperty.Register<PhoneInputFlagContainer, string?>(nameof(Iso));

    public static readonly DirectProperty<PhoneInputFlagContainer, string?> EmojiProperty =
        AvaloniaProperty.RegisterDirect<PhoneInputFlagContainer, string?>(nameof(Emoji), o => o.Emoji);

    private string? _emoji;

    /// <summary>Base Web's <c>$iso</c> (and <c>data-iso</c>): the country's ISO 3166-1 alpha-2 code.</summary>
    public string? Iso { get => GetValue(IsoProperty); set => SetValue(IsoProperty, value); }

    /// <summary>The flag's emoji, <c>iso2FlagEmoji(iso)</c>: two regional indicator symbols; null for a code that isn't two letters.</summary>
    public string? Emoji
    {
        get => _emoji;
        private set => SetAndRaise(EmojiProperty, ref _emoji, value);
    }

    /// <summary>utils.js's iso2FlagEmoji: each letter of a two-letter code as its regional indicator symbol.</summary>
    public static string? Iso2FlagEmoji(string? iso)
    {
        if (iso is not { Length: 2 } || !iso.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z')) return null;
        return string.Concat(iso.ToUpperInvariant().Select(c => char.ConvertFromUtf32(c + Offset)));
    }

    /// <summary>The size Base Web gives this flag (<c>$size</c>), or none.</summary>
    internal void SetSize(InputSize? size)
    {
        PseudoClasses.Set(":size-mini", size == InputSize.Mini);
        PseudoClasses.Set(":size-compact", size == InputSize.Compact);
        PseudoClasses.Set(":size-default", size == InputSize.Default);
        PseudoClasses.Set(":size-large", size == InputSize.Large);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsoProperty) Emoji = Iso2FlagEmoji(Iso);
    }

    public override string ToString() => Emoji ?? "";
}
