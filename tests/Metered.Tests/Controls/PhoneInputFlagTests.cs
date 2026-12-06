using System.Buffers.Binary;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Fonts.Flags;
using Metered.Tests.Typography;
using Menu = Metered.Controls.Menu;

namespace Metered.Tests.Controls;

/// <summary>
/// Where the PhoneInput's flag emoji is drawn and how much of it shows (#245), against Base Web's PhoneInput laid out in
/// headless Chromium with Metered's fonts (<c>tools/reference/phone-input-flag.js</c>, the oracle's <c>flagLayout</c>): the
/// value's flag at each size, in the select's SingleValue, whose line is shorter than the emoji (a negative half-leading,
/// CSS 2.2 §10.8.1, that Avalonia clamps; <see cref="CentredLineTextBlock"/>), and cut by its <c>overflow: hidden</c> as the
/// browser cuts it; and a dropdown option's. Drawn at a render scaling of 4, as the browser was measured at a device scale
/// of 4, so a row is a quarter of a pixel. Each in two emoji fonts: Metered.Fonts.Flags', as an app on a platform with no
/// flags has it (<c>flags</c>), and the same font with an ascent and a descent larger than the primary font's
/// (<c>tall</c>, made here as phone-input-flag.js makes it), as another platform's emoji font may have: Avalonia's line
/// takes a fallback's metrics, CSS's doesn't, so the browser puts the flag where it did.
/// </summary>
public class PhoneInputFlagTests
{
    private const double Scale = 4;

    // A row's anti-aliased edge can fall either side of the threshold in two renderers: a device pixel.
    private const double Row = 1 / Scale;

    private static JsonElement Layout => PhoneInputOracle.Root.GetProperty("flagLayout");

    /// <summary>The browser's measurement in one of the two fonts.</summary>
    private static JsonElement In(string font) => font == "flags" ? Layout : Layout.GetProperty("tall");

    public static TheoryData<string> Fonts() => ["flags", "tall"];

    public static TheoryData<string, string> Sizes()
    {
        var data = new TheoryData<string, string>();
        foreach (var font in new[] { "flags", "tall" })
        foreach (var size in Layout.GetProperty("value").EnumerateObject())
            data.Add(font, size.Name);
        return data;
    }

    private static readonly Uri TallKey = new("fonts:MeteredTallFlags");

    /// <summary>The flags' font as a fallback for the regional indicators: Metered.Fonts.Flags' own, or the tall one.</summary>
    private static IDisposable Fallback(string font)
    {
        if (font == "flags") return new FontFallbackScope(FlagEmoji.Fallbacks);
        var tall = Layout.GetProperty("tall");
        using (var stream = AssetLoader.Open(new Uri(FlagEmoji.Assets + "/MeteredTwemojiFlags.ttf")))
        using (var copy = new MemoryStream())
        {
            stream.CopyTo(copy);
            FontManager.Current.AddFontCollection(new BytesFontCollection(TallKey,
                Tall(copy.ToArray(), tall.GetProperty("ascent").GetDouble(), tall.GetProperty("descent").GetDouble())));
        }

        var scope = new FontFallbackScope([new FontFallback { FontFamily = new FontFamily(TallKey + "#Metered Twemoji Flags"), UnicodeRange = FlagEmoji.Range }]);
        return new Undo(() =>
        {
            scope.Dispose();
            FontManager.Current.RemoveFontCollection(TallKey);
        });
    }

    private sealed class Undo(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }

    /// <summary>
    /// phone-input-flag.js's <c>tall</c>: the font with hhea's ascender and descender and OS/2's typographic and Windows
    /// ascent and descent set to these, in ems, its table checksums and head's checkSumAdjustment made again.
    /// </summary>
    internal static byte[] Tall(byte[] font, double ascent, double descent)
    {
        var b = (byte[])font.Clone();
        var tables = new Dictionary<string, (int Entry, int Offset, int Length)>();
        for (var i = 0; i < BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(4)); i++)
        {
            var at = 12 + 16 * i;
            tables[System.Text.Encoding.Latin1.GetString(b, at, 4)] =
                (at, (int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(at + 8)), (int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(at + 12)));
        }

