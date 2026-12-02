using Avalonia;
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
/// An open popover whose anchor is scrolled wholly out of its scroll viewer's view is hidden by default, and shown when
/// the anchor comes back; it stays open (#166, the developer, 2026-11-28). "Wholly out" is popper.js's own test: its
/// <c>hide</c> modifier (popper.js 1.16.1, <c>node_modules/popper.js/dist/popper.js</c>, <c>function hide</c>) holds the
/// reference's rectangle against <c>preventOverflow</c>'s boundaries, the anchor's scroll parent's box for a scrolling
/// element (<c>getBoundaries</c>), with four strict comparisons: an anchor that touches an edge is in. Base Web never
/// reads it (layer/tether.js's <c>applyReactStyle</c> takes only the offsets), so its popover follows its anchor:
/// <see cref="PopoverAnchorOutOfViewMode.Follow"/>. The scroll viewer's geometry is the scene's own.
/// </summary>
public class PopoverOutOfViewTests
{
    /// <summary>A bar above the page, as the sample shell's.</summary>
    private const double Bar = 56;

    /// <summary>The anchor's place in the page, and its size (<see cref="PopoverTests.Fixed"/>'s).</summary>
    private const double AnchorX = 1000, AnchorY = 1000, AnchorWidth = 90, AnchorHeight = 40;

    private static Visual Body(Popover p) => (Visual)p.Part(Popover.BodyPart)!;

    private static OverlayPopupHost Host(Popover p) => Body(p).GetVisualAncestors().OfType<OverlayPopupHost>().First();

    /// <summary>
    /// Hidden: its layer open, its body not drawn. The body is what is hidden, its host left shown and empty (#195: a host
    /// hidden breaks Avalonia's UI Automation tree, docs/avalonia-issues.md §7).
    /// </summary>
    private static bool Hidden(Popover p) => p.PopupHost!.IsOpen && Host(p).IsVisible && !Body(p).IsVisible;

