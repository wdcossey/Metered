using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// The masked input beside its oracle's sequences (MaskedInputBehaviourTests): Base Web's defaults, Input's look and parts,
/// no mask as no mask, a finger's tap as react-input-mask's quick press, its own menu not a blur, and Android's soft
/// keyboard: its commits and deletions sent as Avalonia's Android backend sends them (its TextEditBuffer's Replace and
/// Remove, through the text input client), and its composition, which isn't in the text.
/// </summary>
public class MaskedInputTests
{
    private const string Phone = "(999) 999-9999";

    private static (MaskedInput Input, Avalonia.Controls.Button Elsewhere, Scene Scene) Show(MaskedInput input)
    {
        var elsewhere = new Avalonia.Controls.Button { Content = "Elsewhere" };
        var scene = new Scene(new StackPanel { Margin = new Thickness(20), Spacing = 8, Children = { input, elsewhere } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        return (input, elsewhere, scene);
    }

    private static void Type(Scene scene, string text)
    {
        foreach (var ch in text)
        {
            scene.Window.KeyTextInput(ch.ToString());
            scene.Advance(20);
        }
    }

    [AvaloniaFact]
    public void Its_defaults_are_those_Base_Web_gives_react_input_mask()
    {
        var input = new MaskedInput();
        var given = MaskedInputOracle.Value.Defaults;

        Assert.Equal("18.2.0", MaskedInputOracle.Value.Baseui);
        Assert.Equal("2.0.4", MaskedInputOracle.Value.ReactInputMask);
        // masked-input.js's defaultProps: a space, not react-input-mask's own '_'.
        Assert.Equal(given.MaskChar, input.MaskChar);
        Assert.Null(input.Mask);
        Assert.False(input.AlwaysShowMask);
        Assert.Null(input.FormatChars);
        Assert.Null(input.BeforeMaskedValueChange);
        Assert.False(given.ReadOnly);
        Assert.False(given.Disabled);
    }

    // masked-input.js renders Base Web's Input, only its Input part's component changed: Input's parts, and their look.
    [AvaloniaFact]
    public void It_is_an_input_with_inputs_parts_and_look()
    {
        var c = MaskedInputOracle.Case("phone-focus-tab-filled");
        var masked = new MaskedInput { Mask = c.Mask, Text = c.Value, StartEnhancer = "+1", Clearable = true };
        var plain = new Input { Text = c.Initial.Value, StartEnhancer = "+1", Clearable = true };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Spacing = 8, Children = { masked, plain } });

        Assert.IsAssignableFrom<Input>(masked);
        foreach (var name in Input.PartNames)
        {
            var a = masked.Part(name);
            var b = plain.Part(name);
            Assert.True((a is null) == (b is null), name);
            if (a is Visual va && b is Visual vb) Assert.Equal(vb.IsVisible, va.IsVisible);
        }

        Assert.Equal(plain.Bounds.Size, masked.Bounds.Size);
        var root = (OutlinedBox)masked.Part(Input.RootPart)!;
        var plainRoot = (OutlinedBox)plain.Part(Input.RootPart)!;
        Assert.Equal(((ISolidColorBrush)plainRoot.Background!).Color, ((ISolidColorBrush)root.Background!).Color);
        Assert.Equal(((ISolidColorBrush)plainRoot.BorderBrush!).Color, ((ISolidColorBrush)root.BorderBrush!).Color);
        Assert.Equal(plain.Foreground?.ToString(), masked.Foreground?.ToString());
        Assert.Equal(c.Initial.Value, masked.Text);
    }

    // beforeMaskedValueChange answering with no value: JavaScript's react-input-mask would fail on it; Metered's reads it as
    // empty (a guard of its own, no Base Web value), so a focus doesn't throw.
    [AvaloniaFact]
    public void A_before_change_with_no_value_is_read_as_empty()
    {
        var (input, _, scene) = Show(new MaskedInput { Mask = Phone, BeforeMaskedValueChange = (_, _, _, _) => default });
        using var __ = scene;

        input.Focus();
        scene.Advance(20);
        Type(scene, "4");

        Assert.True(input.IsFocused);
        Assert.Equal("", input.Text ?? "");
    }

