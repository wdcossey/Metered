using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;
using Menu = Metered.Controls.Menu;

namespace Metered.Tests.Controls;

/// <summary>
/// The menu's touch, pointer, keys and API beyond the container's state (MenuBehaviourTests): a finger's drag over a long
/// menu scrolls it and chooses nothing, a tap highlights and chooses; a press let go elsewhere chooses nothing; Page Down a
/// browser's; keyboardControlNode as Select uses it; the overrides; an href option; UI Automation; items that change. Each
/// expectation is Base Web's, its file named.
/// </summary>
public class MenuTests
{
    internal static List<object> Numbered(int n, Func<int, bool>? disabled = null) =>
        [.. Enumerable.Range(0, n).Select(i => (object)new MenuItemData { Label = "Item " + i, Disabled = disabled?.Invoke(i) ?? false })];

    internal static OverrideCollection Height(double height, OverrideCollection? more = null)
    {
        var style = new ControlTheme(typeof(MenuList));
        style.Setters.Add(new Setter(Layoutable.HeightProperty, height));
        var all = new OverrideCollection { new Override { Part = Menu.ListPart, Style = style } };
        if (more is not null) all.AddRange(more);
        return all;
    }

    internal static void Tap(Scene scene, Point at)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
    }

    // ---- Touch first ----

    // A phone's browser sends no mouse events for a drag that scrolls: nothing is focused, highlighted or chosen.
    [AvaloniaFact]
    public void A_fingers_drag_over_a_long_menu_scrolls_it_and_highlights_and_chooses_nothing()
    {
        var menu = MenuKit.Make(Numbered(30), Height(300));
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        using var scene = new Scene(menu);
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        var at = scene.CentreOf(menu.OptionAt(4)!);
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        for (var i = 1; i <= 15; i++)
        {
            scene.Window.TouchMove(touch, at - new Vector(0, 6 * i), RawInputModifiers.None);
            scene.Pump();
        }

        scene.Window.TouchEnd(touch, at - new Vector(0, 90), RawInputModifiers.None);
        scene.Pump();
        Assert.True(list.Offset.Y > 40, $"the list moved {list.Offset.Y}");
        Assert.Equal(-1, menu.HighlightedIndex);
        Assert.False(menu.IsMenuFocused);
        Assert.Empty(chosen);
    }

    // A tap is the mouse events a phone's browser sends as the finger lifts: mouseover (focusMenu), mouseenter (the
    // highlight: stateful-container.js's mouseEnter change), then the click.
    [AvaloniaFact]
    public void A_tap_highlights_an_option_and_chooses_it_and_a_disabled_one_neither()
    {
        var menu = MenuKit.Make(Numbered(6, i => i == 2));
        var chosen = new List<object>();
        var changes = new List<MenuStateChangeType>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        menu.StateReducer = (type, next, _) => { changes.Add(type); return next; };
        using var scene = new Scene(menu);
        Tap(scene, scene.CentreOf(menu.OptionAt(3)!));
        Assert.Equal(3, menu.HighlightedIndex);
        Assert.True(menu.IsMenuFocused);
        Assert.Same(menu.FlatItems[3], Assert.Single(chosen));
        Assert.Equal([MenuStateChangeType.Focus, MenuStateChangeType.MouseEnter, MenuStateChangeType.Click], changes);
        // A finger's tap isn't a keyboard's focus: no outline.
        Assert.DoesNotContain(":focus-visible", ((MenuList)menu.Part(Menu.ListPart)!).Classes);

        Tap(scene, scene.CentreOf(menu.OptionAt(2)!));
        Assert.Equal(3, menu.HighlightedIndex);
        Assert.Single(chosen);
    }

    // A click is a press and a release on the same element: let go on another, it is the list's, not an option's.
    [AvaloniaFact]
    public void A_press_let_go_on_another_option_chooses_nothing_and_a_click_chooses_once()
    {
        var menu = MenuKit.Make(Numbered(6));
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        using var scene = new Scene(menu);
        var from = scene.CentreOf(menu.OptionAt(1)!);
        var to = scene.CentreOf(menu.OptionAt(3)!);
        scene.Window.MouseMove(from);
        scene.Window.MouseDown(from, MouseButton.Left);
        scene.Window.MouseMove(to);
        scene.Window.MouseUp(to, MouseButton.Left);
        scene.Pump();
        Assert.Empty(chosen);

        scene.Click(menu.OptionAt(4)!);
        Assert.Same(menu.FlatItems[4], Assert.Single(chosen));
        // A right click isn't a click.
        var at = scene.CentreOf(menu.OptionAt(5)!);
        scene.Window.MouseDown(at, MouseButton.Right);
        scene.Window.MouseUp(at, MouseButton.Right);
        scene.Pump();
        Assert.Single(chosen);
    }

    // ---- The page round it (Metered's, #132) ----

    /// <summary>
    /// A menu in a page that scrolls, its list from 700 px down the window's 844: its first options in view, the rest of it
    /// below the window's foot.
    /// </summary>
    private static (Menu Menu, MenuList List, ScrollViewer Page, Scene Scene) InAPage()
    {
        var menu = MenuKit.Make(Numbered(12), Height(266));
        var page = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 700 }, menu, new Border { Height = 2000 } } } };
        // SimpleTheme's template, so the page scrolls.
        var scene = PopoverTests.Show(page);
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        Assert.True(scene.CentreOf(menu.OptionAt(1)!).Y < Scene.Height);
        Assert.True(Foot(list, scene) > Scene.Height);
        return (menu, list, page, scene);
    }

    private static double Foot(Visual v, Scene scene) => v.TranslatePoint(new Point(0, v.Bounds.Height), scene.Window)!.Value.Y;

    // A tap on an option in view chooses it and leaves the page where it is: a deviation (Metered's, #132, found on a
    // Pixel 8). Base Web's focusMenu focuses the list as the tap's mouseover comes, and a browser's focus() then scrolls the
    // page to show the whole list: in Chromium, measured, a tap on the first option of a list 137 px below the foot scrolled
    // the page 137 px and chose the fifth, which had come under the finger (docs/controls/Menu).
    [AvaloniaFact]
    public void A_tap_on_an_option_in_a_page_that_scrolls_leaves_the_page_where_it_is_and_chooses_it()
    {
        var (menu, list, page, scene) = InAPage();
        using var _s = scene;
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        Tap(scene, scene.CentreOf(menu.OptionAt(1)!));
        Assert.Equal(0, page.Offset.Y);
        Assert.True(list.IsFocused);
        Assert.True(menu.IsMenuFocused);
        Assert.Equal(1, menu.HighlightedIndex);
        Assert.Same(menu.FlatItems[1], Assert.Single(chosen));
        Assert.Equal(0, list.Offset.Y);
    }

    // Only the focus's own scroll is let go: once the tap's focus has been, the app's BringIntoView of the list scrolls the page.
    [AvaloniaFact]
    public void After_a_taps_focus_the_lists_own_bring_into_view_scrolls_the_page()
    {
        var (menu, list, page, scene) = InAPage();
        using var _s = scene;
        Tap(scene, scene.CentreOf(menu.OptionAt(1)!));
        Assert.True(list.IsFocused);
        Assert.Equal(0, page.Offset.Y);
        list.BringIntoView();
        scene.Pump();
        Assert.Equal(Scene.Height, Foot(list, scene), 3);
    }

    // The same for a mouse: coming over the list focuses the menu (focusMenu), and neither that focus nor the click's moves
    // the page (#132).
    [AvaloniaFact]
    public void A_mouse_over_an_option_and_its_click_leave_the_page_where_it_is()
    {
        var (menu, list, page, scene) = InAPage();
        using var _s = scene;
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        var at = scene.CentreOf(menu.OptionAt(1)!);
        scene.Window.MouseMove(new Point(at.X, 600));
        scene.Window.MouseMove(at);
        scene.Pump();
        Assert.True(list.IsFocused);
        Assert.Equal(1, menu.HighlightedIndex);
        Assert.Equal(0, page.Offset.Y);
        scene.Window.MouseDown(at, MouseButton.Left);
        scene.Window.MouseUp(at, MouseButton.Left);
        scene.Pump();
        Assert.Equal(0, page.Offset.Y);
        Assert.Same(menu.FlatItems[1], Assert.Single(chosen));
    }

    // The keyboard's focus shows what it focuses, as a browser's does: Tab onto the list brings it into the page's view, its
    // foot to the window's (Chromium's focus, measured, scrolled the page by the list's overflow). Then the arrows scroll only
    // the list, as Base Web's scrollItemIntoView sets the list's scrollTop and never the page's (utils.js).
    [AvaloniaFact]
    public void Tab_brings_the_list_into_the_pages_view_and_the_arrows_scroll_only_the_list()
    {
        var (menu, list, page, scene) = InAPage();
        using var _s = scene;
        list.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.True(page.Offset.Y > 0);
        Assert.Equal(Scene.Height, Foot(list, scene), 3);
        var pageAt = page.Offset.Y;
        for (var i = 0; i < 8; i++) MenuKit.Press(scene, "ArrowDown");
        Assert.Equal(8, menu.HighlightedIndex);
        Assert.True(list.Offset.Y > 0, $"the list at {list.Offset.Y}");
        Assert.Equal(pageAt, page.Offset.Y);
    }

    // A menu in a popover is in the window's overlay layer, not in the page: a tap on its option leaves the page where it is.
    [AvaloniaFact]
    public void A_tap_on_an_option_of_a_menu_in_a_popover_leaves_the_page_where_it_is()
    {
        var menu = MenuKit.Make(Numbered(12), Height(266));
        var anchor = new Border { Width = 120, Height = 40, Background = Brushes.Transparent };
        var popover = new Popover { Anchor = anchor, Content = menu, HorizontalAlignment = HorizontalAlignment.Left };
        var page = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 700 }, popover, new Border { Height = 2000 } } } };
        using var scene = PopoverTests.Show(page);
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        Tap(scene, scene.CentreOf(anchor));
        PopoverTests.Settle(scene);
        Assert.True(popover.IsOpen);
        Assert.Equal(0, page.Offset.Y);
        Tap(scene, scene.CentreOf(menu.OptionAt(1)!));
        Assert.Equal(0, page.Offset.Y);
        Assert.Same(menu.FlatItems[1], Assert.Single(chosen));
    }

    // menu.js gives every option the menu's $isFocused as it changes: the highlighted one's text and its selection follow.
    [AvaloniaFact]
    public void The_menus_focus_reaches_every_option_as_it_changes()
    {
        var menu = MenuKit.Make(Numbered(3), initial: new MenuInitialState(1, null));
        var elsewhere = new Border { Focusable = true, Height = 20 };
        using var scene = new Scene(new StackPanel { Children = { elsewhere, menu } });
        var boxes = Enumerable.Range(0, 3).Select(i => (StyledElement)((MenuOptionList)menu.OptionAt(i)!).Part(MenuOptionList.ListItemPart)!).ToList();
        var selected = MenuKit.Peer(menu.OptionAt(1)!).GetProvider<ISelectionItemProvider>()!;
        Assert.All(boxes, b => Assert.DoesNotContain(":is-focused", b.Classes));
        Assert.False(selected.IsSelected);
        ((MenuList)menu.Part(Menu.ListPart)!).Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.All(boxes, b => Assert.Contains(":is-focused", b.Classes));
        Assert.True(selected.IsSelected);
        elsewhere.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.All(boxes, b => Assert.DoesNotContain(":is-focused", b.Classes));
        Assert.False(selected.IsSelected);
    }

    // menu.js's onKeyDown: the keys are the container's only while the menu is focused, its list's focus or not (here a
    // reducer refuses the focus its list's onFocus asks for).
    [AvaloniaFact]
    public void Keys_on_the_list_do_nothing_while_the_menu_isnt_focused()
    {
        var menu = MenuKit.Make(Numbered(5));
        menu.StateReducer = (type, next, current) => type == MenuStateChangeType.Focus ? current : next;
        using var scene = new Scene(menu);
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        list.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.True(list.IsFocused);
        Assert.False(menu.IsMenuFocused);
        scene.Key(Key.Down);
        MenuKit.Press(scene, "i");
        Assert.Equal(-1, menu.HighlightedIndex);
    }

    // Base Web doesn't prevent Page Up, Page Down or Space: a browser scrolls the focused list by them.
    [AvaloniaFact]
    public void Page_Down_and_Space_scroll_the_focused_list_as_a_browser_does_and_move_no_highlight()
    {
        var menu = MenuKit.Make(Numbered(30), Height(300));
        using var scene = new Scene(menu);
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        list.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.Equal(0, menu.HighlightedIndex);
        scene.Key(Key.PageDown);
        var page = list.Offset.Y;
        Assert.True(page > 0);
        Assert.Equal(0, menu.HighlightedIndex);
        // Each is a letter of type-ahead's too ("PageDown", then "PageDown "), which matches nothing and keeps the
        // highlight, scrolled into view as handleAlphaDown does (to the top), before the browser's page.
        MenuKit.Press(scene, " ");
        Assert.Equal(page, list.Offset.Y);
        Assert.Equal(0, menu.HighlightedIndex);
        scene.Key(Key.PageUp);
        Assert.Equal(0, list.Offset.Y);
    }


    // ---- A mouse at rest ----

    // mouseenter and mouseover fire as the mouse comes onto an element, not as it moves on it: the keys' highlight stays.
    [AvaloniaFact]
    public void A_mouse_moving_on_one_option_doesnt_take_the_highlight_back_from_the_keys_nor_focus_the_menu_again()
    {
        var menu = MenuKit.Make(Numbered(8));
        var elsewhere = new Border { Focusable = true, Height = 20 };
        using var scene = new Scene(new StackPanel { Children = { elsewhere, menu } });
        var at = scene.CentreOf(menu.OptionAt(2)!);
        scene.Window.MouseMove(at);
        scene.Pump();
        Assert.Equal(2, menu.HighlightedIndex);
        Assert.True(menu.IsMenuFocused);
        scene.Key(Key.Down);
        scene.Key(Key.Down);
        Assert.Equal(4, menu.HighlightedIndex);
        scene.Window.MouseMove(at + new Vector(1, 1));
        scene.Pump();
        Assert.Equal(4, menu.HighlightedIndex);

        elsewhere.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.False(menu.IsMenuFocused);
        scene.Window.MouseMove(at + new Vector(2, 2));
        scene.Pump();
        Assert.False(menu.IsMenuFocused);
        // Onto another option: mouseover, then mouseenter.
        scene.Window.MouseMove(scene.CentreOf(menu.OptionAt(3)!));
        scene.Pump();
        Assert.True(menu.IsMenuFocused);
        Assert.Equal(3, menu.HighlightedIndex);
    }

    // ---- Made again ----

    // An option's template is a theme's to replace, after its item has come: it keeps the theme's priority.
    [AvaloniaFact]
    public void An_Option_overrides_template_replaces_the_options_own()
    {
        var style = new ControlTheme(typeof(MenuOptionList));
        style.Setters.Add(new Setter(TemplatedControl.TemplateProperty,
            new Avalonia.Controls.Templates.FuncControlTemplate<MenuOptionList>((o, _) => new TextBlock { Text = "custom " + o.Item })));
        var menu = MenuKit.Make(["a", "b"], [new Override { Part = Menu.OptionPart, Style = style }]);
        using var scene = new Scene(menu);
        Assert.Equal("custom a", Assert.IsType<TextBlock>(menu.OptionAt(0)!.GetVisualChildren().Single()).Text);
    }

    // Made again (a new label function here), an option's template is still a theme's to give: no local value over it.
    [AvaloniaFact]
    public void An_option_made_again_still_takes_a_themes_template()
    {
        var menu = MenuKit.Make(["a", "b"]);
        using var scene = new Scene(menu);
        var option = (MenuOptionList)menu.OptionAt(0)!;
        option.GetItemLabel = item => "label " + item;
        scene.Pump();
        Assert.Equal("label a", ((ContentPresenter)option.Part(MenuOptionList.ListItemPart)!).Content);
        var theme = new ControlTheme(typeof(MenuOptionList));
        theme.Setters.Add(new Setter(TemplatedControl.TemplateProperty,
            new Avalonia.Controls.Templates.FuncControlTemplate<MenuOptionList>((o, _) => new TextBlock { Text = "themed" })));
        option.Theme = theme;
        scene.Pump();
        Assert.Equal("themed", Assert.IsType<TextBlock>(option.GetVisualChildren().Single()).Text);
    }

    // A control has one parent: the options made again for the same items take their labels, their child menus and the
    // empty state's message from the ones before.
    [AvaloniaFact]
    public void Made_again_the_options_take_the_controls_of_the_ones_before()
    {
        var label = new TextBlock { Text = "a control" };
        var child = new Menu { ItemsSource = new List<object> { "x", "y" } };
        var props = new ControlTheme(typeof(MenuOptionList));
        props.Setters.Add(new Setter(MenuOptionBase.GetChildMenuProperty, (Func<object, object?>)(item => item is "parent" ? child : null)));
        var items = new ObservableCollection<object> { new MenuItemData { Label = label }, "parent" };
        var menu = new Menu { ItemsSource = items, Overrides = [new Override { Part = Menu.OptionPart, Props = props }] };
        using var scene = PopoverTests.Show(menu);
        items.Add("more");
        scene.Pump();
        Assert.Same(label, ((ContentPresenter)((MenuOptionList)menu.OptionAt(0)!).Part(MenuOptionList.ListItemPart)!).Content);
        Assert.True(label.IsAttachedToVisualTree());
        menu.HighlightedIndex = 1;
        PopoverTests.Settle(scene);
        Assert.Same(child, menu.OptionAt(1)!.ChildMenuPopover!.Content);
        Assert.True(child.IsAttachedToVisualTree());

        var message = new TextBlock { Text = "none" };
        var empty = new Menu { NoResultsMsg = message };
        using var other = new Scene(empty);
        empty.Overrides = [];
        other.Pump();
        Assert.Same(message, ((ContentPresenter)empty.Part(Menu.EmptyStatePart)!).Content);
        Assert.True(message.IsAttachedToVisualTree());
    }

    // ---- Leaving the tree ----

    [AvaloniaFact]
    public void Out_of_the_tree_a_menu_lets_its_letters_and_its_collection_go()
    {
        var items = new ObservableCollection<object>(MenuOracle.Items("FRUIT", null));
        var menu = new Menu { ItemsSource = items };
        var host = new Border { Child = menu };
        using var scene = new Scene(host);
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        list.Focus(NavigationMethod.Tab);
        scene.Pump();
        MenuKit.Press(scene, "b");
        Assert.Equal(2, menu.HighlightedIndex);
        host.Child = null;
        scene.Pump();
        items.Add(new MenuItemData { Label = "Date" });
        Assert.Equal(6, menu.Elements(Menu.OptionPart).Count);
        host.Child = menu;
        scene.Pump();
        Assert.Equal(7, menu.Elements(Menu.OptionPart).Count);
        // Within type-ahead's 500 ms, but its letters went with it: "c", not "bc".
        ((MenuList)menu.Part(Menu.ListPart)!).Focus(NavigationMethod.Tab);
        scene.Pump();
        MenuKit.Press(scene, "c");
        Assert.Equal(4, menu.HighlightedIndex);
    }

    // ---- A child's keys ----

    // A key the child's content leaves goes through its option to the parent's list: not the parent's to scroll by.
    [AvaloniaFact]
    public void Space_in_a_child_menus_content_doesnt_scroll_the_parent()
    {
        var field = new Input();
        var props = new ControlTheme(typeof(MenuOptionList));
        props.Setters.Add(new Setter(MenuOptionBase.GetChildMenuProperty, (Func<object, object?>)(item => item is "Item 1" ? field : null)));
        var parent = new Menu
        {
            ItemsSource = Enumerable.Range(0, 30).Select(i => (object)("Item " + i)).ToList(),
            Overrides = Height(200, [new Override { Part = Menu.OptionPart, Props = props }]),
            Width = 200, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        using var scene = new Scene(parent, width: 600, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        parent.HighlightedIndex = 1;
        PopoverTests.Settle(scene);
        field.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.True(field.IsFocused);
        MenuKit.Press(scene, " ");
        scene.Key(Key.PageDown);
        Assert.Equal(0, ((MenuList)parent.Part(Menu.ListPart)!).Offset.Y);
    }

    // ---- keyboardControlNode (dropdown.js: Select's input keeps the focus, the menu follows its keys) ----

    [AvaloniaFact]
    public void A_keyboard_control_node_drives_the_menu_while_it_is_focused()
    {
        var input = new Input();
        var menu = MenuKit.Make(Numbered(5), initial: new MenuInitialState(1, true));
        menu.KeyboardControlNode = input;
        menu.TypeAhead = false;
        menu.ForceHighlight = true;
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        using var scene = PopoverTests.Show(new StackPanel { Children = { input, menu } });
        input.Focus(NavigationMethod.Tab);
        scene.Pump();
        scene.Key(Key.Down);
        scene.Key(Key.Down);
        Assert.Equal(3, menu.HighlightedIndex);
        scene.Key(Key.Enter);
        Assert.Same(menu.FlatItems[3], Assert.Single(chosen));
        Assert.True(input.IsFocused);

        // The list's own keys are the node's now: focused, it takes none.
        var list = (MenuList)menu.Part(Menu.ListPart)!;
        list.Focus(NavigationMethod.Tab);
        scene.Pump();
        scene.Key(Key.Down);
        Assert.Equal(3, menu.HighlightedIndex);

        // A key the menu takes is its own (Base Web's preventDefault): the text's caret stays.
        input.Focus(NavigationMethod.Tab);
        input.Text = "abc";
        input.CaretIndex = 3;
        menu.IsMenuFocused = true;
        scene.Pump();
        scene.Key(Key.Home);
        Assert.Equal(0, menu.HighlightedIndex);
        Assert.Equal(3, input.CaretIndex);

        // Unfocused, the menu follows no key of the node's.
        list.Focus(NavigationMethod.Tab);
        input.Focus(NavigationMethod.Tab);
        scene.Pump();
        Assert.False(menu.IsMenuFocused);
        scene.Key(Key.Down);
        Assert.Equal(0, menu.HighlightedIndex);
    }

    // ---- Overrides ----

    // An override's plain value replaces the default's however the default reached it (ADR 0001, item 6).
    [AvaloniaFact]
    public void Overrides_reach_the_list_each_option_header_divider_and_the_empty_state()
    {
        Override Style(string part, Type type, AvaloniaProperty property, object value)
        {
            var theme = new ControlTheme(type);
            theme.Setters.Add(new Setter(property, value));
            return new Override { Part = part, Style = theme };
        }

        var fill = new SolidColorBrush(Colors.Transparent);
        var overrides = new OverrideCollection
        {
            Style(Menu.ListPart, typeof(MenuList), Layoutable.WidthProperty, 222.0),
            Style(MenuOptionList.ListItemPart, typeof(ContentPresenter), ContentPresenter.BackgroundProperty, fill),
            Style(Menu.OptgroupHeaderPart, typeof(TextBlock), TextBlock.PaddingProperty, new Thickness(1)),
            Style(Menu.MenuDividerPart, typeof(Border), Layoutable.MarginProperty, new Thickness(2)),
            Style(Menu.EmptyStatePart, typeof(ContentPresenter), ContentPresenter.PaddingProperty, new Thickness(3)),
        };
        var group = new MenuGroup { Label = "G", Items = { new MenuItemData { Label = "a" }, new MenuItemData { Divider = true } } };
        var menu = MenuKit.Make([group], overrides, new MenuInitialState(0, true));
        var empty = MenuKit.Make([], overrides);
        using var scene = new Scene(new StackPanel { Children = { menu, empty } });
        Assert.Equal(222, ((MenuList)menu.Part(Menu.ListPart)!).Bounds.Width);
        // Over the highlight's own fill, a state style's.
        Assert.Same(fill, ((ContentPresenter)((MenuOptionList)menu.OptionAt(0)!).Part(MenuOptionList.ListItemPart)!).Background);
        Assert.Equal(new Thickness(1), ((TextBlock)menu.Part(Menu.OptgroupHeaderPart)!).Padding);
        Assert.Equal(new Thickness(2), ((Border)menu.Part(Menu.MenuDividerPart)!).Margin);
        Assert.Equal(new Thickness(3), ((ContentPresenter)empty.Part(Menu.EmptyStatePart)!).Padding);
    }

    // menu.js spreads the Option override's props last: an option's own overrides replace the menu's for its parts
    // (dropdown.js gives the options a ListItem of its own this way).
    [AvaloniaFact]
    public void An_options_own_overrides_replace_the_menus_for_its_parts()
    {
        var own = new ControlTheme(typeof(ContentPresenter));
        own.Setters.Add(new Setter(ContentPresenter.PaddingProperty, new Thickness(5)));
        var menus = new ControlTheme(typeof(ContentPresenter));
        menus.Setters.Add(new Setter(ContentPresenter.PaddingProperty, new Thickness(9)));
        var props = new ControlTheme(typeof(MenuOptionList));
        props.Setters.Add(new Setter(MenuOptionBase.OverridesProperty, new OverrideCollection { new Override { Part = MenuOptionList.ListItemPart, Style = own } }));
        var menu = MenuKit.Make(Numbered(2), [new Override { Part = MenuOptionList.ListItemPart, Style = menus }, new Override { Part = Menu.OptionPart, Props = props }]);
        using var scene = new Scene(menu);
        Assert.Equal(new Thickness(5), ((ContentPresenter)((MenuOptionList)menu.OptionAt(0)!).Part(MenuOptionList.ListItemPart)!).Padding);
    }

    // The documentation's Overrides note: an Option override's component, OptionProfile, makes profile options.
    [AvaloniaFact]
    public void An_Option_override_whose_theme_targets_the_profile_option_makes_profile_options()
    {
        var menu = MenuKit.Make([new Person("A", "B", "C")], MenuKit.OptionProps(profile: true));
        using var scene = new Scene(menu);
        Assert.IsType<MenuOptionProfile>(menu.OptionAt(0));
        menu.Overrides = null;
        scene.Pump();
        Assert.IsType<MenuOptionList>(menu.OptionAt(0));
        menu.Overrides = [new Override { Part = Menu.OptionPart, Component = new ControlTheme(typeof(MenuOptionProfile)) }];
        scene.Pump();
        Assert.IsType<MenuOptionProfile>(menu.OptionAt(0));
    }

    // ---- Links ----

    // option-list.js: an href with renderHrefAsAnchor is a link round the label; choosing it is a click on the option all
    // the same. A link without a scheme is opened by https; a relative one, which a page would resolve, not at all.
    [AvaloniaFact]
    public void An_href_option_is_chosen_by_a_click_on_its_link_and_its_link_is_resolved_as_a_browser_would()
    {
        var menu = MenuKit.Make(MenuOracle.Items("HREF", null));
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        using var scene = new Scene(menu);
        var anchor = (Visual)((MenuOptionList)menu.OptionAt(1)!).Part(MenuOptionList.ListItemAnchorPart)!;
        scene.Click(anchor);
        Assert.Equal("Orange", ((MenuItemData)Assert.Single(chosen)).Label);
        Assert.Equal(new Uri("https://www.example.com/orange"), MenuOptionList.LinkOf("//www.example.com/orange"));
        Assert.Equal(new Uri("mailto:a@example.com"), MenuOptionList.LinkOf("mailto:a@example.com"));
        Assert.Null(MenuOptionList.LinkOf("#a"));
        Assert.Null(MenuOptionList.LinkOf("/apple"));
    }


    // A browser follows the link a click was on whatever onItemSelect does: here it makes the menu again.
    [AvaloniaFact]
    public void A_links_click_follows_it_though_ItemSelect_makes_the_menu_again()
    {
        var menu = MenuKit.Make(MenuOracle.Items("HREF", null));
        menu.ItemSelect += (_, _) => menu.ItemsSource = new List<object> { "other" };
        var followed = new List<Uri>();
        void Follow(Uri u) => followed.Add(u);
        MenuOptionList.Followed += Follow;
        try
        {
            using var scene = new Scene(menu);
            scene.Click((Visual)((MenuOptionList)menu.OptionAt(2)!).Part(MenuOptionList.ListItemAnchorPart)!);
            Assert.Equal(new Uri("https://www.example.com/strawberry"), Assert.Single(followed));
            Assert.Equal("other", Assert.Single(menu.FlatItems));
        }
        finally
        {
            MenuOptionList.Followed -= Follow;
        }
    }

    /// <summary>A collection that counts who follows it.</summary>
    private sealed class Counted : List<object>, System.Collections.Specialized.INotifyCollectionChanged
    {
        private System.Collections.Specialized.NotifyCollectionChangedEventHandler? _changed;

        public int Followers { get; private set; }

        public event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add { _changed += value; Followers++; }
            remove { _changed -= value; Followers--; }
        }
    }

    [AvaloniaFact]
    public void A_menu_follows_its_collection_only_while_it_is_in_the_tree()
    {
        var items = new Counted { "a" };
        var menu = new Menu { ItemsSource = items };
        Assert.Equal(0, items.Followers);
        var host = new Border { Child = menu };
        using var scene = new Scene(host);
        Assert.Equal(1, items.Followers);
        host.Child = null;
        Assert.Equal(0, items.Followers);
    }

    // A picture that isn't an image is a browser's broken image: no picture, the option drawn.
    [AvaloniaFact]
    public void A_profile_picture_that_isnt_an_image_is_none()
    {
        var path = Path.Combine(Path.GetTempPath(), $"metered-menu-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, "not an image");
        try
        {
            var props = new ControlTheme(typeof(MenuOptionProfile));
            props.Setters.Add(new Setter(MenuOptionProfile.GetProfileItemLabelsProperty, (Func<object?, MenuProfileLabels?>)(_ => new MenuProfileLabels("Title"))));
            props.Setters.Add(new Setter(MenuOptionProfile.GetProfileItemImgProperty, (Func<object?, object?>)(_ => path)));
            var menu = MenuKit.Make(["a"], [new Override { Part = Menu.OptionPart, Props = props }]);
            using var scene = new Scene(menu);
            var option = (MenuOptionProfile)menu.OptionAt(0)!;
            Assert.Null(option.Part(MenuOptionProfile.ProfileImgPart));
            Assert.Equal("Title", ((TextBlock)option.Part(MenuOptionProfile.ProfileTitlePart)!).Text);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ---- UI Automation ----

    [AvaloniaFact]
    public void UI_Automation_names_the_list_and_selecting_an_option_chooses_it_but_not_a_disabled_one()
    {
        var menu = MenuKit.Make(Numbered(3, i => i == 1));
        var chosen = new List<object>();
        menu.ItemSelect += (_, e) => chosen.Add(e.Item);
        using var scene = new Scene(menu);
        var list = MenuKit.Peer((Control)menu.Part(Menu.ListPart)!);
        Assert.Equal("Menu", list.GetName());
        AutomationProperties.SetName(menu, "Actions");
        Assert.Equal("Actions", list.GetName());
        Assert.True(list.IsControlElement());
        // Its children in the control view are the options, the boxes round them nothing of their own; each option's parent
        // in that view the list, the peer that lists it (#169).
        Assert.Equal(["Item 0", "Item 1", "Item 2"], MenuKit.ControlChildren(list).Select(p => p.GetName()));
        Assert.All(MenuKit.ControlChildren(list), p => Assert.Same(list, MenuKit.ControlParent(p)));
        // The menu round it is no element of its own in the control view.
        Assert.False(MenuKit.Peer(menu).IsControlElement());

        MenuKit.Peer(menu.OptionAt(2)!).GetProvider<ISelectionItemProvider>()!.Select();
        Assert.Same(menu.FlatItems[2], Assert.Single(chosen));
        Assert.Equal(2, menu.HighlightedIndex);
        Assert.Throws<ElementNotEnabledException>(() => MenuKit.Peer(menu.OptionAt(1)!).GetProvider<ISelectionItemProvider>()!.Select());
        Assert.Single(chosen);
    }

    // ---- Items ----

    [AvaloniaFact]
    public void The_options_follow_the_items_their_collection_and_a_groups()
    {
        var items = new ObservableCollection<object> { new MenuItemData { Label = "a" } };
        var menu = new Menu { ItemsSource = items };
        using var scene = new Scene(menu);
        Assert.Single(menu.Elements(Menu.OptionPart));
        items.Add(new MenuItemData { Label = "b" });
        scene.Pump();
        Assert.Equal(2, menu.Elements(Menu.OptionPart).Count);
        var group = new MenuGroup { Label = "G" };
        items.Add(group);
        scene.Pump();
        Assert.Single(menu.Elements(Menu.OptgroupHeaderPart));
        group.Items.Add("c");
        scene.Pump();
        Assert.Equal(3, menu.Elements(Menu.OptionPart).Count);
        // A string is its own label.
        Assert.Equal("c", ((ContentPresenter)((MenuOptionList)menu.OptionAt(2)!).Part(MenuOptionList.ListItemPart)!).Content);

        // XAML's content, when there is no ItemsSource.
        var own = new Menu { Items = { "x", new MenuItemData { Divider = true }, "y" } };
        using var other = new Scene(own);
        Assert.Equal(2, own.Elements(Menu.OptionPart).Count);
        Assert.Single(own.Elements(Menu.MenuDividerPart));
        own.ItemsSource = items;
        other.Pump();
        Assert.Equal(3, own.Elements(Menu.OptionPart).Count);
    }

    [AvaloniaFact]
    public void The_empty_states_message_is_any_content()
    {
        var message = new TextBlock { Text = "Nothing" };
        var menu = new Menu { NoResultsMsg = message };
        using var scene = new Scene(menu);
        Assert.Same(message, ((ContentPresenter)menu.Part(Menu.EmptyStatePart)!).Content);
        Assert.True(message.IsVisible && message.Bounds.Width > 0);
    }

    // menu.js marks the empty state aria-live="polite" and aria-atomic whatever its message (#184): a control as the message
    // is under an element the control view shows, polite, named by the whole message; the control's own elements keep their
    // place under it, each one's parent the peer that lists it. Base Web leaves the element's type and name to the browser:
    // a group, and the names joined by spaces, are Metered's own (Menu's known difference 17), as is following a name that
    // changes in place, which a browser's live region says (Avalonia's Windows provider raises a live region's change on a
    // name change, docs/avalonia-issues.md §6).
    [AvaloniaFact]
    public void An_empty_states_message_that_is_a_control_is_in_a_live_region_UI_Automation_shows()
    {
        var text = new TextBlock { Text = "Nothing" };
        var again = new Avalonia.Controls.Button { Content = "Try again" };
        var menu = new Menu { NoResultsMsg = new StackPanel { Children = { text, again } } };
        using var scene = new Scene(menu);
        var empty = MenuOracle.Data.Structure.Single(c => c.Name == "empty").Elements.Single(e => e.Part == "EmptyState");
        var state = MenuKit.AssertLiveRegion(menu, "Nothing Try again", empty.AriaLive, empty.AriaAtomic);
        Assert.Same(MenuKit.Peer((Control)menu.Part(Menu.EmptyStatePart)!), state);
        Assert.Equal(AutomationControlType.Group, state.GetAutomationControlType());
        Assert.Equal([MenuKit.Peer(text), MenuKit.Peer(again)], MenuKit.ControlChildren(state));
        Assert.All(MenuKit.ControlChildren(state), p => Assert.Same(state, MenuKit.ControlParent(p)));
        Assert.Equal(AutomationLiveSetting.Off, AutomationProperties.GetLiveSetting(text));

        // Its text changed in place: its name follows, its change raised.
        var changes = new List<(object? Old, object? New)>();
        state.PropertyChanged += (_, e) => { if (e.Property == AutomationElementIdentifiers.NameProperty) changes.Add((e.OldValue, e.NewValue)); };
        text.Text = "Still nothing";
        Assert.Equal([("Nothing Try again", "Still nothing Try again")], changes);
        Assert.Equal("Still nothing Try again", state.GetName());

        changes.Clear();

        // Named by an app, its own name; a blank one is none.
        var part = (Control)menu.Part(Menu.EmptyStatePart)!;
        AutomationProperties.SetName(part, "Empty");
        Assert.Equal("Empty", state.GetName());
        AutomationProperties.SetName(part, " ");
        Assert.Equal("Still nothing Try again", state.GetName());

        // A text block of the app's is a control as any other: a group round it, the text block its own element.
        var block = new TextBlock { Text = "Gone" };
        menu.NoResultsMsg = block;
        scene.Pump();
        var round = MenuKit.AssertLiveRegion(menu, "Gone", empty.AriaLive, empty.AriaAtomic);
        Assert.Same(MenuKit.Peer((Control)menu.Part(Menu.EmptyStatePart)!), round);
        Assert.Equal(AutomationControlType.Group, round.GetAutomationControlType());
        // The part let go as the menu is made again raised no empty name.
        Assert.Empty(changes);
        Assert.Equal([MenuKit.Peer(block)], MenuKit.ControlChildren(round));
        Assert.Equal(AutomationLiveSetting.Off, AutomationProperties.GetLiveSetting(block));

        // Its message text again: the text block made from it the live region, the part passed over.
        menu.NoResultsMsg = "None";
        scene.Pump();
        var now = MenuKit.AssertLiveRegion(menu, "None", empty.AriaLive, empty.AriaAtomic);
        Assert.Same(MenuKit.Peer(((ContentPresenter)menu.Part(Menu.EmptyStatePart)!).Child!), now);
        Assert.Equal(AutomationControlType.Text, now.GetAutomationControlType());
        Assert.False(MenuKit.Peer((Control)menu.Part(Menu.EmptyStatePart)!).IsControlElement());
        Assert.Equal(AutomationLiveSetting.Off, AutomationProperties.GetLiveSetting(block));

        // A part let go follows its message no more: the message's peer holds no handler of its peer (Avalonia's event's
        // field, read by reflection, as nothing it raises shows a handler left behind).
        static IEnumerable<object?> Listeners(AutomationPeer peer) =>
            ((Delegate?)typeof(AutomationPeer).GetField(nameof(AutomationPeer.PropertyChanged), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(peer))?.GetInvocationList().Select(d => d.Target) ?? [];
        Assert.DoesNotContain(round, Listeners(MenuKit.Peer(block)));
        Assert.DoesNotContain(state, Listeners(MenuKit.Peer(text)));
    }

    // Base Web's getOverrides spreads an override's props over menu.js's own, aria-live="polite" among them: an EmptyState
    // override's theme setting the live setting replaces it (#210), its style's (Off) and its props' (Assertive), for a text
    // message (the text block made from it the live region) and a control (the part's group round it). With none, polite.
    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void An_EmptyState_overrides_live_setting_replaces_menu_js_polite(bool props, bool control)
    {
        var expected = props ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Off;
        var theme = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(AutomationProperties.LiveSettingProperty, expected) } };
        var entry = props ? new Override { Part = Menu.EmptyStatePart, Props = theme } : new Override { Part = Menu.EmptyStatePart, Style = theme };
        var menu = new Menu { Overrides = [entry], NoResultsMsg = control ? new TextBlock { Text = "Nothing" } : "Nothing" };
        var plain = new Menu { NoResultsMsg = control ? new TextBlock { Text = "Nothing" } : "Nothing" };
        using var scene = new Scene(new StackPanel { Children = { menu, plain } });
        Assert.Equal(expected, EmptyStateLiveRegion(menu).GetLiveSetting());
        var empty = MenuOracle.Data.Structure.Single(c => c.Name == "empty").Elements.Single(e => e.Part == "EmptyState");
        MenuKit.AssertLiveRegion(plain, "Nothing", empty.AriaLive, empty.AriaAtomic);

        // The override taken away: menu.js's polite again.
        menu.Overrides = null;
        scene.Pump();
        MenuKit.AssertLiveRegion(menu, "Nothing", empty.AriaLive, empty.AriaAtomic);
    }

    // An EmptyState override added to the menu's collection while it is shown gives the part its theme in place (the menu
    // isn't made again): the text block made from a text message follows its new live setting, and its old one when the
    // override goes.
    [AvaloniaFact]
    public void An_EmptyState_override_added_while_shown_reaches_the_text_blocks_live_setting()
    {
        var overrides = new OverrideCollection();
        var menu = new Menu { Overrides = overrides, NoResultsMsg = "Nothing" };
        using var scene = new Scene(menu);
        var part = menu.Part(Menu.EmptyStatePart);
        Assert.Equal(AutomationLiveSetting.Polite, EmptyStateLiveRegion(menu).GetLiveSetting());
        var theme = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(AutomationProperties.LiveSettingProperty, AutomationLiveSetting.Off) } };
        overrides.Add(new Override { Part = Menu.EmptyStatePart, Style = theme });
        scene.Pump();
        Assert.Same(part, menu.Part(Menu.EmptyStatePart));
        Assert.Equal(AutomationLiveSetting.Off, EmptyStateLiveRegion(menu).GetLiveSetting());
        overrides.Clear();
        scene.Pump();
        Assert.Same(part, menu.Part(Menu.EmptyStatePart));
        Assert.Equal(AutomationLiveSetting.Polite, EmptyStateLiveRegion(menu).GetLiveSetting());
    }

    // menu.js gives an EmptyState override's component aria-live="polite" too: a component theme that sets no live setting
    // (no Menu.StyledEmptyState under it) leaves it polite, as does a part on its own.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_EmptyState_component_override_keeps_menu_js_polite(bool control)
    {
        var component = new ControlTheme(typeof(ContentPresenter)) { Setters = { new Setter(ContentPresenter.PaddingProperty, new Thickness(3)) } };
        var menu = new Menu
        {
            Overrides = [new Override { Part = Menu.EmptyStatePart, Component = component }],
            NoResultsMsg = control ? new TextBlock { Text = "Nothing" } : "Nothing",
        };
        var alone = new MenuEmptyState { Content = new TextBlock { Text = "Alone" } };
        using var scene = new Scene(new StackPanel { Children = { menu, alone } });
        Assert.Equal(new Thickness(3), ((ContentPresenter)menu.Part(Menu.EmptyStatePart)!).Padding);
        Assert.Equal(AutomationLiveSetting.Polite, EmptyStateLiveRegion(menu).GetLiveSetting());
        Assert.Equal(AutomationLiveSetting.Polite, MenuKit.Peer(alone).GetLiveSetting());
    }

    /// <summary>The peer of the empty state's live region: a text message's text block, or the part round a control.</summary>
    internal static AutomationPeer EmptyStateLiveRegion(Menu menu)
    {
        var part = (ContentPresenter)menu.Part(Menu.EmptyStatePart)!;
        return MenuKit.Peer(part.Content is not Control && part.Child is TextBlock made ? made : part);
    }

    // The part taken out of the tree and shown again follows its message's names still (a menu shown again makes its parts
    // again, so the part alone).
    [AvaloniaFact]
    public void An_empty_state_shown_again_follows_its_messages_names()
    {
        var text = new TextBlock { Text = "Nothing" };
        var part = new MenuEmptyState { Content = new StackPanel { Children = { text } } };
        var host = new StackPanel { Children = { part } };
        using var scene = new Scene(host);
        var peer = MenuKit.Peer(part);
        Assert.Equal("Nothing", peer.GetName());
        var changes = new List<object?>();
        peer.PropertyChanged += (_, e) => { if (e.Property == AutomationElementIdentifiers.NameProperty) changes.Add(e.NewValue); };
        host.Children.Remove(part);
        text.Text = "Out";
        Assert.Empty(changes);
        // Its name read while nothing raised it: raised all the same once it is shown.
        Assert.Equal("Out", peer.GetName());
        host.Children.Add(part);
        scene.Pump();
        text.Text = "Back";
        Assert.Equal(["Out", "Back"], changes);
    }

    // ---- Keys by name ----

    // stateful-container.js reads event.key: a printable key's character, any other's name.
    [AvaloniaFact]
    public void A_key_is_named_as_the_DOM_names_it()
    {
        static string Name(Key key, string? symbol = null) => MenuKeys.Name(new KeyEventArgs { Key = key, KeySymbol = symbol });
        Assert.Equal("a", Name(Key.A));
        Assert.Equal("Q", Name(Key.Q, "Q"));
        Assert.Equal("é", Name(Key.Oem7, "é"));
        Assert.Equal(" ", Name(Key.Space));
        Assert.Equal("Shift", Name(Key.RightShift));
        Assert.Equal("Control", Name(Key.LeftCtrl));
        Assert.Equal("Meta", Name(Key.LWin));
        Assert.Equal("F5", Name(Key.F5));
        Assert.Equal("Escape", Name(Key.Escape, "\x1b"));
        Assert.Equal("Backspace", Name(Key.Back, "\b"));
        Assert.Equal("7", Name(Key.D7));
        // An input method's key, its committing Enter too: "Process" (keyCode 229), never Enter's choice.
        Assert.Equal("Process", Name(Key.ImeProcessed));
    }
}
