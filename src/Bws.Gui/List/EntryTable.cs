using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bws.Gui;

/// <summary>
/// The list of services and drivers: headings, the drawn rows under them and two bars to move them by. It is told which
/// rows there are and says which are picked. What a row says is in the table of columns, how it looks in the theme.
/// </summary>
internal sealed class EntryTable : Grid, IColumnsOnScreen
{
    private readonly EntryHeadings _headings;
    private readonly ScrollBar _down = new() { Orientation = Orientation.Vertical };
    private readonly ScrollBar _across = new() { Orientation = Orientation.Horizontal };
    private readonly ColumnNeeds _needs;
    private RowList _source = [];
    private bool _others;
    private bool _barsFollow;

    public EntryTable()
    {
        _headings = new EntryHeadings
        {
            Sorts = Sort,
            Reaches = column => Rows!.Place.Beside(column),
            Widens = (column, wide) => Arrange(() => Room.Drag(column, wide, _needs!.Words), headings: false),
            Widened = Tell,
            Fits = column => Arrange(() => Room.Drag(column, _needs!.Longest(_source, column), _needs.Words), headings: false, Tell),
            Moves = (column, before) => Arrange(() => Room.Move(column, before), headings: true, Tell),
        };
        Rows = new RowsSheet { HeadingOf = _headings.Of };
        _needs = new ColumnNeeds(Rows, Room);
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition());
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Put(_headings, 0, 0);
        Put(Rows, 1, 0);
        Put(_down, 1, 1);
        Put(_across, 2, 0);

