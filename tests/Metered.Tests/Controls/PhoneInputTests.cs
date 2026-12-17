using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;
using Menu = Metered.Controls.Menu;

namespace Metered.Tests.Controls;

/// <summary>
/// Metered's PhoneInput against Base Web's (phone-input-lite.js, country-picker.js, base-country-picker.js,
/// stateful-phone-input-container.js): every value from <see cref="PhoneInputOracle"/>, Base Web's PhoneInput rendered, or
/// from its source with the file named. Which of the dropdown's rows are made (#266), which Base Web doesn't do (it makes
/// them all), is tested against the scene's own geometry: the list's view, its offset and a row's height.
/// </summary>
public class PhoneInputTests
{
    private static (PhoneInput Phone, Scene Scene) Show(Action<PhoneInput>? set = null, ThemeVariant? variant = null)
    {
        var phone = new PhoneInput();
        set?.Invoke(phone);
        var page = new StackPanel { Margin = new Thickness(20), Children = { phone, new Border { Height = 600 } } };
        return (phone, SelectKit.Show(page, variant));
    }

    /// <summary>A case's props, as Base Web's are given.</summary>
    private static void Apply(PhoneInput phone, JsonElement c)
    {
        foreach (var p in c.EnumerateObject())
        {
            switch (p.Name)
            {
                case "case": break;
                case "size": phone.Size = Enum.Parse<InputSize>(p.Value.GetString()!, ignoreCase: true); break;
                case "country": phone.Country = PhoneInputCountries.Get(p.Value.GetString())!; break;
                case "text": phone.Text = p.Value.GetString()!; break;
                case "positive": phone.Positive = p.Value.GetBoolean(); break;
                case "error": phone.Error = p.Value.GetBoolean(); break;
                case "disabled": phone.IsEnabled = !p.Value.GetBoolean(); break;
                case "placeholder": phone.Placeholder = p.Value.GetString(); break;
                case "required": phone.Required = p.Value.GetBoolean(); break;
                case "clearable": phone.Clearable = p.Value.GetBoolean(); break;
                case "aria-label": AutomationProperties.SetName(phone, p.Value.GetString()); break;
                case "id": case "name": break; // An element's id and name: Avalonia's forms have none (the README's deviation).
                case "mapIsoToLabel": phone.MapIsoToLabel = PhoneInputFlagContainer.Iso2FlagEmoji!; break;
                case "countries": phone.Countries = [.. p.Value.EnumerateArray().Select(i => PhoneInputCountries.Get(i.GetString())!)]; break;
                case "maxDropdownHeight": phone.MaxDropdownHeight = p.Value.GetString()!; break;
                case "maxDropdownWidth": phone.MaxDropdownWidth = p.Value.GetString()!; break;
                case "parts" or "styles" or "input" or "select" or "popover" or "menu" or "dropdown": break;
                default: throw new InvalidOperationException("a prop the tests don't set: " + p.Name);
            }
        }
    }

    private static T Part<T>(Select s, string name) where T : class => s.P<T>(name);

    private static T Part<T>(Input i, string name) where T : class => (i.Part(name) as T) ?? throw new InvalidOperationException("no part " + name);

    /// <summary>
    /// A country's option in the open dropdown, scrolled into the list's view first, as a user scrolls to it: the dropdown
    /// makes only the options in its view (#266). One in view already scrolls nothing (scrollItemIntoView).
    /// </summary>
    private static MenuOptionBase Option(Scene scene, PhoneInput phone, string iso)
    {
        var menu = phone.CountrySelect!.DropdownMenu!;
        menu.ScrollIntoView(menu.FlatItems.ToList().FindIndex(o => o is PhoneInputCountry c && c.Id == iso));
        scene.Pump();
        return menu.Elements(Menu.OptionPart).OfType<MenuOptionBase>().Single(o => o.Item is PhoneInputCountry c && c.Id == iso);
    }

    private static void Open(PhoneInput phone, Scene scene)
    {
        SelectKit.ClickAt(scene, SelectKit.ControlPoint(scene, phone.CountrySelect!));
        PopoverTests.Settle(scene);
        Assert.True(phone.CountrySelect!.IsOpen);
    }

    // ---- The countries and the flags ----

    [AvaloniaFact]
    public void Its_Countries_Are_Base_Webs_In_Its_Order()
    {
        var reference = PhoneInputOracle.Root.GetProperty("countries").EnumerateArray().ToList();
        Assert.Equal(reference.Count, PhoneInputCountries.All.Count);
        foreach (var (country, r) in PhoneInputCountries.All.Zip(reference))
        {
            Assert.Equal(r.Text("id"), country.Id);
            Assert.Equal(r.Text("label"), country.Label);
            Assert.Equal(r.Text("dialCode"), country.DialCode);
            // iso2FlagEmoji (phone-input/utils.js).
            Assert.Equal(r.Text("emoji"), PhoneInputFlagContainer.Iso2FlagEmoji(country.Id));
            Assert.Same(country, PhoneInputCountries.Get(country.Id));
        }

        Assert.Null(PhoneInputCountries.Get("XX"));
        Assert.Null(PhoneInputCountries.Get(null));
    }

    [AvaloniaFact]
    public void Every_Flag_Base_Web_Has_Is_A_Resource_And_Reads_At_Its_Size()
    {
        var flags = PhoneInputOracle.Root.GetProperty("flags").EnumerateArray().Select(f => f.GetString()!).ToList();
        Assert.Equal(PhoneInputCountries.All.Select(c => c.Id).Order(), flags.Order());
        Assert.All(flags, iso => Assert.True(Flag.Has(iso), iso));
        Assert.False(Flag.Has("XX"));
        Assert.Null(Flag.Image("XX"));
        Assert.Equal(Flag.ImageSize, Flag.Image("GB")!.PixelSize);
        Assert.Same(Flag.Image("GB"), Flag.Image("gb"));
    }

