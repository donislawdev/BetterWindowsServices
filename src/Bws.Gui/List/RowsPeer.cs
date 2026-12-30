using System.Runtime.CompilerServices;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace Bws.Gui;

/// <summary>
/// What a reader of the screen, and a test, see of the drawn rows: a table with headings, rows and cells. A row is
/// there whether it is in sight or not, and only those somebody asked for are made.
/// </summary>
internal sealed class RowsPeer : FrameworkElementAutomationPeer, ITableProvider, ISelectionProvider, IScrollProvider
{
    /// <summary>A service that was removed takes what was made for it along.</summary>
    private readonly ConditionalWeakTable<EntryRow, RowPeer> _rows = [];

    /// <summary>Rows out of sight that stand among the others while they are introduced (<see cref="Handed"/>).</summary>
    private IReadOnlyList<RowPeer> _asked = [];
    private IReadOnlyList<EntryRow> _inSight = [];

    private int _picked;

    internal RowsPeer(RowsSheet sheet)
        : base(sheet) => Sheet = sheet;

    int IGridProvider.RowCount => Sheet.Picking.Rows.Count;

    int IGridProvider.ColumnCount => Sheet.Shown.Count;

    RowOrColumnMajor ITableProvider.RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    bool ISelectionProvider.CanSelectMultiple => true;

    bool ISelectionProvider.IsSelectionRequired => false;

    bool IScrollProvider.HorizontallyScrollable => Sheet.Scroll.MostAcross > 0;

    bool IScrollProvider.VerticallyScrollable => Sheet.Scroll.MostDown > 0;

    double IScrollProvider.HorizontalScrollPercent => Percent(Sheet.Scroll.Across, Sheet.Scroll.MostAcross);

    double IScrollProvider.VerticalScrollPercent => Percent(Sheet.Scroll.Down, Sheet.Scroll.MostDown);

    double IScrollProvider.HorizontalViewSize => Math.Min(100, Sheet.Scroll.Room.Width / Math.Max(1, Sheet.Scroll.Whole.Width) * 100);

    double IScrollProvider.VerticalViewSize => Math.Min(100, Sheet.Scroll.Room.Height / Math.Max(1, Sheet.Scroll.Whole.Height) * 100);

    internal RowsSheet Sheet { get; }

    IRawElementProviderSimple IGridProvider.GetItem(int row, int column)
    {
        if (Row(Sheet.Picking.Rows.ElementAtOrDefault(row)) is not { } peer || peer.Cell(column) is not { } cell)
        {
            throw new ArgumentOutOfRangeException(nameof(row));
        }

        Handed([peer]);
        peer.ResetChildrenCache();

        return ProviderFromPeer(cell);
    }

    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders() => [.. Sheet.Shown.SelectMany(HeadingOf)];

    IRawElementProviderSimple[] ITableProvider.GetRowHeaders() => [];

    IRawElementProviderSimple[] ISelectionProvider.GetSelection() => Handed([.. Sheet.Picking.Picked.Select(row => Row(row)!)]);

    void IScrollProvider.Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) => Sheet.Scroll.To(
        Sheet.Scroll.Across + By(horizontalAmount, Sheet.Scroll.Room.Width),
        Sheet.Scroll.Down + By(verticalAmount, Sheet.Scroll.Room.Height));

    void IScrollProvider.SetScrollPercent(double horizontalPercent, double verticalPercent) => Sheet.Scroll.To(
        horizontalPercent < 0 ? Sheet.Scroll.Across : horizontalPercent / 100 * Sheet.Scroll.MostAcross,
        verticalPercent < 0 ? Sheet.Scroll.Down : verticalPercent / 100 * Sheet.Scroll.MostDown);

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Grid or PatternInterface.Table or PatternInterface.Selection or PatternInterface.Scroll
            ? this
            : base.GetPattern(patternInterface);

    internal RowPeer? Row(EntryRow? row) => row is null ? null : _rows.GetValue(row, made => new RowPeer(this, made));

    /// <summary>The keyboard stands on this row.</summary>
    internal void WentTo(EntryRow? row)
    {
        if (Row(row) is { } peer)
        {
            Handed([peer]);
            peer.RaiseAutomationEvent(AutomationEvents.AutomationFocusChanged);
        }
    }

    /// <summary>
    /// Other rows are picked than a moment ago. One that was picked or let go of is named, and of many only that it is so,
    /// because nobody listens to eight hundred names.
    /// </summary>
    internal void Picked()
    {
        var before = _picked;
        _picked = Sheet.Picking.Count;

        if (Row(Sheet.Picking.CurrentRow) is { } peer && Named(before, Sheet.Picking.Has(peer.Row)) is { } said)
        {
            Handed([peer]);
            peer.RaiseAutomationEvent(said);
        }
        else
        {
            RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
        }
    }

    /// <summary>The list moved, and where other rows are in sight now, a reader finds those among its children.</summary>
    internal void Moved()
    {
        EntryRow[] now = [.. Sheet.InSight.Select(index => Sheet.Picking.Rows[index])];

        if (!now.SequenceEqual(_inSight))
        {
            _inSight = now;
            ResetChildrenCache();
        }
    }

    internal IRawElementProviderSimple[] HeadingOf(ListedColumn column) =>
        Sheet.HeadingOf?.Invoke(column) is { } heading && UIElementAutomationPeer.CreatePeerForElement(heading) is { } peer
            ? [ProviderFromPeer(peer)]
            : [];

    internal IRawElementProviderSimple Said(AutomationPeer peer) => ProviderFromPeer(peer);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataGrid;

    protected override string GetClassNameCore() => nameof(EntryTable);

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;

    // Only the rows in sight. A reader asks for the rest through the table, and 800 of them are not made for nobody.
    protected override List<AutomationPeer> GetChildrenCore() =>
        [.. Sheet.InSight.Select(index => Row(Sheet.Picking.Rows[index])!).Union(_asked)];

    private static double Percent(double at, double most) => most > 0 ? at / most * 100 : ScrollPatternIdentifiers.NoScroll;

    private AutomationEvents? Named(int before, bool has) => (_picked - before, _picked, has) switch
    {
        (_, 1, true) => AutomationEvents.SelectionItemPatternOnElementSelected,
        (1, _, true) => AutomationEvents.SelectionItemPatternOnElementAddedToSelection,
        (-1, _, false) => AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection,
        _ => null,
    };

    /// <summary>
    /// Rows as another program can hold them. WPF hands out only what it met among the children of something on the
    /// screen, and says nothing at all about the rest - so a row that was never in sight stands among those that are for a
    /// moment, and is known from then on.
    /// </summary>
    private IRawElementProviderSimple[] Handed(IReadOnlyList<RowPeer> rows)
    {
        if (rows.Any(row => !row.IsKnown))
        {
            _asked = rows;
            ResetChildrenCache();
            _asked = [];
            ResetChildrenCache();
        }

        var handed = new List<IRawElementProviderSimple>(rows.Count);

        foreach (var row in rows)
        {
            if (ProviderFromPeer(row) is { } provider)
            {
                row.IsKnown = true;
                handed.Add(provider);
            }
        }

        return [.. handed];
    }

    private double By(ScrollAmount amount, double page) => amount switch
    {
        ScrollAmount.LargeDecrement => -page,
        ScrollAmount.LargeIncrement => page,
        ScrollAmount.SmallDecrement => -Sheet.Looks.Height,
        ScrollAmount.SmallIncrement => Sheet.Looks.Height,
        _ => 0,
    };
}
