using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Metered.Tests.Spikes;

/// <summary>
/// What one global style rule costs each element, measured here (#223): the figures behind the style budget
/// (docs/performance/README.md, "What it costs"). Runs only when <c>METERED_BENCH</c> is set, in Release, on its
/// own: <c>--filter FullyQualifiedName~GlobalRuleCost</c>. Prints the tables the README reads.
/// </summary>
/// <remarks>
/// <para>5,000 elements in a <see cref="StackPanel"/>, built off the tree, join a shown window under a chain of
/// <see cref="Border"/>s; the window's <c>Styles</c> hold the rule, or nothing. The clock times only the joining
/// (where Avalonia styles each element), not the jobs it queues, layout or drawing, which a rule that matches
/// nothing doesn't change. Each round times the same scene without the rule and with it, in alternating order; a
/// point is the median of the rounds' paired differences, per element, with their quartiles.</para>
/// <para>Alternatives: one rule of N alternatives, each a class on a type: another type (stopped there) or the
/// element's own (past its type, as the budget counts apart). The slope per alternative is a least-squares fit over N, and over N up to 20;
/// a descendant selector's, over the logical ancestors.
/// Descendant selectors: <c>Grid TextBlock</c> and <c>.a TextBlock</c>, which match nothing here, on a
/// <see cref="TextBlock"/> at depths of 0 to 20 <see cref="Border"/>s round the host.</para>
/// </remarks>
public class GlobalRuleCostSpike(ITestOutputHelper output)
{
    private const int Elements = 5000;
    private const int WarmUpRounds = 4;
    private const int Rounds = 25;

    /// <summary>The <see cref="Border"/>s round the host <see cref="Border"/> for the alternatives: 21 above the panel, one more than <c>StyleCostBenchmark</c>'s 20.</summary>
    private const int Depth = 20;

    private static readonly int[] Counts = [1, 2, 5, 10, 20, 50, 100, 200];
    private static readonly int[] Depths = [0, 1, 2, 5, 10, 15, 20];

    private readonly record struct Point(double Median, double Low, double High, double Bytes);

    private static Style Rule(Func<Selector?, Selector> selector)
    {
        var rule = new Style(selector);
        rule.Setters.Add(new Setter(Visual.OpacityProperty, 0.5));
        return rule;
    }

    // Avalonia's Or takes two or more: one alternative is the selector alone.
    private static Style Alternatives(int count, Type type) =>
        Rule(x =>
        {
            var alternatives = Enumerable.Range(0, count).Select(i => x.OfType(type).Class("a" + i.ToString(CultureInfo.InvariantCulture))).ToList();
            return count == 1 ? alternatives[0] : Selectors.Or(alternatives);
        });

    /// <summary>Microseconds and bytes for <see cref="Elements"/> of an element to join a window, under <paramref name="depth"/> Borders.</summary>
    private static (double Microseconds, long Bytes, int Ancestors) Join(Func<Control> make, int depth, Func<Style>? rule)
    {
        var host = new Border();
        Control root = host;
        for (var i = 0; i < depth; i++)
            root = new Border { Child = root };

        using var scene = new Scene(root, themes: rule is null ? [] : [new Styles { rule() }], realTime: true);
        var panel = new StackPanel();
        for (var i = 0; i < Elements; i++)
            panel.Children.Add(make());

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        host.Child = panel;
        watch.Stop();
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Dispatcher.UIThread.RunJobs();

        var first = panel.Children[0];
        if (!((ILogical)first).IsAttachedToLogicalTree || TopLevel.GetTopLevel(first) is null)
            throw new InvalidOperationException("The elements never joined the window's logical and visual trees.");
        var ancestors = first.GetLogicalAncestors().Count();
        return (watch.Elapsed.TotalMicroseconds, bytes, ancestors);
    }

    /// <summary>The rounds' paired differences, rule less none, per element: nanoseconds and bytes.</summary>
    private static (Point Point, int Ancestors) Measure(Func<Control> make, int depth, Func<Style> rule)
    {
        var differences = new List<double>();
        var bytes = new List<double>();
        var ancestors = 0;
        for (var round = 0; round < WarmUpRounds + Rounds; round++)
        {
            (double Microseconds, long Bytes, int Ancestors) without, with;
            if (round % 2 == 0)
            {
                without = Join(make, depth, null);
                with = Join(make, depth, rule);
            }
            else
            {
                with = Join(make, depth, rule);
                without = Join(make, depth, null);
            }

            ancestors = with.Ancestors;
            if (round < WarmUpRounds)
                continue;
            differences.Add((with.Microseconds - without.Microseconds) * 1000 / Elements);
            bytes.Add((double)(with.Bytes - without.Bytes) / Elements);
        }

        differences.Sort();
        bytes.Sort();
        return (new Point(differences[Rounds / 2], differences[Rounds / 4], differences[Rounds * 3 / 4], bytes[Rounds / 2]), ancestors);
    }

