using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// The input's behaviour, as Base Web's input.js and base-input.js give it, and its e2e test (input.e2e.ts): which parts
/// render and their labels (InputOracle's rendered cases); the clear icon by click, touch, Enter and Space, and Escape;
/// the mask toggle; maxLength; focus and the tab order; the parts' own keys kept from the text box; enhancers and
/// adjoined; overrides; transitions after load; UI Automation. All by real input.
/// </summary>
public class InputTests
{
    private static readonly IBrush Red = new ImmutableSolidColorBrush(Colors.Red);

    private static Scene Show(params Control[] controls)
    {
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 8 };
        panel.Children.AddRange(controls);
        return new Scene(panel);
    }

    private static T P<T>(BaseInput input, string part) where T : class => (T)(object)input.Part(part)!;

    private static void Type(Scene scene, string text)
    {
        foreach (var ch in text) scene.Window.KeyTextInput(ch.ToString());
        scene.Pump();
    }

    private static void Tap(Scene scene, Visual target)
    {
        var at = scene.CentreOf(target);
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
    }

    private static void TouchDrag(Scene scene, Point from, Point to, int steps = 15)
    {
        var touch = scene.Window.TouchBegin(from, RawInputModifiers.None);
        scene.Pump();
        for (var i = 1; i <= steps; i++)
        {
            scene.Window.TouchMove(touch, from + (to - from) * ((double)i / steps), RawInputModifiers.None);
            scene.Pump();
        }

        scene.Window.TouchEnd(touch, to, RawInputModifiers.None);
        scene.Pump();
    }

    /// <summary>A finger's drag through each point in turn, in even steps.</summary>
    private static void TouchPath(Scene scene, params Point[] points)
    {
        var touch = scene.Window.TouchBegin(points[0], RawInputModifiers.None);
        scene.Pump();
        for (var p = 1; p < points.Length; p++)
        {
            const int steps = 15;
            for (var i = 1; i <= steps; i++)
            {
                scene.Window.TouchMove(touch, points[p - 1] + (points[p] - points[p - 1]) * ((double)i / steps), RawInputModifiers.None);
                scene.Pump();
            }
        }

        scene.Window.TouchEnd(touch, points[^1], RawInputModifiers.None);
        scene.Pump();
    }

    /// <summary>A value far longer than a phone's input is wide.</summary>
    private const string LongValue =
        "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen";

    private static ScrollViewer Scroller(BaseInput input) =>
        P<Visual>(input, BaseInput.InputPart).GetVisualDescendants().OfType<ScrollViewer>().Single();

    private static double End(ScrollViewer scroller) => scroller.Extent.Width - scroller.Viewport.Width;

    private static TextPresenter Presenter(BaseInput input) =>
        P<Visual>(input, BaseInput.InputPart).GetVisualDescendants().OfType<TextPresenter>().Single();

    /// <summary>An input in a page that scrolls, as the sample's: a ScrollViewer from Avalonia's Simple theme, which pans by touch.</summary>
    private static (Input Input, ScrollViewer Page, Scene Scene) InAPage(Input input)
    {
        var page = new ScrollViewer
        {
            Content = new StackPanel { Margin = new Thickness(20, 200, 20, 1600), Children = { input } },
        };
        return (input, page, new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]));
    }

    [AvaloniaFact]
    public void Defaults_are_Base_Webs()
    {
        var d = InputOracle.Value.Defaults;
        var input = new Input();
        Assert.Equal(Enum.Parse<InputSize>(d.Size, ignoreCase: true), input.Size);
        Assert.Equal(Enum.Parse<InputType>(d.Type, ignoreCase: true), input.Type);
        Assert.Equal(d.Clearable, input.Clearable);
        Assert.Equal(d.ClearOnEscape, input.ClearOnEscape);
        Assert.Equal(d.Error, input.Error);
        Assert.Equal(d.Positive, input.Positive);
        Assert.Equal(d.Placeholder, input.PlaceholderText ?? "");
        Assert.Equal(!d.Disabled, input.IsEnabled);
        Assert.Equal(d.ReadOnly, input.IsReadOnly);
        Assert.Equal(InputAdjoined.None, input.Adjoined);
        // base-input.js's isMasked starts as type === 'password'.
        Assert.Equal(d.Type == "password", input.IsMasked);
    }

    [AvaloniaFact]
    public void IsMasked_follows_the_type_until_the_toggle_is_clicked()
    {
        var input = new Input { Type = InputType.Password, Text = "1234" };
        using var scene = Show(input);
        Assert.True(input.IsMasked);
        input.Type = InputType.Text;
        Assert.False(input.IsMasked);
        Assert.Equal(default, input.PasswordChar);
        input.Type = InputType.Password;
        Assert.True(input.IsMasked);
        scene.Click(P<Visual>(input, BaseInput.MaskToggleButtonPart));
        Assert.False(input.IsMasked);
    }

    public static TheoryData<int> PartsCases => new(Enumerable.Range(0, InputOracle.Value.Parts.Length));

    [AvaloniaTheory]
    [MemberData(nameof(PartsCases))]
    public void Renders_the_parts_Base_Web_renders_with_its_labels(int index)
    {
        var c = InputOracle.Value.Parts[index];
        var input = new Input { Clearable = c.Clearable, Text = c.Value, IsReadOnly = c.ReadOnly, Type = Enum.Parse<InputType>(c.Type, ignoreCase: true) };
        using var scene = Show(input);
        if (!c.Masked)
        {
            // The toggle's click unmasks; then it is disabled if the case is.
            scene.Click(P<Visual>(input, BaseInput.MaskToggleButtonPart));
        }

        input.IsEnabled = !c.Disabled;
        scene.Pump();

        var shown = Input.PartNames.Where(name => input.Part(name) is Visual { IsEffectivelyVisible: true }).ToHashSet();
        Assert.Equal(c.Rendered.OrderBy(x => x), shown.OrderBy(x => x));
        // The case's mask is the toggle's; base-input.js's isMasked is only ever true for a password.
        Assert.Equal(c.Masked && c.Type == "password", input.IsMasked);
        Assert.Equal(c.InputType == "password", input.PasswordChar != default);

        var clear = P<InputIcon>(input, BaseInput.ClearIconPart);
        if (c.ClearLabel is not null)
        {
            Assert.Equal(c.ClearLabel, AutomationProperties.GetName(clear));
            Assert.Equal(c.ClearTitle, ToolTip.GetTip(clear));
            Assert.Equal("button", c.ClearRole);
            Assert.Equal(AutomationControlType.Button, ControlAutomationPeer.CreatePeerForElement(clear).GetAutomationControlType());
            // tabIndex 0: in the tab order.
            Assert.Equal(0, c.ClearTabIndex);
            Assert.True(clear.Focusable);
            Assert.True(clear.IsTabStop);
        }

        var toggle = P<InputMaskToggleButton>(input, BaseInput.MaskToggleButtonPart);
        if (c.ToggleLabel is not null)
        {
            Assert.Equal(c.ToggleLabel, AutomationProperties.GetName(toggle));
            Assert.Equal(c.ToggleTitle, ToolTip.GetTip(toggle));
        }
    }

    [AvaloniaFact]
    public void The_clear_icons_click_clears_the_value_and_focuses_the_input()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        var other = new Input { Clearable = true, Text = "Or other" };
        using var scene = Show(input, other);
        // TextChanged is raised from the dispatcher: the initial value's has come and gone.
        var changes = 0;
        input.TextChanged += (_, _) => changes++;
        var clear = P<Visual>(input, BaseInput.ClearIconPart);
        Assert.True(clear.IsEffectivelyVisible);

        scene.Click(clear);

        Assert.Equal("", input.Text);
        Assert.Equal(1, changes);
        Assert.True(input.IsFocused);
        Assert.False(clear.IsEffectivelyVisible);
        // The correct input (input.e2e.ts, Base Web #1643).
        Assert.Equal("Or other", other.Text);
        // Undone as an edit.
        input.Undo();
        Assert.Equal("Thing", input.Text);
    }

    [AvaloniaFact]
    public void A_finger_on_the_clear_icon_clears_and_a_press_dragged_off_it_doesnt()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        var clear = P<Visual>(input, BaseInput.ClearIconPart);

        // Pressed, then let go away from it: no click.
        var at = scene.CentreOf(clear);
        scene.Window.MouseMove(at);
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Window.MouseMove(new Point(at.X, at.Y + 40));
        scene.Window.MouseUp(new Point(at.X, at.Y + 40), MouseButton.Left);
        scene.Pump();
        Assert.Equal("Thing", input.Text);
        // A pointer pressed on it isn't the text box's: no caret moved, nothing selected.
        Assert.Equal(0, input.SelectionEnd - input.SelectionStart);

        Tap(scene, clear);
        Assert.Equal("", input.Text);
        Assert.True(input.IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void Enter_or_Space_on_the_clear_icon_clears(Key key)
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        var clear = P<InputIcon>(input, BaseInput.ClearIconPart);
        scene.Key(Key.Tab);
        scene.Key(Key.Tab);
        Assert.True(clear.IsFocused);

        // A real key: its press, the text a platform sends with it, its release.
        scene.Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        scene.Window.KeyTextInput(key == Key.Space ? " " : "\r");
        scene.Window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        scene.Pump();

        Assert.Equal("", input.Text);
        Assert.True(input.IsFocused);
        // Base Web's preventDefault: the key's text isn't typed into the input it focused.
        Type(scene, "a");
        Assert.Equal("a", input.Text);
    }

    [AvaloniaFact]
    public void A_Space_whose_text_never_comes_doesnt_eat_a_later_one()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        scene.Key(Key.Tab);
        scene.Key(Key.Tab);
        // Space down on the icon clears; its text and its release never come here.
        scene.Window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, null);
        scene.Pump();
        Assert.Equal("", input.Text);

        scene.Window.KeyPress(Key.A, RawInputModifiers.None, PhysicalKey.A, null);
        scene.Window.KeyTextInput("a");
        scene.Window.KeyRelease(Key.A, RawInputModifiers.None, PhysicalKey.A, null);
        scene.Window.KeyTextInput(" ");
        scene.Pump();

        Assert.Equal("a ", input.Text);
    }

    [AvaloniaFact]
    public void A_second_finger_on_the_clear_icon_doesnt_take_the_firsts_tap()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.ClearIconPart));
        var first = scene.Window.TouchBegin(at, RawInputModifiers.None);
        var second = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();

        scene.Window.TouchEnd(first, at, RawInputModifiers.None);
        scene.Pump();

        Assert.Equal("", input.Text);
        scene.Window.TouchEnd(second, at, RawInputModifiers.None);
        scene.Pump();
    }

    [AvaloniaFact]
    public void An_override_relabels_the_clear_icon_and_the_toggle()
    {
        // base-input.js spreads an override's props after its own aria-label and title.
        ControlTheme Labels<T>(string label) => new(typeof(T))
        {
            Setters = { new Setter(AutomationProperties.NameProperty, label), new Setter(ToolTip.TipProperty, label) },
        };
        var input = new Input
        {
            Clearable = true, Type = InputType.Password, Text = "1234",
            Overrides =
            [
                new Override { Part = BaseInput.ClearIconPart, Props = Labels<InputIcon>("Effacer") },
                new Override { Part = BaseInput.MaskToggleButtonPart, Props = Labels<InputMaskToggleButton>("Afficher") },
            ],
        };
        using var scene = Show(input);
        Assert.Equal("Effacer", AutomationProperties.GetName(P<Control>(input, BaseInput.ClearIconPart)));
        Assert.Equal("Effacer", ToolTip.GetTip(P<Control>(input, BaseInput.ClearIconPart)));
        Assert.Equal("Afficher", AutomationProperties.GetName(P<Control>(input, BaseInput.MaskToggleButtonPart)));
        scene.Click(P<Visual>(input, BaseInput.MaskToggleButtonPart));
        Assert.Equal("Afficher", ToolTip.GetTip(P<Control>(input, BaseInput.MaskToggleButtonPart)));
    }

    private sealed class PasswordOnly : BaseInput
    {
        public PasswordOnly() : base("Input", Input.PartNames) { }

        protected override bool IsPassword => true;
    }

    [AvaloniaFact]
    public void A_password_is_masked_before_its_template()
    {
        var input = new PasswordOnly();
        Assert.True(input.IsMasked);
        Assert.Equal(BaseInput.MaskCharacter, input.PasswordChar);
    }

    [AvaloniaFact]
    public void Keys_and_text_on_the_clear_icon_arent_the_text_boxs()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        var clear = P<InputIcon>(input, BaseInput.ClearIconPart);
        scene.Key(Key.Tab);
        scene.Key(Key.Tab);
        Assert.True(clear.IsFocused);
        Assert.DoesNotContain(":is-focused", input.Classes);
        // Its focus isn't the text box's: Avalonia's text box would select everything on a Tab's focus.
        Assert.Equal(input.SelectionStart, input.SelectionEnd);

        Type(scene, "x");
        scene.Key(Key.Back);
        scene.Key(Key.Delete);

        Assert.Equal("Thing", input.Text);
        Assert.True(clear.IsFocused);
    }

    [AvaloniaFact]
    public void The_texts_selection_stays_while_the_focus_moves_between_the_icons()
    {
        // A browser keeps an input's selection when the focus is elsewhere; the clear icon's losing it isn't the text box's.
        var input = new Input { Clearable = true, Type = InputType.Password, Text = "Thing" };
        using var scene = Show(input);
        scene.Key(Key.Tab);
        scene.Key(Key.Tab);
        Assert.True(P<InputElement>(input, BaseInput.ClearIconPart).IsFocused);
        input.SelectionStart = 1;
        input.SelectionEnd = 3;

        scene.Key(Key.Tab);

        Assert.True(P<InputElement>(input, BaseInput.MaskToggleButtonPart).IsFocused);
        Assert.Equal((1, 3), (input.SelectionStart, input.SelectionEnd));
    }

    [AvaloniaFact]
    public void A_press_on_a_control_of_its_own_doesnt_move_the_caret()
    {
        // Not a Border: Avalonia's text box leaves a press a Border holds alone on its own.
        var mine = new Panel { Focusable = true, Width = 20, Height = 20, Background = Brushes.Transparent };
        var input = new Input { Text = "Thing", InnerLeftContent = mine };
        using var scene = Show(input);
        input.CaretIndex = 3;

        scene.Click(mine);

        Assert.True(mine.IsFocused);
        Assert.Equal(3, input.CaretIndex);
    }

    [AvaloniaFact]
    public void A_menu_asked_for_on_the_icons_isnt_the_text_boxs()
    {
        var input = new Input { Clearable = true, Type = InputType.Password, Text = "Thing" };
        // A popup needs the app theme's window, its overlay layer.
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { input } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var flyout = Assert.IsAssignableFrom<Avalonia.Controls.Primitives.FlyoutBase>(input.ContextFlyout);
        foreach (var part in new[] { BaseInput.ClearIconPart, BaseInput.MaskToggleButtonPart })
        {
            P<Control>(input, part).RaiseEvent(new ContextRequestedEventArgs());
            scene.Pump();
            Assert.False(flyout.IsOpen, part);
        }

        // On the text it is: the cut, copy and paste menu.
        P<Control>(input, BaseInput.InputPart).RaiseEvent(new ContextRequestedEventArgs());
        scene.Pump();
        Assert.True(flyout.IsOpen);
        flyout.Hide();
    }

    /// <summary>
    /// Two inputs in the app theme's window, as the sample's page has them: its text selector layer (the touch handles)
    /// and its light-dismiss layer (the menu's).
    /// </summary>
    private static (Input A, Input B, Scene Scene) TwoInputs()
    {
        var a = new Input { StartEnhancer = "@", Text = "hello world" };
        var b = new Input { Clearable = true, Text = "Clear me!" };
        var scene = new Scene(new StackPanel { Margin = new Thickness(20, 100), Spacing = 20, Children = { a, b } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        return (a, b, scene);
    }

    /// <summary>Where a character of the text is, on the window.</summary>
    private static Point AtCharacter(Scene scene, BaseInput input, int index)
    {
        var presenter = Presenter(input);
        var box = presenter.TextLayout.HitTestTextPosition(index);
        return presenter.TranslatePoint(new Point(box.X + 2, box.Center.Y), scene.Window)!.Value;
    }

    /// <summary>A finger held past the platform's hold wait, then lifted: Avalonia's hold, which selects a word.</summary>
    private static void TouchHold(Scene scene, Point at)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Advance((int)Application.Current!.PlatformSettings!.HoldWaitDuration.TotalMilliseconds + 1);
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
    }

    /// <summary>The touch handles shown: each text box's are a canvas of its own in the window's text selector layer.</summary>
    private static int ShownHandles(Scene scene) =>
        scene.Window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.TextSelectorLayer>().Single()
            .Children.Count(canvas => canvas.IsVisible);

    // The Pixel's (#109): a long press selects a word in one input, with its handles and its menu; once the menu has gone,
    // a long press on another selects there and takes the focus, and the first is left with no selection and no handles,
    // as a phone's browser leaves it. Avalonia's text box kept both on the first, unfocused, until it was touched again.
    [AvaloniaFact]
    public void A_long_press_on_another_input_leaves_the_first_with_no_selection_or_handles()
    {
        var (a, b, scene) = TwoInputs();
        using var _ = scene;
        TouchHold(scene, AtCharacter(scene, a, 7));
        Assert.True(a.IsFocused);
        Assert.Equal((6, 11), (a.SelectionStart, a.SelectionEnd));
        Assert.True(a.ContextFlyout!.IsOpen);
        Assert.Equal(1, ShownHandles(scene));
        // A tap on nothing closes the menu (the light-dismiss layer takes it), and the selection stays.
        var nothing = new Point(Scene.Width - 10, Scene.Height - 10);
        var touch = scene.Window.TouchBegin(nothing, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, nothing, RawInputModifiers.None);
        scene.Pump();
        Assert.False(a.ContextFlyout.IsOpen);
        Assert.Equal((6, 11), (a.SelectionStart, a.SelectionEnd));

        TouchHold(scene, AtCharacter(scene, b, 2));

        Assert.True(b.IsFocused);
        Assert.Equal((0, 5), (b.SelectionStart, b.SelectionEnd));
        // The theme's one menu, opened for B by its hold, before the finger lifted and focused it.
        Assert.Same(a.ContextFlyout, b.ContextFlyout);
        Assert.Same(b, b.ContextFlyout!.Target);
        Assert.True(b.ContextFlyout.IsOpen);
        Assert.False(a.IsFocused);
        Assert.Equal(a.SelectionStart, a.SelectionEnd);
        Assert.Equal(1, ShownHandles(scene));
    }

    // The menu hidden from the text box's check comes back as it was: after a long press on another input, its own still
    // opens on its text and not on its clear icon (BaseInput's handler before the flyout's).
    [AvaloniaFact]
    public void After_another_inputs_menu_its_own_opens_on_its_text_alone()
    {
        var (a, b, scene) = TwoInputs();
        using var _ = scene;
        TouchHold(scene, AtCharacter(scene, b, 2));
        b.ContextFlyout!.Hide();
        scene.Pump();
        TouchHold(scene, AtCharacter(scene, a, 7));
        Assert.Same(a, a.ContextFlyout!.Target);
        Assert.Equal(b.SelectionStart, b.SelectionEnd);
        a.ContextFlyout.Hide();
        scene.Pump();

        P<Control>(b, BaseInput.ClearIconPart).RaiseEvent(new ContextRequestedEventArgs());
        scene.Pump();
        Assert.False(b.ContextFlyout.IsOpen);
        P<Control>(b, BaseInput.InputPart).RaiseEvent(new ContextRequestedEventArgs());
        scene.Pump();
        Assert.True(b.ContextFlyout.IsOpen);
        Assert.Same(b, b.ContextFlyout.Target);
        b.ContextFlyout.Hide();
    }

    // Its own menu left open while the focus goes elsewhere (a key, the soft keyboard's next, code): the menu closes, and the
    // selection and handles go with the focus, as they do with the menu closed; the focus is where it went.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Its_menu_left_open_closes_with_its_selection_when_the_focus_moves_on(bool byTab)
    {
        var (a, b, scene) = TwoInputs();
        using var _ = scene;
        TouchHold(scene, AtCharacter(scene, a, 7));
        Assert.True(a.ContextFlyout!.IsOpen);

        if (byTab) scene.Key(Key.Tab);
        else
        {
            b.Focus();
            scene.Pump();
        }

        Assert.True(b.IsFocused);
        Assert.False(a.IsFocused);
        Assert.False(a.ContextFlyout.IsOpen);
        Assert.Equal(a.SelectionStart, a.SelectionEnd);
        Assert.Equal(0, ShownHandles(scene));
    }

    // The same to a control of its own (the clear icon), where Avalonia's text box lets the selection go with the menu
    // closed: the menu is for the text's selection.
    [AvaloniaFact]
    public void Its_menu_closes_with_its_selection_when_the_focus_goes_to_its_clear_icon()
    {
        var (_, b, scene) = TwoInputs();
        using var __ = scene;
        TouchHold(scene, AtCharacter(scene, b, 2));
        Assert.Equal((0, 5), (b.SelectionStart, b.SelectionEnd));
        Assert.True(b.ContextFlyout!.IsOpen);

        scene.Key(Key.Tab);

        Assert.True(P<InputElement>(b, BaseInput.ClearIconPart).IsFocused);
        Assert.False(b.ContextFlyout.IsOpen);
        Assert.Equal(b.SelectionStart, b.SelectionEnd);
        Assert.Equal(0, ShownHandles(scene));
    }

    // An app's own menu given to two inputs is as the theme's: the one another input's hold opened is left open for it, and
    // the first is left with no selection and no handles.
    [AvaloniaFact]
    public void An_apps_one_menu_for_two_inputs_stays_open_for_the_one_that_opened_it()
    {
        var (a, b, scene) = TwoInputs();
        using var _ = scene;
        var menu = new MenuFlyout { Items = { new MenuItem { Header = "Mine" } } };
        a.ContextFlyout = menu;
        b.ContextFlyout = menu;
        TouchHold(scene, AtCharacter(scene, a, 7));
        Assert.True(menu.IsOpen);
        menu.Hide();
        scene.Pump();

        TouchHold(scene, AtCharacter(scene, b, 2));

        Assert.True(b.IsFocused);
        Assert.True(menu.IsOpen);
        Assert.Same(b, menu.Target);
        Assert.Equal(a.SelectionStart, a.SelectionEnd);
        Assert.Equal(1, ShownHandles(scene));
        menu.Hide();
    }

    // The focus taken from it to nowhere with its menu open: the menu closes and the selection and handles go.
    [AvaloniaFact]
    public void Its_menu_closes_with_its_selection_when_the_focus_goes_nowhere()
    {
        var (a, _, scene) = TwoInputs();
        using var __ = scene;
        TouchHold(scene, AtCharacter(scene, a, 7));
        Assert.True(a.ContextFlyout!.IsOpen);

        ((FocusManager)scene.Window.FocusManager!).Focus(null);
        scene.Pump();

        Assert.False(a.IsFocused);
        Assert.False(a.ContextFlyout.IsOpen);
        Assert.Equal(a.SelectionStart, a.SelectionEnd);
        Assert.Equal(0, ShownHandles(scene));
    }

    // Only its menu's popup is the menu: a popup of its content's (an app's, in an enhancer) is elsewhere.
    [AvaloniaFact]
    public void The_focus_going_into_another_popup_of_its_content_closes_its_menu()
    {
        var inside = new Avalonia.Controls.Button { Content = "Inside" };
        var popup = new Avalonia.Controls.Primitives.Popup { Child = inside };
        var a = new Input { StartEnhancer = "@", Text = "hello world", InnerRightContent = new Panel { Children = { popup } } };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20, 100), Children = { a } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        TouchHold(scene, AtCharacter(scene, a, 7));
        popup.IsOpen = true;
        scene.Pump();
        Assert.True(a.ContextFlyout!.IsOpen);

        inside.Focus();
        scene.Pump();

        Assert.True(inside.IsFocused);
        Assert.False(a.ContextFlyout.IsOpen);
        Assert.Equal(a.SelectionStart, a.SelectionEnd);
        popup.IsOpen = false;
    }

    // The focus that goes into the menu (a mouse's right click opens it and focuses it) keeps the selection the menu is for,
    // as Avalonia's text box keeps it, and the menu stays.
    [AvaloniaFact]
    public void The_focus_going_into_its_menu_keeps_the_selection()
    {
        var (a, _, scene) = TwoInputs();
        using var __ = scene;
        scene.Click(a);
        a.SelectionStart = 6;
        a.SelectionEnd = 11;
        var at = AtCharacter(scene, a, 7);

        scene.Window.MouseDown(at, MouseButton.Right);
        scene.Window.MouseUp(at, MouseButton.Right);
        scene.Pump();

        Assert.True(a.ContextFlyout!.IsOpen);
        Assert.False(a.IsFocused);
        Assert.Equal((6, 11), (a.SelectionStart, a.SelectionEnd));
        a.ContextFlyout.Hide();
    }

    [AvaloniaFact]
    public void Escape_clears_a_clearable_input_and_goes_no_further()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        var reached = 0;
        var panel = new StackPanel { Margin = new Thickness(20), Children = { input } };
        panel.KeyDown += (_, e) => { if (e.Key == Key.Escape) reached++; };
        using var scene = new Scene(panel);
        scene.Key(Key.Tab);

        scene.Key(Key.Escape);

        Assert.Equal("", input.Text);
        Assert.Equal(0, reached);
        Assert.False(P<Visual>(input, BaseInput.ClearIconPart).IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void Escape_leaves_the_value_unless_clearable_clearOnEscape_and_editable(bool clearable, bool readOnly, bool noEscape)
    {
        var input = new Input { Clearable = clearable, ClearOnEscape = !noEscape, IsReadOnly = readOnly, Text = "Thing" };
        var reached = 0;
        var panel = new StackPanel { Margin = new Thickness(20), Children = { input } };
        panel.KeyDown += (_, e) => { if (e.Key == Key.Escape) reached++; };
        using var scene = new Scene(panel);
        scene.Key(Key.Tab);
        Assert.True(input.IsFocused);

        scene.Key(Key.Escape);

        Assert.Equal("Thing", input.Text);
        Assert.Equal(1, reached);
    }

    [AvaloniaFact]
    public void The_toggle_shows_and_hides_a_passwords_text()
    {
        var input = new Input { Type = InputType.Password, Text = "1234" };
        using var scene = Show(input);
        var toggle = P<InputMaskToggleButton>(input, BaseInput.MaskToggleButtonPart);
        Assert.Equal(BaseInput.MaskCharacter, input.PasswordChar);
        Assert.Equal(TextInputContentType.Password, TextInputOptions.GetContentType(input));
        Assert.False(input.CanCopy);

        scene.Click(toggle);
        Assert.False(input.IsMasked);
        Assert.Equal(default, input.PasswordChar);
        Assert.NotEqual(TextInputContentType.Password, TextInputOptions.GetContentType(input));
        Assert.Equal(BaseInput.HidePasswordLabel, AutomationProperties.GetName(toggle));
        Assert.True(P<Visual>(input, BaseInput.MaskToggleHideIconPart).IsEffectivelyVisible);
        Assert.False(P<Visual>(input, BaseInput.MaskToggleShowIconPart).IsEffectivelyVisible);
        // Base Web's toggle is a button: it takes the focus from the input.
        Assert.True(toggle.IsFocused);

        // Shown text stays shown when the focus goes (Avalonia's own RevealPassword would hide it).
        input.Focus();
        scene.Pump();
        toggle.Focus();
        scene.Pump();
        Assert.Equal(default, input.PasswordChar);

        scene.Click(toggle);
        Assert.True(input.IsMasked);
        Assert.Equal(BaseInput.MaskCharacter, input.PasswordChar);
    }

    [AvaloniaFact]
    public void Enter_in_the_input_doesnt_toggle_and_Enter_on_the_toggle_does()
    {
        // input.e2e.ts: "while focusing input, enter does not toggle password masking"; "while focusing mask toggle, enter
        // does not submit the form".
        var input = new Input { Type = InputType.Password, Text = "1234" };
        using var scene = Show(input);
        scene.Key(Key.Tab);
        Assert.True(input.IsFocused);
        scene.Key(Key.Enter);
        Assert.True(input.IsMasked);

        scene.Key(Key.Tab);
        Assert.True(P<InputElement>(input, BaseInput.MaskToggleButtonPart).IsFocused);
        scene.Key(Key.Enter);
        Assert.False(input.IsMasked);
        Assert.Equal("1234", input.Text);
    }

    [AvaloniaFact]
    public void An_app_hides_the_toggle_by_an_override()
    {
        // The documentation's opt-out, MaskToggleButton: () => null.
        var input = new Input
        {
            Type = InputType.Password, Text = "1234",
            Overrides = [new Override { Part = BaseInput.MaskToggleButtonPart, Props = Theme<InputMaskToggleButton>(Visual.IsVisibleProperty, false) }],
        };
        using var scene = Show(input);
        Assert.False(P<Visual>(input, BaseInput.MaskToggleButtonPart).IsEffectivelyVisible);
        Assert.True(input.IsMasked);
    }

    [AvaloniaFact]
    public void MaxLength_stops_typing_at_it()
    {
        var input = new Input { MaxLength = 4 };
        using var scene = Show(input);
        scene.Click(P<Visual>(input, BaseInput.InputPart));
        Assert.True(input.IsFocused);

        Type(scene, "123456");

        Assert.Equal("1234", input.Text);
    }

    [AvaloniaFact]
    public void Typing_and_focus_reach_the_text_and_every_part_takes_is_focused()
    {
        var input = new Input { StartEnhancer = "@", Clearable = true, Type = InputType.Password };
        using var scene = Show(input);
        Assert.All(Input.PartNames, name => Assert.DoesNotContain(":is-focused", input.Part(name)!.Classes));

        scene.Click(P<Visual>(input, BaseInput.InputPart));
        Assert.True(input.IsFocused);
        Assert.All(Input.PartNames, name => Assert.Contains(":is-focused", input.Part(name)!.Classes));
        Type(scene, "ab");
        Assert.Equal("ab", input.Text);
        Assert.True(P<Visual>(input, BaseInput.ClearIconPart).IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Tab_goes_from_the_text_to_the_clear_icon_then_the_toggle_then_on()
    {
        var input = new Input { Clearable = true, Type = InputType.Password, Text = "1234" };
        var next = new Input();
        using var scene = Show(input, next);
        scene.Key(Key.Tab);
        Assert.True(input.IsFocused);
        scene.Key(Key.Tab);
        Assert.True(P<InputElement>(input, BaseInput.ClearIconPart).IsFocused);
        scene.Key(Key.Tab);
        Assert.True(P<InputElement>(input, BaseInput.MaskToggleButtonPart).IsFocused);
        scene.Key(Key.Tab);
        Assert.True(next.IsFocused);
    }

    [AvaloniaFact]
    public void A_touch_on_the_text_focuses_it()
    {
        var input = new Input { Text = "Thing" };
        using var scene = Show(input);
        Tap(scene, P<Visual>(input, BaseInput.InputPart));
        Assert.True(input.IsFocused);
        Assert.Contains(":is-focused", input.Part(Input.RootPart)!.Classes);
    }

    // A finger's drag on an input is the page's, focused or not, as on a phone's browser, where the caret moves by its
    // handle (#94): the page moves, the caret stays and nothing is selected. Avalonia's text box would take the drag to
    // move its caret and keep the page from panning.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_finger_drag_on_an_input_moves_the_page(bool focused)
    {
        var (input, page, scene) = InAPage(new Input { Text = "one two three four five" });
        using var _ = scene;
        Assert.True(page.Extent.Height > page.Viewport.Height);
        if (focused)
        {
            Tap(scene, P<Visual>(input, BaseInput.InputPart));
            Assert.True(input.IsFocused);
        }

        input.CaretIndex = 0;
        scene.Pump();
        // From the middle of the text, away from the caret, up and along it: the way a caret drag would go.
        var presenter = Presenter(input);
        var at = presenter.TranslatePoint(new Point(presenter.TextLayout.Width / 2, presenter.Bounds.Height / 2), scene.Window)!.Value;
        TouchDrag(scene, at, new Point(at.X + 60, at.Y - 150));

        Assert.True(page.Offset.Y > 60, $"the page moved {page.Offset.Y}");
        Assert.Equal(0, input.CaretIndex);
        Assert.Equal(0, input.SelectionEnd - input.SelectionStart);
    }

    // A finger's sideways drag on a value longer than the input scrolls its text, focused or not, and focuses nothing, as
    // Chrome scrolls an <input>'s on a phone (the Pixel 8, 2026-11-23, #117): the caret stays, nothing is selected and the
    // page stays where it is. Back the other way scrolls it back; at its start, that way moves nothing.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_finger_drag_sideways_on_a_long_value_scrolls_its_text(bool focused)
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        Assert.True(End(scroller) > 200, $"the text overflows by {End(scroller)}");
        if (focused)
        {
            Tap(scene, P<Visual>(input, BaseInput.InputPart));
            Assert.True(input.IsFocused);
        }

        input.CaretIndex = 0;
        scene.Pump();
        Assert.Equal(0, scroller.Offset.X);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));

        // At its start, a drag that way has nothing to show, and is no tap: it focuses nothing either. (Each gesture
        // a second after the last, so that a press isn't a double tap's.)
        scene.Advance(1000);
        TouchDrag(scene, at, new Point(at.X + 80, at.Y));
        Assert.Equal(0, scroller.Offset.X);
        Assert.Equal(focused, input.IsFocused);

        scene.Advance(1000);
        TouchDrag(scene, at, new Point(at.X - 120, at.Y));
        Assert.True(scroller.Offset.X > 60, $"the text moved {scroller.Offset.X}");
        Assert.Equal(focused, input.IsFocused);
        Assert.Equal(0, input.CaretIndex);
        Assert.Equal(0, input.SelectionEnd - input.SelectionStart);
        Assert.Equal(default, page.Offset);

        // The caret's blinking, focused, doesn't bring it back.
        var was = scroller.Offset.X;
        scene.Advance(1200);
        Assert.Equal(was, scroller.Offset.X);

        TouchDrag(scene, at, new Point(at.X + 50, at.Y));
        Assert.InRange(scroller.Offset.X, 1, was - 20);
        Assert.Equal(focused, input.IsFocused);
        Assert.Equal(0, input.CaretIndex);
        Assert.Equal(default, page.Offset);
    }

    // A drag that sets off the way the text can't go (towards its start, at its start) isn't the text's when it turns back:
    // a browser gives a touch's scroll to a scroller as it starts.
    [AvaloniaFact]
    public void A_finger_drag_that_sets_off_towards_its_start_doesnt_take_the_text_turning_back()
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));
        TouchPath(scene, at, new Point(at.X + 60, at.Y), new Point(at.X - 100, at.Y));

        Assert.Equal(0, scroller.Offset.X);
        Assert.Equal(default, page.Offset);
        Assert.False(input.IsFocused);
    }

    // A drag that's more up than sideways on a long value is still the page's (#94): the text stays where it is. In few
    // moves too, as a quick flick's are, its first already past the gesture's start distance sideways.
    [AvaloniaTheory]
    [InlineData(15)]
    [InlineData(3)]
    public void A_vertical_finger_drag_on_a_long_value_moves_the_page(int steps)
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));
        TouchDrag(scene, at, new Point(at.X - 40, at.Y - 150), steps);

        Assert.True(page.Offset.Y > 60, $"the page moved {page.Offset.Y}");
        Assert.Equal(0, scroller.Offset.X);
        Assert.False(input.IsFocused);
    }

    // And one more sideways than up is the text's, the page left where it is.
    [AvaloniaFact]
    public void A_mostly_sideways_finger_drag_on_a_long_value_scrolls_its_text()
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));
        TouchDrag(scene, at, new Point(at.X - 120, at.Y - 60), steps: 3);

        Assert.True(scroller.Offset.X > 60, $"the text moved {scroller.Offset.X}");
        Assert.Equal(default, page.Offset);
        Assert.False(input.IsFocused);
    }

    // A fling that has carried the text to its end ends there: the scroll latched to it, at its end, still goes no further,
    // and asks the gesture to stop (Avalonia's recognizer reads it while it flings). The next gesture isn't latched: at the
    // end, it is the page's. Raised as the recognizer raises them: the fling runs on a stopwatch, not the test's clock.
    [AvaloniaFact]
    public void A_latched_scroll_at_the_texts_end_ends_there()
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        var presenter = scroller.Presenter!;
        var id = ScrollGestureEventArgs.GetNextFreeId();

        var moving = new ScrollGestureEventArgs(id, new Vector(End(scroller) + 50, 0));
        presenter.RaiseEvent(moving);
        scene.Pump();
        Assert.True(moving.Handled);
        Assert.False(moving.ShouldEndScrollGesture);
        Assert.Equal(End(scroller), scroller.Offset.X, 1);

        var atEnd = new ScrollGestureEventArgs(id, new Vector(30, 40));
        presenter.RaiseEvent(atEnd);
        scene.Pump();
        Assert.True(atEnd.Handled);
        Assert.True(atEnd.ShouldEndScrollGesture);
        Assert.Equal(default, page.Offset);

        presenter.RaiseEvent(new ScrollGestureEndedEventArgs(id));
        var next = new ScrollGestureEventArgs(ScrollGestureEventArgs.GetNextFreeId(), new Vector(30, 40));
        presenter.RaiseEvent(next);
        scene.Pump();
        Assert.Equal(40, page.Offset.Y, 1);
        Assert.False(next.ShouldEndScrollGesture);
    }

    // An app's ScrollViewer.IsScrollChainingEnabled on the input is its text scroller's, as on Avalonia's own text box.
    [AvaloniaFact]
    public void Scroll_chaining_set_on_the_input_reaches_its_text()
    {
        var input = new Input { Text = LongValue };
        ScrollViewer.SetIsScrollChainingEnabled(input, false);
        using var scene = Show(input);
        Assert.False(Scroller(input).IsScrollChainingEnabled);
        Assert.False(((ScrollContentPresenter)Scroller(input).Presenter!).IsScrollChainingEnabled);
    }

    // A browser latches a touch's scroll to the scroller that took it: a sideways drag that carries the text to its end goes
    // no further in that drag, even as it turns up the page.
    [AvaloniaFact]
    public void A_sideways_drag_past_its_end_stops_there()
    {
        var (input, page, scene) = InAPage(new Input { Text = LongValue });
        using var _ = scene;
        var scroller = Scroller(input);
        var end = End(scroller);
        // 60 short of its end, then twice as far: the rest, and the turn up, would move the page.
        scroller.Offset = new Vector(end - 60, 0);
        scene.Pump();
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));
        var past = new Point(at.X - 120, at.Y);

        TouchPath(scene, at, past, new Point(past.X, past.Y - 150));
        Assert.Equal(end, scroller.Offset.X, 1);
        Assert.Equal(default, page.Offset);
        Assert.False(input.IsFocused);
    }

    // A finger's drag that nothing scrolls (a short value, where nothing round it scrolls) is no tap: it focuses nothing,
    // as in a phone's browser. A tap after it does.
    [AvaloniaFact]
    public void A_finger_drag_that_nothing_scrolls_focuses_nothing()
    {
        var input = new Input { Text = "one two" };
        var round = new StackPanel { Margin = new Thickness(20), Children = { input } };
        // What is round it still sees the release, unhandled, as before.
        var seen = new List<bool>();
        round.AddHandler(InputElement.PointerReleasedEvent, (_, e) => seen.Add(e.Handled), handledEventsToo: true);
        using var scene = new Scene(round, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var at = scene.CentreOf(P<Visual>(input, BaseInput.InputPart));
        TouchDrag(scene, at, new Point(at.X - 120, at.Y));
        Assert.False(input.IsFocused);
        Assert.Equal([false], seen);
        TouchDrag(scene, at, new Point(at.X + 20, at.Y - 30));
        Assert.False(input.IsFocused);

        scene.Advance(1000);
        Tap(scene, P<Visual>(input, BaseInput.InputPart));
        Assert.True(input.IsFocused);
    }

    // A finger's drag that nothing scrolls (sideways, where nothing scrolls) still isn't the caret's: it doesn't move it, by
    // its moves or where it lifts, and selects nothing. A tap there does.
    [AvaloniaFact]
    public void A_finger_drag_that_nothing_scrolls_leaves_the_caret()
    {
        var input = new Input { Text = "one two three four five" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { input } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        Tap(scene, P<Visual>(input, BaseInput.InputPart));
        Assert.True(input.IsFocused);
        input.CaretIndex = 0;
        scene.Pump();

        var presenter = Presenter(input);
        var at = presenter.TranslatePoint(new Point(4, presenter.Bounds.Height / 2), scene.Window)!.Value;
        var end = new Point(at.X + 120, at.Y);
        TouchDrag(scene, at, end);

        Assert.Equal(0, input.CaretIndex);
        Assert.Equal(0, input.SelectionEnd - input.SelectionStart);

        var touch = scene.Window.TouchBegin(end, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, end, RawInputModifiers.None);
        scene.Pump();
        Assert.InRange(input.CaretIndex, 1, input.Text!.Length);
        Assert.Equal(0, input.SelectionEnd - input.SelectionStart);
    }

    // A finger lifted after another has pressed isn't a tap the text box saw last: it doesn't place the caret.
    [AvaloniaFact]
    public void A_finger_lifted_after_another_pressed_leaves_the_caret()
    {
        var input = new Input { Text = "one two three four five" };
        using var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { input } },
            themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        Tap(scene, P<Visual>(input, BaseInput.InputPart));
        input.CaretIndex = 0;
        scene.Pump();
        var presenter = Presenter(input);
        var at = presenter.TranslatePoint(new Point(presenter.TextLayout.Width / 2, presenter.Bounds.Height / 2), scene.Window)!.Value;

        var first = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        var second = scene.Window.TouchBegin(new Point(at.X + 40, at.Y), RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(first, at, RawInputModifiers.None);
        scene.Pump();
        Assert.Equal(0, input.CaretIndex);

        scene.Window.TouchEnd(second, new Point(at.X + 40, at.Y), RawInputModifiers.None);
        scene.Pump();
    }

    // A mouse's drag on the text still selects it, and the page stays where it is.
    [AvaloniaFact]
    public void A_mouse_drag_on_an_input_selects_its_text()
    {
        var (input, page, scene) = InAPage(new Input { Text = "one two three" });
        using var _ = scene;
        var presenter = Presenter(input);
        var from = presenter.TranslatePoint(new Point(0, presenter.Bounds.Height / 2), scene.Window)!.Value;
        var to = presenter.TranslatePoint(new Point(presenter.Bounds.Width - 1, presenter.Bounds.Height / 2), scene.Window)!.Value;

        scene.Window.MouseMove(from);
        scene.Window.MouseDown(from, MouseButton.Left);
        scene.Pump();
        // The left button held as it moves, as a real drag's moves say.
        scene.Window.MouseMove(from + (to - from) / 2, RawInputModifiers.LeftMouseButton);
        scene.Pump();
        scene.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        scene.Window.MouseUp(to, MouseButton.Left);
        scene.Pump();

        Assert.True(input.IsFocused);
        Assert.Equal((0, input.Text!.Length), (input.SelectionStart, input.SelectionEnd));
        Assert.Equal(0, page.Offset.Y);
    }

    [AvaloniaFact]
    public void A_press_on_an_enhancer_focuses_the_input_as_a_text_boxs_own_box_does()
    {
        // Metered's: Base Web's enhancer is a div outside its input (docs/controls/Input, known differences).
        var input = new Input { StartEnhancer = "@", Text = "Thing" };
        using var scene = Show(input);
        scene.Click(P<Visual>(input, Input.StartEnhancerPart));
        Assert.True(input.IsFocused);
    }

    [AvaloniaTheory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(false, false)]
    [InlineData(0, true)]
    [InlineData("@", true)]
    [InlineData(true, true)]
    [InlineData(double.NaN, false)]
    [InlineData(0.0, true)]
    public void An_enhancer_is_what_JavaScripts_truth_or_0_makes_one(object? value, bool shown)
    {
        Assert.Equal(shown, Input.IsEnhancer(value));
        var input = new Input { EndEnhancer = value };
        using var scene = Show(input);
        Assert.Equal(shown, P<Visual>(input, Input.EndEnhancerPart).IsEffectivelyVisible);
        Assert.Equal(shown ? InputAdjoined.Right : InputAdjoined.None, input.Adjoined);
    }

    [AvaloniaFact]
    public void Adjoined_and_the_trailing_flag_follow_the_props()
    {
        var input = new Input();
        using var scene = Show(input);
        input.StartEnhancer = "@";
        Assert.Equal(InputAdjoined.Left, input.Adjoined);
        Assert.Contains(":adjoined-left", input.Part(Input.RootPart)!.Classes);
        input.EndEnhancer = ".com";
        Assert.Equal(InputAdjoined.Both, input.Adjoined);
        input.StartEnhancer = null;
        Assert.Equal(InputAdjoined.Right, input.Adjoined);
        Assert.DoesNotContain(":adjoined-left", input.Part(Input.RootPart)!.Classes);

        Assert.DoesNotContain(":has-icon-trailing", input.Classes);
        input.Clearable = true;
        Assert.Contains(":has-icon-trailing", input.Part(Input.RootPart)!.Classes);
        input.Clearable = false;
        input.Type = InputType.Password;
        Assert.Contains(":has-icon-trailing", input.Part(Input.RootPart)!.Classes);
        input.Type = InputType.Text;
        Assert.DoesNotContain(":has-icon-trailing", input.Classes);
        Assert.False(P<Visual>(input, BaseInput.MaskToggleButtonPart).IsVisible);
    }

    [AvaloniaFact]
    public void Before_and_After_show_the_text_boxs_inner_content()
    {
        var before = new TextBlock { Text = "B" };
        var after = new TextBlock { Text = "A" };
        var input = new Input { InnerLeftContent = before, InnerRightContent = after };
        using var scene = Show(input);
        Assert.Same(input.Part(BaseInput.BeforePart), before.GetVisualParent());
        Assert.Same(input.Part(BaseInput.AfterPart), after.GetVisualParent());
        Assert.True(InputLayoutTests.At(before, input).Right <= InputLayoutTests.At(P<Visual>(input, BaseInput.InputPart), input).X);
    }

    [AvaloniaFact]
    public void Overrides_merge_over_each_parts_theme()
    {
        var input = new Input
        {
            StartEnhancer = "@", Clearable = true, Type = InputType.Password, Text = "Value",
            Overrides =
            [
                new Override { Part = Input.RootPart, Style = Theme<OutlinedBox>(Border.BorderBrushProperty, Red) },
                new Override { Part = Input.StartEnhancerPart, Style = Theme<ContentPresenter>(ContentPresenter.BackgroundProperty, Red) },
                new Override { Part = BaseInput.InputContainerPart, Style = Theme<Border>(Border.BackgroundProperty, Red) },
                new Override { Part = BaseInput.InputPart, Style = Theme<InputField>(InputField.CaretBrushProperty, Red) },
                new Override { Part = BaseInput.ClearIconPart, Style = Theme<InputIcon>(InputIcon.ForegroundProperty, Red) },
                new Override { Part = BaseInput.MaskToggleShowIconPart, Style = Theme<InputIcon>(Layoutable.WidthProperty, 30.0) },
            ],
        };
        using var scene = Show(input);
        Assert.Same(Red, P<OutlinedBox>(input, Input.RootPart).BorderBrush);
        Assert.Same(Red, P<ContentPresenter>(input, Input.StartEnhancerPart).Background);
        Assert.Same(Red, P<Border>(input, BaseInput.InputContainerPart).Background);
        Assert.Same(Red, P<InputField>(input, BaseInput.InputPart).CaretBrush);
        Assert.Same(Red, P<InputIcon>(input, BaseInput.ClearIconPart).Foreground);
        Assert.Equal(30, P<InputIcon>(input, BaseInput.MaskToggleShowIconPart).Bounds.Width);
        // Merged over the part's theme: the root keeps its radius, the icon its height and path.
        Assert.Equal(new CornerRadius(InputOracle.Value.Layout.First(c => c.Size == "default").RootRadius), P<OutlinedBox>(input, Input.RootPart).CornerRadius);
        var size = InputOracle.Value.Layout.First(c => c.Size == "default" && c.Toggle is not null).Toggle!.ShowIconSize;
        Assert.Equal(size, P<InputIcon>(input, BaseInput.MaskToggleShowIconPart).Bounds.Height);
        Assert.NotNull(P<InputIcon>(input, BaseInput.MaskToggleShowIconPart).Data);

        // Even over a state style: an override's plain setter wins (ADR 0001, item 6).
        scene.Key(Key.Tab);
        Assert.Same(Red, P<OutlinedBox>(input, Input.RootPart).BorderBrush);
    }

    [AvaloniaFact]
    public void The_icons_are_Base_Webs_paths()
    {
        var input = new Input { Clearable = true, Type = InputType.Password, Text = "1234" };
        using var scene = Show(input);
        scene.Click(P<Visual>(input, BaseInput.MaskToggleButtonPart));
        foreach (var (part, name) in new[] { (BaseInput.ClearIconPart, "clear"), (BaseInput.MaskToggleShowIconPart, "show"), (BaseInput.MaskToggleHideIconPart, "hide") })
        {
            var facts = InputOracle.Value.Icons[name];
            var icon = P<InputIcon>(input, part);
            var expected = Geometry.Parse(facts.D);
            Assert.NotNull(icon.Data);
            Assert.Equal(expected.Bounds, icon.Data.Bounds);
            Assert.Equal(new Rect(facts.ViewBox[0], facts.ViewBox[1], facts.ViewBox[2], facts.ViewBox[3]), icon.ViewBox);
            // Filled by the SVG's rule: the same points inside as the path drawn by that rule, over the whole viewBox.
            var byRule = Geometry.Parse((facts.FillRule == "evenodd" ? "F0 " : "F1 ") + facts.D);
            for (var x = 0.25; x < facts.ViewBox[2]; x += 0.5)
            {
                for (var y = 0.25; y < facts.ViewBox[3]; y += 0.5)
                {
                    Assert.True(byRule.FillContains(new Point(x, y)) == icon.Data.FillContains(new Point(x, y)), $"{name} at ({x}, {y})");
                }
            }
        }
    }

    [AvaloniaFact]
    public void Transitions_wait_for_load()
    {
        var input = new Input { StartEnhancer = "@" };
        var host = new Border { Child = input };
        using var scene = Show(host);
        var t = InputOracle.Value.Transitions;
        void Check(string part, string[] css, params AvaloniaProperty[] properties)
        {
            var element = P<Animatable>(input, part);
            var transitions = Assert.IsType<Transitions>(element.Transitions);
            Assert.Equal(properties, transitions.OfType<BrushTransition>().Select(x => (AvaloniaProperty)x.Property!));
            var facts = t[css[0]];
            Assert.Equal(css[1..], facts.Properties);
            Assert.All(transitions.OfType<BrushTransition>(), x => Assert.Equal(TimeSpan.FromSeconds(facts.Seconds), x.Duration));
        }

        Check(Input.RootPart, ["root", "border"], Border.BorderBrushProperty);
        Check(Input.StartEnhancerPart, ["enhancer", "color", "background-color"], ContentPresenter.ForegroundProperty, ContentPresenter.BackgroundProperty);
        Check(BaseInput.InputContainerPart, ["container", "background-color"], Border.BackgroundProperty);

        host.Child = null;
        scene.Pump();
        Assert.Null(P<Animatable>(input, Input.RootPart).Transitions);
        Assert.DoesNotContain(":loaded", input.Part(Input.RootPart)!.Classes);

        // Back in the tree, styled before it has loaded: no transitions yet, so its first paint doesn't move.
        host.Child = input;
        Assert.Null(P<Animatable>(input, Input.RootPart).Transitions);
        scene.Pump();
        Assert.NotNull(P<Animatable>(input, Input.RootPart).Transitions);
    }

    [AvaloniaFact]
    public void The_clear_icon_is_a_button_to_UI_Automation_and_its_invoke_clears()
    {
        var input = new Input { Clearable = true, Text = "Thing" };
        using var scene = Show(input);
        var peer = ControlAutomationPeer.CreatePeerForElement(P<Control>(input, BaseInput.ClearIconPart));
        Assert.Equal(BaseInput.ClearLabel, peer.GetName());
        Assert.True(peer.IsControlElement());
        Assert.True(peer.IsContentElement());
        ((IInvokeProvider)peer).Invoke();
        scene.Pump();
        Assert.Equal("", input.Text);

        var toggleInput = new Input { Type = InputType.Password };
        ((StackPanel)input.Parent!).Children.Add(toggleInput);
        scene.Pump();
        var toggle = ControlAutomationPeer.CreatePeerForElement(P<Control>(toggleInput, BaseInput.MaskToggleButtonPart));
        Assert.Equal(AutomationControlType.Button, toggle.GetAutomationControlType());
        Assert.Equal(BaseInput.ShowPasswordLabel, toggle.GetName());
        ((IInvokeProvider)toggle).Invoke();
        scene.Pump();
        Assert.False(toggleInput.IsMasked);

        // Not where a click can't: a read-only input has no clear icon.
        input.Text = "Thing";
        input.IsReadOnly = true;
        scene.Pump();
        ((IInvokeProvider)peer).Invoke();
        Assert.Equal("Thing", input.Text);

        // The input itself is Avalonia's text box to UI Automation: an edit with its value.
        Assert.Equal(AutomationControlType.Edit, ControlAutomationPeer.CreatePeerForElement(input).GetAutomationControlType());
    }

    private static ControlTheme Theme<T>(AvaloniaProperty property, object value) =>
        new(typeof(T)) { Setters = { new Setter(property, value) } };
}