    [AvaloniaFact]
    public void A_Country_In_Xaml_Is_Its_Code()
    {
        Assert.Equal("United Kingdom", ((PhoneInputCountry)new PhoneInputCountryConverter().ConvertFrom("GB")!).Label);
        Assert.Throws<FormatException>(() => PhoneInputCountry.Parse("XX"));
        Assert.Equal("United Kingdom", PhoneInputCountries.Get("GB")!.ToString());
    }

    // ---- Defaults and each case ----

    [AvaloniaFact]
    public void Its_Defaults_Are_Base_Webs()
    {
        var d = PhoneInputOracle.Defaults;
        var phone = new PhoneInput();
        Assert.Equal(d.GetProperty("country").Text("id"), phone.Country.Id);
        Assert.Equal(d.Text("text"), phone.Text);
        Assert.Equal(d.Flag("clearable"), phone.Clearable);
        Assert.Equal(d.Text("maxDropdownHeight"), phone.MaxDropdownHeight);
        Assert.Equal(d.Text("maxDropdownWidth"), phone.MaxDropdownWidth);
        Assert.Equal(PhoneInput.AriaLabelDefault, d.Text("ariaLabel"));
        Assert.Equal(InputSize.Default, phone.Size);
        Assert.Null(phone.Countries);
    }

    [AvaloniaTheory]
    [MemberData(nameof(PhoneInputOracle.CaseNames), MemberType = typeof(PhoneInputOracle))]
    public void Each_Case_Gives_Its_Select_And_Input_Base_Webs_Props_And_Styles(string name)
    {
        var c = PhoneInputOracle.Case(name);
        var (phone, scene) = Show(p => Apply(p, c));
        using var _ = scene;
        var select = phone.CountrySelect!;
        var input = phone.PhoneTextInput!;

        // The select (base-country-picker.js's SingleSelect).
        var s = c.GetProperty("select");
        Assert.Equal(s.Text("ariaLabel"), AutomationProperties.GetName(select));
        Assert.Equal(s.Flag("clearable"), select.Clearable);
        Assert.Equal(s.Text("size"), select.Size.ToString().ToLowerInvariant());
        Assert.Equal(s.Flag("error"), select.Error);
        Assert.Equal(s.Flag("positive"), select.Positive);
        Assert.Equal(s.Flag("required"), select.Required);
        Assert.Equal(s.Flag("disabled"), !select.IsEffectivelyEnabled);
        Assert.Equal(s.Text("maxDropdownHeight"), select.MaxDropdownHeight);
        Assert.Equal(s.GetProperty("value").EnumerateArray().Select(v => v.GetString()), select.Value!.Cast<PhoneInputCountry>().Select(v => v.Id));
        Assert.Equal(s.GetProperty("options").GetInt32(), select.Options!.Cast<object>().Count());

        // The input (phone-input-lite.js's Input): required is the picker's alone.
        var i = c.GetProperty("input");
        Assert.Equal(i.Text("ariaLabel"), AutomationProperties.GetName(input));
        Assert.Equal(i.Text("value"), input.Text ?? "");
        Assert.Equal(i.Flag("clearable"), input.Clearable);
        Assert.Equal(i.Text("placeholder"), input.PlaceholderText);
        Assert.Equal(i.Text("size"), input.Size.ToString().ToLowerInvariant());
        Assert.Equal(i.Flag("error"), input.Error);
        Assert.Equal(i.Flag("positive"), input.Positive);
        Assert.Equal(i.Flag("disabled"), !input.IsEffectivelyEnabled);
        Assert.False(i.Flag("required"));
        // inputMode="tel": the phone's keypad, Avalonia's Digits ("numeric keypad ... i.e. Phone number").
        Assert.Equal("tel", i.Text("inputMode"));
        Assert.Equal(TextInputContentType.Digits, TextInputOptions.GetContentType(input));

        // The parts' styles.
        var st = c.GetProperty("styles");
        var root = Part<Border>(select, Select.RootPart);
        Assert.Equal(PhoneInputOracle.Sides(st.GetProperty("CountrySelect.Root").GetProperty("margin")), root.Margin);
        Assert.Equal("auto", st.GetProperty("CountrySelect.Root").Text("width"));
        Assert.True(double.IsNaN(root.Width));
        Assert.Equal(PhoneInputOracle.Sides(st.GetProperty("CountrySelect.ControlContainer").GetProperty("padding")),
            Part<Decorator>(select, Select.ControlContainerPart).Padding);
        Assert.Equal(st.GetProperty("CountrySelect.Input").GetProperty("width").GetDouble(), Part<Control>(select, Select.InputPart).Bounds.Width);
        Assert.Equal(PhoneInputOracle.Sides(st.GetProperty("CountrySelect.IconsContainer").GetProperty("padding")),
            Part<Control>(select, Select.IconsContainerPart).Margin);
        Assert.Equal(VerticalAlignment.Center, Part<ContentPresenter>(select, Select.SingleValuePart).VerticalContentAlignment);

        var flag = phone.ValueFlag;
        var f = st.GetProperty("FlagContainer");
        Assert.Same(flag, Part<ContentPresenter>(select, Select.SingleValuePart).Content);
        Assert.Equal(f.GetProperty("fontSize").GetDouble(), flag.FontSize);
        Assert.Equal(PhoneInputOracle.Sides(f.GetProperty("margin")), flag.Margin);
        Assert.Equal(f.Text("iso"), flag.Iso);
        Assert.Equal(f.Text("text"), flag.Emoji);
        Assert.Equal(f.Text("text"), flag.GetVisualDescendants().OfType<TextBlock>().Single().Text);

        var dial = st.GetProperty("DialCode");
        var before = Part<ContentPresenter>(input, BaseInput.BeforePart);
        Assert.Equal(dial.Text("text"), before.Content);
        Assert.Equal(PhoneInputOracle.Sides(dial.GetProperty("margin")), before.Margin);
        Assert.Equal(PhoneInputOracle.Sides(dial.GetProperty("padding")), before.Padding);
        Assert.Equal(VerticalAlignment.Center, before.VerticalContentAlignment);
        Assert.True(before.IsVisible);
        Assert.Equal(PhoneInputOracle.Sides(st.GetProperty("Input.Input").GetProperty("padding")), Part<Decorator>(input, BaseInput.InputPart).Padding);

        // The root's flex row: the picker at its content's width, then the input.
        Assert.True(input.TranslatePoint(default, select)!.Value.X >= select.Bounds.Width);
        Assert.Equal(phone.Bounds.Width, select.Bounds.Width + input.Bounds.Width, 3);
    }

