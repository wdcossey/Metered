using System.ComponentModel;
using System.Globalization;

namespace Metered.Controls;

/// <summary>
/// One of Base Web's countries (<c>phone-input/types.d.ts</c>'s <c>Country</c>): its ISO 3166-1 alpha-2 code
/// (<see cref="Id"/>), its name (<see cref="Label"/>) and its dial code (<see cref="DialCode"/>). The country picker's options and
/// value, as Base Web's are its select's: two countries are the same when all three are.
/// </summary>
/// <remarks>In XAML a country is its code: <c>Country="GB"</c>, one of <see cref="PhoneInputCountries"/>.</remarks>
[TypeConverter(typeof(PhoneInputCountryConverter))]
public sealed record PhoneInputCountry(string Id, string Label, string DialCode)
{
    /// <summary>The country of that code among Base Web's (<see cref="PhoneInputCountries.Get"/>).</summary>
    public static PhoneInputCountry Parse(string id) =>
        PhoneInputCountries.Get(id) ?? throw new FormatException($"'{id}' is none of Base Web's countries.");

    /// <summary>Its name: what Base Web's select filters by (its <c>labelKey</c>, <c>label</c>).</summary>
    public override string ToString() => Label;
}

/// <summary>Base Web's <c>COUNTRIES</c> (<c>phone-input/constants.js</c>), generated from it (<c>PhoneInputCountries.g.cs</c>).</summary>
public static partial class PhoneInputCountries
{
    // Made on first use: the order of two partial files' static initialisers isn't defined, and List is the other file's.
    private static Dictionary<string, PhoneInputCountry>? _byId;

    private static Dictionary<string, PhoneInputCountry> ById => _byId ??= List.ToDictionary(c => c.Id, StringComparer.Ordinal);

    /// <summary>Every country, in Base Web's order: the PhoneInput's options by default.</summary>
    public static IReadOnlyList<PhoneInputCountry> All => List;

    /// <summary>The country of that ISO code, as <c>COUNTRIES[iso]</c> gives it; null for none.</summary>
    public static PhoneInputCountry? Get(string? id) => id is not null && ById.TryGetValue(id, out var c) ? c : null;

    /// <summary>Base Web's default, <c>default-props.js</c>'s <c>country</c>: the United States.</summary>
    public static PhoneInputCountry UnitedStates => ById["US"];
}

/// <summary>A country from its ISO code, for XAML.</summary>
public sealed class PhoneInputCountryConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string s ? PhoneInputCountry.Parse(s.Trim()) : base.ConvertFrom(context, culture, value);
}
