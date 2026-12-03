using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Metered.Controls;

/// <summary>
/// Base Web's <c>PhoneInput</c> and <c>StatefulPhoneInput</c> (baseui 18.2.0, <c>phone-input/phone-input.js</c>,
/// <c>phone-input-lite.js</c>, <c>stateful-phone-input-container.js</c>) in one: a country picker, Metered's
/// <see cref="Select"/> as Base Web's <c>CountryPicker</c> gives its <c>SingleSelect</c>, and Metered's <see cref="Input"/> with
/// the country's dial code in its <c>Before</c>.
/// </summary>
/// <remarks>
/// <para>Controlled and stateful are one, as Select's are: <see cref="Country"/> and <see cref="Text"/> are set by the phone
/// input as StatefulPhoneInputContainer sets them, whatever bound them, through <see cref="StateReducer"/>;
/// <see cref="CountryChange"/> and <see cref="TextChange"/> are <c>onCountryChange</c> and <c>onTextChange</c>, raised first.
/// <see cref="Countries"/> is PhoneInputLite's <c>countries</c>, all of Base Web's by default.</para>
/// <para>Parts, by Base Web's names: <c>Root</c>, <c>CountrySelect</c> and <c>Input</c> (the template's), <c>FlagContainer</c> (the
/// value's and each option's), <c>CountrySelectDropdownFlagColumn</c>, <c>CountrySelectDropdownNameColumn</c> and
/// <c>CountrySelectDropdownDialcodeColumn</c> (each option's, which it makes); and <c>DialCode</c>, <c>CountrySelectDropdown</c> and
/// <c>CountrySelectDropdownListItem</c>, which are the input's <c>Before</c> and the select's <c>Dropdown</c> and
/// <c>DropdownListItem</c>, and go to them as their overrides, as Base Web gives them. An app's <c>Input</c> and
/// <c>CountrySelect</c> overrides may hold the input's and the select's own <c>Overrides</c> in their props; those are merged
/// over the phone input's, as Base Web's <c>mergeOverrides</c> merges them. Base Web's <c>CountrySelectContainer</c> is only
/// its deprecated CountrySelect's: the phone input renders none.</para>
/// <para>The input's soft keyboard is the phone's keypad, Base Web's <c>inputMode="tel"</c>: Avalonia's
/// <see cref="TextInputContentType.Digits"/>.</para>
/// </remarks>
[TemplatePart(RootPart, typeof(Control))]
[TemplatePart(CountrySelectPart, typeof(Select))]
[TemplatePart(InputPart, typeof(Input))]
public class PhoneInput : TemplatedControl
{
    public const string RootPart = "Root";
    public const string CountrySelectPart = "CountrySelect";
    public const string InputPart = "Input";
    public const string DialCodePart = "DialCode";
    public const string FlagContainerPart = "FlagContainer";
    public const string CountrySelectDropdownPart = "CountrySelectDropdown";
    public const string CountrySelectDropdownListItemPart = "CountrySelectDropdownListItem";
    public const string CountrySelectDropdownFlagColumnPart = "CountrySelectDropdownFlagColumn";
    public const string CountrySelectDropdownNameColumnPart = "CountrySelectDropdownNameColumn";
    public const string CountrySelectDropdownDialcodeColumnPart = "CountrySelectDropdownDialcodeColumn";

    /// <summary>Base Web's <c>aria-label</c> default (<c>default-props.js</c>), the input's name.</summary>
    public const string AriaLabelDefault = "Please enter a phone number without the country dial code.";

    /// <summary>The country picker's <c>aria-label</c> (<c>base-country-picker.js</c>).</summary>
    public const string CountrySelectLabel = "Select country";

    /// <summary>Base Web's <c>DEFAULT_MAX_DROPDOWN_HEIGHT</c> and <c>DEFAULT_MAX_DROPDOWN_WIDTH</c> (<c>constants.js</c>).</summary>
    public const string MaxDropdownHeightDefault = "400px", MaxDropdownWidthDefault = "400px";

    private static readonly string[] PartNames =
    [
        RootPart, CountrySelectPart, InputPart, FlagContainerPart, CountrySelectDropdownFlagColumnPart, CountrySelectDropdownNameColumnPart,
        CountrySelectDropdownDialcodeColumnPart,
    ];