    // The config beforeMaskedValueChange is given is a copy: changing it changes no masked input, nor the rules they share.
    [AvaloniaFact]
    public void The_before_changes_config_is_read_only()
    {
        MaskedInputConfig? seen = null;
        var (input, _, scene) = Show(new MaskedInput { Mask = Phone, BeforeMaskedValueChange = (n, _, _, config) => { seen = config; return n; } });
        using var __ = scene;
        input.Focus();
        scene.Advance(20);

        Assert.NotNull(seen);
        Assert.IsNotType<Dictionary<char, string>>(seen.FormatChars);
        Assert.IsNotType<int[]>(seen.Permanents);
        Assert.False(InputMask.DefaultFormatChars is IDictionary<char, string> { IsReadOnly: false });
    }

    // react-input-mask with no mask renders its input untouched: typed, focused and blurred as any input.
    [AvaloniaFact]
    public void With_no_mask_it_is_a_plain_input()
    {
        // MaskedInputOracle's no-mask: typed, a Backspace, the blur.
        var c = MaskedInputOracle.Case("no-mask");
        var (input, elsewhere, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var _ = scene;
        input.Focus();
        scene.Advance(20);
        Assert.Equal(c.Results[0].Value, input.Text ?? "");

        Type(scene, c.Steps[1].Text!);
        Assert.Equal(c.Results[1].Value, input.Text);
        scene.Key(Key.Back);
        elsewhere.Focus();
        scene.Advance(20);

        Assert.Equal(c.Results[3].Value, input.Text);
    }

    // A paste or a cut in a text box of its own content (an enhancer's) is that text box's, not the masked input's.
    [AvaloniaFact]
    public void A_paste_in_a_text_box_in_an_enhancer_is_that_boxs()
    {
        var c = MaskedInputOracle.Case("phone-focus-tab-filled");
        var inner = new TextBox { Width = 60 };
        var input = MaskedInputBehaviourTests.Build(c);
        input.EndEnhancer = inner;
        var (_, _, scene) = Show(input);
        using var __ = scene;
        inner.Focus();
        scene.Advance(20);

        MaskedInputBehaviourTests.Clipboard(scene).SetTextAsync("99").GetAwaiter().GetResult();
        inner.Paste();
        scene.Advance(20);

        Assert.Equal("99", inner.Text);
        Assert.Equal(c.Initial.Value, input.Text);
    }

    // A rule that won't compile (here an unclosed class, which JavaScript's RegExp throws on too) matches nothing, rather than
    // throw from a key or a paste: a guard of Metered's own, with no Base Web value.
    [AvaloniaFact]
    public void A_rule_that_wont_compile_matches_nothing()
    {
        var (input, _, scene) = Show(new MaskedInput { Mask = "9-#", FormatChars = new Dictionary<char, string> { ['9'] = "[0-9]", ['#'] = "[" } });
        using var __ = scene;
        input.Focus();
        scene.Advance(20);
        var empty = input.Text;

        Type(scene, "1x");

        Assert.Equal(empty!.Length, input.Text!.Length);
        Assert.Equal('1', input.Text[0]);
        Assert.Equal(empty[2], input.Text[2]);
    }

    // Typed or pasted text is cut at its first break character, as Avalonia's text box cuts a plain Input's (U+000B too).
    [AvaloniaFact]
    public void Pasted_text_is_cut_where_a_plain_inputs_is()
    {
        var plain = new Input();
        var (input, _, scene) = Show(new MaskedInput { Mask = "999999" });
        using var __ = scene;
        ((StackPanel)input.Parent!).Children.Add(plain);
        scene.Pump();
        MaskedInputBehaviourTests.Clipboard(scene).SetTextAsync("123\v456").GetAwaiter().GetResult();
        plain.Focus();
        scene.Advance(20);
        plain.Paste();
        scene.Advance(20);
        input.Focus();
        scene.Advance(20);
        input.Paste();
        scene.Advance(20);

        var expected = new MaskedInput { Mask = "999999", Text = plain.Text };
        Assert.Equal(expected.Text, input.Text);
    }

    // A finger's tap that focuses it is react-input-mask's quick press: the caret at the first empty position, where a phone's
    // browser sends its tap's mousedown and mouseup (MaskedInputOracle's phone-click-quick).
    [AvaloniaFact]
    public void A_tap_that_focuses_it_puts_the_caret_at_the_first_empty_position()
    {
        var c = MaskedInputOracle.Case("phone-click-quick");
        var (input, _, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var __ = scene;
        var at = MaskedInputBehaviourTests.AtCaret(scene, input, c.Steps[0].At);

        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Advance(50);
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Advance(20);

        Assert.True(input.IsFocused);
        Assert.Equal(c.Results[0].Value, input.Text);
        Assert.Equal((c.Results[0].Selection[0], c.Results[0].Selection[1]), (input.SelectionStart, input.SelectionEnd));
    }

    // A slow press (past react-input-mask's 300 ms) leaves the caret where it put it, once the value is filled.
    [AvaloniaFact]
    public void A_slow_press_leaves_the_caret_where_it_is()
    {
        var c = MaskedInputOracle.Case("phone-click-filled-slow");
        var (input, _, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var __ = scene;
        var at = MaskedInputBehaviourTests.AtCaret(scene, input, c.Steps[0].At);
        scene.Window.MouseMove(at);
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Advance(c.Steps[0].Hold);
        scene.Window.MouseUp(at, MouseButton.Left);
        scene.Advance(20);

        Assert.Equal(c.Results[0].Selection[1], input.CaretIndex);
    }

    // A paste reads the selection as it is when the paste comes, as a browser's paste event does (react-input-mask's onPaste),
    // not the one saved a frame before: the selection made and the paste in one frame (MaskedInputOracle's phone-paste-middle,
    // its fourth and fifth steps with no frame between).
    [AvaloniaFact]
    public void A_paste_reads_the_selection_it_comes_with()
    {
        var c = MaskedInputOracle.Case("phone-paste-middle");
        var (input, _, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var __ = scene;
        input.Focus();
        scene.Advance(20);
        var select = c.Steps[3];
        var paste = c.Steps[4];
        Assert.Equal(("select", "paste"), (select.Op, paste.Op));

        input.CaretIndex = select.End;
        input.SelectionStart = select.Start;
        input.SelectionEnd = select.End;
        MaskedInputBehaviourTests.Clipboard(scene).SetTextAsync(paste.Text!).GetAwaiter().GetResult();
        input.Paste();
        scene.Pump();
        scene.Advance(20);

        Assert.Equal(c.Results[4].Value, input.Text);
        Assert.Equal((c.Results[4].Selection[0], c.Results[4].Selection[1]), (input.SelectionStart, input.SelectionEnd));
    }

    // Its own menu (a right click's, a hold's on a phone) takes the focus where a browser's leaves it on the input: no blur, so
    // the empty mask stays for the menu's paste, and it goes only when the focus goes elsewhere.
    [AvaloniaFact]
    public void The_focus_going_into_its_own_menu_is_no_blur()
    {
        // The empty mask while it has focus, and a paste into it: MaskedInputOracle's phone-paste.
        var c = MaskedInputOracle.Case("phone-paste");
        var (input, elsewhere, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var _ = scene;
        scene.Click(input);
        scene.Advance(20);
        Assert.Equal(c.Results[0].Value, input.Text);
        var at = MaskedInputBehaviourTests.AtCaret(scene, input, 1);

        scene.Window.MouseDown(at, MouseButton.Right);
        scene.Window.MouseUp(at, MouseButton.Right);
        scene.Advance(20);
        Assert.True(input.ContextFlyout!.IsOpen);
        Assert.False(input.IsFocused);
        Assert.Equal(c.Results[0].Value, input.Text);

        // The menu's paste, as its item calls it.
        MaskedInputBehaviourTests.Clipboard(scene).SetTextAsync(c.Steps[1].Text!).GetAwaiter().GetResult();
        input.Paste();
        scene.Advance(20);
        Assert.Equal(c.Results[1].Value, input.Text);

        input.ContextFlyout.Hide();
        elsewhere.Focus();
        scene.Advance(20);
        Assert.Equal(c.Results[2].Value, input.Text);
    }

    [AvaloniaFact]
    public void Its_menu_closed_with_the_focus_elsewhere_is_its_blur()
    {
        // Emptied by the blur: MaskedInputOracle's phone-blur-empty, its first two steps.
        var c = MaskedInputOracle.Case("phone-blur-empty");
        var (input, elsewhere, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var _ = scene;
        scene.Click(input);
        scene.Advance(20);
        var at = MaskedInputBehaviourTests.AtCaret(scene, input, 1);
        scene.Window.MouseDown(at, MouseButton.Right);
        scene.Window.MouseUp(at, MouseButton.Right);
        scene.Advance(20);
        Assert.True(input.ContextFlyout!.IsOpen);

        elsewhere.Focus();
        input.ContextFlyout.Hide();
        scene.Advance(20);

        Assert.False(input.IsFocused);
        Assert.Equal(c.Results[1].Value, input.Text);
    }

    /// <summary>The text box's text input client, as Avalonia's Android backend asks for it.</summary>
    private static TextInputMethodClient Client(MaskedInput input)
    {
        var request = new TextInputMethodClientRequestedEventArgs { RoutedEvent = InputElement.TextInputMethodClientRequestedEvent };
        input.RaiseEvent(request);
        return request.Client ?? throw new InvalidOperationException("The text box gave no client.");
    }

    /// <summary>
    /// Avalonia.Android 12.1.4's TextEditBuffer.Replace and CommitTextCommand, for a commit with no composition, in one go as
    /// the backend applies them, with no frame between: the selection removed by a forward delete key, the text sent as text
    /// input, the client's selection put after it, then the commit's own (the same caret, at a newCursorPosition of 1).
    /// </summary>
    private static void Commit(MaskedInput input, TextInputMethodClient client, string text)
    {
        var start = Math.Min(client.Selection.Start, client.Selection.End);
        var end = Math.Max(client.Selection.Start, client.Selection.End);
        if (end > start)
        {
            client.Selection = new TextSelection(start, end);
            ForwardDelete(input);
        }

        input.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = text });
        client.Selection = new TextSelection(start + text.Length, start + text.Length);
        var caret = client.Selection.Start;
        client.Selection = new TextSelection(caret, caret);
    }

    /// <summary>The backend's forward delete key (Android's KEYCODE_FORWARD_DEL), to the focused text box.</summary>
    private static void ForwardDelete(MaskedInput input)
    {
        input.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Delete });
        input.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = Key.Delete });
    }

