using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Metered.Controls;

/// <summary>
/// A virtualising menu's rows (#266): a column as tall as all its rows, of which only those in its scroller's view, half a
/// view either side of it, the highlighted option's and one asked for (scrollItemIntoView's) are made, as react-virtualized's
/// <c>List</c> in Base Web's older <c>country-select-dropdown.js</c> made them. The menu makes each row and lets it go
/// (<see cref="Menu"/>); this lays them out where a column of all of them would put them, a row never made yet as tall as the
/// rows made so far are on average.
/// </summary>
/// <remarks>
/// Not Base Web's: its menu renders every item (docs/controls/Menu, Known differences). The menu turns it on for a select's
/// dropdown that asks (a PhoneInput's 241 countries); it puts it in its <c>PART_Items</c> panel, and leaves the column of
/// every row as it was otherwise.
/// </remarks>
internal sealed class MenuVirtualPanel : Panel
{
    /// <summary>A row's height before any has been measured: a stand-in, as the first row made is measured before any other is placed.</summary>
    private const double FirstEstimate = 36;

    private readonly Menu _owner;
    private readonly SortedDictionary<int, Control> _made = [];
    private double[] _heights = [];
    private double _estimate = FirstEstimate;
    private int _wanted = -1;

    public MenuVirtualPanel(Menu owner)
    {
        _owner = owner;
        EffectiveViewportChanged += OnViewportChanged;
    }

    /// <summary>The rows made, by row.</summary>
    internal IReadOnlyDictionary<int, Control> Made => _made;

    /// <summary>How many rows there are.</summary>
    internal int Count => _heights.Length;

    /// <summary>Lets every row go and stops following the view: the menu no longer uses it.</summary>
    internal void Detach()
    {
        EffectiveViewportChanged -= OnViewportChanged;
        Reset(0);
    }

    /// <summary>How many rows it has made since its rows were new, those let go since included: for tests.</summary>
    internal int RowsMade { get; private set; }

    /// <summary>The rows are new (the menu's items changed): every row made is let go, and the column laid out again.</summary>
    internal void Reset(int count)
    {
        foreach (var (row, control) in _made) _owner.UnrealizeRow(row, control);
        _made.Clear();
        Children.Clear();
        _heights = new double[count];
        Array.Fill(_heights, double.NaN);
        _wanted = -1;
        RowsMade = 0;
        InvalidateMeasure();
    }

    /// <summary>
    /// A row's top in the column and its height, made now if it isn't (scrollItemIntoView reads the option's offsetTop and
    /// height): kept made until the next layout, by which time the menu has scrolled it into view.
    /// </summary>
    internal (double Top, double Height)? Box(int row)
    {
        if (row < 0 || row >= _heights.Length) return null;
        if (!_made.ContainsKey(row))
        {
            // Asked for through the layout that makes it, and the layouts its view's changes bring within the same pass.
            _wanted = row;
            InvalidateMeasure();
            try
            {
                if (TopLevel.GetTopLevel(this) is { } top) top.UpdateLayout();
            }
            finally
            {
                _wanted = -1;
            }

            if (!_made.ContainsKey(row)) return null;
        }

        return (Top(row), RowHeight(row));
    }

    private double RowHeight(int row) => double.IsNaN(_heights[row]) ? _estimate : _heights[row];

    private double Top(int row)
    {
        var top = 0.0;
        for (var i = 0; i < row; i++) top += RowHeight(i);
        return top;
    }

    /// <summary>
    /// The span of the column to have made: the list's view and half a view either side, read from its scroller as it is
    /// now (an offset just set included); before the menu is loaded, the rows round the highlighted one.
    /// </summary>
    private (double From, double To) Span()
    {
        double view;
        double centre;
        // The view is followed once the menu is loaded and has scrolled its highlighted option to the middle of it
        // (componentDidMount): the view before that, at the list's top, would make rows that are let go at once.
        if (_owner.IsLoaded && _owner.List is { ContentPart: { Child: Visual content } presenter } list && list.Viewport.Height > 0
            && this.TranslatePoint(default, content) is { } at)
        {
            view = list.Viewport.Height;
            centre = list.Offset.Y - presenter.Padding.Top - at.Y + view / 2;
        }
        else
        {
            // Before it is loaded: as tall as its scroller may be (a select's maxDropdownHeight), else its window, round
            // the highlighted option, which the menu then scrolls to the middle of the view (componentDidMount).
            view = Math.Min(_owner.List?.MaxHeight ?? double.PositiveInfinity, TopLevel.GetTopLevel(this)?.ClientSize.Height ?? 1000);
            if (double.IsInfinity(view) || double.IsNaN(view) || view <= 0) view = 1000;
            var pinned = _owner.PinnedRow;
            centre = pinned >= 0 && pinned < _heights.Length ? Top(pinned) + RowHeight(pinned) / 2 : view / 2;
        }

        return (centre - view, centre + view);
    }

