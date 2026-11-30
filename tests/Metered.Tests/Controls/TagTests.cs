using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Metered.Controls;
using MeteredTag = Metered.Controls.Tag;

namespace Metered.Tests.Controls;

/// <summary>
/// What a tag does, as tag.js does it: a click or a tap on it is its onClick while it is clickable, one on its action its
/// onActionClick and not its onClick; Enter and Space its onClick, Backspace and Delete its onActionClick and
/// onActionKeyDown (handleKeyDown); disabled, none of these; focusable only while it is a button; UI Automation's invoke;
/// its parts shown and hidden; overrides; a finger's drag a scroller takes clicks nothing, as a browser's.
/// </summary>
public class TagTests
{
    private sealed class Counts
    {
        public int Click;
        public int Action;
        public List<Key> ActionKeys { get; } = [];
    }

    private static Counts Count(MeteredTag tag)
    {
        var counts = new Counts();
        tag.Click += (_, _) => counts.Click++;
        tag.ActionClick += (_, _) => counts.Action++;
        tag.ActionKeyDown += (_, e) => counts.ActionKeys.Add(e.Key);
        return counts;
    }

    private static (Scene Scene, MeteredTag Tag, Counts Counts) Show(Action<MeteredTag>? set = null)
    {
        var tag = new MeteredTag { Content = "Label", Clickable = true };
        set?.Invoke(tag);
        var counts = Count(tag);
        var scene = new Scene(new StackPanel { Margin = new Thickness(20), Children = { new Avalonia.Controls.Button { Content = "Before" }, tag } });
        return (scene, tag, counts);
    }

    private static Control Text(MeteredTag tag) => (Control)tag.Part(MeteredTag.TextPart)!;

    private static Control Action(MeteredTag tag) => (Control)tag.Part(MeteredTag.ActionPart)!;

    private static void Tap(Scene scene, Point at, Point? to = null)
    {
        var touch = scene.Window.TouchBegin(at, RawInputModifiers.None);
        scene.Pump();
        if (to is { } end)
        {
            for (var i = 1; i <= 10; i++)
            {
                scene.Window.TouchMove(touch, at + (end - at) * (i / 10.0), RawInputModifiers.None);
                scene.Pump();
            }
        }

        scene.Window.TouchEnd(touch, to ?? at, RawInputModifiers.None);
        scene.Pump();
    }

    [AvaloniaFact]
    public void A_click_on_a_clickable_tag_is_its_Click_and_on_its_action_its_ActionClick_alone()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        scene.Click(Text(tag));
        Assert.Equal(1, counts.Click);
        Assert.Equal(0, counts.Action);

