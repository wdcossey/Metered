using System.Text.Json;

namespace Metered.Tests;

/// <summary>
/// What Base Web's own link gives (tools/reference/link.js, written by tools/reference/cases.js): its style function
/// (link/styled-components.js) on the light and dark themes, plain and animated, resolved for each state of CSS's
/// :hover, :focus (a pointer's, or the keyboard's with $isFocusVisible), :visited and :active in the order styletron
/// writes its rules, which StyledLink rendered confirms; and the background lines right to left. In Avalonia's units.
/// </summary>
internal static class LinkOracle
{
    public static LinkOracleFile Value { get; } = Load();

    private static LinkOracleFile Load()
    {
        using var stream = typeof(LinkOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.link.oracle.json")
            ?? throw new InvalidOperationException("link.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonSerializer.Deserialize<LinkOracleFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

internal sealed record LinkOracleFile(string Baseui, LinkRendered[] Rendered, LinkCase[] Cases, LinkRtlCase[] Rtl);

/// <summary>StyledLink rendered: its element, its data-baseweb, and its CSS rules in the order styletron writes them.</summary>
internal sealed record LinkRendered(bool AnimateUnderline, string Element, string DataBaseweb, string[] Rules);

/// <summary>
/// One case: the theme, animateUnderline and the state (focus "none", "pointer" or "keyboard"), and what Base Web draws:
/// the text's colour and font, the underline, the outline, the two background lines and the transition.
/// </summary>
internal sealed record LinkCase(
    string Theme, bool AnimateUnderline, string State, bool Hover, string Focus, bool Visited, bool Active,
    string Foreground, LinkFont Font, bool Underlined, LinkOutline? Outline, LinkLines? Lines, LinkTransition Transition)
{
    public override string ToString() => $"{Theme}{(AnimateUnderline ? " animated" : "")} {State}";
}

internal sealed record LinkFont(string Family, string Weight);

internal sealed record LinkOutline(double Thickness, string Colour, double Offset);

/// <summary>The upper line over the lower one, from the box's left edge at its share of the width.</summary>
internal sealed record LinkLines(string Upper, string Lower, double UpperShare);

/// <summary>The properties that move (none, or "all"), over how long, by what curve.</summary>
internal sealed record LinkTransition(string[] Properties, double Seconds, double[] Easing);

internal sealed record LinkRtlCase(bool AnimateUnderline, bool Hover, LinkLines? Lines);