    /// <summary>
    /// Avalonia.Android 12.1.4's DeleteRegionCommand(1, 0), in one go: the character before the caret selected and
    /// forward-deleted, the caret put where it was.
    /// </summary>
    private static void DeleteBefore(MaskedInput input, TextInputMethodClient client)
    {
        var start = client.Selection.Start;
        var from = Math.Max(0, start - 1);
        client.Selection = new TextSelection(start, start);
        client.Selection = new TextSelection(from, start);
        if (start > from) ForwardDelete(input);
        client.Selection = new TextSelection(from, from);
    }

    // The soft keyboard moves the caret after its commit, where its own text would end; the mask's caret is set again a frame
    // later (react-input-mask's deferred setSelection), so each commit lands where typing it does.
    [AvaloniaFact]
    public void The_soft_keyboards_commits_land_where_typed_text_does()
    {
        var typed = new MaskedInput { Mask = Phone, Text = "" };
        var (input, _, scene) = Show(new MaskedInput { Mask = Phone, Text = "" });
        using var __ = scene;
        ((StackPanel)input.Parent!).Children.Add(typed);
        scene.Pump();
        typed.Focus();
        scene.Advance(20);
        Type(scene, "4155550123");
        input.Focus();
        scene.Advance(20);
        var client = Client(input);

        foreach (var ch in "4155550123")
        {
            Commit(input, client, ch.ToString());
            scene.Advance(20);
        }

        Assert.Equal(MaskedInputOracle.Case("phone-typed").Results[1].Value, typed.Text);
        Assert.Equal(typed.Text, input.Text);
        Assert.Equal(typed.CaretIndex, input.CaretIndex);
    }

