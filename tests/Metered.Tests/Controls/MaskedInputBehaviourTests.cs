using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// react-input-mask 2.0.4's own InputElement, given the props Base Web's MaskedInput gives it, driven through each case
/// (MaskedInputOracle), replayed here on the masked input with real input: Tab and a script's focus, a mouse's press held
/// for a time, typed text, Backspace and Delete, a selection, a paste and a cut through the clipboard, Escape and the clear
/// icon's click, an app's value and a new mask, the focus moved elsewhere. After each step and a frame, the value is the
/// one react-input-mask showed, and while it has focus the selection too (a browser keeps a blurred input's selection,
/// which Avalonia's text box collapses, and neither draws one).
/// </summary>
public class MaskedInputBehaviourTests
{
    public static TheoryData<string> Cases => new(MaskedInputOracle.Value.Cases.Select(c => c.Name));

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void The_value_and_selection_after_each_step_are_react_input_masks(string name)
    {
        var c = MaskedInputOracle.Case(name);
        var calls = new List<MaskedInputCall>();
        var input = Build(c, calls);
        var elsewhere = new Avalonia.Controls.Button { Content = "Elsewhere" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Spacing = 8, Children = { input, elsewhere } });
        scene.Advance(20);
        calls.Clear();
        Check(c.Initial, input, "mounted");
        for (var i = 0; i < c.Steps.Length; i++)
        {
            var step = c.Steps[i];
            Run(scene, input, elsewhere, step);
            scene.Advance(20);
            Check(c.Results[i], input, $"step {i + 1}, {step}");
        }