    [AvaloniaTheory]
    [InlineData("the dropdown")]
    [InlineData("the dropdown, large, a country")]
    [InlineData("the dropdown, mapIsoToLabel")]
    [InlineData("PhoneInputLite, seven countries")]
    [InlineData("the dropdown, a max height and width")]
    public void Its_Dropdown_Is_Base_Webs(string name)
    {
        var c = PhoneInputOracle.Case(name);
        var (phone, scene) = Show(p => Apply(p, c));
        using var _ = scene;
        Open(phone, scene);
        var select = phone.CountrySelect!;
        var menu = select.DropdownMenu!;

        // base-country-picker.js's StatefulMenu initialState: focused, the country highlighted.
        var m = c.GetProperty("menu");
        Assert.Equal(m.GetProperty("highlightedIndex").GetInt32(), menu.HighlightedIndex);
        Assert.Equal(m.GetProperty("items").GetInt32(), menu.FlatItems.Count);

        // Its Popover override: bottom left, no focus lock.
        var pop = c.GetProperty("popover");
        Assert.Equal("bottomLeft", pop.Text("placement"));
        Assert.Equal(PopoverPlacement.BottomLeft, select.DropdownPopover!.Placement);
        Assert.Equal(pop.Flag("focusLock"), select.DropdownPopover.FocusLock);

        // The container's width maxDropdownWidth, at most calc(100vw - 10px); the list's max height maxDropdownHeight.
        var d = c.GetProperty("dropdown");
        var container = (Control)select.Part(Select.DropdownContainerPart)!;
        Assert.Equal("calc(100vw - 10px)", d.GetProperty("container").Text("maxWidth"));
        Assert.Equal(Math.Min(PhoneInput.Pixels(d.GetProperty("container").Text("width"))!.Value, Scene.Width - 10), container.Bounds.Width);
        var list = (Control)menu.Part(Menu.ListPart)!;
        Assert.Equal(PhoneInput.Pixels(d.GetProperty("list").Text("maxHeight")), list.MaxHeight);

        foreach (var o in d.GetProperty("options").EnumerateArray())
        {
            var st = o.GetProperty("styles");
            var item = st.GetProperty("CountrySelect.DropdownListItem");
            var option = Option(scene, phone, item.Text("iso")!);
            var listItem = option.GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == MenuOptionList.ListItemPart);
            Assert.Equal(item.GetProperty("height").GetDouble(), listItem.Bounds.Height);
            Assert.Equal(PhoneInputOracle.Sides(item.GetProperty("padding")), listItem.Padding);

            var columns = new[] { PhoneInput.CountrySelectDropdownFlagColumnPart, PhoneInput.CountrySelectDropdownNameColumnPart, PhoneInput.CountrySelectDropdownDialcodeColumnPart }
                .Select(part => option.GetVisualDescendants().OfType<ContentPresenter>().Single(p => phone.Elements(part).Contains(p))).ToArray();
            Assert.Equal(PhoneInputOracle.Sides(st.GetProperty(PhoneInput.CountrySelectDropdownFlagColumnPart).GetProperty("padding")), columns[0].Padding);
            Assert.Equal(PhoneInputOracle.Sides(st.GetProperty(PhoneInput.CountrySelectDropdownNameColumnPart).GetProperty("padding")), columns[1].Padding);
            Assert.Equal(st.GetProperty(PhoneInput.CountrySelectDropdownNameColumnPart).Text("text"), columns[1].Content);
            var dialcode = st.GetProperty(PhoneInput.CountrySelectDropdownDialcodeColumnPart);
            Assert.Equal(PhoneInputOracle.Sides(dialcode.GetProperty("padding")), columns[2].Padding);
            Assert.Equal(dialcode.Text("text"), columns[2].Content);
            // margin-left: auto, at the row's end.
            Assert.True(dialcode.Flag("marginLeftAuto"));
            Assert.Equal(listItem.Bounds.Width, columns[2].TranslatePoint(new Point(columns[2].Bounds.Width, 0), listItem)!.Value.X, 1);

            var flag = (PhoneInputFlagContainer)columns[0].Content!;
            var f = st.GetProperty("FlagContainer");
            Assert.Equal(f.GetProperty("fontSize").GetDouble(), flag.FontSize);
            Assert.Equal(PhoneInputOracle.Sides(f.GetProperty("margin")), flag.Margin);
            Assert.Equal(f.Text("text"), flag.Emoji);
            Assert.Contains(flag, phone.Elements(PhoneInput.FlagContainerPart));
        }
    }

    // ---- Behaviour: StatefulPhoneInput ----

    [AvaloniaFact]
    public void Typing_United_Then_Down_Down_Enter_Chooses_The_United_Kingdom()
    {
        // phone-input.e2e.ts: "United", ArrowDown twice and Enter give +44.
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        // Key by key, as a browser types it: the menu's highlight is clamped to the first option once the list is shorter.
        foreach (var ch in "United")
        {
            scene.Window.KeyTextInput(ch.ToString());
            scene.Pump();
        }

        SelectKit.Key(scene, Key.Down);
        SelectKit.Key(scene, Key.Down);
        SelectKit.Key(scene, Key.Enter);
        PopoverTests.Settle(scene);

        Assert.Equal("GB", phone.Country.Id);
        Assert.Equal("+44", Part<ContentPresenter>(phone.PhoneTextInput!, BaseInput.BeforePart).Content);
        Assert.False(phone.CountrySelect!.IsOpen);
    }

    [AvaloniaFact]
    public void Clicking_A_Country_Chooses_It_And_Raises_CountryChange_Leaving_The_Focus()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        var raised = new List<SelectChangeEventArgs>();
        phone.CountryChange += (_, e) => raised.Add(e);
        Open(phone, scene);
        var option = Option(scene, phone, "CA");
        option.BringIntoView();
        scene.Pump();
        SelectKit.ClickAt(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);

        Assert.Equal("CA", phone.Country.Id);
        Assert.Equal("CA", phone.ValueFlag.Iso);
        var e = Assert.Single(raised);
        Assert.Equal("CA", ((PhoneInputCountry)e.Option!).Id);
        Assert.Same(phone, e.Source);
        // PhoneInputLite gives the picker no inputRef: the focus doesn't move to the number.
        Assert.False(phone.PhoneTextInput!.IsFocused);
    }

    [AvaloniaFact]
    public void A_Tap_Opens_The_Countries_And_A_Tap_Chooses_One()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        SelectKit.Tap(scene, SelectKit.ControlPoint(scene, phone.CountrySelect!));
        PopoverTests.Settle(scene);
        Assert.True(phone.CountrySelect!.IsOpen);
        var option = Option(scene, phone, "US");
        SelectKit.Tap(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);
        Assert.False(phone.CountrySelect.IsOpen);
        Assert.Equal("US", phone.Country.Id);
    }

    [AvaloniaFact]
    public void Typing_A_Number_Sets_Text_And_Raises_TextChange()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        var raised = new List<string>();
        phone.TextChange += (_, e) => raised.Add(e.Text);
        scene.Click(phone.PhoneTextInput!);
        foreach (var ch in "555")
        {
            scene.Window.KeyTextInput(ch.ToString());
            scene.Pump();
        }


        Assert.Equal("555", phone.Text);
        Assert.Equal(["5", "55", "555"], raised);

        // The clear icon: the text empty.
        SelectKit.Key(scene, Key.Escape);
        Assert.Equal("", phone.Text);
    }

    [AvaloniaFact]
    public void The_State_Reducer_Keeps_What_It_Returns()
    {
        var (phone, scene) = Show(p => p.StateReducer = (type, next, current) =>
            type == PhoneInputStateChangeType.TextChange ? next with { Text = new string(next.Text.Where(char.IsDigit).ToArray()) } : current);
        using var _ = scene;
        scene.Click(phone.PhoneTextInput!);
        foreach (var ch in "5a5")
        {
            scene.Window.KeyTextInput(ch.ToString());
            scene.Pump();
        }

        Assert.Equal("55", phone.Text);
        Assert.Equal("55", phone.PhoneTextInput!.Text);

        // A country change the reducer refuses: the country stays, as does the picker's value.
        Open(phone, scene);
        SelectKit.ClickAt(scene, scene.CentreOf(Option(scene, phone, "US")));
        phone.CountrySelect!.SetDropdownOpen(true);
        PopoverTests.Settle(scene);
        var option = Option(scene, phone, "UY");
        option.BringIntoView();
        scene.Pump();
        SelectKit.ClickAt(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);
        Assert.Equal("US", phone.Country.Id);
        Assert.Equal("US", ((PhoneInputCountry)phone.CountrySelect.Value![0]).Id);
    }

    [AvaloniaFact]
    public void Country_And_Text_Bind_Both_Ways()
    {
        var model = new Model();
        var (phone, scene) = Show(p =>
        {
            p.DataContext = model;
            p.Bind(PhoneInput.CountryProperty, new Binding(nameof(Model.Country)));
            p.Bind(PhoneInput.TextProperty, new Binding(nameof(Model.Text)));
        });
        using var _ = scene;
        model.Country = PhoneInputCountries.Get("FR")!;
        scene.Pump();
        Assert.Equal("+33", Part<ContentPresenter>(phone.PhoneTextInput!, BaseInput.BeforePart).Content);
        scene.Click(phone.PhoneTextInput!);
        scene.Window.KeyTextInput("1");
        scene.Pump();
        Assert.Equal("1", model.Text);
        Open(phone, scene);
        var option = Option(scene, phone, "DE");
        option.BringIntoView();
        scene.Pump();
        SelectKit.ClickAt(scene, scene.CentreOf(option));
        PopoverTests.Settle(scene);
        Assert.Equal("DE", model.Country.Id);
    }

    private sealed class Model : System.ComponentModel.INotifyPropertyChanged
    {
        private PhoneInputCountry _country = PhoneInputCountries.UnitedStates;
        private string _text = "";

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public PhoneInputCountry Country { get => _country; set { _country = value; PropertyChanged?.Invoke(this, new(nameof(Country))); } }

        public string Text { get => _text; set { _text = value; PropertyChanged?.Invoke(this, new(nameof(Text))); } }
    }

    [AvaloniaFact]
    public void Its_Props_Changed_While_Shown_Reach_Its_Parts()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        phone.Size = InputSize.Large;
        phone.Error = true;
        phone.Country = PhoneInputCountries.Get("JP")!;
        scene.Pump();
        var large = PhoneInputOracle.Case("large").GetProperty("styles");
        Assert.Equal(large.GetProperty("FlagContainer").GetProperty("fontSize").GetDouble(), phone.ValueFlag.FontSize);
        Assert.Equal(SelectSize.Large, phone.CountrySelect!.Size);
        Assert.Equal(InputSize.Large, phone.PhoneTextInput!.Size);
        Assert.True(phone.CountrySelect.Error && phone.PhoneTextInput.Error);
        Assert.Equal("+81", Part<ContentPresenter>(phone.PhoneTextInput, BaseInput.BeforePart).Content);
        Assert.Equal("JP", phone.ValueFlag.Iso);
    }

    // ---- Overrides ----

    [AvaloniaFact]
    public void An_Apps_Overrides_Merge_Over_The_Phone_Inputs_Own()
    {
        var dialStyle = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(ContentPresenter.ForegroundProperty, Brushes.Transparent) } };
        var nested = new OverrideCollection { new Override { Part = Input.RootPart, Props = new ControlTheme(typeof(Control)) { Setters = { new Setter(Control.TagProperty, "root") } } } };
        var inputProps = new ControlTheme(typeof(Input)) { Setters = { new Setter(BaseInput.OverridesProperty, nested) } };
        var item = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(Layoutable.HeightProperty, 50.0) } };
        var (phone, scene) = Show(p => p.Overrides =
        [
            new Override { Part = PhoneInput.DialCodePart, Style = dialStyle },
            new Override { Part = PhoneInput.InputPart, Props = inputProps },
            new Override { Part = PhoneInput.CountrySelectDropdownListItemPart, Style = item },
        ]);
        using var _ = scene;
        var input = phone.PhoneTextInput!;
        var before = Part<ContentPresenter>(input, BaseInput.BeforePart);
        // The app's style over the dial code's own: its margin kept, its foreground the app's.
        Assert.Equal(PhoneInputOracle.Sides(PhoneInputOracle.Case("default").GetProperty("styles").GetProperty("DialCode").GetProperty("margin")), before.Margin);
        Assert.Same(Brushes.Transparent, before.Foreground);
        // The app's nested input overrides reach the input, and the phone input's own stay.
        Assert.Equal("root", Part<Control>(input, Input.RootPart).Tag);
        Assert.Equal(PhoneInputOracle.Sides(PhoneInputOracle.Case("default").GetProperty("styles").GetProperty("Input.Input").GetProperty("padding")),
            Part<Decorator>(input, BaseInput.InputPart).Padding);
        // CountrySelectDropdownListItem is the select's DropdownListItem, the app's style over Base Web's.
        Open(phone, scene);
        var listItem = Option(scene, phone, "US").GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == MenuOptionList.ListItemPart);
        Assert.Equal(50, listItem.Bounds.Height);
        Assert.Equal(new Thickness(0), listItem.Padding);
    }

    [AvaloniaFact]
    public void An_Apps_CountrySelect_Overrides_Merge_Over_The_Pickers()
    {
        var nested = new OverrideCollection
        {
            new Override { Part = Select.ControlContainerPart, Style = new ControlTheme(typeof(OutlinedBox)) { Setters = { new Setter(Layoutable.MinWidthProperty, 150.0) } } },
        };
        var (phone, scene) = Show(p => p.Overrides =
            [new Override { Part = PhoneInput.CountrySelectPart, Props = new ControlTheme(typeof(Select)) { Setters = { new Setter(Select.OverridesProperty, nested) } } }]);
        using var _ = scene;
        var control = Part<Decorator>(phone.CountrySelect!, Select.ControlContainerPart);
        Assert.Equal(150, control.MinWidth);
        Assert.Equal(PhoneInputOracle.Sides(PhoneInputOracle.Case("default").GetProperty("styles").GetProperty("CountrySelect.ControlContainer").GetProperty("padding")), control.Padding);
    }

    [AvaloniaFact]
    public void StyledFlag_As_The_Flag_Container_Draws_The_Flags_Image_At_Its_Width_By_Size()
    {
        var widths = PhoneInputOracle.Root.GetProperty("styledFlag");
        foreach (var size in Enum.GetValues<InputSize>())
        {
            PhoneInput? phone = null;
            var (p, scene) = Show(x =>
            {
                phone = x;
                x.Country = PhoneInputCountries.Get("ZA")!;
                x.Size = size;
            });
            using var _ = scene;
            Assert.True(p.TryFindResource("PhoneInput.StyledFlag", out var theme));
            p.Overrides = [new Override { Part = PhoneInput.FlagContainerPart, Component = (ControlTheme)theme! }];
            scene.Pump();
            var flag = p.ValueFlag.GetVisualDescendants().OfType<Flag>().Single();
            var width = widths.GetProperty(size.ToString().ToLowerInvariant()).GetDouble();
            Assert.Equal(width, flag.Bounds.Width);
            // Its height its image's aspect, laid out to whole pixels (Avalonia's layout rounding).
            Assert.Equal(width * 45 / 63, flag.Bounds.Height, 1.0);
            Assert.Equal("ZA", flag.Iso);
            // country-picker.js's FlagContainer margin still merged over it.
            Assert.Equal(PhoneInputOracle.Sides(PhoneInputOracle.Case(size.ToString().ToLowerInvariant()).GetProperty("styles").GetProperty("FlagContainer").GetProperty("margin")),
                p.ValueFlag.Margin);
        }
    }

    [AvaloniaFact]
    public void A_Flag_On_Its_Own_Is_Base_Webs_Width_And_Draws_Its_Image()
    {
        var reference = PhoneInputOracle.Root.GetProperty("flag");
        var flag = new Flag { Iso = "GB" };
        using var scene = new Scene(new StackPanel { Children = { flag } });
        Assert.Equal(reference.GetProperty("width").GetDouble(), flag.Bounds.Width);
        Assert.Equal(16.0 * 45 / 63, flag.Bounds.Height, 1.0);
        var peer = ControlAutomationPeer.CreatePeerForElement(flag);
        Assert.Equal(reference.Text("alt"), peer.GetName());
        Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
        // Drawn: the frame isn't empty where it is.
        var frame = scene.Capture();
        var at = flag.TranslatePoint(new Point(4, 4), scene.Window)!.Value;
        Assert.NotEqual(Colors.White, Frames.PixelAt(frame, (int)at.X, (int)at.Y));
    }

    // ---- UI Automation ----

    [AvaloniaFact]
    public void To_UI_Automation_The_Picker_Is_Select_Country_And_The_Input_Its_Label()
    {
        var (phone, scene) = Show(p => AutomationProperties.SetName(p, "Mobile"));
        using var _ = scene;
        Assert.Equal(PhoneInput.CountrySelectLabel, ControlAutomationPeer.CreatePeerForElement(phone.CountrySelect!).GetName());
        Assert.Equal("Mobile", ControlAutomationPeer.CreatePeerForElement(phone.PhoneTextInput!).GetName());
        // The phone input itself raw, as Base Web's root div: its name said once, by the input.
        var own = ControlAutomationPeer.CreatePeerForElement(phone);
        Assert.False(own.IsControlElement());
        Assert.False(own.IsContentElement());
        Assert.True(string.IsNullOrEmpty(own.GetName()));
        Assert.Contains(own.GetChildren().SelectMany(c => c.GetChildren()), c => c.GetName() == PhoneInput.CountrySelectLabel);
        AutomationProperties.SetName(phone, null);
        Assert.Equal(PhoneInput.AriaLabelDefault, ControlAutomationPeer.CreatePeerForElement(phone.PhoneTextInput!).GetName());
    }

    [AvaloniaFact]
    public void An_Option_Reads_As_Its_Flag_Name_And_Dial_Code()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        var peer = ControlAutomationPeer.CreatePeerForElement(Option(scene, phone, "GB"));
        Assert.Contains("United Kingdom", peer.GetName());
        Assert.Contains("+44", peer.GetName());
    }

    // ---- Cost: only the rows in the dropdown's view are made (#266) ----

    // Base Web's menu renders all 241 options; Metered's dropdown makes only those in its view and half a view either side,
    // and the highlighted one (docs/controls/Menu, Known differences): a deviation Base Web has no value for, so these read
    // the scene's own geometry, its rows' height and the list's view, as KeyboardInset's tests do. Where Base Web does
    // define it (the list's scroll range, componentDidMount's scrollItemIntoView, utils.js), the value is Base Web's.

    /// <summary>The open dropdown's menu, its list, and the options it has made, in order.</summary>
    private static (Menu Menu, MenuList List, List<MenuOptionBase> Made) Dropdown(PhoneInput phone)
    {
        var menu = phone.CountrySelect!.DropdownMenu!;
        return (menu, menu.List!, [.. menu.Elements(Menu.OptionPart).OfType<MenuOptionBase>()]);
    }

    /// <summary>
    /// The options a column of every row of <paramref name="row"/> px makes at the list's scroll: those within its view and half a
    /// view either side, and the highlighted one.
    /// </summary>
    private static List<int> InSpan(MenuList list, double row, int count, int highlighted)
    {
        var view = list.Viewport.Height;
        var top = list.Offset.Y - list.ContentPart!.Padding.Top;
        return [.. Enumerable.Range(0, count).Where(i => ((i + 1) * row > top - view / 2 && i * row < top + view * 1.5) || i == highlighted)];
    }

    /// <summary>The list items UI Automation finds under the list.</summary>
    private static int ListItems(MenuList list)
    {
        var found = 0;
        var queue = new Queue<AutomationPeer>([ControlAutomationPeer.CreatePeerForElement(list)]);
        while (queue.TryDequeue(out var peer))
        {
            foreach (var child in peer.GetChildren())
            {
                if (child.GetAutomationControlType() == AutomationControlType.ListItem) found++;
                else queue.Enqueue(child);
            }
        }

        return found;
    }

    [AvaloniaTheory]
    [InlineData("US")] // Base Web's default, in the middle of the list.
    [InlineData("AF")] // The first: the list stays at its top.
    public void Opening_The_Dropdown_Makes_Only_The_Rows_In_And_Round_Its_View(string iso)
    {
        var (phone, scene) = Show(p => p.Country = PhoneInputCountries.Get(iso)!);
        using var _ = scene;
        Open(phone, scene);
        var (menu, list, made) = Dropdown(phone);
        var count = PhoneInputCountries.All.Count;
        Assert.Equal(count, menu.FlatItems.Count);
        var row = made[0].Bounds.Height;
        Assert.All(made, o => Assert.Equal(row, o.Bounds.Height));

        // The list scrolls as a column of all 241 would: its range, and the country highlighted in the middle of the view
        // (componentDidMount's scrollItemIntoView, utils.js: offsetTop + height - round((clientHeight + height) / 2)).
        var padding = list.ContentPart!.Padding;
        Assert.Equal(count * row + padding.Top + padding.Bottom, list.Extent.Height);
        var highlighted = menu.HighlightedIndex;
        Assert.Equal(iso, ((PhoneInputCountry)menu.FlatItems[highlighted]).Id);
        Assert.Equal(Math.Max(0, padding.Top + highlighted * row + row - Math.Floor((list.Viewport.Height + row) / 2 + 0.5)), list.Offset.Y);

        // Made: the rows in the view and half a view either side, a small part of the 241, each where the column puts it.
        Assert.Equal(InSpan(list, row, count, highlighted), made.Select(o => o.Index));
        Assert.InRange(made.Count, (int)(list.Viewport.Height / row), (int)(2 * list.Viewport.Height / row) + 2);
        // Each made once: none made for the list's top before it scrolled to the country, nor at a guessed height.
        Assert.Equal(made.Count, menu.VirtualPanel!.RowsMade);
        var content = (Visual)list.ContentPart.Child!;
        Assert.All(made, o => Assert.Equal(o.Index * row, o.TranslatePoint(default, content)!.Value.Y));

        // A row of four parts for each, and nothing for the rest; UI Automation lists those made.
        Assert.Equal(made.Count, phone.RowCount);
        Assert.Equal(made.Count, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Count);
        Assert.Equal(made.Count + 1, phone.Elements(PhoneInput.FlagContainerPart).Count);
        Assert.Equal(made.Count, ListItems(list));
    }

    [AvaloniaFact]
    public void Scrolling_The_Dropdown_Makes_The_Rows_Coming_Into_View_And_Lets_Go_Of_Those_Leaving_It()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        var (menu, list, before) = Dropdown(phone);
        var row = before[0].Bounds.Height;
        var highlighted = menu.HighlightedIndex;
        var columns = phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).ToList();

        // To the top, as a wheel or a finger scrolls it.
        list.Offset = default;
        scene.Pump();
        var (_, _, made) = Dropdown(phone);
        Assert.Equal(InSpan(list, row, PhoneInputCountries.All.Count, highlighted), made.Select(o => o.Index));
        Assert.Equal("AF", ((PhoneInputCountry)made[0].Item!).Id);
        var content = (Visual)list.ContentPart!.Child!;
        Assert.Equal(0, made[0].TranslatePoint(default, content)!.Value.Y);
        // The highlighted option stays made, where the column puts it, as the focus's would.
        var kept = Assert.Single(made, o => o.Index == highlighted);
        Assert.Same(before.Single(o => o.Index == highlighted), kept);
        Assert.Equal(highlighted * row, kept.TranslatePoint(default, content)!.Value.Y);

        // The rows that left let go, their parts' themes with them, and the select's labels round them; those made now are
        // the phone input's rows.
        Assert.Equal(made.Count, phone.RowCount);
        Assert.Equal(made.Count, phone.CountrySelect!.Elements(Select.OptionContentPart).Count);
        var gone = columns.Where(c => !phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Contains(c)).ToList();
        Assert.Equal(before.Count - 1, gone.Count);
        Assert.All(gone, c => Assert.Null(c.Theme));
        Assert.Equal(made.Count, ListItems(list));

        // Back down: Uruguay made again, a new row, shown as Base Web's.
        var uy = Option(scene, phone, "UY");
        Assert.Equal("Uruguay", uy.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Contains(p)).Content);
        Assert.DoesNotContain(uy.GetVisualDescendants(), v => gone.Contains(v));
    }

    [AvaloniaFact]
    public void The_Highlighted_Option_Is_Made_Wherever_It_Is_Set()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        var (menu, list, _) = Dropdown(phone);
        list.Offset = default;
        scene.Pump();
        // An app's highlight, far out of the view: made, highlighted, as the focus's would be; the one before let go.
        var us = menu.HighlightedIndex;
        var last = menu.FlatItems.Count - 1;
        menu.HighlightedIndex = last;
        scene.Pump();
        var (_, _, made) = Dropdown(phone);
        var option = Assert.Single(made, o => o.Index == last);
        Assert.True(option.IsHighlighted);
        Assert.DoesNotContain(made, o => o.Index == us);
        Assert.Equal(made.Count, phone.RowCount);
    }

    [AvaloniaFact]
    public void Searching_After_Scrolling_Makes_Rows_Only_For_The_Options_Shown()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        var (_, list, _) = Dropdown(phone);
        // Through the list, top to bottom: every option has been made once, and let go of as it left.
        for (var y = 0.0; y <= list.Extent.Height; y += list.Viewport.Height)
        {
            list.Offset = new Vector(0, y);
            scene.Pump();
        }

        // The search's new labels are asked for only of the options shown: the rest make no row.
        scene.Window.KeyTextInput("a");
        scene.Pump();
        var (_, _, made) = Dropdown(phone);
        Assert.NotEmpty(made);
        Assert.Equal(made.Count, phone.RowCount);
        Assert.Equal(made.Count, phone.CountrySelect!.Elements(Select.OptionContentPart).Count);
        Assert.Equal(made.Count, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Count);
    }

    [AvaloniaFact]
    public void Rows_Are_Made_Once_For_A_Dropdown_And_Let_Go_With_It()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Assert.Single(phone.Elements(PhoneInput.FlagContainerPart));
        Open(phone, scene);
        var count = Dropdown(phone).Made.Count;
        Assert.InRange(count, 1, PhoneInputCountries.All.Count / 4);
        Assert.Equal(count, phone.RowCount);
        Assert.Equal(count, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Count);
        Assert.Equal(count + 1, phone.Elements(PhoneInput.FlagContainerPart).Count);
        var first = phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart)[0];
        SelectKit.Key(scene, Key.Down);
        Assert.Same(first, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart)[0]);

        // Closed: the rows let go, their themes with them; the value's flag stays.
        SelectKit.Key(scene, Key.Escape);
        PopoverTests.Settle(scene);
        Assert.Equal(0, phone.RowCount);
        Assert.Empty(phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart));
        Assert.Equal([phone.ValueFlag], phone.Elements(PhoneInput.FlagContainerPart));
        Assert.Null(first.Theme);

        Open(phone, scene);
        Assert.Equal(count, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Count);
        Assert.NotSame(first, phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart)[0]);
    }

    [AvaloniaFact]
    public void Two_Equal_Countries_Are_Two_Rows()
    {
        var copy = PhoneInputCountries.Get("GB")! with { };
        var (phone, scene) = Show(p => p.Countries = [copy, PhoneInputCountries.Get("GB")!]);
        using var _ = scene;
        Open(phone, scene);
        var rows = phone.CountrySelect!.DropdownMenu!.Elements(Menu.OptionPart).OfType<MenuOptionBase>().ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal("United Kingdom", r.GetVisualDescendants().OfType<ContentPresenter>()
            .Single(p => phone.Elements(PhoneInput.CountrySelectDropdownNameColumnPart).Contains(p)).Content));
    }

    [AvaloniaFact]
    public void A_Change_To_Its_Countries_Reaches_The_Picker()
    {
        var countries = new System.Collections.ObjectModel.ObservableCollection<PhoneInputCountry> { PhoneInputCountries.Get("CA")! };
        var (phone, scene) = Show(p => p.Countries = countries);
        using var _ = scene;
        countries.Add(PhoneInputCountries.Get("FR")!);
        scene.Pump();
        Assert.Equal(["CA", "FR"], phone.CountrySelect!.Options!.Cast<PhoneInputCountry>().Select(c => c.Id));
    }

    [AvaloniaFact]
    public void A_New_Template_Shows_The_Value_Flag_Again()
    {
        var (phone, scene) = Show(p => p.Country = PhoneInputCountries.Get("JP")!);
        using var _ = scene;
        Assert.True(phone.TryFindResource(typeof(PhoneInput), out var theme));
        phone.Theme = new ControlTheme(typeof(PhoneInput)) { BasedOn = (ControlTheme)theme! };
        scene.Pump();
        var value = Part<ContentPresenter>(phone.CountrySelect!, Select.SingleValuePart);
        Assert.Same(phone.ValueFlag, value.Content);
        Assert.True(phone.ValueFlag.IsAttachedToVisualTree());
        Assert.Equal("JP", phone.ValueFlag.Iso);
        Assert.Equal(PhoneInputOracle.Case("default").GetProperty("styles").GetProperty("FlagContainer").GetProperty("fontSize").GetDouble(), phone.ValueFlag.FontSize);
    }

    [AvaloniaFact]
    public void A_Dial_Code_Component_Keeps_Lites_Margin_Before_It()
    {
        // phone-input-lite.js: the base DialCode override's style (marginLeft scale600) is merged whatever component an app gives.
        var component = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(ContentPresenter.ForegroundProperty, Brushes.Transparent) } };
        var (phone, scene) = Show(p => p.Overrides = [new Override { Part = PhoneInput.DialCodePart, Component = component }]);
        using var _ = scene;
        var before = Part<ContentPresenter>(phone.PhoneTextInput!, BaseInput.BeforePart);
        Assert.Same(Brushes.Transparent, before.Foreground);
        Assert.Equal(PhoneInputOracle.Sides(PhoneInputOracle.Case("default").GetProperty("styles").GetProperty("DialCode").GetProperty("margin")), before.Margin);
    }

    [AvaloniaFact]
    public void Nested_Overrides_In_A_Theme_It_Is_Based_On_Reach_The_Input()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        var nested = new OverrideCollection { new Override { Part = Input.RootPart, Props = new ControlTheme(typeof(Control)) { Setters = { new Setter(Control.TagProperty, "root") } } } };
        Assert.True(phone.TryFindResource(typeof(Input), out var own));
        // A theme with a BasedOn is the part's whole theme (ADR 0001): this one is the input's own, with the nested overrides.
        var basis = new ControlTheme(typeof(Input)) { BasedOn = (ControlTheme)own!, Setters = { new Setter(BaseInput.OverridesProperty, nested) } };
        phone.Overrides = [new Override { Part = PhoneInput.InputPart, Component = new ControlTheme(typeof(Input)) { BasedOn = basis } }];
        scene.Pump();
        Assert.Equal("root", Part<Control>(phone.PhoneTextInput!, Input.RootPart).Tag);
    }

    [AvaloniaFact]
    public void A_Flag_Laid_Out_Taller_Keeps_Its_Aspect()
    {
        // An <img> with only a width keeps its picture's shape whatever room its parent gives it.
        var flag = new Flag { Iso = "ZA", Width = 16, Height = 40 };
        using var scene = new Scene(new StackPanel { Background = Brushes.White, Children = { flag } });
        var frame = scene.Capture();
        var origin = flag.TranslatePoint(default, scene.Window)!.Value;
        Assert.Equal(Colors.White, Frames.PixelAt(frame, (int)origin.X + 8, (int)origin.Y + 2));
        Assert.NotEqual(Colors.White, Frames.PixelAt(frame, (int)origin.X + 8, (int)origin.Y + 20));
    }

    [AvaloniaFact]
    public void MapIsoToLabel_Changed_While_Open_Renames_The_Options()
    {
        var (phone, scene) = Show();
        using var _ = scene;
        Open(phone, scene);
        phone.MapIsoToLabel = iso => iso;
        scene.Pump();
        var option = Option(scene, phone, "GB");
        Assert.Contains("GB", ControlAutomationPeer.CreatePeerForElement(option).GetName());
        Assert.DoesNotContain("United Kingdom", ControlAutomationPeer.CreatePeerForElement(option).GetName());
    }
}