    public static readonly StyledProperty<PhoneInputCountry> CountryProperty =
        AvaloniaProperty.Register<PhoneInput, PhoneInputCountry>(nameof(Country), PhoneInputCountries.UnitedStates, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> TextProperty =
        AvaloniaProperty.Register<PhoneInput, string>(nameof(Text), "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<IEnumerable<PhoneInputCountry>?> CountriesProperty =
        AvaloniaProperty.Register<PhoneInput, IEnumerable<PhoneInputCountry>?>(nameof(Countries));

    public static readonly StyledProperty<InputSize> SizeProperty =
        AvaloniaProperty.Register<PhoneInput, InputSize>(nameof(Size), InputSize.Default);

    public static readonly StyledProperty<bool> ErrorProperty = AvaloniaProperty.Register<PhoneInput, bool>(nameof(Error));
    public static readonly StyledProperty<bool> PositiveProperty = AvaloniaProperty.Register<PhoneInput, bool>(nameof(Positive));
    public static readonly StyledProperty<bool> RequiredProperty = AvaloniaProperty.Register<PhoneInput, bool>(nameof(Required));
    public static readonly StyledProperty<bool> ClearableProperty = AvaloniaProperty.Register<PhoneInput, bool>(nameof(Clearable), true);
    public static readonly StyledProperty<string?> PlaceholderProperty = AvaloniaProperty.Register<PhoneInput, string?>(nameof(Placeholder));

    public static readonly StyledProperty<string> MaxDropdownHeightProperty =
        AvaloniaProperty.Register<PhoneInput, string>(nameof(MaxDropdownHeight), MaxDropdownHeightDefault);

    public static readonly StyledProperty<string> MaxDropdownWidthProperty =
        AvaloniaProperty.Register<PhoneInput, string>(nameof(MaxDropdownWidth), MaxDropdownWidthDefault);

    public static readonly StyledProperty<Func<string, string>?> MapIsoToLabelProperty =
        AvaloniaProperty.Register<PhoneInput, Func<string, string>?>(nameof(MapIsoToLabel));

    public static readonly StyledProperty<Func<PhoneInputStateChangeType, PhoneInputState, PhoneInputState, PhoneInputState>?> StateReducerProperty =
        AvaloniaProperty.Register<PhoneInput, Func<PhoneInputStateChangeType, PhoneInputState, PhoneInputState, PhoneInputState>?>(nameof(StateReducer));

    public static readonly StyledProperty<OverrideCollection?> OverridesProperty =
        AvaloniaProperty.Register<PhoneInput, OverrideCollection?>(nameof(Overrides));

    public static readonly RoutedEvent<SelectChangeEventArgs> CountryChangeEvent =
        RoutedEvent.Register<PhoneInput, SelectChangeEventArgs>(nameof(CountryChange), RoutingStrategies.Bubble);

    public static readonly RoutedEvent<PhoneInputTextChangeEventArgs> TextChangeEvent =
        RoutedEvent.Register<PhoneInput, PhoneInputTextChangeEventArgs>(nameof(TextChange), RoutingStrategies.Bubble);

    private readonly Parts _parts;
    // The value's flag: one at a time, made again when a new template's presenter would take it from an old one.
    private PhoneInputFlagContainer _valueFlag = new();

    // The dropdown's rows, by option (the object itself, as Select keys its option contents), in the order made, while it is
    // open; and the parts' element lists, grown a row at a time.
    private readonly Dictionary<object, Row> _rows = new(ReferenceEqualityComparer.Instance);
    private readonly List<StyledElement> _flagColumns = [], _names = [], _dialcodes = [], _rowFlags = [];
    private INotifyCollectionChanged? _watchedCountries;
    private double _windowWidth = double.NaN;
    private List<PhoneInputCountry>? _options;
    private readonly ControlTheme _menuProps;
    private Select? _select;
    private Input? _input;
    private OverrideCollection? _watched;
    private bool _resetScrollIndex;
    private bool _syncing;
    private (string Width, double Window, ControlTheme Theme)? _containerStyle;
    private TopLevel? _top;

    public PhoneInput()
    {
        _parts = new Parts(this, "PhoneInput", PartNames);
        _valueFlag.SetSize(Size);
        // base-country-picker.js's StatefulMenu override: after the input changes, the next state the menu makes has its
        // highlight at the first option.
        _menuProps = new ControlTheme(typeof(Menu))
        {
            Setters = { new Setter(Menu.StateReducerProperty, (Func<MenuStateChangeType, MenuState, MenuState, MenuState>)ReduceMenu) },
        };
    }

    /// <summary>Base Web's <c>country</c>: the country chosen, the United States by default. Set by the phone input (StatefulPhoneInput's).</summary>
    public PhoneInputCountry Country { get => GetValue(CountryProperty); set => SetValue(CountryProperty, value); }

    /// <summary>Base Web's <c>text</c>: the number typed, without the dial code. Set by the phone input (StatefulPhoneInput's).</summary>
    public string Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }

    /// <summary>PhoneInputLite's <c>countries</c>: the countries the picker lists, in order; null is all of Base Web's (<see cref="PhoneInputCountries.All"/>).</summary>
    public IEnumerable<PhoneInputCountry>? Countries { get => GetValue(CountriesProperty); set => SetValue(CountriesProperty, value); }

    /// <summary>Base Web's <c>size</c>, the input's and the select's.</summary>
    public InputSize Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>Base Web's <c>error</c>, the input's and the select's.</summary>
    public bool Error { get => GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }

    /// <summary>Base Web's <c>positive</c>, the input's and the select's.</summary>
    public bool Positive { get => GetValue(PositiveProperty); set => SetValue(PositiveProperty, value); }

    /// <summary>Base Web's <c>required</c>: PhoneInputLite gives it the country picker only, not the input.</summary>
    public bool Required { get => GetValue(RequiredProperty); set => SetValue(RequiredProperty, value); }

    /// <summary>Base Web's <c>clearable</c>: the input's clear icon. True by default.</summary>
    public bool Clearable { get => GetValue(ClearableProperty); set => SetValue(ClearableProperty, value); }

    /// <summary>Base Web's <c>placeholder</c>, the input's.</summary>
    public string? Placeholder { get => GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    /// <summary>Base Web's <c>maxDropdownHeight</c>, a CSS length (the select's): <c>400px</c> by default.</summary>
    public string MaxDropdownHeight { get => GetValue(MaxDropdownHeightProperty); set => SetValue(MaxDropdownHeightProperty, value); }

    /// <summary>Base Web's <c>maxDropdownWidth</c>, a CSS length in pixels: the dropdown's width, at most the window's less 10. <c>400px</c> by default.</summary>
    public string MaxDropdownWidth { get => GetValue(MaxDropdownWidthProperty); set => SetValue(MaxDropdownWidthProperty, value); }

    /// <summary>Base Web's <c>mapIsoToLabel</c>: an option's name from its ISO code, in place of its label (the filter still reads the label).</summary>
    public Func<string, string>? MapIsoToLabel { get => GetValue(MapIsoToLabelProperty); set => SetValue(MapIsoToLabelProperty, value); }

    /// <summary>StatefulPhoneInput's <c>stateReducer</c>: (type, the next state, the current) to the state kept. Null keeps the next.</summary>
    public Func<PhoneInputStateChangeType, PhoneInputState, PhoneInputState, PhoneInputState>? StateReducer
    {
        get => GetValue(StateReducerProperty);
        set => SetValue(StateReducerProperty, value);
    }

    /// <summary>Base Web's <c>overrides</c>, by part (the class remarks list them).</summary>
    public OverrideCollection? Overrides { get => GetValue(OverridesProperty); set => SetValue(OverridesProperty, value); }

    /// <summary>Base Web's <c>onCountryChange</c>: the select's change, its option the country chosen.</summary>
    public event EventHandler<SelectChangeEventArgs>? CountryChange { add => AddHandler(CountryChangeEvent, value); remove => RemoveHandler(CountryChangeEvent, value); }

    /// <summary>Base Web's <c>onTextChange</c>: the input's text changed.</summary>
    public event EventHandler<PhoneInputTextChangeEventArgs>? TextChange { add => AddHandler(TextChangeEvent, value); remove => RemoveHandler(TextChangeEvent, value); }

    internal StyledElement? Part(string name) => _parts[name];

    internal IReadOnlyList<StyledElement> Elements(string name) => _parts.All(name);

    internal Select? CountrySelect => _select;

    internal Input? PhoneTextInput => _input;

    internal PhoneInputFlagContainer ValueFlag => _valueFlag;

    internal int RowCount => _rows.Count;

    protected override Type StyleKeyOverride => typeof(PhoneInput);

    /// <summary>
    /// To UI Automation the phone input is raw, as Base Web's root, a <c>div</c> with no role, is no node of a page's
    /// accessibility tree: the picker and the input are the controls, the input named as Base Web's <c>aria-label</c> names it.
    /// </summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new PhoneInputAutomationPeer(this);

    private sealed class PhoneInputAutomationPeer(PhoneInput owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        protected override bool IsControlElementCore() => false;

        protected override bool IsContentElementCore() => false;

        // Its name is the input's: said once.
        protected override string? GetNameCore() => null;
    }

    // ---- The template ----

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        Unhook();
        _parts.Attach(e.NameScope);
        _select = e.NameScope.Find<Select>(CountrySelectPart);
        _input = e.NameScope.Find<Input>(InputPart);
        ClearRows();
        if (_select is not null)
        {
            _select.Change += OnSelectChange;
            _select.InputChange += OnSelectInputChange;
            _select.PropertyChanged += OnSelectPropertyChanged;
            _select.SetValue(Select.GetOptionLabelProperty, (Func<object, SelectOptionState, object?>)OptionLabel, BindingPriority.Template);
            _select.SetValue(Select.GetValueLabelProperty, (Func<object, object?>)ValueLabel, BindingPriority.Template);
        }

        if (_input is not null) _input.PropertyChanged += OnInputPropertyChanged;
        ApplyOverrides();
        Push();
        PlaceFlags();
    }

    private void Unhook()
    {
        if (_select is not null)
        {
            _select.Change -= OnSelectChange;
            _select.InputChange -= OnSelectInputChange;
            _select.PropertyChanged -= OnSelectPropertyChanged;
        }

        if (_input is not null) _input.PropertyChanged -= OnInputPropertyChanged;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        if (_top is not null) _top.PropertyChanged += OnTopChanged;
        ApplyOverrides();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_top is not null) _top.PropertyChanged -= OnTopChanged;
        _top = null;
    }

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Watch();
        WatchCountries();
    }

    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        Unwatch();
        WatchCountries();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == OverridesProperty)
        {
            Watch();
            ApplyOverrides();
        }
        else if (p == MaxDropdownWidthProperty) ApplyOverrides();
        else if (p == SizeProperty)
        {
            _valueFlag.SetSize(Size);
            Push();
        }
        else if (p == CountriesProperty)
        {
            WatchCountries();
            _options = null;
            Push();
        }
        else if (p == MapIsoToLabelProperty)
        {
            foreach (var row in _rows.Values) row.Name.Content = NameOf(row.Country);
            // A new label function, so the select labels its options again: their names and type-ahead text the new ones.
            _select?.SetValue(Select.GetOptionLabelProperty, (Func<object, SelectOptionState, object?>)((o, st) => OptionLabel(o, st)), BindingPriority.Template);
        }
        else if (p == CountryProperty || p == TextProperty || p == ErrorProperty || p == PositiveProperty
            || p == RequiredProperty || p == ClearableProperty || p == PlaceholderProperty || p == MaxDropdownHeightProperty
            || p == AutomationProperties.NameProperty || p == AutomationProperties.LabeledByProperty || p == AutomationProperties.HelpTextProperty)
        {
            Push();
        }
    }

    private void OnTopChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // calc(100vw - 10px) follows the window's width, and only its width.
        if (e.Property == TopLevel.ClientSizeProperty && _top is not null && _top.ClientSize.Width != _windowWidth) ApplyOverrides();
    }

    private void WatchCountries()
    {
        if (_watchedCountries is not null) _watchedCountries.CollectionChanged -= OnCountriesChanged;
        _watchedCountries = ((ILogical)this).IsAttachedToLogicalTree ? Countries as INotifyCollectionChanged : null;
        if (_watchedCountries is not null) _watchedCountries.CollectionChanged += OnCountriesChanged;
    }

    // The picker lists the countries as they are now, as Lite renders its select again with them.
    private void OnCountriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _options = null;
        Push();
    }

    /// <summary>
    /// Its props given to the select and the input, as phone-input-lite.js and base-country-picker.js give them: at the
    /// template's priority, so an app's <c>CountrySelect</c> or <c>Input</c> override's props win, as Base Web spreads them after.
    /// </summary>
    private void Push()
    {
        var country = Country ?? PhoneInputCountries.UnitedStates;
        _valueFlag.Iso = country.Id;
        if (_select is { } s)
        {
            // The options copied once, when the countries or their collection change, not on each keystroke.
            if (_options is null || !ReferenceEquals(s.Options, _options))
            {
                _options ??= [.. Countries ?? PhoneInputCountries.All];
                s.SetValue(Select.OptionsProperty, _options, BindingPriority.Template);
            }

            if (s.Value is not [PhoneInputCountry v] || v != country) s.SetValue(Select.ValueProperty, new object[] { country }, BindingPriority.Template);
            s.SetValue(Select.ClearableProperty, false, BindingPriority.Template);
            s.SetValue(Select.SizeProperty, ToSelect(Size), BindingPriority.Template);
            s.SetValue(Select.ErrorProperty, Error, BindingPriority.Template);
            s.SetValue(Select.PositiveProperty, Positive, BindingPriority.Template);
            s.SetValue(Select.RequiredProperty, Required, BindingPriority.Template);
            s.SetValue(Select.MaxDropdownHeightProperty, MaxDropdownHeight, BindingPriority.Template);
            s.SetValue(AutomationProperties.NameProperty, CountrySelectLabel, BindingPriority.Template);
        }

        if (_input is { } i)
        {
            _syncing = true;
            try
            {
                if (i.Text != Text) i.Text = Text;
            }
            finally
            {
                _syncing = false;
            }

            i.SetValue(TextBox.InnerLeftContentProperty, country.DialCode, BindingPriority.Template);
            i.SetValue(BaseInput.SizeProperty, Size, BindingPriority.Template);
            i.SetValue(BaseInput.ErrorProperty, Error, BindingPriority.Template);
            i.SetValue(BaseInput.PositiveProperty, Positive, BindingPriority.Template);
            i.SetValue(BaseInput.ClearableProperty, Clearable, BindingPriority.Template);
            i.SetValue(TextBox.PlaceholderTextProperty, Placeholder, BindingPriority.Template);
            i.SetValue(AutomationProperties.NameProperty, AutomationProperties.GetName(this) is { Length: > 0 } name ? name : AriaLabelDefault, BindingPriority.Template);
            i.SetValue(AutomationProperties.LabeledByProperty, AutomationProperties.GetLabeledBy(this), BindingPriority.Template);
            i.SetValue(AutomationProperties.HelpTextProperty, AutomationProperties.GetHelpText(this), BindingPriority.Template);
            // inputMode="tel": the phone's keypad.
            i.SetValue(TextInputOptions.ContentTypeProperty, TextInputContentType.Digits, BindingPriority.Template);
        }
    }

    private static SelectSize ToSelect(InputSize size) => size switch
    {
        InputSize.Mini => SelectSize.Mini,
        InputSize.Compact => SelectSize.Compact,
        InputSize.Large => SelectSize.Large,
        _ => SelectSize.Default,
    };

    // ---- The state: stateful-phone-input-container.js ----

    private PhoneInputState Current => new(Country ?? PhoneInputCountries.UnitedStates, Text ?? "");

    private void SetState(PhoneInputStateChangeType type, PhoneInputState next)
    {
        var kept = StateReducer is { } reducer ? reducer(type, next, Current) : next;
        SetCurrentValue(CountryProperty, kept.Country);
        SetCurrentValue(TextProperty, kept.Text);
        // React renders the controlled select and input again with the state kept.
        Push();
    }

    private void OnSelectChange(object? sender, SelectChangeEventArgs e)
    {
        e.Handled = true;
        RaiseEvent(new SelectChangeEventArgs(CountryChangeEvent, this, e.Value, e.Option, e.Type));
        // onCountryChange: the state's country COUNTRIES[option.id], when the option has an id.
        if (e.Option is PhoneInputCountry { Id: { Length: > 0 } id } chosen)
        {
            SetState(PhoneInputStateChangeType.CountryChange, Current with { Country = PhoneInputCountries.Get(id) ?? chosen });
        }
        else Push();
    }

    /// <summary>
    /// The select is controlled, as PhoneInputLite gives it <c>value={[country]}</c>: StatefulSelect's value, which it keeps
    /// after its change, is held to the country the reducer kept.
    /// </summary>
    private void OnSelectPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Select.ValueProperty && _select is { Value: var v } && (v is not [PhoneInputCountry c] || c != (Country ?? PhoneInputCountries.UnitedStates))) Push();
    }

    private void OnSelectInputChange(object? sender, SelectInputChangeEventArgs e)
    {
        // base-country-picker.js's onInputChange: setResetScrollIndex(true).
        _resetScrollIndex = true;
    }

    private MenuState ReduceMenu(MenuStateChangeType type, MenuState next, MenuState current)
    {
        var reset = _resetScrollIndex;
        _resetScrollIndex = false;
        return reset ? next with { HighlightedIndex = 0 } : next;
    }

    private void OnInputPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != TextBox.TextProperty || _syncing || _input is null) return;
        var text = _input.Text ?? "";
        if (text == (Text ?? "")) return;
        RaiseEvent(new PhoneInputTextChangeEventArgs(TextChangeEvent, this, text));
        SetState(PhoneInputStateChangeType.TextChange, Current with { Text = text });
    }

    // ---- The labels: base-country-picker.js's getValueLabel and getOptionLabel ----

    /// <summary>An option's content: its flag column, name column and dial code column, made once for the dropdown that shows it.</summary>
    private object? OptionLabel(object option, SelectOptionState state)
    {
        if (option is not PhoneInputCountry country) return option.ToString();
        // A row is made once for the dropdown that shows it, and let go when it closes; the next opening's dropdown is new.
        if (_rows.TryGetValue(option, out var row) && (row.Panel.GetVisualParent() is null || row.Panel.IsAttachedToVisualTree())) return row.Panel;
        if (row is not null) Forget(row);
        row = new Row(country, NameOf(country));
        row.Panel.DetachedFromVisualTree += OnRowDetached;
        _rows[option] = row;
        _rowFlags.Add(row.Flag);
        _flagColumns.Add(row.FlagColumn);
        _names.Add(row.Name);
        _dialcodes.Add(row.Dialcode);
        PlaceFlags();
        return row.Panel;
    }

    /// <summary>The value's label: its flag, made again if a presenter no longer shown still holds it (a new template's).</summary>
    private object? ValueLabel(object option)
    {
        if (_valueFlag.GetVisualParent() is { } parent && !parent.IsAttachedToVisualTree())
        {
            var old = _valueFlag;
            _valueFlag = new PhoneInputFlagContainer { Iso = old.Iso };
            _valueFlag.SetSize(Size);
            PlaceFlags();
        }

        return _valueFlag;
    }

    // The closed dropdown's menu leaves the tree (after its exit): its rows let go.
    private void OnRowDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_select is not { IsOpen: true }) ClearRows();
    }

    private void Forget(Row row)
    {
        row.Panel.DetachedFromVisualTree -= OnRowDetached;
        _rowFlags.Remove(row.Flag);
        _flagColumns.Remove(row.FlagColumn);
        _names.Remove(row.Name);
        _dialcodes.Remove(row.Dialcode);
    }

    /// <summary>The dropdown gone: its rows let go, and their themes and overrides with them.</summary>
    private void ClearRows()
    {
        if (_rows.Count == 0) return;
        foreach (var row in _rows.Values) row.Panel.DetachedFromVisualTree -= OnRowDetached;
        _rows.Clear();
        _rowFlags.Clear();
        _flagColumns.Clear();
        _names.Clear();
        _dialcodes.Clear();
        PlaceFlags();
    }

    private string NameOf(PhoneInputCountry country) => MapIsoToLabel is { } map ? map(country.Id) : country.Label;

    // Parts.Place themes only the elements new to it: a row added costs its own four elements.
    private void PlaceFlags() => _parts.Place(
        (FlagContainerPart, [_valueFlag, .. _rowFlags]),
        (CountrySelectDropdownFlagColumnPart, _flagColumns),
        (CountrySelectDropdownNameColumnPart, _names),
        (CountrySelectDropdownDialcodeColumnPart, _dialcodes));

    /// <summary>
    /// An option's label, getOptionLabel's fragment in the list item's flex row: the flag column round the flag, the name
    /// column, the dial code column (its margin-left auto: at the row's end).
    /// </summary>
    private sealed class Row
    {
        public Row(PhoneInputCountry country, string name)
        {
            Country = country;
            Flag = new PhoneInputFlagContainer { Iso = country.Id };
            FlagColumn = new ContentPresenter { Content = Flag };
            Name = new ContentPresenter { Content = name };
            Dialcode = new ContentPresenter { Content = country.DialCode };
            Grid.SetColumn(Name, 1);
            Grid.SetColumn(Dialcode, 2);
            Panel = new OptionRow(this) { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { FlagColumn, Name, Dialcode } };
        }

        public PhoneInputCountry Country { get; }
        public PhoneInputFlagContainer Flag { get; }
        public ContentPresenter FlagColumn { get; }
        public ContentPresenter Name { get; }
        public ContentPresenter Dialcode { get; }
        public Grid Panel { get; }
    }

    /// <summary>A row's panel: its text, for UI Automation and the option's name, the flag, the name and the dial code.</summary>
    private sealed class OptionRow(Row row) : Grid
    {
        public override string ToString() =>
            string.Join(" ", new[] { row.Flag.Emoji, row.Name.Content?.ToString(), row.Country.DialCode }.Where(s => !string.IsNullOrEmpty(s)));
    }

    // ---- Overrides ----

    private void Watch()
    {
        Unwatch();
        if (!((ILogical)this).IsAttachedToLogicalTree || Overrides is not { } o) return;
        _watched = o;
        o.CollectionChanged += OnOverridesChanged;
    }

    private void Unwatch()
    {
        if (_watched is not null) _watched.CollectionChanged -= OnOverridesChanged;
        _watched = null;
    }

    private void OnOverridesChanged(object? sender, NotifyCollectionChangedEventArgs e) => ApplyOverrides();

    private Override? Find(string part) => Overrides?.FirstOrDefault(o => o.Part == part);

    private ControlTheme? PartTheme(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var v) && v is ControlTheme t ? t : null;

    /// <summary>
    /// Its own parts' overrides (country-picker.js's FlagContainer style under an app's), the input's (phone-input-lite.js's
    /// Input style and its Before, the dial code, under an app's nested ones) and the select's (base-country-picker.js's and
    /// country-picker.js's, an app's CountrySelectDropdown and CountrySelectDropdownListItem, under an app's nested ones).
    /// </summary>
    private void ApplyOverrides()
    {
        var own = new OverrideCollection();
        foreach (var o in Overrides ?? [])
        {
            if (o.Part is FlagContainerPart or DialCodePart or CountrySelectDropdownPart or CountrySelectDropdownListItemPart) continue;
            own.Add(o);
        }

        var flag = Find(FlagContainerPart);
        own.Add(new Override { Part = FlagContainerPart, Component = flag?.Component, Style = Both(PartTheme("PhoneInput.FlagContainer"), flag?.Style), Props = flag?.Props });
        _parts.SetOverrides(own);

        if (_input is not null)
        {
            var dial = Find(DialCodePart);
            var mine = new[]
            {
                new Override { Part = BaseInput.InputPart, Style = PartTheme("PhoneInput.Input.Input") },
                new Override { Part = BaseInput.BeforePart, Component = dial?.Component ?? PartTheme("PhoneInput.StyledDialCode"), Style = Both(PartTheme("PhoneInput.DialCode"), dial?.Style), Props = dial?.Props },
            };
            _input.SetValue(BaseInput.OverridesProperty, Merge(mine, Nested(Find(InputPart), BaseInput.OverridesProperty)));
        }

        if (_select is not null)
        {
            var dropdown = Find(CountrySelectDropdownPart);
            var item = Find(CountrySelectDropdownListItemPart);
            var mine = new[]
            {
                new Override { Part = Select.RootPart, Style = PartTheme("PhoneInput.CountrySelect.Root") },
                new Override { Part = Select.ControlContainerPart, Style = PartTheme("PhoneInput.CountrySelect.ControlContainer") },
                new Override { Part = Select.InputPart, Style = PartTheme("PhoneInput.CountrySelect.Input") },
                new Override { Part = Select.IconsContainerPart, Style = PartTheme("PhoneInput.CountrySelect.IconsContainer") },
                new Override { Part = Select.SingleValuePart, Style = PartTheme("PhoneInput.CountrySelect.SingleValue") },
                new Override { Part = Select.StatefulMenuPart, Props = _menuProps },
                new Override { Part = Select.DropdownContainerPart, Style = ContainerStyle() },
                new Override { Part = Select.DropdownPart, Component = dropdown?.Component, Style = dropdown?.Style, Props = dropdown?.Props },
                new Override { Part = Select.DropdownListItemPart, Component = item?.Component, Style = Both(PartTheme("PhoneInput.CountrySelect.DropdownListItem"), item?.Style), Props = item?.Props },
                new Override { Part = Select.OptionContentPart, Component = PartTheme("PhoneInput.CountrySelect.OptionContent") },
                new Override { Part = Select.PopoverPart, Props = PopoverProps },
            };
            _select.SetValue(Select.OverridesProperty, Merge(mine, Nested(Find(CountrySelectPart), Select.OverridesProperty)));
        }
    }

    /// <summary>base-country-picker.js's Popover override: placed at the bottom left, no focus lock.</summary>
    private static readonly ControlTheme PopoverProps = new(typeof(Popover))
    {
        Setters =
        {
            new Setter(Popover.PlacementProperty, PopoverPlacement.BottomLeft),
            new Setter(Popover.FocusLockProperty, false),
        },
    };

    /// <summary>
    /// base-country-picker.js's DropdownContainer style: <c>width: maxDropdownWidth</c>, <c>maxWidth: calc(100vw - 10px)</c>, the
    /// window's width less 10. One theme for the width and window now, made again when either changes.
    /// </summary>
    private ControlTheme ContainerStyle()
    {
        var window = _top?.ClientSize.Width ?? double.PositiveInfinity;
        _windowWidth = _top?.ClientSize.Width ?? double.NaN;
        var width = MaxDropdownWidth ?? MaxDropdownWidthDefault;
        if (_containerStyle is { } c && c.Width == width && c.Window == window) return c.Theme;
        var theme = new ControlTheme(typeof(Border));
        if (Pixels(width) is { } w) theme.Setters.Add(new Setter(WidthProperty, w));
        theme.Setters.Add(new Setter(MaxWidthProperty, Math.Max(0, window - 10)));
        _containerStyle = (width, window, theme);
        return theme;
    }

    /// <summary>A CSS length in pixels (<c>400px</c>, or a number); null for anything else, which a browser drops.</summary>
    internal static double? Pixels(string? length)
    {
        var v = (length ?? "").Trim();
        if (v.EndsWith("px", StringComparison.Ordinal)) v = v[..^2];
        return double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var px) && px >= 0 ? px : null;
    }

    /// <summary>Two styles as one, the second's winning (Base Web's mergeConfigurationOverrides).</summary>
    private static ControlTheme? Both(ControlTheme? first, ControlTheme? second) =>
        first is null ? second : Select.Combine(first, second);

    /// <summary>The nested overrides an app's override of a control part holds in its props (or its style, or its component).</summary>
    private static OverrideCollection? Nested(Override? entry, AvaloniaProperty overrides)
    {
        if (entry is null) return null;
        foreach (var start in new[] { entry.Props, entry.Style, entry.Component })
        {
            // A theme's own setter, else the nearest in what it is based on.
            for (var theme = start; theme is not null; theme = theme.BasedOn as ControlTheme)
            {
                if (theme.Setters.OfType<Setter>().LastOrDefault(s => s.Property == overrides) is { Value: OverrideCollection nested }) return nested;
            }
        }

        return null;
    }

    /// <summary>
    /// Base Web's mergeOverrides: the phone input's own overrides with an app's over them, part by part: the app's component
    /// replacing, its style and props merged over.
    /// </summary>
    private static OverrideCollection Merge(IEnumerable<Override> mine, OverrideCollection? app)
    {
        var all = new OverrideCollection();
        var theirs = app?.ToList() ?? [];
        foreach (var m in mine)
        {
            var a = theirs.FirstOrDefault(o => o.Part == m.Part);
            if (a is not null) theirs.Remove(a);
            all.Add(new Override
            {
                Part = m.Part,
                Component = a?.Component ?? m.Component,
                Style = Both(m.Style, a?.Style),
                Props = Both(m.Props, a?.Props),
            });
        }

        foreach (var a in theirs) all.Add(a);
        return all;
    }
}
