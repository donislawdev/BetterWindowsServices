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

    IRawElementProviderSimple IGridProvider.GetItem(int row, int column) =>
        ProviderFromPeer((AutomationPeer?)Row(Sheet.Picking.Rows.ElementAtOrDefault(row))?.Cell(column) ?? this);

    IRawElementProviderSimple[] ITableProvider.GetColumnHeaders() => [.. Sheet.Shown.SelectMany(HeadingOf)];

    IRawElementProviderSimple[] ITableProvider.GetRowHeaders() => [];

    IRawElementProviderSimple[] ISelectionProvider.GetSelection() => [.. Sheet.Picking.Picked.Select(row => ProviderFromPeer(Row(row)!))];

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
        [.. Sheet.InSight.Select(index => (AutomationPeer)Row(Sheet.Picking.Rows[index])!)];

    private static double Percent(double at, double most) => most > 0 ? at / most * 100 : ScrollPatternIdentifiers.NoScroll;

    private double By(ScrollAmount amount, double page) => amount switch
    {
        ScrollAmount.LargeDecrement => -page,
        ScrollAmount.LargeIncrement => page,
        ScrollAmount.SmallDecrement => -Sheet.Looks.Height,
        ScrollAmount.SmallIncrement => Sheet.Looks.Height,
        _ => 0,
    };
}