        _down.ValueChanged += (_, e) => Pulled(Rows.Scroll.Across, e.NewValue);
        _across.ValueChanged += (_, e) => Pulled(e.NewValue, Rows.Scroll.Down);
        Rows.Scroll.Moved += (_, _) => Along();
        Rows.SizeChanged += (_, _) => Fit(rows: false, headings: false);
        Look.Follow(this, Restyle);
        Loaded += (_, _) => Return();
    }

    /// <summary>A person sorted, widened or moved a column.</summary>
    internal event EventHandler? Arranged;

    internal RowsSheet Rows { get; }

    internal ColumnRoom Room { get; } = new();

    /// <summary>The columns were given their widths, and some may have found no room.</summary>
    internal event EventHandler? Fitted;

    public ColumnLayout Harvest() => Room.Layout();

    public IReadOnlyList<string> Reapply(ColumnPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var refused = Room.Take(plan.Layout);
        Order();
        _headings.Show(Rows.Shown, Room.Sort);

        return refused;
    }

    /// <summary>The rows of this list from now on. What changes in it shows at the next <see cref="Follow"/>.</summary>
    /// <param name="source">The rows, in the order they are read in.</param>
    /// <param name="name">What a reader of the screen calls the list.</param>
    internal void Watch(RowList source, string name)
    {
        CollectionChangedEventManager.RemoveHandler(_source, Others);
        _source = source;
        // Held weakly: the rows live as long as the program, and this list as long as its page.
        CollectionChangedEventManager.AddHandler(_source, Others);
        AutomationProperties.SetName(Rows, name);
        Order();
    }

    /// <summary>
    /// Shows what is in the list now. Only other rows are put in order again. A value that changed is drawn where its row
    /// stands, because a row that jumps away under the pointer is worse than one that is out of order for a moment.
    /// </summary>
    internal void Follow()
    {
        if (_others)
        {
            Order();
        }
    }

    /// <summary>Shows or hides a column, as chosen in the menu of columns.</summary>
    internal void Choose(string id, bool shown)
    {
        if (Room.Columns.FirstOrDefault(column => column.Column.Id == id) is { } column && column.Chosen != shown)
        {
            column.Chosen = shown;
            Order();
        }
    }

    /// <summary>One step to the left or to the right, for somebody who does not drag.</summary>
    internal void Step(ListedColumn column, bool right)
    {
        if (!MayStep(column, right))
        {
            return;
        }

        var shown = Rows.Shown.ToList();
        var at = shown.IndexOf(column);
        Arrange(() => Room.Move(column, right ? shown.ElementAtOrDefault(at + 2) : shown[at - 1]), headings: true);
    }

    internal bool MayStep(ListedColumn column, bool right) =>
        column != (right ? Rows.Shown.LastOrDefault() : Rows.Shown.FirstOrDefault());

    internal Button? HeadingOf(ListedColumn column) => _headings.Of(column);

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Rows.Restyle();
        Restyle();
    }

    /// <summary>Somebody points at the list or stands in it, so its rows stay where they are.</summary>
    internal bool Held => IsMouseOver || IsKeyboardFocusWithin;

    private void Put(UIElement part, int row, int column)
    {
        SetRow(part, row);
        SetColumn(part, column);
        Children.Add(part);
    }

    private void Others(object? sender, NotifyCollectionChangedEventArgs e) => _others = true;

    private void Sort(ListedColumn column)
    {
        Room.Sort = new KeptSort(column.Column.Id, Descending: Room.Sort is { Descending: false } sort && sort.Id == column.Column.Id);
        Order();
        _headings.Show(Rows.Shown, Room.Sort);
        Rows.Place.Bring(Rows.Picking.Current);
        Tell();
    }

    private void Arrange(Action change, bool headings, Action? then = null)
    {
        change();
        Fit(rows: true, headings);
        then?.Invoke();
    }

    /// <summary>The arrangement is a new one, and it is written down. Not at every step of a pulled edge.</summary>
    private void Tell() => Arranged?.Invoke(this, EventArgs.Empty);

    /// <summary>Puts the rows in the order of the sorted column and draws them.</summary>
    private void Order()
    {
        _others = false;
        // Sorted by a column nobody sees, the order would be a riddle.
        var by = Room.Sort is { } sort && Room.Columns.Any(column => column.Chosen && column.Column.Id == sort.Id)
            ? Columns.OrderedBy(Columns.Of(sort.Id)!, !sort.Descending)
            : null;
        Rows.Picking.Follow(by is null ? [.. _source] : [.. _source.Order(Comparer<EntryRow>.Create(by.Compare))]);
        _needs.Meet(_source, anew: false);
        Fit(rows: true, headings: false);
    }

    /// <summary>Gives the columns their widths and draws what is different by them.</summary>
    /// <param name="rows">Other rows, or in another order: they are drawn also when every column is as wide as before.</param>
    /// <param name="headings">The same for the headings.</param>
    private void Fit(bool rows, bool headings)
    {
        var before = Rows.Shown;
        var wider = Room.Fit(Rows.ActualWidth, _needs.Words);

        Fitted?.Invoke(this, EventArgs.Empty);

        if (!wider && !rows)
        {
            Rows.Resize();

            return;
        }

        Rows.Again(Room.Columns);

        if (headings || !before.SequenceEqual(Rows.Shown))
        {
            _headings.Show(Rows.Shown, Room.Sort);
        }
        else if (wider)
        {
            _headings.Widen();
        }
    }

    private void Restyle()
    {
        _needs.Meet(_source, anew: true);
        Fit(rows: true, headings: true);
    }

    /// <summary>The page was opened again, and what it showed was let go of when it was left.</summary>
    private void Return()
    {
        if (!Rows.InSight.Any())
        {
            Restyle();
        }
    }

    /// <summary>The bars and the headings stand where the rows are.</summary>
    private void Along()
    {
        var scroll = Rows.Scroll;
        _headings.Across(scroll.Across);
        _barsFollow = true;
        Bar(_down, scroll.Down, scroll.MostDown, scroll.Room.Height);
        Bar(_across, scroll.Across, scroll.MostAcross, scroll.Room.Width);
        // The bar beside the rows keeps its place, or every column would move when a filter leaves a few of them.
        _down.Visibility = scroll.MostDown > 0 ? Visibility.Visible : Visibility.Hidden;
        _across.Visibility = scroll.MostAcross > 0 ? Visibility.Visible : Visibility.Collapsed;
        _barsFollow = false;
    }

    /// <summary>
    /// Somebody moved a bar. A bar also says that it moved when it was only put where the rows are, and heard then, it
    /// would stop the rows on their way.
    /// </summary>
    private void Pulled(double across, double down)
    {
        if (!_barsFollow)
        {
            Rows.Scroll.To(across, down);
        }
    }

    private void Bar(ScrollBar bar, double at, double most, double room)
    {
        (bar.Maximum, bar.ViewportSize, bar.LargeChange, bar.SmallChange) = (most, room, room, Rows.Looks.Height);
        bar.Value = at;
    }
}