        if (c.Before is not null) Assert.Equal(c.Calls, calls, CallComparer.Instance);
    }

    /// <summary>The masked input with the props Base Web gave react-input-mask, clearable for the clear steps.</summary>
    internal static MaskedInput Build(MaskedInputCase c, List<MaskedInputCall>? calls = null)
    {
        var input = new MaskedInput
        {
            Mask = c.Given.Mask,
            MaskChar = c.Given.MaskChar,
            AlwaysShowMask = c.Given.AlwaysShowMask ?? false,
            IsReadOnly = c.Given.ReadOnly,
            MaxLength = c.Given.MaxLength ?? 0,
            Clearable = true,
        };
        if (c.Given.FormatChars is { } rules) input.FormatChars = rules.ToDictionary(r => r.Key[0], r => r.Value);
        if (c.Before is { } before)
        {
            var fn = Before(before);
            input.BeforeMaskedValueChange = (n, o, userInput, config) =>
            {
                var result = fn(n, o, userInput, config);
                calls?.Add(new MaskedInputCall(n.Value, Pair(n.Selection), o.Value, Pair(o.Selection), userInput,
                    new MaskedInputCallConfig(config.Mask, config.MaskChar, [.. config.Permanents], config.AlwaysShowMask)));
                return result;
            };
        }

        if (c.Parent == "digits")
        {
            // Base Web's parent keeping only the digits of each value: here an app's view model, its data context (a binding
            // holds its source weakly), bound both ways.
            input.DataContext = new DigitsParent { Value = c.Given.Value };
            input.Bind(TextBox.TextProperty, new Binding(nameof(DigitsParent.Value)) { Mode = BindingMode.TwoWay });
        }
        else
        {
            input.Text = c.Given.Value;
        }

        return input;
    }

    /// <summary>A view model that keeps only the digits of the value it is given, as the oracle's <c>parent: 'digits'</c>.</summary>
    private sealed class DigitsParent : System.ComponentModel.INotifyPropertyChanged
    {
        private string? _value;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public string? Value
        {
            get => _value;
            set
            {
                var digits = value is null ? null : new string([.. value.Where(char.IsAsciiDigit)]);
                _value = digits;
                // Told even when its digits are unchanged, as React renders again after each onChange.
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Value)));
            }
        }
    }

    private static int[]? Pair(MaskedInputSelection? s) => s is { } v ? [v.Start, v.End] : null;

    /// <summary>The beforeMaskedValueChange functions of tools/reference/masked-input.js, by the same names.</summary>
    internal static MaskedInputBeforeChange Before(string name) => name switch
    {
        // react-input-mask's README's ZIP code, reading the old state's value where the README reads its state.
        "zip" => (n, o, userInput, _) =>
        {
            var value = n.Value;
            var selection = n.Selection;
            int? cursor = selection?.Start;
            if (value.EndsWith('-') && userInput != "-" && !o.Value.EndsWith('-'))
            {
                if (cursor == value.Length)
                {
                    cursor--;
                    selection = new MaskedInputSelection(cursor.Value, cursor.Value);
                }

                value = value[..^1];
            }

            return new MaskedInputState(value, selection);
        },
        "log" => (n, _, _, _) => n,
        // A unit after the value, with no mask character.
        "kg" => (n, _, _, _) =>
        {
            var value = n.Value.EndsWith(" kg", StringComparison.Ordinal) ? n.Value[..^3] : n.Value;
            return new MaskedInputState(value.Length > 0 ? value + " kg" : value, n.Selection);
        },
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "No such function"),
    };

    private static void Check(MaskedInputResult expected, MaskedInput input, string when)
    {
        Assert.True(expected.Value == (input.Text ?? ""), $"{when}: the value is \"{input.Text}\", react-input-mask's \"{expected.Value}\"");
        Assert.True(expected.Focused == input.IsFocused, $"{when}: focused {input.IsFocused}, react-input-mask's {expected.Focused}");
        if (!expected.Focused) return;
        var start = Math.Min(input.SelectionStart, input.SelectionEnd);
        var end = Math.Max(input.SelectionStart, input.SelectionEnd);
        Assert.True(expected.Selection[0] == start && expected.Selection[1] == end,
            $"{when}: the selection is {start}-{end}, react-input-mask's {expected.Selection[0]}-{expected.Selection[1]} (\"{input.Text}\")");
        Assert.Equal(end, input.CaretIndex);
    }

    internal static void Run(Scene scene, MaskedInput input, Control elsewhere, MaskedInputStep step)
    {
        switch (step.Op)
        {
            case "focus":
                input.Focus(step.How == "tab" ? NavigationMethod.Tab : NavigationMethod.Unspecified);
                scene.Pump();
                break;
            case "click":
            {
                var at = AtCaret(scene, input, step.At);
                scene.Window.MouseMove(at);
                scene.Window.MouseDown(at, MouseButton.Left);
                scene.Pump();
                if (step.Hold > 0) scene.Advance(step.Hold);
                scene.Window.MouseUp(at, MouseButton.Left);
                scene.Pump();
                break;
            }
            case "blur":
                elsewhere.Focus();
                scene.Pump();
                break;
            case "select":
                // A selection made by the user, its caret at its end.
                input.CaretIndex = step.End;
                input.SelectionStart = step.Start;
                input.SelectionEnd = step.End;
                scene.Pump();
                break;
            case "type":
                for (var i = 0; i < step.Text!.Length; i++)
                {
                    if (i > 0) scene.Advance(16);
                    scene.Window.KeyTextInput(step.Text[i].ToString());
                    scene.Pump();
                }

                break;
            case "backspace":
                scene.Key(Key.Back);
                break;
            case "delete":
                scene.Key(Key.Delete);
                break;
            case "cut":
                input.Cut();
                scene.Pump();
                break;
            case "paste":
                Clipboard(scene).SetTextAsync(step.Text!).GetAwaiter().GetResult();
                input.Paste();
                scene.Pump();
                break;
            case "clear" when step.How == "escape":
                scene.Key(Key.Escape);
                break;
            case "clear":
                scene.Click((Visual)input.Part(BaseInput.ClearIconPart)!);
                break;
            case "value":
                input.Text = step.Value;
                scene.Pump();
                break;
            case "mask":
                input.Mask = step.Mask;
                scene.Pump();
                break;
            default:
                throw new InvalidOperationException($"No such step: {step.Op}");
        }
    }

    internal static IClipboard Clipboard(Scene scene) =>
        TopLevel.GetTopLevel(scene.Window)!.Clipboard ?? throw new InvalidOperationException("The headless window has no clipboard.");

    /// <summary>Where a press puts the caret at this position: the start of the character there, on the window.</summary>
    internal static Point AtCaret(Scene scene, BaseInput input, int index)
    {
        var presenter = input.TextPresenterPart!;
        var box = presenter.TextLayout.HitTestTextPosition(index);
        return presenter.TranslatePoint(new Point(box.X + 0.5, box.Center.Y), scene.Window)!.Value;
    }

    private sealed class CallComparer : IEqualityComparer<MaskedInputCall>
    {
        public static readonly CallComparer Instance = new();

        public bool Equals(MaskedInputCall? x, MaskedInputCall? y) => x is not null && y is not null
            && x.NewValue == y.NewValue && Same(x.NewSelection, y.NewSelection) && x.OldValue == y.OldValue
            && Same(x.OldSelection, y.OldSelection) && x.UserInput == y.UserInput && x.Config.Mask == y.Config.Mask
            && x.Config.MaskChar == y.Config.MaskChar && x.Config.Permanents.SequenceEqual(y.Config.Permanents)
            && x.Config.AlwaysShowMask == y.Config.AlwaysShowMask;

        private static bool Same(int[]? a, int[]? b) => a is null ? b is null : b is not null && a.SequenceEqual(b);

        public int GetHashCode(MaskedInputCall obj) => obj.NewValue.GetHashCode(StringComparison.Ordinal);
    }
}
