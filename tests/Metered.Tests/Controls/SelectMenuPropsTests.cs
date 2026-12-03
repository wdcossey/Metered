using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Styling;
using Metered.Controls;
using Menu = Metered.Controls.Menu;

namespace Metered.Tests.Controls;

/// <summary>
/// What a select's dropdown gives its menu and its options (#227), against Base Web's (tools/reference/select.js,
/// <c>menuProps</c> and <c>nested</c>): dropdown.js spreads a StatefulMenu override's props after its own (noResultsMsg,
/// typeAhead, forceHighlight, keyboardControlNode, initialState), so each one given wins; and its Option props give each
/// option a ListItem of DropdownListItem's, over which mergeOverrides merges the app's Option override's nested overrides.
/// </summary>
public class SelectMenuPropsTests
{
    public static TheoryData<string, bool> MenuPropsCases()
    {
        var data = new TheoryData<string, bool>();
        foreach (var c in SelectOracle.Data.MenuProps)
        {
            data.Add(c.Name, false);
            data.Add(c.Name, true);
        }

        return data;
    }

    // Each case's StatefulMenu props as a theme of the menu's (or, based, a theme its setters' base, as an app may write one,
    // used as it is: ADR 0001); the menu dropdown.js renders given what Base Web gives it.
    [AvaloniaTheory]
    [MemberData(nameof(MenuPropsCases))]
    public void A_StatefulMenu_overrides_props_win_over_the_dropdowns_own(string name, bool based)
    {
        var c = SelectOracle.Data.MenuProps.Single(x => x.Name == name);
        var options = c.Options is not null ? SelectOracle.Options(c.Options) : SelectOracle.Options(null, c.OptionsGiven);
        var app = new TextBox();
        var select = new Select { Options = options, Value = SelectOracle.Value(options, c.Value), NoResultsMsg = c.NoResultsMsg };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        var props = new ControlTheme(typeof(Menu));
        foreach (var p in c.Props.EnumerateObject())
        {
            switch (p.Name)
            {
                case "noResultsMsg": props.Setters.Add(new Setter(Menu.NoResultsMsgProperty, p.Value.GetString())); break;
                case "typeAhead": props.Setters.Add(new Setter(Menu.TypeAheadProperty, p.Value.GetBoolean())); break;
                case "forceHighlight": props.Setters.Add(new Setter(Menu.ForceHighlightProperty, p.Value.GetBoolean())); break;
                case "keyboardControlNode":
                    Assert.Equal("app", p.Value.GetString());
                    // A control can't be a setter's value: a binding to it, as Base Web's ref.
                    props.Setters.Add(new Setter(Menu.KeyboardControlNodeProperty, new Avalonia.Data.ReflectionBinding(".") { Source = app }));
                    break;
                case "initialState":
                    foreach (var s in p.Value.EnumerateObject())
                    {
                        if (s.Name == "highlightedIndex") props.Setters.Add(new Setter(Menu.HighlightedIndexProperty, s.Value.GetInt32()));
                        else if (s.Name == "isFocused") props.Setters.Add(new Setter(Menu.IsMenuFocusedProperty, s.Value.GetBoolean()));
                        else throw new InvalidOperationException(s.Name);
                    }

                    break;
                default: throw new InvalidOperationException(p.Name);
            }
        }

        if (based)
        {
            Assert.True(scene.Window.TryFindResource(typeof(Menu), out var own));
            props.BasedOn = (ControlTheme)own!;
            props = new ControlTheme(typeof(Menu)) { BasedOn = props, Setters = { new Setter(Layoutable.MinWidthProperty, 1.0) } };
        }

        select.Overrides = [new Override { Part = Select.StatefulMenuPart, Props = props }];
        select.SetDropdownOpen(true);
        scene.Pump();
        var menu = select.DropdownMenu!;
        var m = c.Menu;
        Assert.Equal(m.NoResultsMsg, menu.NoResultsMsg as string);
        Assert.Equal(m.TypeAhead, menu.TypeAhead);
        Assert.Equal(m.ForceHighlight, menu.ForceHighlight);
        Assert.Same(m.KeyboardControlNode == "app" ? app : select, menu.KeyboardControlNode);
        Assert.Equal(m.InitialState.HighlightedIndex, menu.InitialState.HighlightedIndex);
        Assert.Equal(m.InitialState.IsFocused, menu.InitialState.IsFocused);
        var empty = menu.Elements(Menu.EmptyStatePart).Cast<ContentPresenter>().SingleOrDefault();
        Assert.Equal(c.EmptyState, empty?.Content as string);
        // Shown, the Popover renders it again: its componentDidUpdate's state.
        Assert.Equal(c.Updated.HighlightedIndex, menu.HighlightedIndex);
        Assert.Equal(c.Updated.IsFocused, menu.IsMenuFocused);
        // The override gone while it is shown: the container's state stays (initialState read once, in its constructor).
        select.Overrides = null;
        scene.Pump();
        Assert.Same(menu, select.DropdownMenu);
        Assert.Equal(c.Updated.HighlightedIndex, menu.HighlightedIndex);
        Assert.Equal(c.Updated.IsFocused, menu.IsMenuFocused);
    }

