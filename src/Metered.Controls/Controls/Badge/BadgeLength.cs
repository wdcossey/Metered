using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Metered.Controls;

/// <summary>
/// A side of Base Web's badge <c>StyledPositioner</c> (<c>top</c>, <c>right</c>, <c>bottom</c>, <c>left</c>) or its
/// <c>translateX</c>, as CSS reads one: <c>auto</c>, a length in pixels, or a percentage (of the anchor's width across and
/// its height down, or of the Positioner's own width for <c>translateX</c>).
/// </summary>
/// <remarks>
/// <para><see cref="Parse"/> reads CSS's text (CSS Values and Units 4, §5 and §6): a number with an absolute unit, in any
/// case (<c>px</c>, <c>in</c>, <c>cm</c>, <c>mm</c>, <c>q</c>, <c>pt</c>, <c>pc</c>: 1in is 96px), a percentage, a zero with
/// no unit, or <c>auto</c>. Text that is none of these is a declaration a browser drops, which leaves the side
/// <c>auto</c>. A relative unit (<c>em</c>, <c>rem</c>, <c>vw</c>, …) and <c>calc()</c> are lengths a browser reads that
/// Metered doesn't: they are <c>auto</c> too (docs/controls/Badge, known differences).</para>
/// <para>The default value is <c>auto</c>.</para>
/// </remarks>
[TypeConverter(typeof(BadgeLengthConverter))]
public readonly struct BadgeLength : IEquatable<BadgeLength>
{
    private enum Kind
    {
        Auto,
        Pixels,
        Percent,
    }

    private readonly Kind _kind;
    private readonly double _value;

    private BadgeLength(Kind kind, double value)
    {
        _kind = kind;
        _value = value;
    }

    /// <summary>CSS's <c>auto</c>: the side isn't set.</summary>
    public static BadgeLength Auto => default;

    /// <summary>A length in device-independent pixels, CSS's <c>px</c>.</summary>
    public static BadgeLength Pixels(double pixels) => new(Kind.Pixels, pixels);

    /// <summary>A percentage: 50 is <c>50%</c>.</summary>
    public static BadgeLength Percent(double percent) => new(Kind.Percent, percent);

    public bool IsAuto => _kind == Kind.Auto;

    public bool IsPercent => _kind == Kind.Percent;

    /// <summary>The pixels, or the percentage; 0 for <c>auto</c>.</summary>
    public double Value => _value;

    /// <summary>The length in pixels, a percentage of <paramref name="whole"/>; 0 for <c>auto</c>.</summary>
    public double Resolve(double whole) => _kind switch
    {
        Kind.Pixels => _value,
        Kind.Percent => whole * _value / 100,
        _ => 0,
    };

    /// <summary>CSS's absolute units in pixels (CSS Values and Units 4, §6.2).</summary>
    private static readonly Dictionary<string, double> Absolute = new(StringComparer.OrdinalIgnoreCase)
    {
        ["px"] = 1, ["in"] = 96, ["cm"] = 96 / 2.54, ["mm"] = 96 / 25.4, ["q"] = 96 / 101.6, ["pt"] = 96.0 / 72, ["pc"] = 16,
    };

    private static readonly Regex Number = new(@"^([+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:[eE][+-]?\d+)?)([a-zA-Z]*|%)$", RegexOptions.CultureInvariant);

    /// <summary>Reads CSS's text; text a browser drops, and a length Metered doesn't read, is <c>auto</c>.</summary>
    public static BadgeLength Parse(string? text)
    {
        if (text is null) return Auto;
        // CSS's white space round a declaration's value: space, tab and the line breaks (CSS Syntax 3, §4.2).
        var t = text.Trim(' ', '\t', '\n', '\r', '\f');
        var m = Number.Match(t);
        if (!m.Success) return Auto;
        var n = double.Parse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (!double.IsFinite(n)) return Auto;
        var unit = m.Groups[2].Value;
        if (unit == "%") return Percent(n);
        if (unit.Length == 0) return n == 0 ? Pixels(0) : Auto;
        return Absolute.TryGetValue(unit, out var scale) ? Pixels(n * scale) : Auto;
    }

    public bool Equals(BadgeLength other) => _kind == other._kind && _value.Equals(other._value);

    public override bool Equals(object? obj) => obj is BadgeLength other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(_kind, _value);

    public static bool operator ==(BadgeLength left, BadgeLength right) => left.Equals(right);

    public static bool operator !=(BadgeLength left, BadgeLength right) => !left.Equals(right);

    public override string ToString() => _kind switch
    {
        Kind.Pixels => _value.ToString(CultureInfo.InvariantCulture) + "px",
        Kind.Percent => _value.ToString(CultureInfo.InvariantCulture) + "%",
        _ => "auto",
    };
}

/// <summary>Reads a <see cref="BadgeLength"/> from XAML's text (<see cref="BadgeLength.Parse"/>).</summary>
public sealed class BadgeLengthConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text ? BadgeLength.Parse(text) : base.ConvertFrom(context, culture, value);
}
