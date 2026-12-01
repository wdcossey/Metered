using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Metered.Controls;

namespace Metered.Sample;

/// <summary>
/// The sample app: <c>SimpleTheme</c> under <c>BaseTheme</c>, light. On desktop it shows <see cref="MainWindow"/>; on a
/// phone (a single view or an activity), the same <see cref="SampleShell"/> as the whole view, opened at
/// <see cref="StartPage"/>. Every head calls <see cref="SampleFonts.UseSampleFonts"/> and holds only its entry point.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// The page a phone opens at start, by its catalogue title in any case, or null for the list. A head sets it before
    /// Avalonia makes the view (on Android, from its intent, in the activity's <c>OnCreate</c>).
    /// </summary>
    public static string? StartPage { get; set; }

    /// <summary>
    /// The intent extra an Android start names its page in, as <c>tools/android/run.ps1</c> passes it
    /// (<c>am start --es page &lt;title&gt;</c>). The Android head reads it into <see cref="StartPage"/> at start, and opens
    /// the page it names in the running app when a later intent carries it.
    /// </summary>
    public const string PageExtra = "page";

    /// <summary>
    /// The intent extra an Android start names its scroll bars in (<c>am start --es scrollbars AlwaysVisible</c>), and the
    /// desktop head's argument (<c>--scrollbars AlwaysVisible</c>): an <see cref="OverflowScrollbars"/> value, in any case,
    /// for <see cref="MeteredConfig.OverflowScrollbars"/>. Without it, <c>Default</c>, the platform's.
    /// </summary>
    public const string ScrollbarsExtra = "scrollbars";

    /// <summary>
    /// Sets <see cref="MeteredConfig.OverflowScrollbars"/> to the value <paramref name="name"/> names, in any case; null
    /// leaves it as it is.
    /// </summary>
    /// <exception cref="ArgumentException">No <see cref="OverflowScrollbars"/> value has that name.</exception>
    public static void UseScrollbars(string? name)
    {
        if (name is null) return;
        // A name, not a number or a list of flags, which Enum.TryParse would also take.
        var found = Enum.GetNames<OverflowScrollbars>().FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"No scroll bars named '{name}'. The values: {string.Join(", ", Enum.GetNames<OverflowScrollbars>())}.", nameof(name));
        MeteredConfig.OverflowScrollbars = Enum.Parse<OverflowScrollbars>(found);
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.MainWindow = new MainWindow();
                break;
            case IActivityApplicationLifetime activity:
                // Made when the activity is created, after its OnCreate has set StartPage.
                activity.MainViewFactory = () => PhoneView(SampleShell.Pages, StartPage);
                break;
            case ISingleViewApplicationLifetime singleView:
                singleView.MainView = PhoneView(SampleShell.Pages, StartPage);
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// A phone's view: the catalogue of <paramref name="pages"/>, showing the list, or the page titled
    /// <paramref name="startPage"/> if it's given. The platform's back request is Back there.
    /// </summary>
    /// <exception cref="ArgumentException">No page has the title <paramref name="startPage"/>.</exception>
    internal static SampleShell PhoneView(IReadOnlyList<SamplePageEntry> pages, string? startPage)
    {
        var shell = new SampleShell(pages);
        if (startPage is not null)
            shell.Open(startPage);
        return shell;
    }
}
