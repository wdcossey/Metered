using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Metered.Controls;

namespace Metered.Tests.Controls;

/// <summary>
/// The tabs' pointer, touch, focus, motion, scrolling and API, each expectation Base Web's with its file named: a click or a
/// tap chooses a tab, a disabled one isn't (tabs-motion.e2e.ts); a finger's drag sideways scrolls tabs that overflow and
/// chooses none, one up or down is the page's; the highlight placed on mount, moved to a new tab by its transition
/// (tabs.js's $animate, styled-components.js's timing400) and to a resized one (the ResizeObserver); the active tab centred
/// on mount and brought into view on a change; the tab stops (e2e: *tab*); renderAll; the reducer; overrides; UI Automation.
/// </summary>
public class TabsTests
{
    private static Tabs Three(string active = "0") => new()
    {
        ActiveKey = active,
        Items = { new Tab { Title = "Robot", Content = "One" }, new Tab { Title = "Monster", Content = "Two" }, new Tab { Title = "Watermelon", Content = "Three" } },
    };

    private static List<TabButton> Buttons(Tabs tabs) => tabs.Elements(Tabs.TabPart).Cast<TabButton>().ToList();

    private static Tabs Many(string active)
    {
        // tabs-motion-scroll.scenario.tsx: twenty tabs, One to Twenty.
        var words = new[] { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen",
            "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen", "Twenty" };
        var tabs = new Tabs { ActiveKey = active };
        foreach (var w in words) tabs.Items.Add(new Tab { Title = w, Content = w });
        return tabs;
    }

