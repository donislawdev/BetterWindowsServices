using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Which lines of the driver check the table shows - one group under "Show" and the search beside it, the row every
/// table of this window has (<see cref="RowFilter"/>).
///
/// <b>EVERY FILE UNTIL SOMEBODY CHOOSES, WORST FIRST.</b> Leaving the good ones out by default would show an empty
/// table on a healthy machine, and nobody could see what had been checked.
/// </summary>
public sealed class MemoryIntegrityFilter : RowFilter
{
    private readonly RowChoiceSet<CheckedDriverRow> _which;
    private IReadOnlyList<CheckedDriverRow> _all = [];

    internal MemoryIntegrityFilter()
    {
        _which = new RowChoiceSet<CheckedDriverRow>((name, count) => Texts.Of("gui.memoryIntegrity.show.counted", name, count), Show);
        Groups = [Offer()];
    }

    /// <summary>The lines the table shows.</summary>
    public ShownRows<CheckedDriverRow> Rows { get; } = new([]);

    /// <inheritdoc />
    public override string Button => Texts.Of("gui.memoryIntegrity.show", _which.Chosen);

    /// <inheritdoc />
    public override string Hint => Texts.Of("gui.memoryIntegrity.show.hint");

    /// <inheritdoc />
    public override bool Offered => _all.Count > 0;

    /// <inheritdoc />
    public override string SearchHint => Texts.Of("gui.memoryIntegrity.search.hint");

    /// <inheritdoc />
    public override string SearchTip => Texts.Of("gui.memoryIntegrity.search.tip");

    /// <summary>
    /// How many of the files are on screen while some are not. An empty table is always the search's doing, because
    /// each choice under "Show" leaves something by itself (<see cref="RowChoiceSet{TRow}"/>).
    /// </summary>
    public override string Showing =>
        Rows.Count == _all.Count ? string.Empty
        : Rows.Count == 0 ? Texts.Of("gui.memoryIntegrity.search.nothing", RowSearch.Typed(Words))
        : Texts.Of("gui.memoryIntegrity.showing", Rows.Count, _all.Count);

    /// <summary>
    /// The files checked again, with the table, its order, the tick and the search kept - GUI rule 3 of the project
    /// notes: nothing somebody set goes away on a refresh.
    /// </summary>
    internal void Renew(IReadOnlyList<CheckedDriver> drivers)
    {
        _all = [.. drivers.Select(driver => new CheckedDriverRow(driver))];

        Groups = [Offer()];

        Show();
        Raise(nameof(Offered));
    }

    private protected override void Fill() =>
        Rows.ShowOnly(_all.Where(row => _which.Takes(row) && RowSearch.Finds(row.Said, Words)));

    /// <summary>A choice per result, by the words its column says, and the files no entry runs.</summary>
    private List<RowChoice> Offer() => _which.Offered(
        _all,
        Texts.Of("gui.memoryIntegrity.show.all"),
        [
            .. Enum.GetValues<DriverFinding>().Select(finding =>
                (MemoryIntegrityWords.Of(finding), (Func<CheckedDriverRow, bool>)(row => row.Finding == finding))),
            (Texts.Of("gui.memoryIntegrity.show.noEntry"), row => row.ServiceNames.Count == 0)
        ]);
}
