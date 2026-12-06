using System.Globalization;
using Avalonia.Controls;

namespace Metered.Sample.Pages;

/// <summary>
/// Base Web's ProgressBar, as its documentation's examples: basic; a negative fill by override (negative.tsx); the
/// intents; its label, and a custom one (custom-label.tsx: megabytes of 1000); the sizes; the stepped bar with its
/// Previous and Next buttons (steps.tsx); infinite; and the rounded bar, its sizes at 0.5 with no animation
/// (progressbar-rounded.scenario.tsx) and one that animates (rounded.tsx). Its examples tick the value each second; here
/// the values hold still, and a button moves the animated rounded bar as rounded.tsx's interval does, so the page's
/// pictures don't change from run to run.
/// </summary>
[SamplePage("ProgressBar", Order = 53)]
public partial class ProgressBarPage : UserControl
{
    /// <summary>custom-label.tsx's MAX_MB_VALUE.</summary>
    private const double MaxMb = 1000;

    /// <summary>steps.tsx: 100 / STEPS, for its 5 steps.</summary>
    private const double StepSize = 100.0 / 5;

    public ProgressBarPage()
    {
        InitializeComponent();
        Custom.GetProgressLabel = (value, _, _) =>
            $"{(MaxMb / 100 * value).ToString(CultureInfo.InvariantCulture)}mb out of {MaxMb.ToString(CultureInfo.InvariantCulture)}mb downloaded";
        Previous.Click += (_, _) => Steps.Value -= StepSize;
        Next.Click += (_, _) => Steps.Value += StepSize;
        Steps.ValueChanged += (_, _) => UpdateButtons();
        UpdateButtons();
        // rounded.tsx's tick: 0.1 more until it reaches 1, then 0 again. As JavaScript adds them, ten tenths are
        // 0.9999999999999999, under 1, so the eleventh tick takes it to 1.0999999999999999 (still "100%") and the twelfth
        // to 0, as the docs example's does.
        RoundedNext.Click += (_, _) => Rounded.Progress = Rounded.Progress < 1 ? Rounded.Progress + 0.1 : 0;
    }

    /// <summary>steps.tsx: Previous off at 0 and at 100, Next off at 100, and "Complete" from 80.</summary>
    private void UpdateButtons()
    {
        Previous.IsEnabled = Steps.Value != 0 && Steps.Value != 100;
        Next.IsEnabled = Steps.Value != 100;
        Next.Content = Steps.Value >= 80 ? "Complete" : "Next Step";
    }
}
