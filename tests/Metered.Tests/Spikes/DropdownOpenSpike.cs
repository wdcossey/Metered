using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Fonts.Flags;
using Metered.Tests.Controls;
using Metered.Tests.Performance;
using Metered.Tests.Typography;

namespace Metered.Tests.Spikes;

/// <summary>
/// What opening a long dropdown costs (#266): a PhoneInput's 241 countries (its flags as emoji drawn by the platform's
/// fallback, by Metered.Fonts.Flags', or as StyledFlag's images), and a plain Select of the same labels (with the flags'
/// emoji in them, and of 10), split into the open itself (the select's render, the popover's popup opened), the
/// dispatcher's jobs (the layout pass among them, which makes, themes and measures the options), the first frame, and
/// 50 ms of its entrance. Each the median of 20 opens after 3; the first open's whole time apart. Runs only when
/// <c>METERED_BENCH</c> is set, in Release, on its own: <c>--filter FullyQualifiedName~DropdownOpen</c>. Prints the tables
/// docs/controls/PhoneInput's Cost section reads.
/// </summary>
public class DropdownOpenSpike(ITestOutputHelper output)
{
    private const int WarmUp = 3;
    private const int Rounds = 20;

    private static readonly string[] Phases = ["open", "jobs", "frame", "entrance"];

    [AvaloniaFact]
    public void Opening_The_Dropdown()
    {
        if (Environment.GetEnvironmentVariable(StyleTrace.BenchVariable) is null) return;
        Run("PhoneInput, emoji (platform's fallback)", () => Phone(images: false), null);
        Run("PhoneInput, emoji (Metered.Fonts.Flags' fallback)", () => Phone(images: false), FlagEmoji.Fallbacks);
        Run("PhoneInput, StyledFlag images", () => Phone(images: true), null);
        Run("Select, 241 labels", () => Plain(emoji: false), null);
        Run("Select, 241 flag emoji and labels (platform's fallback)", () => Plain(emoji: true), null);
        Run("Select, 10 labels", () => Plain(emoji: false, count: 10), null);
    }

    private static (Control Page, Select Select, Action? Ready) Phone(bool images)
    {
        var phone = new PhoneInput();
        var page = new StackPanel { Margin = new Thickness(20), Children = { phone, new Border { Height = 600 } } };
        return (page, null!, () =>
        {
            if (images && phone.TryFindResource("PhoneInput.StyledFlag", out var theme))
                phone.Overrides = [new Override { Part = PhoneInput.FlagContainerPart, Component = (ControlTheme)theme! }];
        });
    }

    private static (Control Page, Select Select, Action? Ready) Plain(bool emoji, int count = 241)
    {
        var select = new Select
        {
            Options = new List<object>(PhoneInputCountries.All.Take(count).Select(c => new SelectOption { Id = c.Id, Label = emoji ? PhoneInputFlagContainer.Iso2FlagEmoji(c.Id) + " " + c.Label : c.Label })),
        };
        var page = new StackPanel { Margin = new Thickness(20), Children = { select, new Border { Height = 600 } } };
        return (page, select, null);
    }

    private void Run(string name, Func<(Control Page, Select Select, Action? Ready)> make, IReadOnlyList<FontFallback>? fallbacks)
    {
        using var fonts = fallbacks is null ? null : new FontFallbackScope(fallbacks);
        var (page, select, ready) = make();
        using var scene = SelectKit.Show(page);
        ready?.Invoke();
        scene.Pump();
        select ??= page.GetVisualDescendants().OfType<PhoneInput>().First().CountrySelect!;
        var times = Phases.ToDictionary(p => p, _ => new List<double>());
        var first = 0.0;
        var made = 0;
        for (var round = 0; round < WarmUp + Rounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var t = new double[Phases.Length];
            var w = Stopwatch.StartNew();
            select.SetCurrentValue(Select.IsOpenProperty, true);
            t[0] = Lap(w);
            Dispatcher.UIThread.RunJobs();
            scene.Window.UpdateLayout();
            t[1] = Lap(w);
            scene.Window.CaptureRenderedFrame();
            t[2] = Lap(w);
            scene.Advance(50);
            t[3] = Lap(w);
            if (round == 0) first = t.Sum();
            made = select.DropdownMenu?.Elements(Metered.Controls.Menu.OptionPart).Count ?? -1;
            if (round >= WarmUp)
            {
                for (var i = 0; i < Phases.Length; i++) times[Phases[i]].Add(t[i]);
            }

            select.SetCurrentValue(Select.IsOpenProperty, false);
            PopoverTests.Settle(scene, 400);
        }

        output.WriteLine($"## {name}: {made} options made, the first open {first:F1} ms");
        output.WriteLine("| phase | median ms |");
        output.WriteLine("|---|---:|");
        foreach (var p in Phases) output.WriteLine($"| {p} | {Median(times[p]):F1} |");
        output.WriteLine($"| total | {Median(Enumerable.Range(0, Rounds).Select(i => Phases.Sum(p => times[p][i])).ToList()):F1} |");
        output.WriteLine("");
    }

    private static double Lap(Stopwatch w)
    {
        var ms = w.Elapsed.TotalMilliseconds;
        w.Restart();
        return ms;
    }

    private static double Median(List<double> values)
    {
        var s = values.Order().ToList();
        return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
    }
}

