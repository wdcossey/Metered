using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Metered.Controls;
using Metered.Tests.Sample;
using Menu = Metered.Controls.Menu;
using Slider = Metered.Controls.Slider;

namespace Metered.Tests.Controls;

/// <summary>
/// Android's back key, which Avalonia's Android backend sends as an Escape key down and up before its back request
/// (#191): it is no Escape to Metered's Escape handlers (the top layer's, Select's, the menu's type-ahead, an input's
/// ClearOnEscape), so one Back is the back request alone, as a phone's browser sends Base Web no Escape for Back. Base
/// Web has no back key, so the values come from the platform's source (CLAUDE.md, rule 3), Avalonia 12.1.4's Android
/// backend: <c>AndroidKeyboardDevice.cs</c> maps <c>Keycode.Back</c> to <see cref="Key.Escape"/>;
/// <c>AndroidKeyboardEventsHelper.cs</c> raises it down and up with the physical key of its scan code
/// (<c>AndroidKeyInterop.cs</c>: none for the navigation bar's Back or the gesture, <see cref="PhysicalKey.BrowserBack"/>
/// for a hardware back key, evdev 0x9E; <see cref="PhysicalKey.Escape"/>, 0x01, for a keyboard's Escape) and the symbol
/// <c>GetKeySymbol</c> gives it (none for Back, <c>"\u001B"</c> for Escape), and passes the key up on to Android, whose
/// back handling then has <c>TopLevel</c> raise <see cref="TopLevel.BackRequestedEvent"/> on itself. The headless
/// platform isn't Android: <see cref="AndroidBackKey.Fake"/> makes a window's keys read as Android's.
/// </summary>
public class AndroidBackKeyTests
{
    /// <summary>A keyboard's Escape key on Android: its physical key and its symbol.</summary>
    private static void EscapeKey(Scene scene)
    {
        scene.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, "\u001B");
        scene.Window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, "\u001B");
        scene.Pump();
    }

    private static Scene Android(Scene scene)
    {
        AndroidBackKey.Fake(scene.Window, true);
        return scene;
    }

    /// <summary>A window whose app goes back on the request it is left: the count of times it went back.</summary>
    private static Func<int> App(Scene scene)
    {
        var wentBack = 0;
        scene.Window.BackRequested += (_, e) =>
        {
            wentBack++;
            e.Handled = true;
        };
        return () => wentBack;
    }

    // ---- Popover ----

    // One Back, the top popover alone: Escape's release closed it before, and the request then closed the one below (whose
    // layer the closing one still had, for 20 ms) or went back.
    [AvaloniaFact]
    public void Back_closes_the_top_popover_alone_then_the_next_then_goes_back()
    {
        var (lower, _, _) = PopoverTests.Fixed(20, 100);
        var (upper, _, _) = PopoverTests.Fixed(20, 500);
        var escapes = 0;
        lower.Esc += (_, _) => escapes++;
        upper.Esc += (_, _) => escapes++;
        using var scene = Android(PopoverTests.Show(new Panel { Children = { lower, upper } }));
        var wentBack = App(scene);
        lower.IsOpen = true;
        PopoverTests.Settle(scene);
        upper.IsOpen = true;
        PopoverTests.Settle(scene);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(upper.IsOpen);
        Assert.True(lower.IsOpen);
        Assert.Equal(0, wentBack());
        PopoverTests.Settle(scene, 100);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(lower.IsOpen);
        Assert.Equal(0, wentBack());
        PopoverTests.Settle(scene, 100);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.Equal(1, wentBack());
        // The request isn't Escape (#123), and the key wasn't either.
        Assert.Equal(0, escapes);
    }

    // A hardware back key has a scan code (KEY_BACK, which Avalonia reads as BrowserBack), and no character: Back too.
    [AvaloniaFact]
    public void A_hardware_back_key_is_Back_too()
    {
        var (popover, anchor, _) = PopoverTests.Fixed(150, 400);
        using var scene = Android(PopoverTests.Show(new Panel { Children = { popover } }));
        var wentBack = App(scene);
        scene.Click(anchor);
        PopoverTests.Settle(scene);
        Assert.True(popover.IsOpen);

        Assert.True(ShellFrames.AndroidBack(scene.Window, PhysicalKey.BrowserBack));
        Assert.False(popover.IsOpen);
        Assert.Equal(0, wentBack());
    }

    // A keyboard's Escape key on Android is Escape: the top popover closes on its release, with Esc.
    [AvaloniaFact]
    public void A_keyboards_Escape_on_Android_closes_the_top_popover_as_Escape()
    {
        var (popover, anchor, _) = PopoverTests.Fixed(150, 400);
        var escapes = 0;
        popover.Esc += (_, _) => escapes++;
        using var scene = Android(PopoverTests.Show(new Panel { Children = { popover } }));
        scene.Click(anchor);
        PopoverTests.Settle(scene);

        EscapeKey(scene);
        Assert.False(popover.IsOpen);
        Assert.Equal(1, escapes);
    }

    // Elsewhere an Escape with no physical key and no symbol (a test's, a platform's that sends none) is still Escape.
    [AvaloniaFact]
    public void On_another_platform_the_same_key_is_Escape()
    {
        var (popover, anchor, _) = PopoverTests.Fixed(150, 400);
        var escapes = 0;
        popover.Esc += (_, _) => escapes++;
        using var scene = PopoverTests.Show(new Panel { Children = { popover } });
        AndroidBackKey.Fake(scene.Window, false);
        scene.Click(anchor);
        PopoverTests.Settle(scene);

        scene.Key(Key.Escape);
        Assert.False(popover.IsOpen);
        Assert.Equal(1, escapes);
    }

    // ---- Menu ----

    // A phone's browser sends the menu no key for Back, so it is no letter of type-ahead's: "b" after it is "b", not
    // "Escapeb", which matches nothing.
    [AvaloniaFact]
    public void Back_is_no_letter_of_a_menus_type_ahead()
    {
        var items = MenuOracle.Items("FRUIT", null);
        var menu = new Menu { ItemsSource = items };
        using var scene = Android(new Scene(new Border { Child = menu }));
        ((MenuList)menu.Part(Menu.ListPart)!).Focus(NavigationMethod.Tab);
        scene.Pump();

        ShellFrames.AndroidBack(scene.Window);
        MenuKit.Press(scene, "b");
        // stateful-container.js's handleAlphaDown: the first label that starts with the letters typed, upper-cased.
        var b = items.FindIndex(i => MenuKeys.Label(i)!.ToUpperInvariant().StartsWith('B'));
        Assert.True(b > 0);
        Assert.Equal(b, menu.HighlightedIndex);
    }

    // ---- Select ----

    // One Back with the dropdown open closes it, as its Escape (EscOnBack), and the app stays; the second goes back.
    [AvaloniaFact]
    public void Back_closes_Selects_dropdown_alone_then_goes_back()
    {
        var options = SelectOracle.Options("OPTIONS");
        var select = new Select { Options = options };
        var (scene, _) = SelectKit.Page(select);
        using var _s = Android(scene);
        var wentBack = App(scene);
        SelectKit.ClickAt(scene, SelectKit.ControlPoint(scene, select));
        Assert.True(select.IsOpen);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.False(select.IsOpen);
        Assert.Equal(0, wentBack());
        PopoverTests.Settle(scene);

        Assert.True(ShellFrames.AndroidBack(scene.Window));
        Assert.Equal(1, wentBack());
    }

    // Escape while closed clears a clearable select (select-component.js's handleKeyDown); Back doesn't, and a keyboard's
    // Escape on Android still does.
    [AvaloniaFact]
    public void Back_leaves_a_closed_selects_value_and_Escape_clears_it()
    {
        var options = SelectOracle.Options("OPTIONS");
        var select = new Select { Options = options, Value = SelectOracle.Value(options, ["Aqua"]) };
        var (scene, _) = SelectKit.Page(select);
        using var _s = Android(scene);
        select.FocusTarget!.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.False(select.IsOpen);

        ShellFrames.AndroidBack(scene.Window);
        Assert.Equal(["Aqua"], SelectKit.Labels(select.Value));

        select.FocusTarget!.Focus(NavigationMethod.Tab);
        scene.Pump();
        EscapeKey(scene);
        Assert.Empty(SelectKit.Labels(select.Value));
    }

    // ---- Input and Textarea ----

    [AvaloniaFact]
    public void Back_leaves_an_inputs_value_and_Escape_clears_it()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Android(new Scene(new StackPanel { Margin = new Thickness(20), Children = { input } }));
        scene.Key(Key.Tab);
        Assert.True(input.IsFocused);

        ShellFrames.AndroidBack(scene.Window);
        Assert.Equal("Thing", input.Text);

        EscapeKey(scene);
        Assert.Equal("", input.Text);
    }

    [AvaloniaFact]
    public void Back_leaves_a_textareas_value_and_Escape_clears_it()
    {
        var textarea = new Textarea { Clearable = true, Text = "Something" };
        using var scene = Android(new Scene(new StackPanel { Margin = new Thickness(20), Children = { textarea } }));
        scene.Key(Key.Tab);
        Assert.True(textarea.IsFocused);

        ShellFrames.AndroidBack(scene.Window);
        Assert.Equal("Something", textarea.Text);

        EscapeKey(scene);
        Assert.Equal("", textarea.Text);
    }

    // ---- Slider ----

    // react-range's onKeyDown makes a keyed change final on any other key, and its onKeyUp on any key's release: a phone's
    // browser sends it none for Back, so the change held by an arrow key stays unfinished until the arrow's release.
    [AvaloniaFact]
    public void Back_ends_no_change_a_slider_key_is_making()
    {
        var slider = new Slider { Value = [50] };
        using var scene = Android(new Scene(new StackPanel { Margin = new Thickness(20, 80, 20, 20), Children = { slider } }));
        var finals = 0;
        slider.FinalChange += (_, _) => finals++;
        scene.Key(Key.Tab);
        Assert.True(slider.Thumbs[0].IsFocused);
        scene.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, null);
        scene.Pump();
        Assert.Equal([51.0], slider.Value);

        ShellFrames.AndroidBack(scene.Window);
        Assert.Equal(0, finals);

        scene.Window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.None, null);
        scene.Pump();
        Assert.Equal(1, finals);
    }

    // ---- The check ----

    // What the backend gives each key, read alone: Back by its physical key and symbol, only where the window reads as
    // Android's, and only an Escape.
    [AvaloniaTheory]
    [InlineData(Key.Escape, PhysicalKey.None, null, true, true)]
    [InlineData(Key.Escape, PhysicalKey.BrowserBack, null, true, true)]
    [InlineData(Key.Escape, PhysicalKey.Escape, "\u001B", true, false)]
    [InlineData(Key.Escape, PhysicalKey.None, "\u001B", true, false)]
    [InlineData(Key.Escape, PhysicalKey.Escape, null, true, false)]
    [InlineData(Key.Back, PhysicalKey.None, null, true, false)]
    [InlineData(Key.Escape, PhysicalKey.None, null, false, false)]
    public void The_check_reads_the_key_its_physical_key_its_symbol_and_the_platform(Key key, PhysicalKey physical, string? symbol, bool android, bool back)
    {
        var target = new Border();
        using var scene = new Scene(target);
        AndroidBackKey.Fake(scene.Window, android);
        var e = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, PhysicalKey = physical, KeySymbol = symbol, Source = target };
        Assert.Equal(back, AndroidBackKey.Is(e));
    }

    // A fake taken away gives the platform's back: the headless platform isn't Android.
    [AvaloniaFact]
    public void Without_a_fake_the_platform_decides()
    {
        using var scene = new Scene(new Border());
        AndroidBackKey.Fake(scene.Window, true);
        AndroidBackKey.Fake(scene.Window, null);
        var e = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = scene.Window };
        Assert.Equal(OperatingSystem.IsAndroid(), AndroidBackKey.Is(e));
    }
}