    /// <summary>The tabs in a page that scrolls: Avalonia's own scroller, its template Simple's (a phone's page).</summary>
    private static (ScrollViewer Page, Scene Scene) InAPage(Tabs tabs)
    {
        var page = new ScrollViewer { Content = new StackPanel { Children = { new Border { Height = 300 }, tabs, new Border { Height = 1500 } } } };
        return (page, new Scene(page, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]));
    }

    internal static void Tap(Scene scene, Point at)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchEnd(touch, at, RawInputModifiers.None);
        scene.Pump();
    }

    private static void Drag(Scene scene, Point at, Vector by, int steps = 15)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        for (var i = 1; i <= steps; i++)
        {
            scene.Window.TouchMove(touch, at + by * i / steps, RawInputModifiers.None);
            scene.Pump();
        }

        scene.Window.TouchEnd(touch, at + by, RawInputModifiers.None);
        scene.Pump();
    }

    // e2e: *click* selects tab; onChange({activeKey}).
    [AvaloniaFact]
    public void A_click_chooses_a_tab_and_says_so()
    {
        var tabs = Three();
        var changes = new List<string>();
        tabs.Change += (_, e) => changes.Add(e.ActiveKey);
        using var scene = new Scene(tabs);
        scene.Click(Buttons(tabs)[1]);
        Assert.Equal("1", tabs.ActiveKey);
        Assert.Equal(["1"], changes);
        Assert.False(((ContentPresenter)tabs.Elements(Tabs.TabPanelPart)[0]).IsVisible);
        Assert.Equal("Two", ((ContentPresenter)tabs.Elements(Tabs.TabPanelPart)[1]).Content);
        // A pointer's focus isn't a keyboard's: no ring.
        Assert.DoesNotContain(":focus-visible", Buttons(tabs)[1].Classes);
    }

    // e2e: *click* does not select disabled tab (tabs-motion-disabled.scenario.tsx).
    [AvaloniaFact]
    public void A_disabled_tab_isnt_chosen()
    {
        var tabs = Three();
        tabs.Items[1].Disabled = true;
        using var scene = new Scene(tabs);
        scene.Click(Buttons(tabs)[1]);
        Tap(scene, scene.CentreOf(Buttons(tabs)[1]));
        Assert.Equal("0", tabs.ActiveKey);
    }

    [AvaloniaFact]
    public void A_tap_chooses_a_tab()
    {
        var tabs = Three();
        using var scene = new Scene(tabs);
        Tap(scene, scene.CentreOf(Buttons(tabs)[2]));
        Assert.Equal("2", tabs.ActiveKey);
    }

    // A phone's browser scrolls the overflowing list (overflow-x: scroll) by a sideways drag, and gives no click for it.
    [AvaloniaFact]
    public void A_fingers_drag_sideways_scrolls_tabs_that_overflow_and_chooses_none()
    {
        var tabs = Many("0");
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        Assert.Equal(0, list.Offset.X);
        Drag(scene, scene.CentreOf(Buttons(tabs)[2]), new Vector(-150, 0));
        Assert.True(list.Offset.X > 50, $"the list moved {list.Offset.X}");
        Assert.Equal("0", tabs.ActiveKey);
    }

    // A drag mostly up or down is the page's, though it goes sideways past the scroll's start distance (Input's recogniser,
    // #117): it scrolls, and chooses no tab.
    [AvaloniaFact]
    public void A_fingers_drag_up_is_the_pages()
    {
        var tabs = Many("0");
        var (page, scene) = InAPage(tabs);
        using var _ = scene;
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        // Its first move already past the start distance sideways, as a quick flick's is.
        Drag(scene, scene.CentreOf(Buttons(tabs)[1]), new Vector(-40, -150), steps: 1);
        Assert.True(page.Offset.Y > 50, $"the page moved {page.Offset.Y}");
        Assert.Equal(0, list.Offset.X);
        Assert.Equal("0", tabs.ActiveKey);
    }

    // Tabs that fit don't scroll: a sideways drag over them is no tap either.
    [AvaloniaFact]
    public void A_drag_over_tabs_that_fit_chooses_none()
    {
        var tabs = Three();
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var b = Buttons(tabs)[1];
        Drag(scene, scene.CentreOf(b) - new Vector(20, 0), new Vector(40, 0), steps: 4);
        Assert.Equal("0", tabs.ActiveKey);
    }

    // The wheel's turn over the tabs goes on to the page: a browser scrolls an overflow-x box by the wheel only sideways.
    [AvaloniaFact]
    public void The_wheel_over_the_tabs_scrolls_the_page()
    {
        var tabs = Many("0");
        var (page, scene) = InAPage(tabs);
        using var _ = scene;
        scene.Window.MouseWheel(scene.CentreOf(Buttons(tabs)[1]), new Vector(0, -1));
        scene.Pump();
        Assert.True(page.Offset.Y > 0);
        Assert.Equal(0, ((TabList)tabs.Part(Tabs.TabListPart)!).Offset.X);
    }

    // tabs.js: $animate only once the key has changed after mount; the highlight then moves over timing400.
    [AvaloniaFact]
    public void The_highlight_is_placed_on_mount_and_moves_to_a_new_tab()
    {
        var tabs = Three();
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var highlight = (TabHighlight)tabs.Part(Tabs.TabHighlightPart)!;
        var buttons = Buttons(tabs);
        Assert.DoesNotContain(":animate", highlight.Classes);
        Assert.Equal(Math.Round(buttons[0].Bounds.Width), highlight.Length);
        Assert.Equal(0, highlight.Distance);

        scene.Click(buttons[2]);
        Assert.Contains(":animate", highlight.Classes);
        // Its transition starts where it was.
        Assert.True(highlight.Distance < buttons[2].Bounds.X);
        var motion = TabsOracle.Data.Motion.Highlight;
        Assert.Equal("all", motion.Property);
        scene.Advance((int)(motion.Seconds * 1000 / 2));
        Assert.InRange(highlight.Distance, 1, buttons[2].Bounds.X - 1);
        scene.Advance((int)(motion.Seconds * 1000 / 2) + 20);
        Assert.Equal(Math.Round(buttons[2].Bounds.X), highlight.Distance);
        Assert.Equal(Math.Round(buttons[2].Bounds.Width), highlight.Length);
        Assert.Equal(Math.Round(buttons[2].Bounds.X), highlight.TranslatePoint(default, (Visual)buttons[2].Parent!)!.Value.X);
        Assert.Null(TabsOracle.Data.Motion.HighlightStill);
    }

    // The ResizeObserver: a tab whose size changes takes the highlight with it.
    [AvaloniaFact]
    public void The_highlight_follows_the_active_tab_as_it_resizes()
    {
        var tabs = Three("1");
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var highlight = (TabHighlight)tabs.Part(Tabs.TabHighlightPart)!;
        tabs.Items[0].Title = "A much longer robot";
        scene.Advance(500);
        var b = Buttons(tabs)[1];
        Assert.Equal(Math.Round(b.Bounds.X), highlight.Distance);
        Assert.Equal(Math.Round(b.Bounds.Width), highlight.Length);
    }

    // scrollParentToCentreTarget: on mount the active tab (tabs-motion-scroll.scenario.tsx's key 8, the ninth) at the list's centre.
    [AvaloniaFact]
    public void The_active_tab_is_centred_on_mount()
    {
        var tabs = Many("8");
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        var b = Buttons(tabs)[8];
        Assert.Equal(b.Bounds.X + b.Bounds.Width / 2 - list.Viewport.Width / 2, list.Offset.X, 0);
    }

    // Mounted with no width, as a page is on Android before its view has its surface: centred once the list first has a width,
    // as a browser's layout effect runs on a list laid out at its size (#192).
    [AvaloniaFact]
    public void The_active_tab_is_centred_once_the_list_first_has_a_width()
    {
        var tabs = Many("8");
        var host = new Border { Width = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        Assert.Equal(0, list.Viewport.Width);
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        scene.Pump();
        var b = Buttons(tabs)[8];
        Assert.True(list.Viewport.Width > 0);
        Assert.Equal(b.Bounds.X + b.Bounds.Width / 2 - list.Viewport.Width / 2, list.Offset.X, 0);
    }

    // A key changed before the list has a width is scrollIntoView's: no centring on the mount's key after it.
    [AvaloniaFact]
    public void A_key_changed_before_the_list_has_a_width_isnt_centred_later()
    {
        var tabs = Many("8");
        var host = new Border { Width = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        // The sixth: centred, the list would move; already in view at the start, scrollIntoView nearest moves nothing.
        tabs.ActiveKey = "5";
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        scene.Pump();
        var b = Buttons(tabs)[5];
        Assert.True(b.Bounds.X + b.Bounds.Width / 2 - list.Viewport.Width / 2 > 1, "the sixth tab's centring would move the list");
        Assert.True(b.Bounds.Right <= list.Viewport.Width, "the sixth tab is in view at the start");
        Assert.Equal(0, list.Offset.X, 0);
    }

    // A key changed before the list has a width, to a tab out of view at the start: brought into view (nearest) once the list
    // has one, as scrollIntoView on a box laid out at its size.
    [AvaloniaFact]
    public void A_key_changed_before_the_list_has_a_width_is_brought_into_view_when_it_has_one()
    {
        var tabs = Many("0");
        var host = new Border { Width = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        tabs.ActiveKey = "15";
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        scene.Pump();
        var b = Buttons(tabs)[15];
        Assert.True(list.Viewport.Width > 0);
        // Nearest (CSSOM View's scrollIntoView, block and inline "nearest"): its right edge at the view's right edge, not
        // centred.
        Assert.Equal(b.Bounds.Right - list.Viewport.Width, list.Offset.X, 0);
    }

    // A key changed after the list has its width but before the layout pass ends, while the mount's centring is posted: the
    // changed key's scrollIntoView, not the centring.
    [AvaloniaFact]
    public void A_key_changed_as_the_list_gets_its_width_is_brought_into_view_not_centred()
    {
        var tabs = Many("8");
        var host = new Border { Width = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        host.UpdateLayout();
        Assert.True(list.Viewport.Width > 0);
        tabs.ActiveKey = "15";
        scene.Pump();
        var b = Buttons(tabs)[15];
        // Nearest (CSSOM View's scrollIntoView): its right edge at the view's right edge.
        Assert.Equal(b.Bounds.Right - list.Viewport.Width, list.Offset.X, 0);
    }

    // A list that had a width loses it (a container collapsed), the key changes, and the width comes back: the changed key's
    // tab brought into view then (CSSOM View's scrollIntoView, nearest).
    [AvaloniaFact]
    public void A_key_changed_while_the_list_has_lost_its_width_is_brought_into_view_when_it_comes_back()
    {
        var tabs = Many("0");
        var host = new Border { Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        Assert.True(list.Viewport.Width > 0);
        host.Width = 0;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        scene.Pump();
        Assert.Equal(0, list.Viewport.Width);
        tabs.ActiveKey = "15";
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        scene.Pump();
        var b = Buttons(tabs)[15];
        Assert.Equal(b.Bounds.Right - list.Viewport.Width, list.Offset.X, 0);
    }

    // A template applied again while the mount's centring waits for a size: the new list is centred when it has one.
    [AvaloniaFact]
    public void A_new_template_while_waiting_for_a_width_is_centred_when_it_has_one()
    {
        var tabs = Many("8");
        var host = new Border { Width = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Child = tabs };
        using var scene = new Scene(new StackPanel { Children = { host } });
        // The theme's own template applied again, as a new instance of it, so the tabs get a new list.
        var old = (TabList)tabs.Part(Tabs.TabListPart)!;
        var template = (Avalonia.Markup.Xaml.Templates.ControlTemplate)tabs.Template!;
        tabs.Template = new Avalonia.Markup.Xaml.Templates.ControlTemplate { Content = template.Content, TargetType = template.TargetType };
        scene.Pump();
        Assert.NotSame(old, tabs.Part(Tabs.TabListPart));
        host.Width = double.NaN;
        host.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        scene.Pump();
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        var b = Buttons(tabs)[8];
        Assert.True(list.Viewport.Width > 0);
        Assert.Equal(b.Bounds.X + b.Bounds.Width / 2 - list.Viewport.Width / 2, list.Offset.X, 0);
    }

    // scrollIntoView nearest on a change: the new active tab brought into the list's view.
    [AvaloniaFact]
    public void A_new_active_tab_is_brought_into_view()
    {
        var tabs = Many("0");
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        tabs.ActiveKey = "19";
        scene.Pump();
        var b = Buttons(tabs)[19];
        Assert.Equal(list.Extent.Width - list.Viewport.Width, list.Offset.X, 0);
        Assert.True(b.Bounds.Right - list.Offset.X <= list.Viewport.Width + 0.5);
    }

    // e2e: *tab* moves focus to active tab, then to tab content (tabs-motion-focus.scenario.tsx: the second tab active).
    [AvaloniaFact]
    public void Tab_goes_to_the_active_tab_then_into_its_panel()
    {
        var first = new TextBox();
        var inner = new TextBox();
        var tabs = new Tabs
        {
            ActiveKey = "1",
            Items = { new Tab { Title = "Robot", Content = "nada" }, new Tab { Title = "Monster", Content = inner }, new Tab { Title = "Watermelon", Content = "nada" } },
        };
        using var scene = new Scene(new StackPanel { Children = { first, tabs } });
        first.Focus();
        scene.Key(Key.Tab);
        Assert.Same(Buttons(tabs)[1], scene.Window.FocusManager!.GetFocusedElement());
        Assert.Contains(":focus-visible", Buttons(tabs)[1].Classes);
        scene.Key(Key.Tab);
        Assert.Same(inner, scene.Window.FocusManager!.GetFocusedElement());
    }

    // tabs-motion-vertical-pageScroll.scenario.tsx: a vertical list takes its arrows, so the page doesn't scroll.
    [AvaloniaFact]
    public void A_vertical_lists_arrows_dont_scroll_the_page()
    {
        var tabs = Three();
        tabs.Orientation = Orientation.Vertical;
        var (page, scene) = InAPage(tabs);
        using var _ = scene;
        page.Offset = new Vector(0, 100);
        scene.Pump();
        Buttons(tabs)[0].Focus(NavigationMethod.Tab);
        scene.Key(Key.Down);
        scene.Key(Key.Down);
        scene.Key(Key.Up);
        Assert.Equal("1", tabs.ActiveKey);
        Assert.Equal(100, page.Offset.Y);
    }

    // renderAll.tsx; e2e: does not mount non selected tab content, [renderAll] mounts it.
    [AvaloniaFact]
    public void Only_the_active_panel_holds_its_content_unless_all_are_rendered()
    {
        var tabs = Three();
        using var scene = new Scene(tabs);
        var panels = tabs.Elements(Tabs.TabPanelPart).Cast<ContentPresenter>().ToList();
        Assert.Equal([ "One", null, null ], panels.Select(p => p.Content as string));
        tabs.RenderAll = true;
        Assert.Equal([ "One", "Two", "Three" ], panels.Select(p => p.Content as string));
        Assert.Equal([true, false, false], panels.Select(p => p.IsVisible));
    }

    // The content is the app's: a control taken out of the panel and shown again is the same one.
    [AvaloniaFact]
    public void A_panels_control_is_shown_again_as_it_was()
    {
        var box = new TextBox { Text = "kept" };
        var tabs = new Tabs { Items = { new Tab { Title = "A", Content = box }, new Tab { Title = "B", Content = "b" } } };
        using var scene = new Scene(tabs);
        Assert.Same(tabs, ((Tab)box.Parent!).Parent);
        scene.Click(Buttons(tabs)[1]);
        Assert.Null(box.GetVisualParent());
        scene.Click(Buttons(tabs)[0]);
        Assert.Same(tabs.Elements(Tabs.TabPanelPart)[0], box.GetVisualParent());
        Assert.Equal("kept", box.Text);
    }

    // stateful-tabs.js: the reducer decides the state; onChange is called whatever it decides.
    [AvaloniaFact]
    public void The_reducer_decides_the_state()
    {
        var tabs = Three();
        var seen = new List<TabsAction>();
        tabs.StateReducer = (state, action) => { seen.Add(action); return action.Payload == "2" ? state : new TabsState(action.Payload); };
        var changes = new List<string>();
        tabs.Change += (_, e) => changes.Add(e.ActiveKey);
        using var scene = new Scene(tabs);
        scene.Click(Buttons(tabs)[2]);
        Assert.Equal("0", tabs.ActiveKey);
        scene.Click(Buttons(tabs)[1]);
        Assert.Equal("1", tabs.ActiveKey);
        Assert.Equal([new TabsAction(TabsStateChangeType.Change, "2"), new TabsAction(TabsStateChangeType.Change, "1")], seen);
        Assert.Equal(["2", "1"], changes);
    }

    // Controlled and stateful in one: a binding gets the key a click sets, and the tabs follow the binding.
    [AvaloniaFact]
    public void ActiveKey_is_bound_both_ways()
    {
        var source = new Avalonia.Controls.TextBlock { Text = "1" };
        var tabs = Three();
        tabs.Bind(Tabs.ActiveKeyProperty, new Binding(nameof(TextBlock.Text)) { Source = source, Mode = BindingMode.TwoWay });
        using var scene = new Scene(tabs);
        Assert.True(Buttons(tabs)[1].IsActive);
        scene.Click(Buttons(tabs)[2]);
        Assert.Equal("2", source.Text);
        source.Text = "0";
        Assert.True(Buttons(tabs)[0].IsActive);
    }

    // tabs-motion-overrides.scenario.tsx: the tabs' overrides and a tab's own.
    [AvaloniaFact]
    public void Overrides_reach_the_tabs_parts_and_a_tabs_own()
    {
        Avalonia.Styling.ControlTheme Theme(Type t, AvaloniaProperty p, object v) => new ControlThemeBuilder(t).Set(p, v).Theme;
        var tabs = Three();
        tabs.Overrides =
        [
            new Override { Part = Tabs.TabBorderPart, Style = Theme(typeof(Border), Border.BackgroundProperty, Brushes.Transparent) },
            new Override { Part = Tabs.TabHighlightPart, Style = Theme(typeof(TabHighlight), Layoutable.HeightProperty, 2.0) },
        ];
        tabs.Items[1].Overrides =
        [
            new Override { Part = Tabs.TabPart, Style = Theme(typeof(TabButton), TemplatedControl.PaddingProperty, new Thickness(4)) },
            new Override { Part = Tabs.TabPanelPart, Style = Theme(typeof(ContentPresenter), ContentPresenter.PaddingProperty, new Thickness(0)) },
        ];
        using var scene = new Scene(new StackPanel { Children = { tabs } });
        Assert.Equal(Brushes.Transparent, ((Border)tabs.Part(Tabs.TabBorderPart)!).Background);
        Assert.Equal(2, ((TabHighlight)tabs.Part(Tabs.TabHighlightPart)!).Bounds.Height);
        // The other tab and panel keep Base Web's padding (styled-components.js: scale600).
        var layout = TabsOracle.Data.Layout[0];
        Thickness T(double[] s) => new(s[0], s[1], s[2], s[3]);
        Assert.Equal(new Thickness(4), Buttons(tabs)[1].Padding);
        Assert.Equal(T(layout.Tab.Padding), Buttons(tabs)[0].Padding);
        Assert.Equal(new Thickness(0), ((ContentPresenter)tabs.Elements(Tabs.TabPanelPart)[1]).Padding);
        Assert.Equal(T(layout.PanelPadding), ((ContentPresenter)tabs.Elements(Tabs.TabPanelPart)[0]).Padding);
    }

    // UI Automation: selecting a tab item is its click; a disabled one isn't chosen.
    [AvaloniaFact]
    public void Selecting_a_tab_item_chooses_it()
    {
        var tabs = Three();
        tabs.Items[2].Disabled = true;
        using var scene = new Scene(tabs);
        ((ISelectionItemProvider)ControlAutomationPeer.CreatePeerForElement(Buttons(tabs)[1])).Select();
        Assert.Equal("1", tabs.ActiveKey);
        ((ISelectionItemProvider)ControlAutomationPeer.CreatePeerForElement(Buttons(tabs)[2])).Select();
        Assert.Equal("1", tabs.ActiveKey);
    }

    // Tabs added, removed and renamed after it is shown: built again, the state kept.
    [AvaloniaFact]
    public void Tabs_that_change_are_built_again()
    {
        var tabs = Three("2");
        using var scene = new Scene(tabs);
        tabs.Items.RemoveAt(0);
        // Keys are indices: the active key "2" names no tab now, as Base Web's.
        Assert.Equal(2, Buttons(tabs).Count);
        Assert.DoesNotContain(Buttons(tabs), b => b.IsActive);
        tabs.Items.Add(new Tab { Title = "Dragon", Content = "Four" });
        Assert.True(Buttons(tabs)[2].IsActive);
        Assert.Equal("Dragon", tabs.TextOf(Buttons(tabs)[2]));
        tabs.Items[2].Title = "Lizard";
        Assert.Equal("Lizard", tabs.TextOf(Buttons(tabs)[2]));
    }

    // styled-components.js: the tab's fill moves over timing200, linearly, once the tab is loaded: midway it is neither.
    [AvaloniaFact]
    public void A_tabs_fill_fades_under_the_mouse()
    {
        var tabs = Three();
        using var scene = new Scene(tabs);
        var tab = Buttons(tabs)[1];
        Assert.Contains(":loaded", tab.Classes);
        var rest = TabsColourTests.Colour(tab.Background);
        var motion = TabsOracle.Data.Motion.Tab;
        Assert.Equal("background", motion.Property);
        scene.Hover(tab);
        scene.Advance((int)(motion.Seconds * 1000 / 2));
        var hover = TabsOracle.Data.Colours.Single(c => c.Theme == "Light" && c.State == "hover").Background;
        var midway = TabsColourTests.Colour(tab.Background);
        Assert.NotEqual(rest, midway);
        Assert.NotEqual(hover, midway);
        scene.Advance((int)(motion.Seconds * 1000 / 2) + 20);
        Assert.Equal(hover, TabsColourTests.Colour(tab.Background));
    }

    // React renders a changed tab's same elements again: a focused tab stays focused, and the keys go on from it.
    [AvaloniaFact]
    public void A_tab_that_changes_keeps_the_focus()
    {
        var tabs = Three();
        using var scene = new Scene(tabs);
        var focused = Buttons(tabs)[0];
        Assert.True(focused.Focus(NavigationMethod.Tab));
        tabs.Items[2].Title = "Melon";
        tabs.Items[1].Artwork = new Border { Width = 20, Height = 20 };
        tabs.Items[2].Disabled = true;
        tabs.Items.Add(new Tab { Title = "Dragon" });
        scene.Pump();
        Assert.Same(focused, Buttons(tabs)[0]);
        Assert.Same(focused, scene.Window.FocusManager!.GetFocusedElement());
        Assert.Contains(":focus-visible", focused.Classes);
        scene.Key(Key.Right);
        Assert.Equal("1", tabs.ActiveKey);
        Assert.Single(tabs.Elements(Tabs.ArtworkContainerPart));
        Assert.Equal("Melon", tabs.TextOf(Buttons(tabs)[2]));
    }

    // styled-components.js: a disabled tab's cursor is not-allowed; Avalonia hits nothing disabled, so its line shows it.
    [AvaloniaFact]
    public void A_disabled_tab_shows_its_not_allowed_cursor()
    {
        var tabs = Three();
        tabs.Items[1].Disabled = true;
        using var scene = new Scene(tabs);
        var line = (TabListPanel)tabs.Part(Tabs.TabPart)!.Parent!;
        scene.Hover(Buttons(tabs)[1]);
        Assert.NotNull(Buttons(tabs)[1].Cursor);
        Assert.Same(Buttons(tabs)[1].Cursor, line.Cursor);
        scene.Hover(Buttons(tabs)[2]);
        Assert.Null(line.Cursor);
        // The hovered tab disabled under the mouse: the cursor follows.
        tabs.Items[2].Disabled = true;
        Assert.Same(Buttons(tabs)[2].Cursor, line.Cursor);
    }

    // A button's text names it: a title that is a control is named by its own text.
    [AvaloniaFact]
    public void A_tab_titled_by_a_control_is_named_by_its_text()
    {
        var tabs = Three();
        tabs.Items[1].Title = new TextBlock { Text = "Inbox" };
        using var scene = new Scene(tabs);
        Assert.Equal("Inbox", ControlAutomationPeer.CreatePeerForElement(Buttons(tabs)[1]).GetName());
        Assert.Equal("Inbox", Avalonia.Automation.AutomationProperties.GetName((ContentPresenter)tabs.Elements(Tabs.TabPanelPart)[1]));
    }

    // tabs.js's $animate stays once the key has changed: a new template's highlight moves too.
    [AvaloniaFact]
    public void A_new_template_keeps_the_highlight_moving()
    {
        var tabs = Three();
        using var scene = new Scene(tabs);
        scene.Click(Buttons(tabs)[1]);
        var template = tabs.Template;
        tabs.Template = null;
        scene.Pump();
        tabs.Template = template;
        scene.Pump();
        // Placed at once, not slid in from the start of the line; then moving again.
        var highlight = (TabHighlight)tabs.Part(Tabs.TabHighlightPart)!;
        Assert.Equal(Math.Round(Buttons(tabs)[1].Bounds.X), highlight.Distance);
        Assert.Contains(":animate", highlight.Classes);
        Assert.True(Buttons(tabs)[1].IsActive);
    }

    // Shown again after it was taken out (a page left and come back to), it is mounted again: centred, not moving.
    [AvaloniaFact]
    public void Shown_again_it_is_mounted_again()
    {
        var tabs = Many("8");
        var host = new StackPanel { Children = { tabs } };
        using var scene = new Scene(host);
        scene.Click(Buttons(tabs)[9]);
        Assert.Contains(":animate", tabs.Part(Tabs.TabHighlightPart)!.Classes);
        host.Children.Clear();
        scene.Pump();
        var list = (TabList)tabs.Part(Tabs.TabListPart)!;
        list.Offset = default;
        host.Children.Add(tabs);
        scene.Pump();
        Assert.DoesNotContain(":animate", tabs.Part(Tabs.TabHighlightPart)!.Classes);
        var b = Buttons(tabs)[9];
        Assert.Equal(b.Bounds.X + b.Bounds.Width / 2 - list.Viewport.Width / 2, list.Offset.X, 0);
    }

    // One Tab, one place: its content can be in one panel only.
    [AvaloniaFact]
    public void A_tab_is_in_one_tabs_once()
    {
        var tab = new Tab { Title = "A" };
        var tabs = new Tabs { Items = { tab } };
        Assert.Throws<InvalidOperationException>(() => tabs.Items.Add(tab));
        Assert.Throws<InvalidOperationException>(() => new Tabs().Items.Add(tab));
    }

    // A mouse over a disabled tab is its :hover too (styled-components.js's :disabled:hover, background none).
    [AvaloniaFact]
    public void A_mouse_over_a_disabled_tab_hovers_it_and_a_finger_never_does()
    {
        var tabs = Three();
        tabs.Items[1].Disabled = true;
        using var scene = new Scene(tabs);
        scene.Hover(Buttons(tabs)[1]);
        Assert.Contains(":is-hovered", Buttons(tabs)[1].Classes);
        scene.Hover(Buttons(tabs)[2]);
        Assert.DoesNotContain(":is-hovered", Buttons(tabs)[1].Classes);
        Assert.Contains(":is-hovered", Buttons(tabs)[2].Classes);
        scene.Window.MouseMove(new Point(5, 700));
        scene.Pump();
        Assert.DoesNotContain(":is-hovered", Buttons(tabs)[2].Classes);
        var touch = scene.Window.TouchBegin(scene.CentreOf(Buttons(tabs)[2]), RawInputModifiers.None);
        scene.Pump();
        scene.Window.TouchMove(touch, scene.CentreOf(Buttons(tabs)[2]) + new Vector(1, 0), RawInputModifiers.None);
        scene.Pump();
        Assert.DoesNotContain(":is-hovered", Buttons(tabs)[2].Classes);
        scene.Window.TouchEnd(touch, scene.CentreOf(Buttons(tabs)[2]), RawInputModifiers.None);
        scene.Pump();
        Assert.DoesNotContain(":is-hovered", Buttons(tabs)[2].Classes);
    }
}
