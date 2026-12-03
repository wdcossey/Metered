using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media.TextFormatting.Unicode;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>MaskedInput</c> (baseui 18.2.0, <c>input/masked-input.js</c>): an <see cref="Input"/> whose text is held
/// to a mask, as Base Web's renders its <c>Input</c> part through react-input-mask 2.0.4. Its look, parts, states and
/// overrides are Input's.
/// </summary>
/// <remarks>
/// <para>Base Web's own props are <c>mask</c> (<see cref="Mask"/>) and <c>maskChar</c> (<see cref="MaskChar"/>, a space by
/// default); react-input-mask's <c>formatChars</c>, <c>alwaysShowMask</c> and <c>beforeMaskedValueChange</c>, which Base
/// Web passes through <c>overrides.Input.props</c>, are <see cref="FormatChars"/>, <see cref="AlwaysShowMask"/> and
/// <see cref="BeforeMaskedValueChange"/> here. In a mask, <c>9</c> is a digit, <c>a</c> a letter, <c>*</c> either, and
/// any other character (or one escaped with <c>\</c>) a literal the caret passes over.</para>
/// <para>react-input-mask's rules and handlers are ported (its MIT notice is in <c>licenses/react-input-mask.txt</c>): the
/// text box applies an edit as a browser applies it, and the mask then makes of it what react-input-mask's <c>onChange</c>
/// makes (typed or committed text, Backspace and Delete, a paste, a cut, the clear icon and Escape); the focus shows the
/// empty mask and puts the caret at the first empty position, the blur empties it again unless it shows always, a quick
/// press that focuses it puts the caret there too, and the caret is set again a frame later, as react-input-mask's
/// deferred <c>setSelection</c>. <c>Text</c> is Base Web's controlled <c>value</c>: what an app sets is formatted as
/// react-input-mask's <c>componentDidUpdate</c> formats a new value. A soft keyboard's composition (preedit) isn't in
/// <c>Text</c>: the mask takes what the keyboard commits.</para>
/// <para>Base Web's documentation warns that a masked value may sound strange read aloud by a screen reader, which reads it
/// on focus and on change, and suggests formatting on blur instead where that will do.</para>
/// </remarks>
public class MaskedInput : Input
{
    /// <summary>Base Web's <c>maskChar</c> default (masked-input.js's defaultProps).</summary>
    public const string DefaultMaskChar = " ";

    public static readonly StyledProperty<string?> MaskProperty =
        AvaloniaProperty.Register<MaskedInput, string?>(nameof(Mask));

    public static readonly StyledProperty<string?> MaskCharProperty =
        AvaloniaProperty.Register<MaskedInput, string?>(nameof(MaskChar), DefaultMaskChar);

    public static readonly StyledProperty<IReadOnlyDictionary<char, string>?> FormatCharsProperty =
        AvaloniaProperty.Register<MaskedInput, IReadOnlyDictionary<char, string>?>(nameof(FormatChars));

    public static readonly StyledProperty<bool> AlwaysShowMaskProperty =
        AvaloniaProperty.Register<MaskedInput, bool>(nameof(AlwaysShowMask));

    public static readonly StyledProperty<MaskedInputBeforeChange?> BeforeMaskedValueChangeProperty =
        AvaloniaProperty.Register<MaskedInput, MaskedInputBeforeChange?>(nameof(BeforeMaskedValueChange));

    /// <summary>react-input-mask's onMouseDown: a press that may focus it, and the release it waits for.</summary>
    private const double QuickMove = 10;
    private const ulong QuickTime = 200;
    private const double SlowMove = 5;
    private const ulong SlowTime = 300;

    private MaskOptions _options;
    private string _propsValue = "";
    private bool _focused;
    private bool _saving;
    private MaskedInputSelection? _saved;
    private bool _saveAsked;
    private string? _setting;
    private KeyEdit? _edit;
    private MaskedInputState? _afterEdit;
    private (MaskedInputSelection? Selection, bool Changed)? _afterUpdate;
    private (IPointer Pointer, Point At, ulong Time)? _mouseDown;
    private int _selectionDefer;
    private FlyoutBase? _heldByMenu;

