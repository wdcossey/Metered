using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Media;
using Metered.Controls;

namespace Metered.Tests;

/// <summary>
/// What Base Web's own tag gives (tools/reference/tag.js, through cases.js), in Avalonia's units: colours as #AARRGGBB
/// (CSS's currentColor by name), lengths in pixels. Its Tag rendered for the structure, its style functions for the look,
/// its customOnRamp for the custom kind.
/// </summary>
internal static class TagOracle
{
    public static TagReference Data { get; } = Load();

    private static TagReference Load()
    {
        using var stream = typeof(TagOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.tag.oracle.json")
            ?? throw new InvalidOperationException("tag.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonSerializer.Deserialize<TagReference>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    public static TagKind Kind(string kind) => Enum.Parse<TagKind>(kind, ignoreCase: true);

    public static TagSize Size(string size) => Enum.Parse<TagSize>(size, ignoreCase: true);

    public static TagHierarchy Hierarchy(string hierarchy) => Enum.Parse<TagHierarchy>(hierarchy, ignoreCase: true);

    /// <summary>A case's children as Metered's content: a string, a number, a control (Base Web's &lt;b&gt;), or none.</summary>
    public static object? Content(string children) => children switch
    {
        "text" => "Label",
        "number" => 42,
        "element" => new TextBlock { Text = "Bold", FontWeight = FontWeight.Bold },
        "none" => null,
        _ => throw new InvalidOperationException(children),
    };
}

internal sealed record TagReference(
    string Baseui, string[] Kinds, TagStructureCase[] Structure, TagColourCase[] Colours, TagColourCase[] Custom, TagRampData Ramp,
    TagLayoutCase[] Layout, TagMaxWidthCase[] ContentMaxWidth, string ActionIconViewBox);

/// <summary>What Base Web's Tag renders for a case: its parts in order, the root's ARIA and tab stop, the text's title, sizes.</summary>
internal sealed record TagStructureCase(
    bool Closeable, bool Clickable, bool Disabled, string Children, string? Title, string Size, bool Enhancer, string[] Parts, string Text,
    string? TextTitle, TagRootAria Root, TagHiddenPart? Action, TagHiddenPart? StartEnhancerContainer, double? ActionIconSize, double? EnhancerSize)
{
    public override string ToString() =>
        $"closeable {Closeable}, clickable {Clickable}, disabled {Disabled}, {Children}{(Title is null ? "" : ", title")}, {Size}{(Enhancer ? ", enhancer" : "")}";
}

internal sealed record TagRootAria(string? Role, int? TabIndex, string? AriaLabel, bool? AriaDisabled, bool Clickable, bool Closeable);

internal sealed record TagHiddenPart(bool AriaHidden, string Role);

/// <summary>
/// A tag's root resolved for its states, light or dark: its colours (null where none is declared, currentColor by name), its
/// border's width, the overlay under a mouse and while pressed with their spread, the overlay at rest, its ring, its cursor.
/// </summary>
internal sealed record TagColourCase(
    string Theme, string? Kind, string? Color, string Hierarchy, bool Disabled, bool Clickable, bool Closeable, string? Foreground,
    string? Background, string Border, double BorderWidth, string? Hover, double? HoverSpread, string? Active, double? ActiveSpread,
    string? OverlayAtRest, TagRing? FocusRing, string Cursor, string? ActionCursor)
{
    public override string ToString() =>
        $"{Theme} {Kind ?? "custom " + (Color ?? "none")} {Hierarchy}{(Disabled ? " disabled" : "")}{(Clickable ? " clickable" : "")}{(Closeable ? " closeable" : "")}";
}

internal sealed record TagRing(double Width, string Colour);

internal sealed record TagRampData(TagRampValue[] Values, Dictionary<string, string>[] Units);

/// <summary>customOnRamp(color, unit): the colour it gives, null for none.</summary>
internal sealed record TagRampValue(string? Color, string Unit, string? Value);

/// <summary>A tag's boxes by size, closeable, with a start enhancer, without its margin.</summary>
internal sealed record TagLayoutCase(
    string Size, bool Closeable, bool Enhancer, bool NoMargin, double Height, double[] Margin, double[] Padding, double Border, double Radius,
    TagFont Font, double TextMaxWidth, TagActionBox? Action, TagEnhancerBox? EnhancerContainer)
{
    public override string ToString() => $"{Size}{(Closeable ? " closeable" : "")}{(Enhancer ? " enhancer" : "")}{(NoMargin ? " noMargin" : "")}";
}

internal sealed record TagFont(double FontSize, string FontWeight, double LineHeight);

internal sealed record TagActionBox(double MarginLeft, double Radius, double IconSize);

internal sealed record TagEnhancerBox(double PaddingRight, double Size);

/// <summary>contentMaxWidth given ("unset", null, or a length) and the text's maxWidth (null for none, CSS's auto).</summary>
internal sealed record TagMaxWidthCase(JsonElement Given, double? MaxWidth);