    /// <summary>The view moved (a scroll, a resize): the rows it asks for made, if they aren't.</summary>
    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        if (!Covered()) InvalidateMeasure();
    }

    /// <summary>Whether the rows made are the rows the span asks for.</summary>
    private bool Covered() => Wanted().SetEquals(_made.Keys);

    /// <summary>The rows to have made: those in the span, the highlighted option's, and the one asked for.</summary>
    private SortedSet<int> Wanted()
    {
        var (from, to) = Span();
        var want = new SortedSet<int>();
        var top = 0.0;
        for (var row = 0; row < _heights.Length; row++)
        {
            var h = RowHeight(row);
            if (top + h > from && top < to) want.Add(row);
            top += h;
        }

        if (_owner.PinnedRow is var pinned && pinned >= 0 && pinned < _heights.Length) want.Add(pinned);
        if (_wanted >= 0 && _wanted < _heights.Length) want.Add(_wanted);
        return want;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // Before any row has been measured, the row it is kept round (the highlighted one, else the first) is made and
        // measured first, so the rows it then asks for are where they will be.
        if (_heights.Length > 0 && _made.Count == 0 && _heights.All(double.IsNaN))
        {
            var first = _owner.PinnedRow is var p && p >= 0 && p < _heights.Length ? p : 0;
            var control = _owner.RealizeRow(first);
            RowsMade++;
            _made[first] = control;
            _owner.RowsPlaced();
            Children.Add(control);
            control.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            _heights[first] = control.DesiredSize.Height;
            if (_heights[first] > 0) _estimate = _heights[first];
        }

        // The rows' heights, once measured, move the rows not yet made: the span is asked for again, a few times at most, until
        // the rows made are the rows it asks for (rows of one height take one pass).
        var width = 0.0;
        for (var pass = 0; pass < 3; pass++)
        {
            var want = Wanted();

            // Rows no longer asked for let go; those newly asked for made, given their themes, then put in the column in order.
            var gone = _made.Keys.Where(r => !want.Contains(r)).ToList();
            foreach (var row in gone)
            {
                var control = _made[row];
                _made.Remove(row);
                Children.Remove(control);
                _owner.UnrealizeRow(row, control);
            }

            var added = new List<int>();
            foreach (var row in want)
            {
                if (_made.ContainsKey(row)) continue;
                _made[row] = _owner.RealizeRow(row);
                RowsMade++;
                added.Add(row);
            }

            if (added.Count > 0 || gone.Count > 0) _owner.RowsPlaced();
            foreach (var row in added)
            {
                var at = 0;
                foreach (var r in _made.Keys)
                {
                    if (r >= row) break;
                    at++;
                }

                Children.Insert(at, _made[row]);
            }

            var measure = new Size(availableSize.Width, double.PositiveInfinity);
            foreach (var (row, control) in _made)
            {
                control.Measure(measure);
                _heights[row] = control.DesiredSize.Height;
                width = Math.Max(width, control.DesiredSize.Width);
            }

            var known = _heights.Where(h => !double.IsNaN(h)).ToList();
            if (known.Count > 0 && known.Average() > 0) _estimate = known.Average();
            if (Covered()) break;
        }

        var total = 0.0;
        for (var row = 0; row < _heights.Length; row++) total += RowHeight(row);
        return new Size(width, total);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = 0.0;
        var next = 0;
        foreach (var (row, control) in _made)
        {
            for (; next < row; next++) top += RowHeight(next);
            var h = RowHeight(row);
            control.Arrange(new Rect(0, top, finalSize.Width, h));
            top += h;
            next = row + 1;
        }

        return finalSize;
    }
}
