using System.Text.Json;

namespace Metered.Tests;

/// <summary>
/// What Base Web's ProgressBarRounded gives (tools/reference/progress-bar-rounded.js, through cases.js): Base Web's own
/// component rendered for each case, its parts' style functions evaluated with the props it gave them, in Avalonia's
/// units (colours as #AARRGGBB, lengths in pixels); its motion, its own function driven frame by frame, 16 ms apart; and
/// its paths as headless Chromium measures them (progress-bar-rounded-chromium.js). Read as
/// <see cref="ProgressBarOracle"/> reads the progress bar's.
/// </summary>
internal static class ProgressBarRoundedOracle
{
    public static ProgressBarRoundedReference Data { get; } = Load();

    private static ProgressBarRoundedReference Load()
    {
        using var stream = typeof(ProgressBarRoundedOracle).Assembly.GetManifestResourceStream("Metered.Tests.Reference.progress-bar-rounded.oracle.json")
            ?? throw new InvalidOperationException("progress-bar-rounded.oracle.json isn't embedded: run node tools/reference/cases.js");
        return JsonSerializer.Deserialize<ProgressBarRoundedReference>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

internal sealed record ProgressBarRoundedReference(
    string Baseui, ProgressBarRoundedLayoutCase[] Layout, ProgressBarRoundedColourCase[] Colours, ProgressBarRoundedValueCase[] Values,
    ProgressBarRoundedOverrides Overrides, ProgressBarRoundedMotion Motion, ProgressBarRoundedPaths Paths);

/// <summary>A bar by size and inline: the root's box, the svg's box and viewBox, the path, the strokes' width, the text's type.</summary>
internal sealed record ProgressBarRoundedLayoutCase(
    string Size, bool Inline, ProgressBarRoundedRootCase Root, ProgressBarRoundedSvgCase Svg, string D, ProgressBarRoundedStrokes StrokeWidth, ProgressBarText Text)
{
    public override string ToString() => $"{Size}{(Inline ? " inline" : "")}";
}

internal sealed record ProgressBarRoundedRootCase(double Width, double Height, string Display, string Position, string AlignItems, string JustifyContent);

internal sealed record ProgressBarRoundedSvgCase(double Width, double Height, string Position, string Fill, double[] ViewBox);

internal sealed record ProgressBarRoundedStrokes(double Background, double Foreground);

/// <summary>By theme: the tracks' strokes and the text's colour.</summary>
internal sealed record ProgressBarRoundedColourCase(string Theme, string TrackBackground, string TrackForeground, string Text)
{
    public override string ToString() => Theme;
}

/// <summary>A progress, named or not: the percentage, and what assistive technology reads.</summary>
internal sealed record ProgressBarRoundedValueCase(
    double Progress, string? AriaLabel, string? AriaLabelAttribute, string Text, string Name, string Role, double ValueNow, double ValueMin,
    double ValueMax, string Live)
{
    public override string ToString() => $"{Progress.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}{(AriaLabel is null ? "" : $", ariaLabel {AriaLabel}")}{(AriaLabelAttribute is null ? "" : $", aria-label {AriaLabelAttribute}")}";
}

/// <summary>Base Web's overrides scenario: the style each part's override gives.</summary>
internal sealed record ProgressBarRoundedOverrides(
    double Progress, string Text, ProgressBarRoundedBox Root, ProgressBarRoundedBox Svg, string TrackBackground, string TrackForeground,
    string TextColour, double TextFontSize, double[] ViewBox);

internal sealed record ProgressBarRoundedBox(double Width, double Height);

internal sealed record ProgressBarRoundedMotion(double FrameMs, ProgressBarRoundedSequence[] Sequences);

/// <summary>
/// A sequence: Base Web's bar mounted with <see cref="Start"/>, each change of props made before its frame, and the
/// progress it draws once mounted and after each frame.
/// </summary>
internal sealed record ProgressBarRoundedSequence(
    string Name, ProgressBarRoundedStart Start, ProgressBarRoundedChange[] Changes, int Frames, double Mounted, double[] Drawn)
{
    public override string ToString() => Name;
}

internal sealed record ProgressBarRoundedStart(double Progress, bool Animate);

/// <summary>Props changed before a frame (1 is the first): a progress, or animate.</summary>
internal sealed record ProgressBarRoundedChange(int Before, ProgressBarRoundedChangeProps Props);

internal sealed record ProgressBarRoundedChangeProps(double? Progress, bool? Animate);

internal sealed record ProgressBarRoundedPaths(string Chromium, ProgressBarRoundedPath[] Paths);

/// <summary>A size's path as Chromium measures it: getTotalLength(), and getPointAtLength() at every 40th of it.</summary>
internal sealed record ProgressBarRoundedPath(string Size, string D, double Length, double[][] Points)
{
    public override string ToString() => Size;
}
