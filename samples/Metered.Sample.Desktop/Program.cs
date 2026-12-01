using Avalonia;
using Metered.Sample;
using Metered.Sample.Diagnostics;

namespace Metered.Sample.Desktop;

/// <summary>The desktop head's entry point: the sample's <see cref="App"/>, with its fonts.</summary>
public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
#if DEBUG
        // Avalonia reads the switch once, so it's set before Avalonia starts: the shell's Debug line reads
        // Avalonia's own meter (docs/performance/README.md).
        PerformanceMonitor.EnableDiagnostics();
#endif
        // `--scrollbars <value>`: the scroll bars' setting, for checking each in a real window; with none, the platform's.
        var at = Array.IndexOf(args, "--" + App.ScrollbarsExtra);
        if (at >= 0)
        {
            App.UseScrollbars(at + 1 < args.Length ? args[at + 1] : throw new ArgumentException($"--{App.ScrollbarsExtra} needs a value."));
            args = [.. args[..at], .. args[(at + 2)..]];
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Public and named so, for tools that look for it: Avalonia's previewer, with this head as the host of the
    // sample's XAML, which lives in Metered.Sample.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .UseSampleFonts()
            .LogToTrace();
}
