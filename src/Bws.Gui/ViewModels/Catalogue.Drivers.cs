namespace Bws.Gui.ViewModels;

/// <summary>
/// The driver check's cells for the component catalogue - GUI rule 4: every view in every state it has, 2026-12-23.
/// </summary>
public static partial class Catalogue
{
    /// <summary>
    /// The page, twice - it has more states than a row has cells - then the row over its table and the table.
    /// <b>Data</b> is a line of every result, <b>empty</b> a machine without a driver, <b>wrong</b> a manager that did
    /// not answer, <b>loading</b> the first check still out, <b>extreme</b> everything an answer can admit under the
    /// longest name. The second row has the clean answer, the one with the tick, and the same one being checked again.
    /// </summary>
    private static Built[] DriverCheckViews()
    {
        var entries = Specimens();
        var found = DriverCheckSpecimens.Found(entries);
        var extreme = DriverCheckSpecimens.Longest(entries);

        return
        [
            View(() => new MemoryIntegrityView(), data: found, empty: DriverCheckSpecimens.Nothing(), wrong: DriverCheckSpecimens.Failed(),
                loading: new MemoryIntegritySheet(), extreme: extreme),

            View(() => new MemoryIntegrityView(), key: nameof(MemoryIntegrityView) + " with nothing found",
                data: DriverCheckSpecimens.Clean(entries), loading: DriverCheckSpecimens.Again(entries)),

            // The empty cell is a search that finds nothing - the one way the row stands over no line.
            View(() => new ShowRow { Named = "drivers" }, key: nameof(ShowRow) + " over the drivers",
                data: found.Filter, empty: DriverCheckSpecimens.Unmatched(entries), extreme: extreme.Filter),

            View(() => new MemoryIntegrityTable(), data: found, wrong: DriverCheckSpecimens.Failed(), loading: new MemoryIntegritySheet(), extreme: extreme)
        ];
    }
}