    // The override taken away while the dropdown is open: the select's own values again, as Base Web renders the menu again
    // with dropdown.js's props alone (initialState read once, as the container's constructor reads it).
    [AvaloniaFact]
    public void The_dropdowns_own_props_come_back_when_the_override_goes()
    {
        var c = SelectOracle.Data.MenuProps.Single(x => x.Name == "none");
        var options = SelectOracle.Options(c.Options);
        var select = new Select { Options = options };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        select.Overrides =
        [
            new Override
            {
                Part = Select.StatefulMenuPart,
                Props = new ControlTheme(typeof(Menu))
                {
                    Setters = { new Setter(Menu.TypeAheadProperty, true), new Setter(Menu.ForceHighlightProperty, false), new Setter(Menu.NoResultsMsgProperty, "Nada") },
                },
            },
        ];
        select.SetDropdownOpen(true);
        scene.Pump();
        var menu = select.DropdownMenu!;
        Assert.True(menu.TypeAhead);
        select.Overrides = null;
        scene.Pump();
        Assert.Same(menu, select.DropdownMenu);
        Assert.Equal(c.Menu.TypeAhead, menu.TypeAhead);
        Assert.Equal(c.Menu.ForceHighlight, menu.ForceHighlight);
        Assert.Equal(c.Menu.NoResultsMsg, menu.NoResultsMsg as string);
        Assert.Same(select, menu.KeyboardControlNode);
    }

    // stateful-container.js reads keyboardControlNode once, in its constructor: the app's stays while the menu is shown,
    // whatever the overrides become, and the select's comes with the next menu.
    [AvaloniaFact]
    public void An_overrides_keyboardControlNode_is_read_as_the_menu_is_made()
    {
        var c = SelectOracle.Data.MenuProps.Single(x => x.Name == "keyboardControlNode");
        Assert.Equal("app", c.Menu.KeyboardControlNode);
        var select = new Select { Options = SelectOracle.Options(c.Options) };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        var app = new TextBox();
        select.Overrides =
        [
            new Override
            {
                Part = Select.StatefulMenuPart,
                Props = new ControlTheme(typeof(Menu)) { Setters = { new Setter(Menu.KeyboardControlNodeProperty, new Avalonia.Data.ReflectionBinding(".") { Source = app }) } },
            },
        ];
        select.SetDropdownOpen(true);
        scene.Pump();
        var menu = select.DropdownMenu!;
        Assert.Same(app, menu.KeyboardControlNode);
        select.Overrides = null;
        scene.Pump();
        Assert.Same(app, menu.KeyboardControlNode);
        select.SetDropdownOpen(false);
        scene.Pump();
        select.SetDropdownOpen(true);
        scene.Pump();
        Assert.Same(select, select.DropdownMenu!.KeyboardControlNode);
    }

    // mergeOverride deep-merges the nested ListItem's style over DropdownListItem's whole: a DropdownListItem theme with a base
    // of its own (used as it is, ADR 0001) keeps its base's setters under the nested ones.
    [AvaloniaFact]
    public void A_DropdownListItem_theme_with_a_base_keeps_it_under_the_nested_style()
    {
        var c = SelectOracle.Data.Nested.Single(x => x.Name == "the nested ListItem style wins");
        var select = new Select { Options = SelectOracle.Options("OPTIONS") };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        Assert.True(scene.Window.TryFindResource("Menu.StyledListItem", out var listItem));
        // DropdownListItem's min-height on the base, its opacity on the theme.
        var baseTheme = new ControlTheme(typeof(ContentPresenter)) { BasedOn = (ControlTheme)listItem!, Setters = { new Setter(Layoutable.MinHeightProperty, c.ListItem.Style!.MinHeight!.Value) } };
        var dropdownListItem = new ControlTheme(typeof(ContentPresenter)) { BasedOn = baseTheme, Setters = { new Setter(Visual.OpacityProperty, c.ListItem.Style!.Opacity!.Value) } };
        select.Overrides =
        [
            new Override { Part = Select.DropdownListItemPart, Style = dropdownListItem },
            new Override { Part = Select.DropdownOptionPart, Props = OptionProps(c.DropdownOption!, dropdownListItem) },
        ];
        select.SetDropdownOpen(true);
        scene.Pump();
        var option = select.DropdownMenu!.Elements(Menu.OptionPart).Cast<MenuOptionList>().First();
        var item = (ContentPresenter)option.Part(MenuOptionList.ListItemPart)!;
        Assert.Equal(c.Style!.Opacity, item.Opacity);
        Assert.Equal(c.Style!.MinHeight, item.MinHeight);
        Assert.IsType<SelectOptionContent>(item.Content);
    }

