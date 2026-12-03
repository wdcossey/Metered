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
/// An Option override's nested overrides in a plain menu (#227), against Base Web's (tools/reference/menu.js,
/// <c>optionOverrides</c>): menu.js gives each option <c>overrides: props.overrides</c>, the menu's, and spreads the Option
/// override's props after, so the nested ones replace the menu's whole for its options, with no merge.
/// </summary>
public class MenuOptionOverridesTests
{
    private static ControlTheme ItemStyle(MenuItemStyle? style)
    {
        var theme = new ControlTheme(typeof(ContentPresenter));
        if (style?.Opacity is { } o) theme.Setters.Add(new Setter(Visual.OpacityProperty, o));
        if (style?.MinHeight is { } h) theme.Setters.Add(new Setter(Layoutable.MinHeightProperty, h));
        return theme;
    }

    private static OverrideCollection Given(Dictionary<string, MenuGivenOverride> given) =>
        [.. given.Select(g => new Override { Part = g.Key, Style = ItemStyle(g.Value.Style) })];

    public static TheoryData<string, string> Cases()
    {
        var data = new TheoryData<string, string>();
        foreach (var c in MenuOracle.Data.OptionOverrides)
        {
            // The Option override's nested overrides in its props theme, its style theme, or a theme its props are based on.
            foreach (var where in new[] { "props", "style", "based" }) data.Add(c.Name, where);
        }

        return data;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Cases))]
    public void An_Option_overrides_nested_overrides_replace_the_menus_for_its_options(string name, string where)
    {
        var c = MenuOracle.Data.OptionOverrides.Single(x => x.Name == name);
        var overrides = Given(c.Menu);
        var menu = MenuKit.Make(MenuOracle.Items("BASIC", null), overrides);
        using var scene = new Scene(menu);
        if (c.Option is { } nested)
        {
            var setter = new Setter(MenuOptionBase.OverridesProperty, Given(nested));
            var option = new Override { Part = Menu.OptionPart };
            switch (where)
            {
                case "props": option.Props = new ControlTheme(typeof(MenuOptionList)) { Setters = { setter } }; break;
                case "style": option.Style = new ControlTheme(typeof(MenuOptionList)) { Setters = { setter } }; break;
                default:
                    // A props theme with a base of its own, used as it is (ADR 0001); an option has no theme of its own to go under it.
                    Assert.False(scene.Window.TryFindResource(typeof(MenuOptionList), out _));
                    var based = new ControlTheme(typeof(MenuOptionList)) { Setters = { setter } };
                    option.Props = new ControlTheme(typeof(MenuOptionList)) { BasedOn = based, Setters = { new Setter(Layoutable.MinWidthProperty, 1.0) } };
                    break;
            }

            overrides.Add(option);
            // The collection's change reaches the parts, not the options made: the menu makes them again with the new overrides.
            menu.Overrides = [.. overrides];
        }

        scene.Pump();
        var item = (ContentPresenter)((MenuOptionList)menu.OptionAt(0)!).Part(MenuOptionList.ListItemPart)!;
        Assert.Equal(c.Style?.Opacity ?? 1, item.Opacity);
        Assert.Equal(c.Style?.MinHeight ?? 0, item.MinHeight);
        // Base Web's own ListItem where neither gives one: its theme's, as an option with no overrides has.
        if (c.ListItem is null)
        {
            Assert.True(scene.Window.TryFindResource("Menu.StyledListItem", out var plain));
            Assert.Same(plain, item.Theme);
        }
    }
}
