using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>Flag</c> (<c>phone-input/flag.js</c>): a country's flag, the image Base Web's flag component of its code draws
/// (<c>phone-input/flags</c>, FlagKit's, MIT), at its width (16 by default, Base Web's <c>width</c>) and its own aspect.
/// </summary>
/// <remarks>
/// <para>The images are the PNGs Base Web inlines, written out by <c>tools/tokens/phone-input.js</c> as resources of this
/// assembly. Each is read the first time a flag of its code is drawn, and kept: a page that shows no flag reads none.</para>
/// <para>To UI Automation an image named by its code, Base Web's <c>alt</c>.</para>
/// </remarks>
public class Flag : Control
{
    /// <summary>A flag's width and height in pixels where there is no image: every one of Base Web's is 63 × 45.</summary>
    internal static readonly PixelSize ImageSize = new(63, 45);

    private static readonly Dictionary<string, Bitmap?> Images = new(StringComparer.Ordinal);
    private static readonly object Gate = new();

    public static readonly StyledProperty<string?> IsoProperty =
        AvaloniaProperty.Register<Flag, string?>(nameof(Iso));

    static Flag()
    {
        AffectsMeasure<Flag>(IsoProperty);
        AffectsRender<Flag>(IsoProperty);
    }

    /// <summary>Base Web's <c>iso</c> (or <c>$iso</c>): the country's ISO 3166-1 alpha-2 code, in either case.</summary>
    public string? Iso { get => GetValue(IsoProperty); set => SetValue(IsoProperty, value); }

    /// <summary>How many flag images have been read so far (for the tests: none until a flag is drawn).</summary>
    internal static int ImagesRead
    {
        get
        {
            lock (Gate) return Images.Count(x => x.Value is not null);
        }
    }

    /// <summary>The image of a code, read once; null for a code Base Web has no flag of.</summary>
    internal static Bitmap? Image(string? iso)
    {
        if (string.IsNullOrEmpty(iso)) return null;
        var key = iso.ToUpperInvariant();
        lock (Gate)
        {
            if (Images.TryGetValue(key, out var known)) return known;
            Bitmap? image = null;
            var uri = new Uri($"avares://Metered.Controls/Assets/Flags/{key}.png");
            if (key.Length == 2 && AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                image = new Bitmap(stream);
            }

            Images[key] = image;
            return image;
        }
    }

    /// <summary>The ISO codes Base Web has a flag of.</summary>
    internal static bool Has(string iso) => AssetLoader.Exists(new Uri($"avares://Metered.Controls/Assets/Flags/{iso.ToUpperInvariant()}.png"));

    protected override Size MeasureOverride(Size availableSize)
    {
        // An <img> with a width and no height: the height its image's aspect gives (each of Base Web's 63 × 45).
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 16;
        var size = Image(Iso)?.PixelSize ?? ImageSize;
        return new Size(width, width * size.Height / size.Width);
    }

    public override void Render(DrawingContext context)
    {
        // Its own aspect, as an <img> with only a width keeps it, centred in a box laid out taller or shorter.
        if (Image(Iso) is not { } image) return;
        var height = Bounds.Width * image.PixelSize.Height / image.PixelSize.Width;
        context.DrawImage(image, new Rect(0, (Bounds.Height - height) / 2, Bounds.Width, height));
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new FlagAutomationPeer(this);

    private sealed class FlagAutomationPeer(Flag owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override string? GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((Flag)Owner).Iso;

        protected override string GetClassNameCore() => "Flag";
    }
}