    /// <summary>
    /// A popover in a page that scrolls both ways under a bar, its anchor at (1000, 1000) of a page 2000 square, opened
    /// with its anchor in view; and the page's view, its scroll content presenter's box in the window.
    /// </summary>
    private static (Popover Popover, ScrollViewer Page, Scene Scene, Rect View) Open(PopoverPlacement placement = PopoverPlacement.Bottom,
        Action<Popover>? set = null)
    {
        var (popover, _, _) = PopoverTests.Fixed(AnchorX, AnchorY, AnchorWidth, AnchorHeight);
        popover.Placement = placement;
        set?.Invoke(popover);
        var page = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new Panel { Width = 2000, Height = 2000, Children = { popover } },
        };
        var bar = new Border { Height = Bar };
        DockPanel.SetDock(bar, Dock.Top);
        var scene = PopoverTests.Show(new DockPanel { Children = { bar, page } });
        scene.Window.Background = Brushes.White;
        page.Offset = new Vector(AnchorX - 150, AnchorY - 400);
        PopoverTests.Settle(scene);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        var presenter = page.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
        var view = PopoverTests.BoxOf(presenter, scene);
        Assert.Equal(Bar, view.Top);
        Assert.False(Hidden(popover));
        return (popover, page, scene, view);
    }

    /// <summary>The page scrolled so the anchor's top-left is at <paramref name="at"/> in the window.</summary>
    private static void AnchorAt(ScrollViewer page, Scene scene, Rect view, Point at)
    {
        // The page's content starts at the view's top-left, less the offset.
        page.Offset = new Vector(AnchorX + view.X - at.X, AnchorY + view.Y - at.Y);
        PopoverTests.Settle(scene);
    }

    /// <summary>The body's fill, drawn at its centre, or the window's white with it hidden.</summary>
    private static Color DrawnAt(Scene scene, Point at) => Frames.PixelAt(scene.Capture(), (int)at.X, (int)at.Y);

    private static Color Fill => Color.Parse(PopoverOracle.Value.Colours.Single(c => c.Theme == "Light").Body.Background);

    // The issue's case: the page scrolled up until the anchor has gone under the bar, wholly. The popover is hidden, not
    // drawn and not hit, and open all the while, with no Close or Open; scrolled back, it is shown where its anchor is.
    [AvaloniaFact]
    public void It_is_hidden_while_its_anchor_is_scrolled_wholly_out_of_view_and_open_all_the_while()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        var events = 0;
        popover.Open += (_, _) => events++;
        popover.Close += (_, _) => events++;
        var shown = PopoverTests.BoxOf(Body(popover), scene);
        Assert.Equal(Fill, DrawnAt(scene, shown.Center));

        // Its anchor's foot 10 px above the view's top, under the bar: its body, below it, would be drawn over the page.
        AnchorAt(page, scene, view, new Point(150, view.Top - AnchorHeight - 10));
        Assert.True(Hidden(popover));
        Assert.True(popover.IsOpen);
        // Where popper.js would put it, below its anchor (Follow's place): the page's white, and the page's to press.
        var anchor = PopoverTests.BoxOf((Visual)popover.Anchor!, scene);
        var at = new Point(anchor.Center.X, anchor.Bottom + PopoverOracle.Value.Defaults.PopoverMargin + shown.Height / 2);
        Assert.True(at.Y > view.Top + 10, $"inside the view: {at}");
        Assert.Equal(Colors.White, DrawnAt(scene, at));
        var hit = scene.Window.InputHitTest(at);
        Assert.False(hit is Visual v && (v == Body(popover) || v.GetVisualAncestors().Contains(Body(popover))), $"the body takes no press: {hit}");

        // Back in view: shown where popper.js puts it, below its anchor.
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        Assert.False(Hidden(popover));
        Assert.Equal(shown, PopoverTests.BoxOf(Body(popover), scene));
        Assert.Equal(Fill, DrawnAt(scene, shown.Center));
        Assert.True(popover.IsOpen);
        Assert.Equal(0, events);
    }

    /// <summary>popper.js's four strict tests: on each side, the anchor touching the view's edge is in, a pixel past it out.</summary>
    [AvaloniaTheory]
    [InlineData("above", 0, false)]
    [InlineData("above", 1, true)]
    [InlineData("below", 0, false)]
    [InlineData("below", 1, true)]
    [InlineData("left", 0, false)]
    [InlineData("left", 1, true)]
    [InlineData("right", 0, false)]
    [InlineData("right", 1, true)]
    public void Wholly_out_is_popper_js_hide_test(string side, double past, bool hidden)
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        // The anchor's top-left in the window: its far side on the view's edge, then past it.
        var at = side switch
        {
            "above" => new Point(view.X + 150, view.Top - AnchorHeight - past),
            "below" => new Point(view.X + 150, view.Bottom + past),
            "left" => new Point(view.Left - AnchorWidth - past, view.Y + 300),
            _ => new Point(view.Right + past, view.Y + 300),
        };
        AnchorAt(page, scene, view, at);
        var anchor = PopoverTests.BoxOf((Visual)popover.Anchor!, scene);
        Assert.Equal(at, anchor.TopLeft);
        Assert.Equal(hidden, Tether.OutOfBoundaries(anchor, view));
        Assert.Equal(hidden, Hidden(popover));
        Assert.True(popover.IsOpen);
    }

    // Follow, Base Web's: it moves with its anchor out of view, drawn over the bar's band as the overlay layer's.
    [AvaloniaFact]
    public void Follow_moves_with_its_anchor_out_of_view_as_Base_Webs()
    {
        var (popover, page, scene, view) = Open(set: p => p.AnchorOutOfViewMode = PopoverAnchorOutOfViewMode.Follow);
        using var _ = scene;
        var shown = PopoverTests.BoxOf(Body(popover), scene);
        AnchorAt(page, scene, view, new Point(150, view.Top - AnchorHeight - 10));
        Assert.False(Hidden(popover));
        var body = PopoverTests.BoxOf(Body(popover), scene);
        // The anchor moved from 400 below the view's top to 10 above it.
        Assert.Equal(shown.Translate(new Vector(0, -AnchorHeight - 10 - 400)), body);
        Assert.Equal(Fill, DrawnAt(scene, new Point(body.Center.X, body.Bottom - 4)));
    }

    // The property changed while it is open and its anchor out of view: shown or hidden at once.
    [AvaloniaFact]
    public void Changed_while_its_anchor_is_out_of_view_it_shows_or_hides_at_once()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        // At once: nothing else lays the window out again.
        popover.AnchorOutOfViewMode = PopoverAnchorOutOfViewMode.Follow;
        Assert.False(Hidden(popover));
        popover.AnchorOutOfViewMode = PopoverAnchorOutOfViewMode.Hide;
        Assert.True(Hidden(popover));
    }

    // Opened with its anchor out of view: hidden from the first, then shown, its entrance run, when it comes into view.
    [AvaloniaFact]
    public void Opened_with_its_anchor_out_of_view_it_is_shown_when_the_anchor_comes_in()
    {
        var (popover, _, _) = PopoverTests.Fixed(150, 1000);
        popover.Placement = PopoverPlacement.Bottom;
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { popover } } };
        using var scene = PopoverTests.Show(page);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.True(popover.IsOpen);
        Assert.True(Hidden(popover));

        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        Assert.Equal(1, Body(popover).Opacity);
        // Unclipped up to its host, as one shown at once is (its shadow reaches past its box).
        Assert.All(Body(popover).GetVisualAncestors().TakeWhile(v => v is not OverlayLayer), v => Assert.False(v.ClipToBounds, $"{v}"));
        var anchor = PopoverTests.BoxOf((Visual)popover.Anchor!, scene);
        Assert.Equal(anchor.Bottom + PopoverOracle.Value.Defaults.PopoverMargin, PopoverTests.BoxOf(Body(popover), scene).Top);
    }

    // Closed while hidden, then opened in view: shown (each opening's layer is its own).
    [AvaloniaFact]
    public void Closed_while_hidden_and_opened_again_in_view_it_is_shown()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        popover.IsOpen = false;
        PopoverTests.Settle(scene);
        // Closed, its body is hidden no longer (#195).
        Assert.True(Body(popover).IsVisible);
        AnchorAt(page, scene, view, new Point(150, 400));
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        Assert.Equal(Fill, DrawnAt(scene, PopoverTests.BoxOf(Body(popover), scene).Center));
    }

    // Hidden as the page leaves the window (its popup closed after the tree is taken down, its body left hidden so it is
    // never drawn where it was), then put back with its anchor already in view: shown as it opens again, and drawn (#195).
    [AvaloniaFact]
    public void Hidden_as_it_leaves_the_window_it_is_shown_when_it_comes_back_in_view()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        var content = scene.Window.Content;
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        scene.Window.Content = null;
        PopoverTests.Settle(scene);
        Assert.False(popover.PopupHost!.IsOpen);
        Assert.False(Body(popover).IsVisible);
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        scene.Window.Content = content;
        PopoverTests.Settle(scene);
        Assert.Equal(new Point(view.X + 150, view.Y + 400), PopoverTests.BoxOf((Visual)popover.Anchor!, scene).TopLeft);
        Assert.True(popover.IsOpen);
        Assert.False(Hidden(popover));
        Assert.Equal(Fill, DrawnAt(scene, PopoverTests.BoxOf(Body(popover), scene).Center));
    }

    // With no scroll viewer nothing scrolls it out: an anchor below the window keeps its popover.
    [AvaloniaFact]
    public void Without_a_scroll_viewer_it_is_never_hidden()
    {
        var (popover, _, _) = PopoverTests.Fixed(150, 900);
        popover.Placement = PopoverPlacement.Bottom;
        using var scene = PopoverTests.Show(new Panel { Children = { popover } });
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.True(popover.PopupHost!.IsOpen);
        Assert.False(Hidden(popover));
    }

    // A style sets it, as a theme's would: every Popover in the window follows.
    [AvaloniaFact]
    public void A_style_sets_it()
    {
        var style = new Style(x => x.OfType<Popover>()) { Setters = { new Setter(Popover.AnchorOutOfViewModeProperty, PopoverAnchorOutOfViewMode.Follow) } };
        var (popover, page, scene, view) = Open(set: p => p.Styles.Add(style));
        using var _ = scene;
        Assert.Equal(PopoverAnchorOutOfViewMode.Follow, popover.AnchorOutOfViewMode);
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.False(Hidden(popover));
    }

    // Every scroll viewer round the anchor counts, not only the nearest (popper.js's): an anchor in a strip that scrolls
    // sideways, the strip scrolled out of the page's view, is out of view.
    [AvaloniaFact]
    public void An_anchor_in_a_strip_the_page_has_scrolled_away_is_out_of_view()
    {
        var (popover, _, _) = PopoverTests.Fixed(20, 0);
        popover.Placement = PopoverPlacement.Bottom;
        var strip = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Height = 60, Margin = new Thickness(0, 1000, 0, 0), VerticalAlignment = VerticalAlignment.Top,
            Content = new Panel { Width = 1000, Children = { popover } },
        };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { strip } } };
        using var scene = PopoverTests.Show(page);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        popover.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        page.Offset = new Vector(0, 1100);
        PopoverTests.Settle(scene);
        Assert.True(PopoverTests.BoxOf(strip, scene).Bottom < 0, "the strip is above the page's view");
        Assert.True(Hidden(popover));
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
    }

    // A popover in another's content goes with it: its anchor is in the outer one's layer, hidden.
    [AvaloniaFact]
    public void A_popover_in_a_hidden_popovers_content_is_hidden_with_it()
    {
        var (inner, _, _) = PopoverTests.Fixed(0, 0);
        inner.Placement = PopoverPlacement.Right;
        var (outer, _, _) = PopoverTests.Fixed(150, 1000);
        outer.Placement = PopoverPlacement.Bottom;
        outer.AutoFocus = false;
        outer.Content = new Panel { Width = 120, Height = 60, Children = { inner } };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { outer } } };
        using var scene = PopoverTests.Show(page);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        outer.IsOpen = true;
        PopoverTests.Settle(scene);
        inner.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(outer) || Hidden(inner));
        page.Offset = new Vector(0, 1200);
        PopoverTests.Settle(scene);
        Assert.True(Hidden(outer));
        Assert.True(Hidden(inner));
        Assert.True(outer.IsOpen && inner.IsOpen);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(outer) || Hidden(inner));
    }

    // Focus inside a body that is hidden is taken off it, as a browser's focus leaves a hidden element (Avalonia's own),
    // and given back as it is shown.
    [AvaloniaFact]
    public void Focus_inside_leaves_as_it_is_hidden_and_comes_back_as_it_is_shown()
    {
        var button = new Avalonia.Controls.Button { Content = "Inside" };
        var (popover, page, scene, view) = Open(set: p => p.Content = button);
        using var _ = scene;
        Assert.True(button.IsFocused, "auto focus");
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        Assert.False(button.IsFocused);
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        Assert.False(Hidden(popover));
        Assert.True(button.IsFocused);
    }

    // Focus gone elsewhere while it was hidden stays there.
    [AvaloniaFact]
    public void Focus_moved_elsewhere_while_it_is_hidden_stays_there()
    {
        var button = new Avalonia.Controls.Button { Content = "Inside" };
        var outside = new Avalonia.Controls.Button { Content = "Outside" };
        var (popover, page, scene, view) = Open(set: p => p.Content = button);
        using var _ = scene;
        ((Panel)page.Content!).Children.Add(outside);
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        outside.Focus();
        PopoverTests.Settle(scene, 20);
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        Assert.False(Hidden(popover));
        Assert.True(outside.IsFocused);
        Assert.False(button.IsFocused);
    }

    /// <summary>
    /// #214: a popover opened by a click or a tap on a focusable anchor (a Button, which takes the focus as it is clicked
    /// or tapped), its content focused (autoFocus); and a button outside it, in the page 600 px below the anchor.
    /// </summary>
    private static (Popover Popover, Avalonia.Controls.Button Anchor, Avalonia.Controls.Button Inside, Avalonia.Controls.Button Outside,
        ScrollViewer Page, Scene Scene, Rect View) OpenByAnchor(bool touch, Action<Popover>? set = null)
    {
        var anchor = new Avalonia.Controls.Button { Content = "Anchor", Width = AnchorWidth, Height = AnchorHeight };
        var inside = new Avalonia.Controls.Button { Content = "Inside" };
        var outside = new Avalonia.Controls.Button
        {
            Content = "Outside", HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(AnchorX, AnchorY + 600, 0, 0),
        };
        var (popover, page, scene, view) = Open(set: p =>
        {
            p.Anchor = anchor;
            p.Content = inside;
            set?.Invoke(p);
        });
        ((Panel)page.Content!).Children.Add(outside);
        popover.IsOpen = false;
        PopoverTests.Settle(scene);
        Assert.Null(scene.Window.FocusManager!.GetFocusedElement());
        if (touch)
        {
            var at = scene.CentreOf(anchor);
            var t = scene.Window.TouchBegin(at, RawInputModifiers.None);
            scene.Pump();
            scene.Window.TouchEnd(t, at, RawInputModifiers.None);
            scene.Pump();
        }
        else
        {
            scene.Click(anchor);
        }

        PopoverTests.Settle(scene);
        Assert.True(popover.IsOpen);
        Assert.False(Hidden(popover));
        Assert.True(inside.IsFocused, "auto focus");
        return (popover, anchor, inside, outside, page, scene, view);
    }

    // #214: hidden with the focus inside, the focus goes to nothing, as a browser's focus fixup leaves it on the body, not
    // on the anchor (Avalonia's own move): so the page isn't brought back to the anchor (a scroll viewer brings a newly
    // focused control into view), and the focus comes back inside as the anchor comes back into view.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Hidden_with_the_focus_inside_after_a_focusable_anchor_opened_it_the_page_stays_and_the_focus_comes_back(bool touch)
    {
        var (popover, anchor, inside, _, page, scene, view) = OpenByAnchor(touch);
        using var _ = scene;
        var below = new Point(150, view.Bottom + 20);
        AnchorAt(page, scene, view, below);
        PopoverTests.Settle(scene, 20);
        Assert.True(Hidden(popover));
        Assert.Equal(below.Y, PopoverTests.BoxOf(anchor, scene).Top);
        Assert.Null(scene.Window.FocusManager!.GetFocusedElement());
        Assert.False(anchor.IsFocused);
        Assert.False(inside.IsFocused);

        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        PopoverTests.Settle(scene, 20);
        Assert.False(Hidden(popover));
        Assert.True(inside.IsFocused);
    }

    // #214: the window activated again while it is hidden (the user back from another window) gives the focus to nothing,
    // as a browser's window gives it to its document's focused area, the body: not to the anchor, the window's focus
    // scope's last element (Avalonia's WindowBase.HandleActivated, FocusManager.SetFocusScope), which the page would bring
    // into view. Shown again, the focus comes back inside.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_window_activated_again_while_it_is_hidden_leaves_the_focus_on_nothing(bool touch)
    {
        var (popover, anchor, inside, _, page, scene, view) = OpenByAnchor(touch);
        using var _ = scene;
        var below = new Point(150, view.Bottom + 20);
        AnchorAt(page, scene, view, below);
        Assert.True(Hidden(popover));
        scene.Window.Activate();
        PopoverTests.Settle(scene, 20);
        Assert.Null(scene.Window.FocusManager!.GetFocusedElement());
        Assert.True(Hidden(popover));
        Assert.Equal(below.Y, PopoverTests.BoxOf(anchor, scene).Top);

        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        PopoverTests.Settle(scene, 20);
        Assert.False(Hidden(popover));
        Assert.True(inside.IsFocused);
    }

    // #214: hidden and shown again, the popover closed by Escape gives the focus back to its anchor, as Avalonia's popup
    // does (docs/controls/Popover, Known differences 4): the window's focus scope still has the anchor once it is shown.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Hidden_and_shown_again_it_gives_the_focus_back_to_its_anchor_as_it_closes(bool touch)
    {
        var (popover, anchor, inside, _, page, scene, view) = OpenByAnchor(touch);
        using var _ = scene;
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        PopoverTests.Settle(scene, 20);
        Assert.True(inside.IsFocused);

        scene.Key(Key.Escape);
        PopoverTests.Settle(scene);
        Assert.False(popover.IsOpen);
        Assert.True(anchor.IsFocused);
    }

    // #214: an app that moves the focus as it leaves the content (its LostFocus) keeps its move, and the focus isn't taken
    // back as it is shown.
    [AvaloniaFact]
    public void A_focus_move_an_app_makes_as_the_focus_leaves_is_kept()
    {
        var (popover, anchor, inside, outside, page, scene, view) = OpenByAnchor(touch: false);
        using var _ = scene;
        inside.LostFocus += (_, _) => outside.Focus();
        AnchorAt(page, scene, view, new Point(150, view.Top - AnchorHeight - 40));
        PopoverTests.Settle(scene, 20);
        Assert.True(Hidden(popover));
        Assert.True(outside.IsFocused);

        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        PopoverTests.Settle(scene, 20);
        Assert.False(Hidden(popover));
        Assert.True(outside.IsFocused);
        Assert.False(anchor.IsFocused);
    }

    // #214: focus the user moves elsewhere while it is hidden, a click on another button in view, stays there as it is
    // shown. The popover doesn't close on a click outside here, so it is still open, hidden, as the focus moves.
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Focus_the_user_moves_elsewhere_while_it_is_hidden_is_not_taken_back(bool touch)
    {
        var (popover, anchor, inside, outside, page, scene, view) = OpenByAnchor(touch, p => p.DismissOnClickOutside = false);
        using var _ = scene;
        // The anchor 40 px above the view, out of it: the outside button, 600 px below it in the page, in the view.
        AnchorAt(page, scene, view, new Point(150, view.Top - AnchorHeight - 40));
        PopoverTests.Settle(scene, 20);
        Assert.True(Hidden(popover));
        scene.Click(outside);
        PopoverTests.Settle(scene, 20);
        Assert.True(outside.IsFocused);
        Assert.True(popover.IsOpen, "open");
        Assert.True(Hidden(popover));

        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        PopoverTests.Settle(scene, 20);
        Assert.False(Hidden(popover));
        Assert.True(outside.IsFocused);
        Assert.False(inside.IsFocused);
        Assert.False(anchor.IsFocused);
    }

    // Back passes over a hidden popover (nothing seen to close), to the app; shown again, Back closes it (#123's rule).
    [AvaloniaFact]
    public void Back_passes_over_it_while_it_is_hidden()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        Assert.False(Metered.Tests.Sample.ShellFrames.Back(scene.Window));
        Assert.True(popover.IsOpen);
        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        Assert.True(Metered.Tests.Sample.ShellFrames.Back(scene.Window));
        Assert.False(popover.IsOpen);
    }

    // #195: what is hidden is the body, not its popup's host, which stays shown, empty and listed by the overlay layer; and
    // the UI Automation tree holds together as Windows walks it (Sample/AutomationTreeTests' contract) through a hiding and
    // a showing, with a walk while it is hidden: Avalonia's tree loses a host hidden after the overlay layer has listed it
    // (docs/avalonia-issues.md §7). Shown again, the body's content's peer, as a hit test or the focus gives it, reaches the
    // window before anything walks the tree again. The scene's own geometry; Base Web has no counterpart.
    [AvaloniaFact]
    public void Its_UI_Automation_tree_holds_together_as_it_is_hidden_and_shown()
    {
        var (popover, page, scene, view) = Open();
        using var _ = scene;
        Sample.AutomationTreeTests.AssertHoldsTogether(scene.Window);
        AnchorAt(page, scene, view, new Point(150, view.Bottom + 20));
        Assert.True(Hidden(popover));
        Assert.True(Host(popover).IsVisible);
        Assert.Equal(default, Host(popover).Bounds.Size);
        Sample.AutomationTreeTests.AssertHoldsTogether(scene.Window);

        AnchorAt(page, scene, view, new Point(view.X + 150, view.Y + 400));
        Assert.False(Hidden(popover));
        Sample.AutomationTreeTests.AssertEveryShownControlReachesTheWindow(scene.Window);
        Sample.AutomationTreeTests.AssertHoldsTogether(scene.Window);
    }

    // When METERED_FRAMES names a folder: the anchor in view, then scrolled up under a bar, hidden and followed.
    [AvaloniaFact]
    public void Gallery()
    {
        var folder = Environment.GetEnvironmentVariable(ButtonFrames.Variable);
        if (string.IsNullOrEmpty(folder)) return;
        Directory.CreateDirectory(folder);
        foreach (var mode in new[] { PopoverAnchorOutOfViewMode.Hide, PopoverAnchorOutOfViewMode.Follow })
        {
            var (popover, page, scene, view) = Open(set: p =>
            {
                p.AnchorOutOfViewMode = mode;
                ((Border)p.Anchor!).Background = Brushes.SteelBlue;
            });
            using var _ = scene;
            ((Border)((DockPanel)page.Parent!).Children[0]).Background = Brushes.LightGray;
            if (mode == PopoverAnchorOutOfViewMode.Hide)
            {
                scene.Capture().Save(Path.Combine(folder, "popover-out-of-view-shown.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
            }

            AnchorAt(page, scene, view, new Point(150, view.Top - AnchorHeight - 10));
            scene.Capture().Save(Path.Combine(folder, $"popover-out-of-view-{mode.ToString().ToLowerInvariant()}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        }
    }

    // ---- What is built on it ----

    // Tooltip is a Popover: the same, by default.
    [AvaloniaFact]
    public void A_tooltip_is_hidden_too()
    {
        var anchor = new Border { Width = 90, Height = 40, Background = Brushes.Transparent };
        var tooltip = new Tooltip
        {
            Anchor = anchor, Content = "Tooltip", Placement = PopoverPlacement.Bottom, Margin = new Thickness(150, 1000, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { tooltip } } };
        using var scene = PopoverTests.Show(page);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        tooltip.IsOpen = true;
        PopoverTests.Settle(scene);
        Assert.False(Hidden(tooltip));
        page.Offset = new Vector(0, 1100);
        PopoverTests.Settle(scene);
        Assert.True(Hidden(tooltip));
        Assert.True(tooltip.IsOpen);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(tooltip));
    }

    // Select's dropdown is a Popover round its control: scrolled out of the page's view with it, hidden, the select open.
    [AvaloniaFact]
    public void Selects_dropdown_is_hidden_while_the_select_is_scrolled_out_of_view()
    {
        var select = new Select
        {
            Options = SelectOracle.Options("OPTIONS"), Width = 300, Margin = new Thickness(20, 1000, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        var page = new ScrollViewer { Content = new Panel { Height = 2000, Children = { select } } };
        using var scene = SelectKit.Show(page);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        SelectKit.ClickAt(scene, SelectKit.ControlPoint(scene, select));
        PopoverTests.Settle(scene);
        var popover = select.DropdownPopover!;
        Assert.True(select.IsOpen);
        Assert.False(Hidden(popover));

        page.Offset = new Vector(0, 1200);
        PopoverTests.Settle(scene);
        Assert.True(PopoverTests.BoxOf(select, scene).Bottom < 0, "the select is above the view");
        Assert.True(Hidden(popover));
        Assert.True(select.IsOpen);
        page.Offset = new Vector(0, 600);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
        Assert.True(select.IsOpen);
    }

    // A child menu is a Popover round its option, in its parent menu's list, which scrolls: the option scrolled out of the
    // list's view, the child menu is hidden, still open; back, shown.
    [AvaloniaFact]
    public void A_child_menu_is_hidden_while_its_option_is_scrolled_out_of_its_lists_view()
    {
        var child = new Menu { ItemsSource = new[] { "One", "Two" }.Select(l => (object)new MenuItemData { Label = l }).ToList(), Width = 200 };
        var props = new ControlTheme(typeof(MenuOptionList));
        props.Setters.Add(new Setter(MenuOptionBase.GetChildMenuProperty, (Func<object, object?>)(item => item is MenuItemData { Label: "More" } ? child : null)));
        var labels = new[] { "More" }.Concat(Enumerable.Range(1, 30).Select(i => $"Item {i}"));
        var parent = new Menu
        {
            ItemsSource = labels.Select(l => (object)new MenuItemData { Label = l }).ToList(), Width = 150, Height = 200,
            Overrides = [new Override { Part = Menu.OptionPart, Props = props }],
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
        };
        var root = new NestedMenus { Child = parent, Margin = new Thickness(10, 100, 0, 0) };
        using var scene = PopoverTests.Show(root);
        var option = parent.OptionAt(0)!;
        // Highlighted by the keyboard (a mouse's would highlight the option scrolled under it).
        ((Visual)parent.Part(Menu.ListPart)! as InputElement)!.Focus(NavigationMethod.Tab);
        scene.Pump();
        if (parent.HighlightedIndex != 0) scene.Key(Key.Down);
        PopoverTests.Settle(scene);
        Assert.Equal(0, parent.HighlightedIndex);
        var popover = option.ChildMenuPopover!;
        Assert.True(popover.IsOpen);
        Assert.False(Hidden(popover));

        var list = (MenuList)parent.Part(Menu.ListPart)!;
        list.Offset = new Vector(0, 300);
        PopoverTests.Settle(scene);
        var view = PopoverTests.BoxOf(list.GetVisualDescendants().OfType<ScrollContentPresenter>().First(), scene);
        Assert.True(list.Offset.Y > 0, $"the list scrolled: {list.Offset}, {list.Extent}, {list.Viewport}, {PopoverTests.BoxOf(list, scene)}");
        Assert.True(PopoverTests.BoxOf(option, scene).Bottom < view.Top, $"the option is above the list's view: {PopoverTests.BoxOf(option, scene)}, {view}");
        Assert.True(popover.IsOpen);
        Assert.True(Hidden(popover));
        list.Offset = new Vector(0, 0);
        PopoverTests.Settle(scene);
        Assert.False(Hidden(popover));
    }
}