    // Each commit, one at a time against typing: after the frame, the value and the caret are typing's.
    [AvaloniaFact]
    public void Each_commit_matches_typing_it_after_a_frame()
    {
        var c = MaskedInputOracle.Case("phone-typed");
        var (input, _, scene) = Show(new MaskedInput { Mask = Phone, Text = "" });
        using var __ = scene;
        input.Focus();
        scene.Advance(20);
        var client = Client(input);
        var expected = new MaskedInput { Mask = Phone, Text = "" };
        ((StackPanel)input.Parent!).Children.Add(expected);
        scene.Pump();

        var text = c.Steps[1].Text!;
        for (var i = 0; i < text.Length; i++)
        {
            expected.Focus();
            scene.Advance(20);
            Type(scene, text[i].ToString());
            input.Focus();
            scene.Advance(20);
            Commit(input, client, text[i].ToString());
            scene.Advance(20);
            Assert.Equal(expected.Text, input.Text);
            Assert.Equal(expected.CaretIndex, input.CaretIndex);
        }

        Assert.Equal(c.Results[1].Value, input.Text);
        Assert.Equal(c.Results[1].Selection[0], input.CaretIndex);
    }

    // The keyboard's backspace as a deletion of the character before the caret (deleteSurroundingText): react-input-mask reads
    // it from the selection before it, as a Backspace (MaskedInputOracle's phone-backspace-middle: over a literal, the digit
    // before it).
    [AvaloniaFact]
    public void The_soft_keyboards_deletion_is_a_backspace()
    {
        var c = MaskedInputOracle.Case("phone-backspace-middle");
        var (input, _, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var __ = scene;
        input.Focus();
        scene.Advance(20);
        input.CaretIndex = c.Steps[1].Start;
        scene.Advance(20);
        var client = Client(input);

        for (var i = 2; i <= 4; i++)
        {
            DeleteBefore(input, client);
            scene.Advance(20);
            Assert.Equal(c.Results[i].Value, input.Text);
            Assert.Equal(c.Results[i].Selection[0], input.CaretIndex);
        }
    }

    // The keyboard's composition (preedit) is drawn by the text presenter, not put in the text: the mask sees only the commit.
    [AvaloniaFact]
    public void The_soft_keyboards_composition_leaves_the_text_alone()
    {
        // MaskedInputOracle's letters: the empty mask, then its typed text committed at once.
        var c = MaskedInputOracle.Case("letters");
        var (input, _, scene) = Show(MaskedInputBehaviourTests.Build(c));
        using var __ = scene;
        input.Focus();
        scene.Advance(20);
        var client = Client(input);
        var changes = 0;
        input.TextChanged += (_, _) => changes++;

        client.SetPreeditText("ab");
        scene.Advance(20);
        Assert.Equal(c.Results[0].Value, input.Text);
        Assert.Equal(0, changes);
        Assert.Equal("ab", input.TextPresenterPart!.PreeditText);

        client.SetPreeditText(null);
        Commit(input, client, c.Steps[1].Text!);
        scene.Advance(20);

        Assert.Equal(c.Results[1].Value, input.Text);
        Assert.Equal(c.Results[1].Selection[1], input.CaretIndex);
    }
}
