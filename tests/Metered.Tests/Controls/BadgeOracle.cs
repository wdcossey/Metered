using System.Text.Json;

namespace Metered.Tests;

/// <summary>
/// What Base Web's own badge gives (tools/reference/badge.js, written by tools/reference/cases.js): Badge,
/// NotificationCircle and HintDot rendered with each part recorded, their style functions (badge/styled-components.js)
/// on the light and dark themes, and each Positioner's sides solved to its place over an anchor as CSS 2.2 places an
/// absolutely positioned box (§10.3.7, §10.6.4). In Avalonia's units.
/// </summary>
internal static class BadgeOracle
{
    public static BadgeOracleFile Value { get; } = Load();

    private static BadgeOracleFile Load()
    {
        using var stream = typeof(BadgeOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.badge.oracle.json")
            ?? throw new InvalidOperationException("badge.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonSerializer.Deserialize<BadgeOracleFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

internal sealed record BadgeOracleFile(string Baseui, BadgeLook[] Looks, BadgeVisibility[] Visibility, BadgeRendered[] Rendered, BadgePlacementCase[] Placements);

/// <summary>
/// One component's part in a theme, hierarchy, shape and colour (null where the component has none): its fill, its text's
/// colour and font, its size (a null width is its content's), radius, padding, where its content goes across, its border.
/// </summary>
internal sealed record BadgeLook(
    string Component, string Theme, string? Hierarchy, string? Shape, string Color, string Background, string Foreground,
    BadgeFont? Font, double? Width, double Height, double Radius, BadgePadding Padding, string? Justify, BadgeBorder? Border)
{
    public override string ToString() => $"{Component} {Theme} {Hierarchy} {Shape} {Color}".Replace("  ", " ");
}

internal sealed record BadgeFont(string Family, double Size, string Weight, double LineHeight);

internal sealed record BadgePadding(double Left, double Right);

internal sealed record BadgeBorder(double Width, string Colour);

/// <summary>$hidden: CSS's visibility of a component's part.</summary>
internal sealed record BadgeVisibility(string Component, bool Hidden, string Visibility);

/// <summary>
/// A component rendered with this content (its JavaScript type and text) over this anchor (box, text, none, empty text or
/// the number 0): its parts in order, the part's text, and the Positioner's sides, if it has one.
/// </summary>
internal sealed record BadgeRendered(string Component, BadgeContent? Content, string Anchor, string[] Parts, string? Text, BadgeSides? Offsets)
{
    public override string ToString() => $"{Component} {Content?.Kind} {Content?.Value} over {Anchor}";
}

internal sealed record BadgeContent(string Kind, string Value);

internal sealed record BadgeSides(string? Top, string? Right, string? Bottom, string? Left);

/// <summary>
/// One placement: the component, its props (a hint dot's placement is its direction's), the anchor (a box of
/// <see cref="AnchorSize"/>, or text), right to left or not; the Positioner's sides and translateX as CSS reads them
/// (<c>16px</c>, <c>10%</c>, <c>auto</c>); and for a box, the part's size and where the Positioner and the part go in it.
/// </summary>
internal sealed record BadgePlacementCase(
    string Component, string? Placement, string? Shape, string? HorizontalOffset, string? VerticalOffset, string Anchor, bool Rtl,
    string Top, string Right, string Bottom, string Left, string TranslateX, BadgeSize? AnchorSize, BadgeSize PartSize,
    BadgeRect? Positioner, BadgeRect? Part)
{
    public override string ToString() =>
        $"{Component} {Placement} {Shape} h={HorizontalOffset ?? "-"} v={VerticalOffset ?? "-"} {Anchor}{(Rtl ? " rtl" : "")}".Replace("  ", " ");
}

internal sealed record BadgeSize(double Width, double Height);

internal sealed record BadgeRect(double X, double Y, double Width, double Height);
