using System.Text.Json;
using Avalonia;

namespace Metered.Tests;

/// <summary>
/// What Base Web's own PhoneInput gives (tools/reference/phone-input.js, through cases.js): its countries and flags, StyledFlag's
/// widths, and for each case PhoneInput rendered with every part of its input and its select recorded, the parts' styles in
/// pixels (a side's four values left, top, right, bottom), the props the input and the select are given, and for a dropdown
/// case the StatefulMenu's state and the options' parts.
/// </summary>
internal static class PhoneInputOracle
{
    private static readonly JsonDocument Document = Load();

    public static JsonElement Root => Document.RootElement;

    public static JsonElement Defaults => Root.GetProperty("defaults");

    public static IEnumerable<JsonElement> Cases => Root.GetProperty("cases").EnumerateArray();

    public static TheoryData<string> CaseNames() => [.. Cases.Select(c => c.GetProperty("case").GetString()!)];

    public static JsonElement Case(string name) => Cases.Single(c => c.GetProperty("case").GetString() == name);

    private static JsonDocument Load()
    {
        using var stream = typeof(PhoneInputOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.phone-input.oracle.json")
            ?? throw new InvalidOperationException("phone-input.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonDocument.Parse(stream);
    }

    /// <summary>A side's four values, left, top, right, bottom, as a thickness; CSS's auto (null) as 0.</summary>
    public static Thickness Sides(JsonElement four)
    {
        var v = four.EnumerateArray().Select(e => e.ValueKind == JsonValueKind.Null ? 0 : e.GetDouble()).ToArray();
        return new Thickness(v[0], v[1], v[2], v[3]);
    }

    public static string? Text(this JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static bool Flag(this JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