    /// <summary>A Backspace or Delete the text box is applying: what was there before it.</summary>
    private sealed record KeyEdit(bool Back, string Value, MaskedInputSelection Selection, MaskedInputSelection? Previous);

    public MaskedInput()
    {
        _options = Parse();
        AddHandler(PastingFromClipboardEvent, OnPasting);
        AddHandler(CuttingToClipboardEvent, OnCutting);
    }

    /// <summary>
    /// Base Web's <c>mask</c>: <c>9</c> a digit, <c>a</c> a letter, <c>*</c> a letter or a digit (or <see cref="FormatChars"/>'
    /// own), any other character a literal, and <c>\</c> before one of those a literal too. None, or empty, masks nothing.
    /// </summary>
    public string? Mask { get => GetValue(MaskProperty); set => SetValue(MaskProperty, value); }

    /// <summary>
    /// Base Web's <c>maskChar</c>: what an unfilled position shows, a space by default (Base Web's, not react-input-mask's
    /// <c>_</c>). Null or empty shows none: the value ends where its typing ends.
    /// </summary>
    public string? MaskChar { get => GetValue(MaskCharProperty); set => SetValue(MaskCharProperty, value); }

    /// <summary>react-input-mask's <c>formatChars</c>: each mask character and the regular expression a character typed there
    /// must match. Null is react-input-mask's own (<c>9</c>, <c>a</c>, <c>*</c>).</summary>
    public IReadOnlyDictionary<char, string>? FormatChars { get => GetValue(FormatCharsProperty); set => SetValue(FormatCharsProperty, value); }

    /// <summary>react-input-mask's <c>alwaysShowMask</c>: the mask shows while the input is empty and unfocused too.</summary>
    public bool AlwaysShowMask { get => GetValue(AlwaysShowMaskProperty); set => SetValue(AlwaysShowMaskProperty, value); }

    /// <summary>react-input-mask's <c>beforeMaskedValueChange</c>: a last say over each value and selection the mask makes.</summary>
    public MaskedInputBeforeChange? BeforeMaskedValueChange
    {
        get => GetValue(BeforeMaskedValueChangeProperty);
        set => SetValue(BeforeMaskedValueChangeProperty, value);
    }

    private bool Masks => _options.Mask is not null;

    /// <summary>react-input-mask's handlers of edits are bound only while it is neither disabled nor read-only.</summary>
    private bool Editable => IsEffectivelyEnabled && !IsReadOnly;

    private string Value => Text ?? "";

    /// <summary>The text box's selection, start first, as an input's selectionStart and selectionEnd.</summary>
    private MaskedInputSelection Selection
    {
        get
        {
            var length = Value.Length;
            var a = Math.Clamp(SelectionStart, 0, length);
            var b = Math.Clamp(SelectionEnd, 0, length);
            return new MaskedInputSelection(Math.Min(a, b), Math.Max(a, b));
        }
    }

    /// <summary>
    /// react-input-mask's <c>previousSelection</c>: the selection its loop saves every frame while it has focus and a mask
    /// (and its setSelection sets), null otherwise: what the selection was before the edit a browser has just applied. Here
    /// saved a frame after the selection changes, rather than every frame.
    /// </summary>
    private MaskedInputSelection? PreviousSelection => _saving ? _saved : null;

    /// <summary>react-input-mask's runSaveSelectionLoop: the selection saved now, and after each change.</summary>
    private void RunSaveSelectionLoop()
    {
        if (_saving) return;
        _saving = true;
        _saved = Selection;
    }

    /// <summary>react-input-mask's stopSaveSelectionLoop.</summary>
    private void StopSaveSelectionLoop()
    {
        if (!_saving) return;
        _saving = false;
        _saved = null;
    }