        // The action stops the click there (tag.js: stopPropagation, then onActionClick).
        scene.Click(Action(tag));
        Assert.Equal(1, counts.Click);
        Assert.Equal(1, counts.Action);
        Assert.Empty(counts.ActionKeys);
    }

    [AvaloniaFact]
    public void A_click_on_a_tag_that_isnt_clickable_does_nothing_but_its_actions_still_removes()
    {
        var (scene, tag, counts) = Show(t => t.Clickable = false);
        using var _ = scene;
        scene.Click(Text(tag));
        Assert.Equal(0, counts.Click);
        scene.Click(Action(tag));
        Assert.Equal(1, counts.Action);
    }

    [AvaloniaFact]
    public void A_click_is_where_the_press_and_the_release_both_are()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        // Pressed on the action, let go on the text: the click's target is the root, so its onClick, not the action's.
        scene.Window.MouseMove(scene.CentreOf(Action(tag)));
        scene.Window.MouseDown(scene.CentreOf(Action(tag)), MouseButton.Left);
        scene.Window.MouseMove(scene.CentreOf(Text(tag)));
        scene.Window.MouseUp(scene.CentreOf(Text(tag)), MouseButton.Left);
        scene.Pump();
        Assert.Equal(1, counts.Click);
        Assert.Equal(0, counts.Action);

        // Pressed on the text, let go outside: no click at all.
        scene.Window.MouseMove(scene.CentreOf(Text(tag)));
        scene.Window.MouseDown(scene.CentreOf(Text(tag)), MouseButton.Left);
        scene.Window.MouseMove(new Point(300, 400));
        scene.Window.MouseUp(new Point(300, 400), MouseButton.Left);
        scene.Pump();
        Assert.Equal(1, counts.Click);

        // The right button: no click.
        scene.Window.MouseDown(scene.CentreOf(Text(tag)), MouseButton.Right);
        scene.Window.MouseUp(scene.CentreOf(Text(tag)), MouseButton.Right);
        scene.Pump();
        Assert.Equal(1, counts.Click);
    }

    [AvaloniaFact]
    public void A_tap_is_a_click_and_a_fingers_drag_is_not()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        Tap(scene, scene.CentreOf(Text(tag)));
        Assert.Equal(1, counts.Click);
        Tap(scene, scene.CentreOf(Action(tag)));
        Assert.Equal(1, counts.Action);

        // A drag along the tag, past the tap's distance, ends on it: a browser's pan, no click.
        var root = TagColourTests.Root(tag);
        var from = root.TranslatePoint(new Point(4, root.Bounds.Height / 2), scene.Window)!.Value;
        Tap(scene, from, from + new Vector(30, 0));
        Assert.Equal(1, counts.Click);
        Assert.Equal(1, counts.Action);
    }

    [AvaloniaFact]
    public void A_fingers_drag_that_scrolls_the_page_clicks_nothing()
    {
        var tag = new MeteredTag { Content = "Label", Clickable = true };
        var counts = Count(tag);
        var page = new StackPanel { Children = { new Border { Height = 100 }, tag, new Border { Height = 2000 } } };
        // A page that scrolls: Avalonia's own scroller, its template Simple's (a phone's page).
        var scroller = new ScrollViewer { Content = page };
        using var scene = new Scene(scroller, themes: [new Avalonia.Themes.Simple.SimpleTheme(), new Metered.Themes.BaseTheme()]);
        var at = scene.CentreOf(Text(tag));
        Tap(scene, at, at - new Vector(0, 80));
        Assert.True(scroller.Offset.Y > 0, "the page didn't scroll");
        Assert.Equal(0, counts.Click);
        Assert.Equal(0, counts.Action);
        Assert.DoesNotContain(":active", TagColourTests.Root(tag).Classes);
    }

    [AvaloniaFact]
    public void Enter_and_Space_click_a_clickable_tag_and_Backspace_and_Delete_its_action()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        tag.Focus(NavigationMethod.Tab);
        scene.Key(Key.Enter);
        scene.Key(Key.Space);
        Assert.Equal(2, counts.Click);
        scene.Key(Key.Back);
        scene.Key(Key.Delete);
        Assert.Equal(2, counts.Action);
        Assert.Equal([Key.Back, Key.Delete], counts.ActionKeys);
        // Any other key: nothing.
        scene.Key(Key.A);
        Assert.Equal(2, counts.Click);
        Assert.Equal(2, counts.Action);
    }

    [AvaloniaFact]
    public void The_keys_do_only_what_the_tag_is()
    {
        var (scene, tag, counts) = Show(t => t.Closeable = false);
        using var _ = scene;
        tag.Focus(NavigationMethod.Tab);
        scene.Key(Key.Back);
        scene.Key(Key.Delete);
        Assert.Equal(0, counts.Action);
        Assert.Empty(counts.ActionKeys);
        scene.Key(Key.Enter);
        Assert.Equal(1, counts.Click);

        tag.Clickable = false;
        tag.Closeable = true;
        scene.Pump();
        tag.Focus(NavigationMethod.Tab);
        scene.Key(Key.Enter);
        scene.Key(Key.Space);
        Assert.Equal(1, counts.Click);
        scene.Key(Key.Delete);
        Assert.Equal(1, counts.Action);
    }

    [AvaloniaFact]
    public void The_apps_KeyDown_comes_after_the_tags_own_as_onKeyDown_does()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        var seen = new List<(Key Key, int Action, bool Handled)>();
        tag.AddHandler(InputElement.KeyDownEvent, (_, e) => seen.Add((e.Key, counts.Action, e.Handled)), handledEventsToo: true);
        tag.Focus(NavigationMethod.Tab);
        scene.Key(Key.Delete);
        scene.Key(Key.B);
        Assert.Equal([(Key.Delete, 1, true), (Key.B, 1, false)], seen);
    }

    [AvaloniaFact]
    public void A_disabled_tag_does_nothing()
    {
        var (scene, tag, counts) = Show(t => t.IsEnabled = false);
        using var _ = scene;
        scene.Click(Text(tag));
        scene.Click(Action(tag));
        Tap(scene, scene.CentreOf(Text(tag)));
        Assert.False(tag.Focus(NavigationMethod.Tab));
        scene.Key(Key.Enter);
        scene.Key(Key.Delete);
        Assert.Equal(0, counts.Click);
        Assert.Equal(0, counts.Action);
        var peer = ControlAutomationPeer.CreatePeerForElement(tag);
        Assert.Throws<ElementNotEnabledException>(() => ((IInvokeProvider)peer).Invoke());
    }

    [AvaloniaFact]
    public void A_tag_is_a_tab_stop_only_while_it_is_closeable_or_clickable()
    {
        var (scene, tag, _) = Show(t => { t.Clickable = false; t.Closeable = false; });
        using var s = scene;
        Assert.False(tag.Focusable);
        tag.Clickable = true;
        Assert.True(tag.Focusable);
        tag.Clickable = false;
        tag.Closeable = true;
        Assert.True(tag.Focusable);
        // Tab reaches it from the button before it.
        var before = (Avalonia.Controls.Button)((StackPanel)scene.Window.Content!).Children[0];
        before.Focus(NavigationMethod.Tab);
        scene.Key(Key.Tab);
        Assert.True(tag.IsFocused);
        Assert.Contains(":focus-visible", TagColourTests.Root(tag).Classes);
    }

    [AvaloniaFact]
    public void UI_Automations_invoke_is_the_click_or_else_the_actions()
    {
        var (scene, tag, counts) = Show();
        using var _ = scene;
        var invoke = (IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(tag);
        invoke.Invoke();
        Assert.Equal(1, counts.Click);
        Assert.Equal(0, counts.Action);
        tag.Clickable = false;
        invoke.Invoke();
        Assert.Equal(1, counts.Click);
        Assert.Equal(1, counts.Action);
        // An app's own name comes first.
        Avalonia.Automation.AutomationProperties.SetName(tag, "Mine");
        Assert.Equal("Mine", ControlAutomationPeer.CreatePeerForElement(tag).GetName());
    }

    [AvaloniaFact]
    public void Its_parts_follow_its_props()
    {
        var (scene, tag, _) = Show(t => t.Clickable = false);
        using var s = scene;
        var container = (Control)tag.Part(MeteredTag.StartEnhancerContainerPart)!;
        Assert.False(container.IsVisible);
        tag.StartEnhancer = new Border { Width = 12, Height = 12 };
        Assert.True(container.IsVisible);
        // tag.js renders no enhancer for 0.
        tag.StartEnhancer = 0;
        Assert.False(container.IsVisible);
        tag.Closeable = false;
        Assert.False(Action(tag).IsVisible);
        tag.Closeable = true;
        Assert.True(Action(tag).IsVisible);

        // The size tag.js gives the enhancer and the icon follows the size.
        foreach (var size in Enum.GetValues<TagSize>())
        {
            tag.Size = size;
            scene.Pump();
            Assert.Equal(((Control)tag.Part(MeteredTag.ActionIconPart)!).Bounds.Width, tag.ActionSize);
        }

        // The title: given, else the text's; a number's as JavaScript writes it.
        Assert.Equal("Label", ToolTip.GetTip(Text(tag)));
        tag.Title = "Hint";
        Assert.Equal("Hint", ToolTip.GetTip(Text(tag)));
        tag.Title = null;
        tag.Content = 1.5;
        Assert.Equal("1.5", ToolTip.GetTip(Text(tag)));
        tag.Content = new TextBlock { Text = "x" };
        Assert.Null(ToolTip.GetTip(Text(tag)));
    }

    [AvaloniaFact]
    public void An_override_of_a_part_wins_over_its_kinds_and_states_and_can_hide_it()
    {
        var root = new ControlTheme(typeof(TagRoot)) { Setters = { new Setter(TagRoot.BackgroundProperty, Brushes.Transparent), new Setter(TagRoot.CornerRadiusProperty, new CornerRadius(0)) } };
        var action = new ControlTheme(typeof(Border)) { Setters = { new Setter(Visual.IsVisibleProperty, false) } };
        var (scene, tag, _) = Show(t =>
        {
            t.Kind = TagKind.Blue;
            t.Hierarchy = TagHierarchy.Primary;
            t.Overrides = [new Override { Part = "Root", Style = root }, new Override { Part = "Action", Style = action }];
        });
        using var _ = scene;
        var r = TagColourTests.Root(tag);
        Assert.Equal(Colors.Transparent, ((ISolidColorBrush)r.Background!).Color);
        Assert.Equal(new CornerRadius(0), r.CornerRadius);
        Assert.False(Action(tag).IsVisible);
        // Its other setters stay the kind's.
        var c = TagOracle.Data.Colours.Single(x => x is { Theme: "Light", Kind: "blue", Hierarchy: "primary", Disabled: false, Clickable: true, Closeable: true });
        Assert.Equal(c.Foreground, RadioColourTests.Colour(r.GetValue(Avalonia.Controls.Documents.TextElement.ForegroundProperty)));
        // Disabled: still the override's.
        tag.IsEnabled = false;
        scene.Pump();
        Assert.Equal(Colors.Transparent, ((ISolidColorBrush)r.Background!).Color);
    }

    [AvaloniaFact]
    public void A_text_label_is_a_line_centred_in_the_row_and_any_other_content_is_itself()
    {
        var (scene, tag, _) = Show(t => t.Size = TagSize.Large);
        using var _ = scene;
        var presenter = (ContentPresenter)Text(tag);
        var line = Assert.IsAssignableFrom<TextBlock>(presenter.Child);
        Assert.Equal(line.LineHeight, line.Bounds.Height);
        var own = new Border { Width = 30, Height = 10 };
        tag.Content = own;
        scene.Pump();
        Assert.Same(own, presenter.Child);
    }
}
