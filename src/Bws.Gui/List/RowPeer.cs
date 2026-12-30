using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace Bws.Gui;

/// <summary>
/// One row of the list for a reader of the screen: the name, the state and how it starts, in that order. Those are what
/// somebody goes down the list for, and the rest is in the cells.
/// </summary>
internal sealed class RowPeer : DrawnPeer, ISelectionItemProvider, IInvokeProvider, IScrollItemProvider
{
    private readonly RowsPeer _table;
    private readonly Dictionary<string, CellPeer> _cells = new(StringComparer.Ordinal);

    internal RowPeer(RowsPeer table, EntryRow row)
    {
        _table = table;
        Row = row;
    }

    bool ISelectionItemProvider.IsSelected => Picking.Has(Row);

    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => _table.Said(_table);

    internal EntryRow Row { get; }

    /// <summary>Another program has met this row, and can be handed it again.</summary>
    internal bool IsKnown { get; set; }

    internal RowsPeer Table => _table;

    internal int Index => Picking.IndexOf(Row);

    private RowsSheet Sheet => _table.Sheet;

    private RowPicking Picking => _table.Sheet.Picking;

    void ISelectionItemProvider.Select() => Go(also: false);

    void ISelectionItemProvider.AddToSelection()
    {
        if (!Picking.Has(Row))
        {
            Go(also: true);
        }
    }

    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (Picking.Has(Row))
        {
            Go(also: true);
        }
    }

    void IInvokeProvider.Invoke() => _ = Dispatcher.BeginInvoke(() => Sheet.Open(Row));

    void IScrollItemProvider.ScrollIntoView() => Sheet.Place.Bring(Index);

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.SelectionItem or PatternInterface.Invoke or PatternInterface.ScrollItem ? this : null;

    internal CellPeer? Cell(int at)
    {
        if (at < 0 || at >= Sheet.Shown.Count)
        {
            return null;
        }

        var column = Sheet.Shown[at];

        if (!_cells.TryGetValue(column.Column.Id, out var cell) || cell.Under != column)
        {
            _cells[column.Column.Id] = cell = new CellPeer(this, column);
        }

        return cell;
    }

    /// <summary>A part of the row on the screen, in pixels, as far as it is in sight.</summary>
    internal Rect Bounds(double left, double wide)
    {
        if (Index < 0 || PresentationSource.FromVisual(Sheet) is null)
        {
            return Rect.Empty;
        }

        var stands = (Index * Sheet.Looks.Height) - Sheet.Scroll.Down;
        var (top, end) = (Math.Max(0, stands), Math.Min(Sheet.Scroll.Room.Height, stands + Sheet.Looks.Height));

        return end <= top
            ? Rect.Empty
            : new Rect(Sheet.PointToScreen(new Point(left, top)), Sheet.PointToScreen(new Point(left + wide, end)));
    }

    protected override string GetNameCore() =>
        string.Join(", ", new[] { Row.DisplayName, Row["status"], Row["startType"] }.Where(words => words.Length > 0));

    protected override string GetAutomationIdCore() => Row.ServiceName;

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    protected override string GetClassNameCore() => nameof(EntryRow);

    protected override List<AutomationPeer> GetChildrenCore() =>
        [.. Enumerable.Range(0, Sheet.Shown.Count).Select(at => (AutomationPeer)Cell(at)!)];

    protected override Rect GetBoundingRectangleCore() => Bounds(0, Sheet.Scroll.Room.Width);

    protected override bool IsOffscreenCore() => !Sheet.InSight.Contains(Index);

    protected override bool HasKeyboardFocusCore() => Sheet.IsKeyboardFocused && ReferenceEquals(Picking.CurrentRow, Row);

    protected override bool IsKeyboardFocusableCore() => true;

    protected override void SetFocusCore()
    {
        Go(also: false);
        Sheet.Focus();
    }

    private void Go(bool also)
    {
        Picking.Go(Index, also: also);
        Sheet.Place.Went();
    }
}

/// <summary>One cell of the list for a reader of the screen: its words, and the heading they stand under.</summary>
internal sealed class CellPeer : DrawnPeer, IValueProvider, ITableItemProvider
{
    private readonly RowPeer _row;
    private readonly ListedColumn _column;

    internal CellPeer(RowPeer row, ListedColumn column)
    {
        _row = row;
        _column = column;
    }

    string IValueProvider.Value => Words;

    bool IValueProvider.IsReadOnly => true;

    int IGridItemProvider.Column => Place;

    int IGridItemProvider.ColumnSpan => 1;

    int IGridItemProvider.Row => _row.Index;

    int IGridItemProvider.RowSpan => 1;

    IRawElementProviderSimple IGridItemProvider.ContainingGrid => _row.Table.Said(_row.Table);

    internal ListedColumn Under => _column;

    private string Words => RowLook.Words(_row.Row, _column.Column);

    /// <summary>Which of the columns in sight it stands in.</summary>
    private int Place => Shown.ToList().IndexOf(_column);

    private IReadOnlyList<ListedColumn> Shown => _row.Table.Sheet.Shown;

    void IValueProvider.SetValue(string value) => throw new InvalidOperationException("The list only shows.");

    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems() => _row.Table.HeadingOf(_column);

    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems() => [];

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Value or PatternInterface.GridItem or PatternInterface.TableItem ? this : null;

    protected override string GetNameCore() => Words;

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    protected override string GetClassNameCore() => "EntryCell";

    protected override string GetAutomationIdCore() => _column.Column.Id;

    protected override List<AutomationPeer>? GetChildrenCore() => null;

    protected override Rect GetBoundingRectangleCore()
    {
        var (left, wide) = Seen();

        return wide > 0 ? _row.Bounds(left, wide) : Rect.Empty;
    }

    protected override bool IsOffscreenCore() => Seen().Wide <= 0 || _row.IsOffscreen();

    /// <summary>
    /// The part of the cell that is on the screen. The first column stands still when the list is moved sideways, and the
    /// others go under it.
    /// </summary>
    private (double Left, double Wide) Seen()
    {
        var (at, scroll) = (Place, _row.Table.Sheet.Scroll);

        if (at < 0)
        {
            return default;
        }

        var from = at == 0 ? 0 : Shown.Take(at).Sum(column => column.Shown) - scroll.Across;
        var left = at == 0 ? 0 : Math.Max(from, Shown[0].Shown);

        return (left, Math.Min(from + _column.Shown, scroll.Room.Width) - left);
    }
}