        var upm = BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(tables["head"].Offset + 18));
        // JavaScript's Math.round: half up.
        short a = (short)Math.Floor(ascent * upm + 0.5), d = (short)Math.Floor(descent * upm + 0.5);
        BinaryPrimitives.WriteInt16BigEndian(b.AsSpan(tables["hhea"].Offset + 4), a);
        BinaryPrimitives.WriteInt16BigEndian(b.AsSpan(tables["hhea"].Offset + 6), (short)-d);
        BinaryPrimitives.WriteInt16BigEndian(b.AsSpan(tables["OS/2"].Offset + 68), a);
        BinaryPrimitives.WriteInt16BigEndian(b.AsSpan(tables["OS/2"].Offset + 70), (short)-d);
        BinaryPrimitives.WriteUInt16BigEndian(b.AsSpan(tables["OS/2"].Offset + 74), (ushort)a);
        BinaryPrimitives.WriteUInt16BigEndian(b.AsSpan(tables["OS/2"].Offset + 76), (ushort)d);
        uint Sum(int from, int length)
        {
            uint sum = 0;
            for (var i = 0; i < length; i += 4)
            {
                uint word = 0;
                for (var k = 0; k < 4; k++) word = (word << 8) | (i + k < length ? b[from + i + k] : 0u);
                sum += word;
            }

            return sum;
        }

        BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(tables["head"].Offset + 8), 0);
        foreach (var t in tables.Values) BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(t.Entry + 4), Sum(t.Offset, t.Length));
        BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(tables["head"].Offset + 8), 0xB1B0AFBA - Sum(0, b.Length));
        return b;
    }

    private sealed class BytesFontCollection : FontCollectionBase
    {
        public BytesFontCollection(Uri key, byte[] font)
        {
            Key = key;
            if (!TryAddGlyphTypeface(new MemoryStream(font), out _)) throw new InvalidOperationException("Avalonia read no typeface from the tall font");
        }

        public override Uri Key { get; }
    }

    private static Scene Show(PhoneInput phone)
    {
        var scene = SelectKit.Show(new StackPanel { Margin = new Thickness(40), Children = { phone, new Border { Height = 500 } } });
        scene.Window.SetRenderScaling(Scale);
        scene.Pump();
        return scene;
    }

    private static Rect Box(Visual v, Visual frame) =>
        new(v.TranslatePoint(default, frame)!.Value, v.Bounds.Size);

    private static void AssertBox(JsonElement expected, Rect actual)
    {
        Assert.Equal(expected.GetProperty("x").GetDouble(), actual.X, 3);
        Assert.Equal(expected.GetProperty("y").GetDouble(), actual.Y, 3);
        Assert.Equal(expected.GetProperty("width").GetDouble(), actual.Width, 3);
        Assert.Equal(expected.GetProperty("height").GetDouble(), actual.Height, 3);
    }

    /// <summary>
    /// The rows the flag inks over its box's width, 12 px above and below it, relative to the frame's top, as
    /// phone-input-flag.js reads Chromium's: a pixel that isn't grey, or is dark.
    /// </summary>
    private static (double Top, double Bottom) Inked(Scene scene, Visual flag, Visual frame)
    {
        WriteableBitmap shot = scene.Capture();
        var at = flag.TranslatePoint(default, scene.Window)!.Value;
        var top0 = frame.TranslatePoint(default, scene.Window)!.Value.Y;
        double? top = null, bottom = null;
        for (var y = (int)Math.Round((at.Y - 12) * Scale); y < (int)Math.Round((at.Y + flag.Bounds.Height + 12) * Scale); y++)
        {
            for (var x = (int)Math.Round(at.X * Scale); x < (int)Math.Round((at.X + flag.Bounds.Width) * Scale); x++)
            {
                var c = Frames.PixelAt(shot, x, y);
                if (Math.Abs(c.R - c.G) > 12 || Math.Abs(c.G - c.B) > 12 || c.R < 200)
                {
                    top ??= y / Scale;
                    bottom = (y + 1) / Scale;
                    break;
                }
            }
        }

        Assert.True(top.HasValue, "no flag drawn");
        return (top!.Value - top0, bottom!.Value - top0);
    }

    private static void AssertRows(JsonElement expected, (double Top, double Bottom) actual, string what)
    {
        Assert.True(Math.Abs(expected.GetProperty("top").GetDouble() - actual.Top) <= Row,
            $"{what}: its top at {actual.Top}, the browser's at {expected.GetProperty("top").GetDouble()}");
        Assert.True(Math.Abs(expected.GetProperty("bottom").GetDouble() - actual.Bottom) <= Row,
            $"{what}: its bottom at {actual.Bottom}, the browser's at {expected.GetProperty("bottom").GetDouble()}");
    }

    // The value's flag: the boxes the browser gives, the glyph where it puts it, and as much of it as it shows (the top of
    // a default or large flag cut by the SingleValue's overflow: hidden, a mini or compact one whole).
    [AvaloniaTheory]
    [MemberData(nameof(Sizes))]
    public void The_Values_Flag_Is_Drawn_And_Cut_As_A_Browser_Draws_It(string font, string size)
    {
        using var _ = Fallback(font);
        var expected = In(font).GetProperty("value").GetProperty(size);
        var phone = new PhoneInput
        {
            Size = Enum.Parse<InputSize>(size, ignoreCase: true),
            Country = PhoneInputCountries.Get(Layout.GetProperty("country").GetString())!,
        };
        using var scene = Show(phone);
        var select = phone.CountrySelect!;
        var frame = select.P<Control>(Select.ValueContainerPart);
        var single = select.P<ContentPresenter>(Select.SingleValuePart);
        var flag = phone.ValueFlag;

        Assert.Equal(expected.GetProperty("frame").GetProperty("width").GetDouble(), frame.Bounds.Width, 3);
        Assert.Equal(expected.GetProperty("frame").GetProperty("height").GetDouble(), frame.Bounds.Height, 3);
        AssertBox(expected.GetProperty("singleValue"), Box(single, frame));
        AssertBox(expected.GetProperty("flag"), Box(flag, frame));
        Assert.Equal(expected.GetProperty("lineHeight").GetDouble(), flag.GetVisualDescendants().OfType<TextBlock>().Single().LineHeight);
        Assert.Equal(expected.GetProperty("fontSize").GetDouble(), flag.FontSize);

        AssertRows(expected.GetProperty("visible"), Inked(scene, flag, frame), "the flag as drawn");

        // The whole glyph, with nothing round it clipping, where the browser puts it.
        single.ClipToBounds = false;
        frame.ClipToBounds = false;
        AssertRows(expected.GetProperty("ink"), Inked(scene, flag, frame), "the whole flag");
    }

    // A size changed while shown: the flag's font size and line change, and it is drawn where the browser draws the new size's.
    [AvaloniaTheory]
    [MemberData(nameof(Fonts))]
    public void The_Values_Flag_Follows_A_Size_Changed_While_Shown(string font)
    {
        using var _ = Fallback(font);
        var phone = new PhoneInput { Size = InputSize.Mini };
        using var scene = Show(phone);
        Inked(scene, phone.ValueFlag, phone.CountrySelect!.P<Control>(Select.ValueContainerPart));
        phone.Size = InputSize.Large;
        scene.Pump();
        var expected = In(font).GetProperty("value").GetProperty("large");
        AssertRows(expected.GetProperty("visible"), Inked(scene, phone.ValueFlag, phone.CountrySelect!.P<Control>(Select.ValueContainerPart)), "the flag made large");
    }

    // A dropdown option's flag: no size, so the default's 32 px emoji on the list item's 20 px line, whole in its 42 px row.
    [AvaloniaTheory]
    [MemberData(nameof(Fonts))]
    public void An_Options_Flag_Is_Drawn_As_A_Browser_Draws_It(string font)
    {
        using var _ = Fallback(font);
        var expected = In(font).GetProperty("option");
        var iso = expected.GetProperty("iso").GetString()!;
        var phone = new PhoneInput { Country = PhoneInputCountries.Get(iso)! };
        using var scene = Show(phone);
        SelectKit.ClickAt(scene, SelectKit.ControlPoint(scene, phone.CountrySelect!));
        PopoverTests.Settle(scene);
        Assert.True(phone.CountrySelect!.IsOpen);

        var option = phone.CountrySelect.DropdownMenu!.Elements(Menu.OptionPart).OfType<MenuOptionBase>()
            .Single(o => o.Item is PhoneInputCountry c && c.Id == iso);
        var listItem = option.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == MenuOptionList.ListItemPart);
        var flag = option.GetVisualDescendants().OfType<PhoneInputFlagContainer>().Single();

        Assert.Equal(expected.GetProperty("frame").GetProperty("height").GetDouble(), listItem.Bounds.Height, 3);
        AssertBox(expected.GetProperty("flag"), Box(flag, listItem));
        Assert.Equal(expected.GetProperty("fontSize").GetDouble(), flag.FontSize);
        AssertRows(expected.GetProperty("visible"), Inked(scene, flag, listItem), "the option's flag as drawn");

        // The whole glyph, with nothing round it clipping, up to the dropdown's list.
        var list = phone.CountrySelect.DropdownMenu!;
        foreach (var v in flag.GetVisualAncestors().TakeWhile(v => v != list).Prepend(flag)) v.ClipToBounds = false;
        AssertRows(expected.GetProperty("ink"), Inked(scene, flag, listItem), "the option's whole flag");
    }

    // The baseline itself, from the flag's top: Chromium's, as the oracle's zero-size inline block reads it.
    [AvaloniaTheory]
    [MemberData(nameof(Sizes))]
    public void The_Flags_Baseline_Is_The_Browsers(string font, string size)
    {
        using var _ = Fallback(font);
        var expected = In(font).GetProperty("value").GetProperty(size);
        var phone = new PhoneInput { Size = Enum.Parse<InputSize>(size, ignoreCase: true) };
        using var scene = Show(phone);
        var text = phone.ValueFlag.GetVisualDescendants().OfType<CentredLineTextBlock>().Single();
        // The font asked for is the one drawn: the flags', or the tall one, whose ascent Avalonia's line takes, larger than
        // the primary font's.
        var run = text.TextLayout.TextLines[0].TextRuns.OfType<Avalonia.Media.TextFormatting.ShapedTextRun>().Single();
        Assert.Equal("Metered Twemoji Flags", run.GlyphRun.GlyphTypeface.FamilyName);
        if (font == "tall")
        {
            var m = run.GlyphRun.GlyphTypeface.Metrics;
            Assert.Equal(Math.Floor(Layout.GetProperty("tall").GetProperty("ascent").GetDouble() * m.DesignEmHeight + 0.5), -m.Ascent);
            Assert.Equal(-m.Ascent * text.FontSize / m.DesignEmHeight, text.TextLayout.TextLines[0].Baseline, 3);
        }

        var baseline = text.TextLayout.TextLines[0].Baseline + text.LeadingShift;
        Assert.Equal(expected.GetProperty("baseline").GetDouble() - expected.GetProperty("flag").GetProperty("y").GetDouble(), baseline, 3);
    }
}