    // An override given while the dropdown is open: Base Web renders the menu again with its props spread over dropdown.js's.
    [AvaloniaFact]
    public void An_overrides_props_given_while_open_win_over_the_dropdowns_own()
    {
        var c = SelectOracle.Data.MenuProps.Single(x => x.Name == "noResultsMsg");
        var options = SelectOracle.Options(null, c.OptionsGiven);
        var select = new Select { Options = options, NoResultsMsg = c.NoResultsMsg };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        select.SetDropdownOpen(true);
        scene.Pump();
        var menu = select.DropdownMenu!;
        Assert.Equal(c.NoResultsMsg, menu.NoResultsMsg as string);
        select.Overrides =
        [
            new Override
            {
                Part = Select.StatefulMenuPart,
                Props = new ControlTheme(typeof(Menu)) { Setters = { new Setter(Menu.NoResultsMsgProperty, c.Props.GetProperty("noResultsMsg").GetString()) } },
            },
        ];
        scene.Pump();
        Assert.Same(menu, select.DropdownMenu);
        Assert.Equal(c.Menu.NoResultsMsg, menu.NoResultsMsg as string);
        Assert.Equal(c.EmptyState, menu.Elements(Menu.EmptyStatePart).Cast<ContentPresenter>().Single().Content as string);
    }

    private static ControlTheme ItemStyle(SelectItemStyle? style)
    {
        var theme = new ControlTheme(typeof(ContentPresenter));
        if (style?.Opacity is { } o) theme.Setters.Add(new Setter(Visual.OpacityProperty, o));
        if (style?.MinHeight is { } h) theme.Setters.Add(new Setter(Layoutable.MinHeightProperty, h));
        return theme;
    }

    /// <summary>A case's nested overrides as an Option override's props: a setter of the option's own overrides.</summary>
    private static ControlTheme OptionProps(Dictionary<string, SelectGivenOverride> nested, ControlTheme appComponent)
    {
        var overrides = new OverrideCollection();
        foreach (var (part, o) in nested)
        {
            overrides.Add(new Override
            {
                Part = part,
                Component = o.Component == "app" ? appComponent : null,
                Style = o.Style is null ? null : ItemStyle(o.Style),
            });
        }

        return new ControlTheme(typeof(MenuOptionList)) { Setters = { new Setter(MenuOptionBase.OverridesProperty, overrides) } };
    }

    public static TheoryData<string> NestedCases() => [.. SelectOracle.Data.Nested.Select(c => c.Name)];

    // DropdownListItem's style, and the nested overrides of a DropdownOption override's props or of a StatefulMenu override's
    // Option's (which replaces DropdownOption, as dropdown.js spreads it after): the first option's ListItem as Base Web
    // renders it, its component the app's where a nested one gives one, its style merged.
    [AvaloniaTheory]
    [MemberData(nameof(NestedCases))]
    public void An_Option_overrides_nested_overrides_merge_over_the_dropdowns_ListItem(string name)
    {
        var c = SelectOracle.Data.Nested.Single(x => x.Name == name);
        var options = SelectOracle.Options("OPTIONS");
        var select = new Select { Options = options };
        var (scene, _) = SelectKit.Page(select);
        using var _s = scene;
        Assert.True(scene.Window.TryFindResource("Menu.StyledListItem", out var listItem));
        // The app's component: Base Web's ListItem's look, marked as the app's.
        var appComponent = new ControlTheme(typeof(ContentPresenter)) { BasedOn = (ControlTheme)listItem!, Setters = { new Setter(Control.TagProperty, "app") } };
        var overrides = new OverrideCollection { new Override { Part = Select.DropdownListItemPart, Style = ItemStyle(c.ListItem.Style) } };
        if (c.DropdownOption is { } d) overrides.Add(new Override { Part = Select.DropdownOptionPart, Props = OptionProps(d, appComponent) });
        if (c.MenuOption is { } m)
        {
            var menuOverrides = new OverrideCollection { new Override { Part = Menu.OptionPart, Props = OptionProps(m, appComponent) } };
            overrides.Add(new Override
            {
                Part = Select.StatefulMenuPart,
                Props = new ControlTheme(typeof(Menu)) { Setters = { new Setter(Menu.OverridesProperty, menuOverrides) } },
            });
        }

        select.Overrides = overrides;
        select.SetDropdownOpen(true);
        scene.Pump();
        var option = select.DropdownMenu!.Elements(Menu.OptionPart).Cast<MenuOptionList>().First();
        var item = (ContentPresenter)option.Part(MenuOptionList.ListItemPart)!;
        Assert.Equal(c.Component == "app" ? "app" : null, item.Tag);
        Assert.Equal(c.Style?.Opacity ?? 1, item.Opacity);
        Assert.Equal(c.Style?.MinHeight ?? 0, item.MinHeight);
        // The dropdown's getItemLabel still under it (its Option props, deep-merged under the app's).
        Assert.IsType<SelectOptionContent>(item.Content);
    }
}
