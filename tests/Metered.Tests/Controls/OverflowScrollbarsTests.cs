using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.VisualTree;
using Metered.Controls;
using Metered.Sample;
using Metered.Themes;
using Menu = Metered.Controls.Menu;

namespace Metered.Tests.Controls;

/// <summary>
/// <see cref="MeteredConfig.OverflowScrollbars"/> (#200). Base Web gives a box CSS's <c>overflow: auto</c> and leaves its
/// bar to the browser, so the values are the browsers' (rule 3): Chromium 141's Android overlay bar, from
/// third_party/blink/renderer/platform/theme/web_theme_engine_helper.cc (<c>AndroidScrollbarStyle</c>: 4 thick, no margin,
/// <c>{0.5, 0.5, 0.5, 0.5}</c>), third_party/blink/renderer/core/scroll/scrollbar_theme_overlay.cc (<c>ThumbThickness</c>:
/// a whole number of device pixels), third_party/blink/renderer/platform/widget/compositing/layer_tree_settings.cc (a
/// 300 ms delay and a 300 ms fade), cc/input/scrollbar_animation_controller.cc (shown at once on a scroll, faded linearly
/// from the fade's first frame), cc/layers/solid_color_scrollbar_layer.cc (hidden at first) and
/// cc/layers/solid_color_scrollbar_layer_impl.cc with cc/layers/scrollbar_layer_impl_base.cc (the thumb's length and
/// place). Where the setting leaves the app's theme's bar, a scroller that follows it is laid out as one that doesn't.
/// Each test sets the setting and puts it back before it ends, on the UI thread.
/// </summary>
public class OverflowScrollbarsTests
{
    private const double ContentHeight = 2000;

    /// <summary>Sets the setting, and the platform, for the test's length.</summary>
    private sealed class Setting : IDisposable
    {
        public Setting(OverflowScrollbars value, bool phone = false)
        {
            MeteredConfig.Phone = phone;
            MeteredConfig.OverflowScrollbars = value;
        }

        public void Dispose()
        {
            MeteredConfig.OverflowScrollbars = OverflowScrollbars.Default;
            MeteredConfig.Phone = null;
        }
    }

    private static IStyle[] SampleThemes => [new SimpleTheme(), new BaseTheme()];