    /// <summary>The selection has changed: saved at the next frame, as the loop would save it.</summary>
    private void SaveSelectionLater()
    {
        if (!_saving || _saveAsked || TopLevel.GetTopLevel(this) is not { } top) return;
        _saveAsked = true;
        top.RequestAnimationFrame(_ =>
        {
            _saveAsked = false;
            if (_saving) _saved = Selection;
        });
    }

    // Copies: the callback can't change the mask's own state, nor the rules every masked input shares.
    private MaskedInputConfig Config => new(_options.Mask, _options.MaskChar, Array.AsReadOnly(_options.Permanents.ToArray()),
        AlwaysShowMask, new System.Collections.ObjectModel.ReadOnlyDictionary<char, string>(new Dictionary<char, string>(_options.FormatChars)));

    /// <summary>BeforeMaskedValueChange's answer, a missing value read as empty (JavaScript's would be its own error).</summary>
    private static MaskedInputState Asked(MaskedInputState state) => state with { Value = state.Value ?? "" };

    private MaskOptions Parse() => InputMask.ParseMask(Mask, MaskChar, FormatChars);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == MaskProperty || p == MaskCharProperty || p == FormatCharsProperty || p == AlwaysShowMaskProperty) Rerender();
        else if (p == SelectionStartProperty || p == SelectionEndProperty || p == CaretIndexProperty) SaveSelectionLater();
        else if (p == TextProperty && _setting is null && _afterUpdate is { } after)
        {
            // An app's value: given to the input as React gives it (a new value puts the caret at its end), then the
            // selection componentDidUpdate sets.
            _afterUpdate = null;
            SetSelectionRaw(Value.Length, Value.Length);
            if (after.Changed) SetSelection(after.Selection);
        }
    }

    /// <summary>
    /// Every value set, the mask's own aside: an app's (react-input-mask's componentDidUpdate with a new <c>value</c>), or
    /// the text box's Backspace or Delete (its onChange).
    /// </summary>
    protected override string? CoerceText(string? value)
    {
        // The text it has already (the text presenter's two-way binding writes it back while the change is told), or the
        // value it is setting itself.
        if ((value ?? "") == Value || (_setting is { } setting && (value ?? "") == setting)) return base.CoerceText(value);
        if (_edit is { } edit)
        {
            // The text box's deletion is one set: any other while it is told (an app's binding writing back a value of its
            // own) is an app's value.
            _edit = null;
            var raw = value ?? "";
            // Where the text box leaves the caret: a Backspace's before what it deleted, otherwise where the deletion began.
            var caret = edit.Back && edit.Selection.Start == edit.Selection.End
                ? edit.Selection.Start - (edit.Value.Length - raw.Length)
                : edit.Selection.Start;
            var state = Change(raw, new MaskedInputSelection(caret, caret), edit.Value, edit.Previous, paste: false);
            _afterEdit = state;
            return base.CoerceText(state.Value);
        }

        _propsValue = value ?? "";
        var (next, selection, selectionChanged) = Update(_propsValue);
        // With no mask, react-input-mask leaves the value to the input: the text box's own.
        if (!Masks) return base.CoerceText(value);
        var changed = next != Value;
        if (changed) _afterUpdate = (selection, true);
        else if (selectionChanged) SetSelection(selection);
        return base.CoerceText(next);
    }

    // react-input-mask's onChange for typed text: the text box's own insertion (Avalonia's HandleTextInput: the selection
    // replaced, a line break ending the text, MaxLength) as a browser applies it, then masked.
    private protected override void InsertText(TextInputEventArgs e)
    {
        if (!Masks || !Editable)
        {
            base.InsertText(e);
            return;
        }

        e.Handled = true;
        var input = Sanitize(e.Text);
        if (input.Length == 0) return;
        var before = Value;
        var selection = Selection;
        input = Limit(input, before.Length - (selection.End - selection.Start));
        if (input.Length == 0) return;
        var caret = selection.Start + input.Length;
        var value = before[..selection.Start] + input + before[selection.End..];
        Apply(Change(value, new MaskedInputSelection(caret, caret), before, PreviousSelection, paste: false));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Source == this && e.Key is Key.Back or Key.Delete && Masks && Editable)
        {
            _edit = new KeyEdit(e.Key == Key.Back, Value, Selection, PreviousSelection);
            _afterEdit = null;
            try
            {
                base.OnKeyDown(e);
            }
            finally
            {
                _edit = null;
            }

            if (_afterEdit is { } after)
            {
                _propsValue = Value;
                // The text box has put its caret where its deletion left it: the mask's goes there now.
                _afterEdit = null;
                SetSelection(after.Selection);
                Rerender();
            }

            return;
        }

        base.OnKeyDown(e);
    }

    // base-input.js's clearValue: the input's value set to '' by its native setter, then an input event, which
    // react-input-mask's onChange masks.
    private protected override void ClearValue()
    {
        if (!Masks || !Editable)
        {
            base.ClearValue();
            return;
        }

        Apply(Change("", new MaskedInputSelection(0, 0), Value, PreviousSelection, paste: false));
    }

    // react-input-mask's onPaste: the text pasted where the selection was, read as it reads it (the value before the
    // paste, and the paste's text inserted into it).
    private async void OnPasting(object? sender, RoutedEventArgs e)
    {
        // Its own paste, not a text box's in an enhancer.
        if (e.Source != this || !Masks || !Editable) return;
        e.Handled = true;
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) return;
        string? text;
        try
        {
            text = await clipboard.TryGetTextAsync();
        }
        catch (Exception ex)
        {
            // The clipboard refused, as Avalonia's own paste is refused: nothing pasted, a warning logged.
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, "The clipboard's text couldn't be read: {Exception}", ex);
            return;
        }

        PasteText(text);
    }

    /// <summary>A paste of this text, as react-input-mask's onPaste and the browser's input event after it.</summary>
    internal void PasteText(string? text)
    {
        if (!Masks || !Editable) return;
        var pasted = Limit(Sanitize(text), 0);
        if (pasted.Length == 0) return;
        var before = Value;
        var selection = Selection;
        var caret = selection.Start + pasted.Length;
        var value = before[..selection.Start] + pasted + before[selection.End..];
        Apply(Change(value, new MaskedInputSelection(caret, caret), before, selection, paste: true));
    }

    // A cut: the selection copied, then deleted as a browser's deleteByCut, which react-input-mask's onChange masks.
    private async void OnCutting(object? sender, RoutedEventArgs e)
    {
        if (e.Source != this || !Masks || !Editable) return;
        e.Handled = true;
        var selection = Selection;
        if (selection.Start == selection.End) return;
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard) return;
        try
        {
            await clipboard.SetTextAsync(Value[selection.Start..selection.End]);
        }
        catch (Exception ex)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, "The selection couldn't be copied: {Exception}", ex);
            return;
        }

        CutSelection();
    }

    /// <summary>The selection deleted, as a cut deletes it once copied.</summary>
    internal void CutSelection()
    {
        if (!Masks || !Editable) return;
        var before = Value;
        var selection = Selection;
        if (selection.Start == selection.End) return;
        var value = before[..selection.Start] + before[selection.End..];
        Apply(Change(value, new MaskedInputSelection(selection.Start, selection.Start), before, PreviousSelection, paste: false));
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.Source != this) return;
        if (_heldByMenu is { } menu)
        {
            // Back from its own menu, which a browser's input never loses its focus to.
            menu.Closed -= OnMenuClosed;
            _heldByMenu = null;
            return;
        }

        OnFocus();
        Rerender();
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        var menu = ContextFlyout is PopupFlyoutBase { IsOpen: true } open && open.Target == this ? open : null;
        var intoMenu = menu is not null && e.NewFocusedElement is ILogical logical
            && logical.GetSelfAndLogicalAncestors().Contains(menu.Popup);
        base.OnLostFocus(e);
        if (e.Source != this) return;
        if (intoMenu && _focused)
        {
            // Into its own menu (a phone's cut, copy and paste), where a browser's input keeps its focus: not a blur until
            // the menu closes with the focus elsewhere.
            _heldByMenu = menu;
            menu!.Closed += OnMenuClosed;
            return;
        }

        OnBlur();
        Rerender();
    }

    private void OnMenuClosed(object? sender, EventArgs e)
    {
        if (sender is FlyoutBase menu) menu.Closed -= OnMenuClosed;
        // After the focus the menu gives back, if it does.
        Dispatcher.UIThread.Post(() =>
        {
            if (_heldByMenu is null || IsFocused) return;
            _heldByMenu = null;
            OnBlur();
            Rerender();
        }, DispatcherPriority.Input);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        // react-input-mask's onMouseDown, the input's own: a press while it hasn't focus, and the release that follows.
        if (!_focused && Masks && Editable && !FromOwnControl(e.Source) && TopLevel.GetTopLevel(this) is { } top)
        {
            _mouseDown = (e.Pointer, e.GetPosition(top), e.Timestamp);
        }

        base.OnPointerPressed(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_mouseDown is not { } down || down.Pointer != e.Pointer) return;
        _mouseDown = null;
        if (!_focused || TopLevel.GetTopLevel(this) is not { } top) return;
        // A small, quick press: the caret at the first empty position, wherever the press put it.
        var at = e.GetPosition(top);
        var axisDelta = Math.Max(Math.Abs(at.X - down.At.X), Math.Abs(at.Y - down.At.Y));
        var timeDelta = e.Timestamp - down.Time;
        if ((axisDelta <= QuickMove && timeDelta <= QuickTime) || (axisDelta <= SlowMove && timeDelta <= SlowTime)) SetCursorToEnd();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        // A release that won't come here (a scroller took the drag) is no quick press.
        if (_mouseDown?.Pointer == e.Pointer && e.Pointer.Captured is not null) _mouseDown = null;
    }

    /// <summary>react-input-mask's onFocus.</summary>
    private void OnFocus()
    {
        _focused = true;
        if (!Masks) return;
        var value = Value;
        if (value.Length == 0)
        {
            var emptyValue = InputMask.FormatValue(_options, _options.Prefix);
            var newValue = InputMask.FormatValue(_options, emptyValue);
            var filledLength = InputMask.GetFilledLength(_options, newValue);
            var cursor = InputMask.GetRightEditablePosition(_options, filledLength);
            MaskedInputSelection? selection = cursor is { } c ? new MaskedInputSelection(c, c) : null;
            if (BeforeMaskedValueChange is { } before)
            {
                var modified = Asked(before(new MaskedInputState(newValue, selection), new MaskedInputState(value, null), null, Config));
                newValue = modified.Value;
                selection = modified.Selection;
            }

            if (newValue != Value) Changed(newValue);
            SetSelection(selection);
        }
        else if (InputMask.GetFilledLength(_options, value) < _options.Mask!.Length)
        {
            SetCursorToEnd();
        }

        RunSaveSelectionLoop();
    }

    /// <summary>react-input-mask's onBlur.</summary>
    private void OnBlur()
    {
        StopSaveSelectionLoop();
        _focused = false;
        var value = Value;
        if (!Masks || AlwaysShowMask || !InputMask.IsEmpty(_options, value)) return;
        var newValue = "";
        if (BeforeMaskedValueChange is { } before)
        {
            newValue = Asked(before(new MaskedInputState("", null), new MaskedInputState(value, PreviousSelection), null, Config)).Value;
        }

        if (newValue != Value) Changed(newValue);
    }

    /// <summary>A value of the mask's own, given to the input and to Base Web's onChange, which the app's value follows.</summary>
    private void Changed(string value)
    {
        SetInputValue(value);
        _propsValue = Value;
    }

    /// <summary>
    /// react-input-mask's onChange: what the mask makes of the browser's change (<paramref name="value"/> and
    /// <paramref name="selection"/>, from <paramref name="previousValue"/> and <paramref name="previousSelection"/>), and
    /// what <see cref="BeforeMaskedValueChange"/> makes of that.
    /// </summary>
    private MaskedInputState Change(string value, MaskedInputSelection selection, string previousValue,
        MaskedInputSelection? previousSelection, bool paste)
    {
        // Autofill replaces the whole value: the old one is ignored (a paste reads its own).
        if (!paste && IsInputAutofilled(value, selection, previousValue, previousSelection))
        {
            previousValue = InputMask.FormatValue(_options, "");
            previousSelection = new MaskedInputSelection(0, 0);
        }

        var previous = previousSelection ?? Selection;
        var (newValue, entered, cursor) = InputMask.ProcessChange(_options, value, selection, previousValue, previous);
        var state = new MaskedInputState(newValue, new MaskedInputSelection(cursor, cursor));
        if (BeforeMaskedValueChange is { } before)
        {
            state = Asked(before(state, new MaskedInputState(previousValue, previous), entered, Config));
        }

        return state;
    }

    /// <summary>
    /// react-input-mask's isInputAutofilled, but for the browser's <c>:-webkit-autofill</c>, which Avalonia has none of: a
    /// change while it hasn't focus, or one that moved the caret to the end where the selection before couldn't.
    /// </summary>
    private bool IsInputAutofilled(string value, MaskedInputSelection selection, string previousValue, MaskedInputSelection? previousSelection)
    {
        if (!_focused) return true;
        return previousSelection is { } p && p.End < previousValue.Length && selection.End == value.Length;
    }

    /// <summary>The rest of onChange: the value given to the input, the selection set, and the controlled render after.</summary>
    private void Apply(MaskedInputState state)
    {
        SetInputValue(state.Value);
        _propsValue = Value;
        SetSelection(state.Selection);
        Rerender();
    }

    /// <summary>The render after a state was set (Base Web's controlled value, BaseInput's focus): componentDidUpdate.</summary>
    private void Rerender()
    {
        var (value, selection, selectionChanged) = Update(_propsValue);
        var valueChanged = value != Value;
        if (valueChanged) SetInputValue(value);
        if (selectionChanged || valueChanged) SetSelection(selection);
    }

    /// <summary>
    /// react-input-mask's componentDidUpdate, for this <c>value</c> (<paramref name="propsValue"/>): the value the input is
    /// given, the selection, and whether the selection changed.
    /// </summary>
    private (string Value, MaskedInputSelection? Selection, bool SelectionChanged) Update(string propsValue)
    {
        var previousSelection = PreviousSelection;
        var showEmpty = AlwaysShowMask || _focused;
        var newValue = propsValue;
        int? cursor = previousSelection?.Start;
        var previous = _options;
        _options = Parse();
        if (_options.Mask is null)
        {
            if (previous.Mask is not null) StopSaveSelectionLoop();
            return (newValue, null, false);
        }

        if (previous.Mask is null && _focused) RunSaveSelectionLoop();
        var maskChanged = _options.Mask != previous.Mask;
        if (maskChanged || newValue.Length > 0 || showEmpty) newValue = InputMask.FormatValue(_options, newValue);
        if (maskChanged)
        {
            var filledLength = InputMask.GetFilledLength(_options, newValue);
            if (cursor is null || filledLength < cursor)
            {
                cursor = InputMask.IsFilled(_options, newValue) ? filledLength : InputMask.GetRightEditablePosition(_options, filledLength);
            }
        }

        if (InputMask.IsEmpty(_options, newValue) && !showEmpty && propsValue.Length == 0) newValue = "";
        MaskedInputSelection? selection = cursor is { } c ? new MaskedInputSelection(c, c) : null;
        if (BeforeMaskedValueChange is { } before)
        {
            var modified = Asked(before(new MaskedInputState(newValue, selection), new MaskedInputState(Value, previousSelection), null, Config));
            newValue = modified.Value;
            selection = modified.Selection;
        }

        var selectionChanged = selection is { } s && previousSelection != s;
        return (newValue, selection, selectionChanged);
    }

    private void SetCursorToEnd()
    {
        var filledLength = InputMask.GetFilledLength(_options, Value);
        if (InputMask.GetRightEditablePosition(_options, filledLength) is { } pos) SetSelection(new MaskedInputSelection(pos, pos));
    }

    /// <summary>
    /// react-input-mask's setInputValue: the input's value, set as a script sets it, which puts the caret at its end when it
    /// changes (the HTML standard's value setter).
    /// </summary>
    private void SetInputValue(string value)
    {
        if (value == Value) return;
        var outer = _setting;
        _setting = value;
        try
        {
            SetCurrentValue(TextProperty, value);
        }
        finally
        {
            _setting = outer;
        }

        SetSelectionRaw(value.Length, value.Length);
    }

    /// <summary>
    /// react-input-mask's setSelection: only while it has focus, at once and again a frame later (its <c>defer</c>, for the
    /// browsers that move the caret after an input event, as Android's soft keyboard moves Avalonia's), the later one
    /// replaced by the next. A missing selection is the start (an input's selectionStart set to null).
    /// </summary>
    private void SetSelection(MaskedInputSelection? selection)
    {
        if (!_focused) return;
        // Saved as given, a reversed one too (react-input-mask's previousSelection, its length Math.abs(end - start)); the
        // input's own is clamped, start never past end.
        var start = selection?.Start ?? 0;
        var end = selection?.End ?? 0;
        SetSelectionRaw(start, end);
        _saved = new MaskedInputSelection(start, end);
        var id = ++_selectionDefer;
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ =>
        {
            if (id == _selectionDefer && _focused) SetSelectionRaw(start, end);
        });
    }

    /// <summary>An input's selectionStart, then selectionEnd: clamped to the value, the start never past the end.</summary>
    private void SetSelectionRaw(int start, int end)
    {
        var length = Value.Length;
        start = Math.Clamp(start, 0, length);
        end = Math.Clamp(end, 0, length);
        start = Math.Min(start, end);
        SetCurrentValue(CaretIndexProperty, end);
        SetCurrentValue(SelectionStartProperty, start);
        SetCurrentValue(SelectionEndProperty, end);
    }

    /// <summary>Avalonia's text box's own cleaning of inserted text: a line break ends it, DEL is dropped.</summary>
    private string Sanitize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (!AcceptsReturn)
        {
            // Avalonia's text box cuts at its first break character (Codepoint.IsBreakChar).
            for (var i = 0; i < text.Length; i++)
            {
                if (new Codepoint(text[i]).IsBreakChar)
                {
                    text = text[..i];
                    break;
                }
            }
        }

        return text.Replace("\u007f", "");
    }

    /// <summary>The text box's MaxLength, as it limits an insertion into a text of this length.</summary>
    private string Limit(string input, int keptLength)
    {
        if (MaxLength <= 0) return input;
        var over = input.Length + keptLength - MaxLength;
        return over > 0 ? input[..Math.Max(0, input.Length - over)] : input;
    }

    /// <summary>Whether a pointer event comes from a control of its own in the template (the clear icon, an enhancer's).</summary>
    private bool FromOwnControl(object? source)
    {
        for (var v = source as Visual; v is not null && v != this; v = v.GetVisualParent())
        {
            if (v is InputElement { Focusable: true }) return true;
        }

        return false;
    }
}