    /// <summary>Nanoseconds per element with no rule, the floor the differences are measured against.</summary>
    private static double Floor(Func<Control> make, int depth)
    {
        var times = new List<double>();
        for (var round = 0; round < WarmUpRounds + Rounds; round++)
        {
            var time = Join(make, depth, null).Microseconds;
            if (round >= WarmUpRounds)
                times.Add(time * 1000 / Elements);
        }

        times.Sort();
        return times[Rounds / 2];
    }

    private static (double Slope, double Intercept) Fit(IReadOnlyList<(double X, double Y)> points)
    {
        var mx = points.Average(p => p.X);
        var my = points.Average(p => p.Y);
        var slope = points.Sum(p => (p.X - mx) * (p.Y - my)) / points.Sum(p => (p.X - mx) * (p.X - mx));
        return (slope, my - slope * mx);
    }

    private static string Row(string label, Point p) =>
        string.Create(CultureInfo.InvariantCulture, $"| {label} | {p.Median:0.0} | {p.Low:0.0} to {p.High:0.0} | {p.Bytes:0} |");

    [AvaloniaFact]
    public void Cost_Of_A_Global_Rule()
    {
        if (Environment.GetEnvironmentVariable("METERED_BENCH") is null)
            return;
#if DEBUG
        Assert.Fail("Run this in Release: a Debug timing would mean nothing.");
#endif
        Assert.False(AppContext.TryGetSwitch(Performance.StyleTrace.DiagnosticsSwitch, out var diagnostics) && diagnostics,
            "Avalonia's diagnostics are on: an app has them off, and they cost.");

        output.WriteLine($"{Environment.ProcessorCount} logical processors, {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
        output.WriteLine($"{Elements} elements a scene, {Rounds} rounds after {WarmUpRounds}; ns and bytes per element, the rule less none: median, quartiles.");

        foreach (var (name, make, type) in new (string, Func<Control>, Type)[]
        {
            ("TextBlock", () => new TextBlock { Text = "x" }, typeof(TextBlock)),
            ("Border", () => new Border(), typeof(Border)),
        })
        {
            output.WriteLine("");
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}, at a depth of {Depth}: {Floor(make, Depth):0} ns per element with no rule"));
            foreach (var (kind, target) in new (string, Type)[] { ("Image.aN, another type", typeof(Image)), ($"{name}.aN, its own type", type) })
            {
                output.WriteLine($"{kind}:");
                output.WriteLine("| Alternatives | ns | quartiles | bytes |");
                output.WriteLine("|---|---|---|---|");
                var points = new List<(double, double)>();
                foreach (var count in Counts)
                {
                    var (point, _) = Measure(make, Depth, () => Alternatives(count, target));
                    points.Add((count, point.Median));
                    output.WriteLine(Row(count.ToString(CultureInfo.InvariantCulture), point));
                }

                var (slope, intercept) = Fit(points);
                var (fewSlope, fewIntercept) = Fit(points.Where(p => p.Item1 <= 20).ToList());
                output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"Fit: {slope:0.00} ns per alternative, {intercept:0.0} ns for the rule; up to 20 alternatives, {fewSlope:0.00} and {fewIntercept:0.0}"));
            }
        }

        Func<Control> text = () => new TextBlock { Text = "x" };
        foreach (var (kind, rule) in new (string, Func<Style>)[]
        {
            ("Grid TextBlock, an ancestor by type", () => Rule(x => x.OfType<Grid>().Descendant().OfType<TextBlock>())),
            (".a TextBlock, an ancestor by class", () => Rule(x => x.Class("a").Descendant().OfType<TextBlock>())),
        })
        {
            output.WriteLine("");
            output.WriteLine($"{kind}:");
            output.WriteLine("| Borders | Logical ancestors | No rule, ns | ns | quartiles | bytes |");
            output.WriteLine("|---|---|---|---|---|---|");
            var points = new List<(double, double)>();
            foreach (var depth in Depths)
            {
                var floor = Floor(text, depth);
                var (point, ancestors) = Measure(text, depth, rule);
                points.Add((ancestors, point.Median));
                output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                    $"| {depth} | {ancestors} | {floor:0} | {point.Median:0.0} | {point.Low:0.0} to {point.High:0.0} | {point.Bytes:0} |"));
            }

            var (slope, intercept) = Fit(points);
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Fit: {slope:0.00} ns per logical ancestor, {intercept:0.0} ns for the rule"));
        }
    }
}