    /// <summary>A page's scroller, as the sample's: tall content, no sideways scrolling, following the setting.</summary>
    private static ScrollViewer PageScroller(bool follows = true, double height = ContentHeight)
    {
        var scroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = new Border { Height = height, Background = Brushes.White },
        };
        if (follows) MeteredConfig.SetFollowsOverflowScrollbars(scroller, true);
        return scroller;
    }

    private static ScrollBar Part(ScrollViewer scroller, string name) =>
        scroller.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Name == name && ReferenceEquals(b.TemplatedParent, scroller));

    private static ScrollBar Vertical(ScrollViewer scroller) => Part(scroller, "PART_VerticalScrollBar");

    private static OverlayScrollIndicator Indicator(ScrollViewer scroller) =>
        Vertical(scroller).GetVisualDescendants().OfType<OverlayScrollIndicator>().Single();

    private static ControlTheme Resource(Scene scene, string key) =>
        scene.Window.TryFindResource(key, out var value) && value is ControlTheme theme ? theme : throw new InvalidOperationException(key);

    private static Size Viewport(ScrollViewer scroller) => scroller.Viewport;

    // ---- The setting ----

    [Theory]
    [InlineData(OverflowScrollbars.Default, true, OverflowScrollbars.WhenScrolling)]
    [InlineData(OverflowScrollbars.Default, false, OverflowScrollbars.Default)]
    [InlineData(OverflowScrollbars.WhenScrolling, false, OverflowScrollbars.WhenScrolling)]
    [InlineData(OverflowScrollbars.WhenScrolling, true, OverflowScrollbars.WhenScrolling)]
    [InlineData(OverflowScrollbars.AlwaysVisible, true, OverflowScrollbars.AlwaysVisible)]
    [InlineData(OverflowScrollbars.AlwaysVisible, false, OverflowScrollbars.AlwaysVisible)]
    [InlineData(OverflowScrollbars.AlwaysHidden, true, OverflowScrollbars.AlwaysHidden)]
    [InlineData(OverflowScrollbars.AlwaysHidden, false, OverflowScrollbars.AlwaysHidden)]
    public void Default_Is_A_Phones_Overlay_Bar_On_A_Phone_And_The_Themes_Own_Bar_Elsewhere(OverflowScrollbars value, bool phone, OverflowScrollbars shown) =>
        Assert.Equal(shown, MeteredConfig.Resolve(value, phone));

    [AvaloniaFact]
    public void The_Platform_Is_A_Phone_On_Android_And_iOS_Only()
    {
        MeteredConfig.Phone = null;
        Assert.Equal(OperatingSystem.IsAndroid() || OperatingSystem.IsIOS(), MeteredConfig.IsPhone);
    }

    [AvaloniaFact]
    public void The_Setting_Is_Default_Until_Set_And_Takes_Only_Its_Values()
    {
        Assert.Equal(OverflowScrollbars.Default, MeteredConfig.OverflowScrollbars);
        Assert.Throws<ArgumentOutOfRangeException>(() => MeteredConfig.OverflowScrollbars = (OverflowScrollbars)42);
        Assert.Equal(OverflowScrollbars.Default, MeteredConfig.OverflowScrollbars);
    }

    [AvaloniaFact]
    public void A_Scroller_Follows_Only_Once_Marked() =>
        Assert.False(MeteredConfig.GetFollowsOverflowScrollbars(new ScrollViewer()));

    // ---- The thumb's geometry, Chromium's ----

    public static TheoryData<double, double, double, double, bool, Rect?> ThumbCases() => new()
    {
        // At scale 1: thickness 4; track 844; length (int)(844 × 844 / 2000) = 356; place (int)(0.5 × (844 − 356)) = 244.
        { 1, 844, 1156, 578, false, new Rect(0, 244, 4, 356) },
        // At the top and at the end of the range.
        { 1, 844, 1156, 0, false, new Rect(0, 0, 4, 356) },
        { 1, 844, 1156, 1156, false, new Rect(0, 488, 4, 356) },
        // A value past the range is clamped to it.
        { 1, 844, 1156, 5000, false, new Rect(0, 488, 4, 356) },
        // At scale 2: thickness 8 px; track 1688; length (int)(1688 × 0.422) = 712; place (int)(0.25 × 976) = 244 px.
        { 2, 844, 1156, 289, false, new Rect(0, 122, 4, 356) },
        // At a Pixel 8's 2.625: thickness (int)10.5 = 10 px; track 2215.5 rounded, 2216; length (int)935.152 = 935;
        // place (int)(0.5 × 1281) = 640.
        { 2.625, 844, 1156, 578, false, new Rect(4 - 10 / 2.625, 640 / 2.625, 10 / 2.625, 935 / 2.625) },
        // A long extent: the length no less than the thickness, (int)(844 × 844 / 1000844) = 0, so 4.
        { 1, 844, 1000000, 500000, false, new Rect(0, 420, 4, 4) },
        // Scrolling both ways: the track is short of the other bar's 4; length (int)(840 × 0.422) = 354, place (int)(0.5 × 486) = 243.
        { 1, 844, 1156, 578, true, new Rect(0, 243, 4, 354) },
        // An axis that can't scroll draws nothing (CanScrollOrientation).
        { 1, 844, 0, 0, false, null },
    };

    [Theory]
    [MemberData(nameof(ThumbCases))]
    public void The_Thumb_Is_Chromiums(double scaling, double viewport, double maximum, double value, bool corner, Rect? thumb)
    {
        var actual = OverlayScrollIndicator.Thumb(new Size(4, 844), Orientation.Vertical, maximum, viewport, value, scaling, corner);

        Assert.Equal(thumb is null, actual is null);
        if (thumb is not { } t) return;
        var a = actual!.Value;
        Assert.Equal(t.X, a.X, 6);
        Assert.Equal(t.Y, a.Y, 6);
        Assert.Equal(t.Width, a.Width, 6);
        Assert.Equal(t.Height, a.Height, 6);
    }

    [Fact]
    public void A_Horizontal_Thumb_Lies_Along_The_Foot()
    {
        // Track 390; length (int)(390 × 390 / 1000) = 152; place (int)(0.5 × 238) = 119; 4 high at the foot of a box 6 high.
        var thumb = OverlayScrollIndicator.Thumb(new Size(390, 6), Orientation.Horizontal, 610, 390, 305, 1, false);

        Assert.Equal(new Rect(119, 2, 152, 4), thumb);
    }

    // ---- Default on a desktop: the theme's own ----

    [AvaloniaFact]
    public void On_A_Desktop_Default_Leaves_The_Themes_Own_Bar()
    {
        using var setting = new Setting(OverflowScrollbars.Default);
        var following = PageScroller();
        var plain = PageScroller(follows: false);
        using var scene = new Scene(new Grid { ColumnDefinitions = new("*,*"), Children = { following, plain } }, themes: SampleThemes);
        Grid.SetColumn(plain, 1);
        scene.Pump();

        var bar = Vertical(following);
        Assert.Null(bar.Theme);
        Assert.True(bar.IsVisible);
        Assert.True(bar.Bounds.Width > 0);
        Assert.Equal(Viewport(plain), Viewport(following));
        Assert.Equal(Vertical(plain).Bounds, bar.Bounds);
        Assert.True(following.AllowAutoHide);
    }

    // ---- WhenScrolling: the overlay bar ----

    [AvaloniaFact]
    public void WhenScrolling_Draws_A_Bar_Over_The_Content_That_Takes_No_Room()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);

        var bar = Vertical(scroller);
        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), bar.Theme);
        Assert.Equal(Scene.Width, Viewport(scroller).Width);
        var place = bar.TranslatePoint(default, scroller)!.Value;
        Assert.Equal(new Rect(Scene.Width - 4, 0, 4, Scene.Height), new Rect(place, bar.Bounds.Size));
        Assert.False(bar.IsHitTestVisible);
        Assert.Same(scroller.Content, scene.Window.InputHitTest(new Point(Scene.Width - 2, 400)));
    }

    [AvaloniaFact]
    public void On_A_Phone_Default_Is_The_Overlay_Bar()
    {
        using var setting = new Setting(OverflowScrollbars.Default, phone: true);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);

        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), Vertical(scroller).Theme);
        Assert.Equal(Scene.Width, Viewport(scroller).Width);
    }

    [AvaloniaFact]
    public void The_Overlay_Bar_Is_Hidden_Until_The_Content_Scrolls_Then_Shown_Where_Chromium_Puts_It()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);
        var indicator = Indicator(scroller);

        Assert.Equal(0, indicator.Opacity);
        var before = scene.Capture();
        Assert.Equal(Colors.White, Frames.PixelAt(before, (int)Scene.Width - 2, 2));

        scroller.Offset = new Vector(0, 578);
        scene.Pump();

        Assert.Equal(1, indicator.Opacity);
        // Track 844, length 356, place 244 (The_Thumb_Is_Chromiums), at the bar's right edge.
        Assert.Equal(new Rect(0, 244, 4, 356), indicator.ThumbRect);
        var frame = scene.Capture();
        // {0.5, 0.5, 0.5, 0.5}, 128 at half over white: 255 − (255 − 128) × 128 / 255, 191.
        var drawn = Frames.PixelAt(frame, (int)Scene.Width - 2, 244 + 178);
        Assert.InRange(drawn.R, 190, 192);
        Assert.Equal(drawn.R, drawn.G);
        Assert.Equal(drawn.R, drawn.B);
        Assert.Equal(Colors.White, Frames.PixelAt(frame, (int)Scene.Width - 2, 240));
        Assert.Equal(Colors.White, Frames.PixelAt(frame, (int)Scene.Width - 5, 244 + 178));
    }

    [AvaloniaFact]
    public void The_Overlay_Bar_Fades_After_300_Ms_Over_300_Ms_And_A_Scroll_Shows_It_Again()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);
        var indicator = Indicator(scroller);

        scroller.Offset = new Vector(0, 100);
        scene.Pump();
        scene.Advance(299);
        Assert.Equal(1, indicator.Opacity);

        // The delay ends at 300 ms; the fade's first frame comes within one frame (16 ms) of it, at full opacity.
        scene.Advance(1 + 16);
        Assert.Equal(1, indicator.Opacity, 0.06);
        // 150 ms into the fade: half, give or take a frame either side.
        scene.Advance(150);
        Assert.InRange(indicator.Opacity, 1 - (150 + 32) / 300.0, 1 - (150 - 16) / 300.0);

        // A scroll in the fade shows it at once, and the delay starts again.
        scroller.Offset = new Vector(0, 200);
        scene.Pump();
        Assert.Equal(1, indicator.Opacity);
        scene.Advance(250);
        Assert.Equal(1, indicator.Opacity);

        scene.Advance(50 + 300 + 32);
        Assert.Equal(0, indicator.Opacity);
    }

    [AvaloniaFact]
    public void The_Overlay_Bar_Draws_Nothing_Where_The_Content_Fits()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller(height: 400);
        using var scene = new Scene(scroller, themes: SampleThemes);

        scroller.Offset = new Vector(0, 10);
        scene.Pump();

        var bar = Vertical(scroller);
        Assert.True(!bar.IsVisible || bar.GetVisualDescendants().OfType<OverlayScrollIndicator>().Single().ThumbRect is null);
        Assert.Equal(Colors.White, Frames.PixelAt(scene.Capture(), (int)Scene.Width - 2, 10));
    }

    [AvaloniaFact]
    public void The_Overlay_Bar_Follows_A_Wheel_Scroll()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);
        var indicator = Indicator(scroller);

        scene.Window.MouseWheel(new Point(100, 100), new Vector(0, -1));
        scene.Pump();

        Assert.True(scroller.Offset.Y > 0);
        Assert.Equal(1, indicator.Opacity);
        Assert.Equal(OverlayScrollIndicator.Thumb(indicator.Bounds.Size, Orientation.Vertical, scroller.ScrollBarMaximum.Y,
            scroller.Viewport.Height, scroller.Offset.Y, 1, false), indicator.ThumbRect);
    }

    // ---- AlwaysHidden and AlwaysVisible ----

    [AvaloniaFact]
    public void AlwaysHidden_Shows_No_Bar_And_The_Content_Still_Scrolls()
    {
        using var setting = new Setting(OverflowScrollbars.AlwaysHidden);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);

        var bar = Vertical(scroller);
        Assert.Same(Resource(scene, "OverflowScrollbars.AlwaysHidden"), bar.Theme);
        Assert.Equal(0, bar.Bounds.Width);
        Assert.Empty(bar.GetVisualChildren());
        Assert.Equal(Scene.Width, Viewport(scroller).Width);

        scene.Window.MouseWheel(new Point(100, 100), new Vector(0, -1));
        scene.Pump();
        Assert.True(scroller.Offset.Y > 0);
        // Its own visibility is its own: the disabled axis stays so.
        Assert.Equal(ScrollBarVisibility.Disabled, scroller.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Auto, scroller.VerticalScrollBarVisibility);
    }

    [AvaloniaFact]
    public void AlwaysVisible_Keeps_The_Themes_Bar_Beside_The_Content_And_Turns_Off_Its_AutoHide()
    {
        using var setting = new Setting(OverflowScrollbars.AlwaysVisible);
        var following = PageScroller();
        var plain = PageScroller(follows: false);
        using var scene = new Scene(new Grid { ColumnDefinitions = new("*,*"), Children = { following, plain } }, themes: SampleThemes);
        Grid.SetColumn(plain, 1);
        scene.Pump();

        Assert.False(following.AllowAutoHide);
        Assert.True(plain.AllowAutoHide);
        Assert.Null(Vertical(following).Theme);
        Assert.Equal(Viewport(plain), Viewport(following));

        // Let go, the scroller's own value is its again.
        MeteredConfig.OverflowScrollbars = OverflowScrollbars.Default;
        Assert.True(following.AllowAutoHide);
    }

    // ---- Changes ----

    [AvaloniaFact]
    public void A_Change_Of_The_Setting_Reaches_The_Scrollers_On_Screen_And_Those_That_Come_Back()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        var away = PageScroller();
        var host = new Border { Child = away };
        using var scene = new Scene(new Grid { ColumnDefinitions = new("*,*"), Children = { scroller, host } }, themes: SampleThemes);
        Grid.SetColumn(host, 1);
        scene.Pump();
        var overlay = Resource(scene, "OverflowScrollbars.WhenScrolling");
        var hidden = Resource(scene, "OverflowScrollbars.AlwaysHidden");
        Assert.Same(overlay, Vertical(away).Theme);
        var awayBar = Vertical(away);

        host.Child = null;
        MeteredConfig.OverflowScrollbars = OverflowScrollbars.AlwaysHidden;
        scene.Pump();
        Assert.Same(hidden, Vertical(scroller).Theme);
        Assert.Equal(Scene.Width / 2, Viewport(scroller).Width);

        MeteredConfig.OverflowScrollbars = OverflowScrollbars.Default;
        scene.Pump();
        Assert.Null(Vertical(scroller).Theme);
        Assert.True(Viewport(scroller).Width < Scene.Width / 2);

        host.Child = away;
        scene.Pump();
        Assert.Same(awayBar, Vertical(away));
        Assert.Null(awayBar.Theme);
    }

    [AvaloniaFact]
    public void A_Scroller_Is_Listed_Only_While_It_Is_In_A_Visual_Tree()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        var host = new Border { Child = scroller };
        using var scene = new Scene(host, themes: SampleThemes);
        Assert.True(OverflowScrollbarsFollower.IsLive(scroller));

        host.Child = null;
        scene.Pump();
        Assert.False(OverflowScrollbarsFollower.IsLive(scroller));

        host.Child = scroller;
        scene.Pump();
        Assert.True(OverflowScrollbarsFollower.IsLive(scroller));

        MeteredConfig.SetFollowsOverflowScrollbars(scroller, false);
        Assert.False(OverflowScrollbarsFollower.IsLive(scroller));
        Assert.Null(OverflowScrollbarsFollower.Of(scroller));
    }

    [AvaloniaFact]
    public void A_Scroller_That_Stops_Following_Gets_Its_Themes_Bar_Back()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);
        Assert.NotNull(Vertical(scroller).Theme);

        MeteredConfig.SetFollowsOverflowScrollbars(scroller, false);
        scene.Pump();

        Assert.Null(Vertical(scroller).Theme);
        Assert.True(Viewport(scroller).Width < Scene.Width);
    }

    [AvaloniaFact]
    public void A_Scroller_That_Doesnt_Follow_Is_Left_Alone()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller(follows: false);
        using var scene = new Scene(scroller, themes: SampleThemes);

        Assert.Null(Vertical(scroller).Theme);
        Assert.True(Viewport(scroller).Width < Scene.Width);
    }

    [AvaloniaFact]
    public void A_New_Template_Gets_The_Setting_Too()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);
        var old = Vertical(scroller);

        scroller.Template = new FuncControlTemplate<ScrollViewer>((_, scope) =>
        {
            var presenter = new ScrollContentPresenter { Name = "PART_ContentPresenter" };
            var bar = new ScrollBar { Name = "PART_VerticalScrollBar", Orientation = Orientation.Vertical, [Grid.ColumnProperty] = 1 };
            scope.Register(presenter.Name, presenter);
            scope.Register(bar.Name, bar);
            return new Grid { ColumnDefinitions = new("*,Auto"), Children = { presenter, bar } };
        });
        scene.Pump();

        var bar = Vertical(scroller);
        Assert.NotSame(old, bar);
        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), bar.Theme);
        Assert.Null(old.Theme);
    }

    // ---- Metered's own scrollers ----

    private static Menu LongMenu() =>
        new() { ItemsSource = Enumerable.Range(1, 40).Select(i => $"Item {i}").ToList(), MaxHeight = 300, VerticalAlignment = VerticalAlignment.Top };

    private static MenuList List(Menu menu) => menu.GetVisualDescendants().OfType<MenuList>().Single();

    [AvaloniaFact]
    public void A_Menus_List_Follows_The_Setting()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var menu = LongMenu();
        using var scene = new Scene(menu, themes: SampleThemes);
        var list = List(menu);

        Assert.True(MeteredConfig.GetFollowsOverflowScrollbars(list));
        Assert.Equal(ScrollBarVisibility.Auto, list.VerticalScrollBarVisibility);
        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), Vertical(list).Theme);
        Assert.Equal(list.Bounds.Width, list.Viewport.Width);
        Assert.True(list.ScrollBarMaximum.Y > 0);

        list.Offset = new Vector(0, 50);
        scene.Pump();
        Assert.Equal(1, Indicator(list).Opacity);
        Assert.NotNull(Indicator(list).ThumbRect);
    }

    [AvaloniaFact]
    public void A_Menus_List_Shows_The_Themes_Bar_On_A_Desktop()
    {
        using var setting = new Setting(OverflowScrollbars.Default);
        var menu = LongMenu();
        using var scene = new Scene(menu, themes: SampleThemes);
        var list = List(menu);

        var bar = Vertical(list);
        Assert.Null(bar.Theme);
        Assert.True(bar.IsVisible);
        Assert.True(bar.Bounds.Width > 0);
        Assert.Equal(list.Bounds.Width - bar.Bounds.Width, list.Viewport.Width, 6);
    }

    private static ScrollViewer TextScroller(Textarea textarea) =>
        textarea.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "PART_ScrollViewer");

    [AvaloniaFact]
    public void A_Textareas_Text_Follows_The_Setting()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var textarea = new Textarea { Rows = 3, Text = string.Join("\n", Enumerable.Range(1, 30).Select(i => $"Line {i}")) };
        using var scene = new Scene(textarea, themes: SampleThemes);
        var scroller = TextScroller(textarea);

        Assert.True(MeteredConfig.GetFollowsOverflowScrollbars(scroller));
        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), Vertical(scroller).Theme);
        Assert.Equal(scroller.Bounds.Width, scroller.Viewport.Width);

        MeteredConfig.OverflowScrollbars = OverflowScrollbars.AlwaysVisible;
        scene.Pump();
        Assert.Null(Vertical(scroller).Theme);
        Assert.True(Vertical(scroller).Bounds.Width > 0);
        Assert.Equal(scroller.Bounds.Width - Vertical(scroller).Bounds.Width, scroller.Viewport.Width, 6);
    }

    [AvaloniaTheory]
    [InlineData(OverflowScrollbars.WhenScrolling)]
    [InlineData(OverflowScrollbars.Default)]
    public void A_Resizable_Textareas_Bar_Ends_Above_Its_Grip(OverflowScrollbars value)
    {
        using var setting = new Setting(value);
        var text = string.Join("\n", Enumerable.Range(1, 30).Select(i => $"Line {i}"));
        var resizable = new Textarea { Rows = 3, Text = text, Resize = TextareaResize.Both };
        var fixedSize = new Textarea { Rows = 3, Text = text, Resize = TextareaResize.None };
        using var scene = new Scene(new StackPanel { Children = { resizable, fixedSize } }, themes: SampleThemes);

        // The grip is 16 square (Textarea.Resizer): Blink's bar ends at its scroll corner.
        var grip = resizable.GetVisualDescendants().OfType<TextareaResizer>().Single();
        Assert.Equal(16, grip.Bounds.Height);
        var scroller = TextScroller(resizable);
        Assert.Equal(scroller.Bounds.Height - 16, Vertical(scroller).Bounds.Height, 6);
        Assert.Equal(scroller.Bounds.Height, scroller.Viewport.Height, 6);
        var plain = TextScroller(fixedSize);
        Assert.Equal(plain.Bounds.Height, Vertical(plain).Bounds.Height, 6);
    }

    [AvaloniaFact]
    public void The_Bars_Of_A_Menus_List_Are_No_Options_To_UI_Automation()
    {
        using var setting = new Setting(OverflowScrollbars.Default);
        var menu = LongMenu();
        using var scene = new Scene(menu, themes: SampleThemes);
        var list = List(menu);
        Assert.True(Vertical(list).IsVisible);

        var peers = Descendants(Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(list)).ToList();

        // The theme's bar is there, with its buttons and thumb, but neither it nor they are listed.
        Assert.NotEmpty(Vertical(list).GetVisualDescendants().OfType<RepeatButton>());
        Assert.Contains(peers, p => p.GetAutomationControlType() == Avalonia.Automation.Peers.AutomationControlType.ListItem);
        Assert.DoesNotContain(peers, p => p.GetAutomationControlType() is Avalonia.Automation.Peers.AutomationControlType.ScrollBar
                                              or Avalonia.Automation.Peers.AutomationControlType.Button
                                              or Avalonia.Automation.Peers.AutomationControlType.Thumb
                                          && (p.IsControlElement() || p.IsContentElement()));


        static IEnumerable<Avalonia.Automation.Peers.AutomationPeer> Descendants(Avalonia.Automation.Peers.AutomationPeer peer) =>
            peer.GetChildren().SelectMany(c => Descendants(c).Prepend(c));
    }

    [AvaloniaFact]
    public void A_Textareas_Bars_Are_Listed_Nowhere_To_UI_Automation()
    {
        using var setting = new Setting(OverflowScrollbars.Default);
        var textarea = new Textarea { Rows = 3, Text = string.Join("\n", Enumerable.Range(1, 30).Select(i => $"Line {i}")) };
        using var scene = new Scene(textarea, themes: SampleThemes);
        var bar = Vertical(TextScroller(textarea));
        Assert.NotEmpty(bar.GetVisualDescendants().OfType<RepeatButton>());

        var peer = Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(bar);

        Assert.False(peer.IsControlElement());
        Assert.False(peer.IsContentElement());
        Assert.NotEmpty(Descendants(peer));
        Assert.All(Descendants(peer), p => Assert.False(p.IsControlElement() || p.IsContentElement(), $"{p.GetAutomationControlType()} is listed."));

        static IEnumerable<Avalonia.Automation.Peers.AutomationPeer> Descendants(Avalonia.Automation.Peers.AutomationPeer peer) =>
            peer.GetChildren().SelectMany(c => Descendants(c).Prepend(c));
    }

    [AvaloniaFact]
    public void The_Overlay_Colour_Is_No_Base_Web_Token()
    {
        Assert.DoesNotContain("overflowScrollbars.overlayThumb", BaseTheme.LightTheme.Tokens.Keys);
        Assert.DoesNotContain("overflowScrollbars.overlayThumb", BaseTheme.DarkTheme.Tokens.Keys);
    }

    [AvaloniaFact]
    public void The_Overlay_Bar_Is_No_Control_To_UI_Automation()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: SampleThemes);

        Assert.Equal(Avalonia.Automation.AccessibilityView.Raw, Avalonia.Automation.AutomationProperties.GetAccessibilityView(Vertical(scroller)));
        MeteredConfig.OverflowScrollbars = OverflowScrollbars.AlwaysHidden;
        scene.Pump();
        Assert.Equal(Avalonia.Automation.AccessibilityView.Raw, Avalonia.Automation.AutomationProperties.GetAccessibilityView(Vertical(scroller)));
    }

    [AvaloniaFact]
    public void A_Theme_Added_Later_Gives_The_Bar_Its_Theme_Then()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var scroller = PageScroller();
        using var scene = new Scene(scroller, themes: [new SimpleTheme()]);
        Assert.Null(Vertical(scroller).Theme);

        scene.Window.Styles.Add(new BaseTheme());
        scene.Pump();

        Assert.Same(Resource(scene, "OverflowScrollbars.WhenScrolling"), Vertical(scroller).Theme);
    }

    [AvaloniaFact]
    public void Tabs_And_A_Button_Group_Never_Show_A_Bar_Whatever_The_Setting()
    {
        using var setting = new Setting(OverflowScrollbars.WhenScrolling);
        var tabs = new Tabs { Width = 200 };
        foreach (var i in Enumerable.Range(1, 12)) tabs.Items.Add(new Tab { Title = $"Tab number {i}", Key = $"{i}" });
        var group = new ButtonGroup { Width = 200, Wrap = false };
        foreach (var i in Enumerable.Range(1, 12)) group.Items.Add(new Metered.Controls.Button { Content = $"Button {i}" });
        using var scene = new Scene(new StackPanel { Children = { tabs, group } }, themes: SampleThemes);

        var scrollers = new[] { tabs, (Control)group }.SelectMany(c => c.GetVisualDescendants().OfType<ScrollViewer>()).ToList();
        Assert.NotEmpty(scrollers);
        foreach (var scroller in scrollers)
        {
            Assert.False(MeteredConfig.GetFollowsOverflowScrollbars(scroller));
            // Marked by an app style for every scroller, they still show none: their own visibility hides it.
            MeteredConfig.SetFollowsOverflowScrollbars(scroller, true);
        }

        scene.Pump();
        foreach (var scroller in scrollers)
        {
            scroller.Offset = new Vector(20, 0);
            scene.Pump();
            Assert.All(scroller.GetVisualDescendants().OfType<ScrollBar>().Where(b => ReferenceEquals(b.TemplatedParent, scroller)), b => Assert.False(b.IsEffectivelyVisible));
        }
    }

    // ---- The sample ----

    /// <summary>
    /// With METERED_FRAMES naming a folder, the sample's Menu page in each value, at a Pixel 8's scale (2.625), its page
    /// and its first menu's list just scrolled, so the overlay bar is shown: <c>scrollbars-&lt;value&gt;.png</c>. Asserts
    /// nothing.
    /// </summary>
    [AvaloniaFact]
    public void Frames_Of_The_Menu_Page_In_Each_Value()
    {
        if (Environment.GetEnvironmentVariable(ButtonFrames.Variable) is not { Length: > 0 } folder)
            return;

        Directory.CreateDirectory(folder);
        foreach (var value in Enum.GetValues<OverflowScrollbars>())
        {
            using var setting = new Setting(value);
            var shell = new SampleShell { Report = _ => { }, ShowsCost = false };
            using var scene = new Scene(shell, themes: SampleThemes);
            scene.Window.SetRenderScaling(2.625);
            shell.Open("Menu");
            scene.Pump();
            var page = ((Control)shell.Shown!).GetVisualDescendants().OfType<ScrollViewer>().First();
            page.Offset = new Vector(0, 120);
            var list = page.GetVisualDescendants().OfType<MenuList>().First();
            list.Offset = new Vector(0, 60);
            scene.Pump();
            scene.Capture().Save(Path.Combine(folder, $"scrollbars-{value}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        }
    }

    [AvaloniaFact]
    public void The_Samples_List_And_Every_Page_Scroller_Follow_The_Setting()
    {
        var shell = new SampleShell();
        Assert.True(MeteredConfig.GetFollowsOverflowScrollbars(shell.GetLogicalDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Index")));
        foreach (var entry in SampleShell.Pages)
        {
            var page = entry.Create();
            var scroller = page.GetLogicalDescendants().OfType<ScrollViewer>().FirstOrDefault();
            Assert.True(scroller is not null, $"{entry.Title} has no scroller.");
            Assert.True(MeteredConfig.GetFollowsOverflowScrollbars(scroller), $"{entry.Title}'s scroller doesn't follow the setting.");
        }
    }

    [AvaloniaTheory]
    [InlineData("WhenScrolling", OverflowScrollbars.WhenScrolling)]
    [InlineData("alwaysvisible", OverflowScrollbars.AlwaysVisible)]
    [InlineData("ALWAYSHIDDEN", OverflowScrollbars.AlwaysHidden)]
    [InlineData("Default", OverflowScrollbars.Default)]
    public void The_Sample_Takes_The_Setting_By_Name(string name, OverflowScrollbars value)
    {
        try
        {
            MeteredConfig.OverflowScrollbars = OverflowScrollbars.AlwaysHidden == value ? OverflowScrollbars.Default : OverflowScrollbars.AlwaysHidden;
            App.UseScrollbars(name);
            Assert.Equal(value, MeteredConfig.OverflowScrollbars);
            App.UseScrollbars(null);
            Assert.Equal(value, MeteredConfig.OverflowScrollbars);
        }
        finally
        {
            MeteredConfig.OverflowScrollbars = OverflowScrollbars.Default;
        }
    }

    [AvaloniaTheory]
    [InlineData("Sometimes")]
    [InlineData("1")]
    [InlineData("WhenScrolling,AlwaysVisible")]
    [InlineData("")]
    public void The_Sample_Refuses_A_Name_It_Doesnt_Know(string name)
    {
        var error = Assert.Throws<ArgumentException>(() => App.UseScrollbars(name));
        Assert.Contains("WhenScrolling", error.Message);
        Assert.Equal(OverflowScrollbars.Default, MeteredConfig.OverflowScrollbars);
    }
}
