using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Which lines of the driver check the table shows - one group under "Show" and the search beside it, the row every
/// table of this window has (<see cref="IRowChoices"/>).
///
/// <b>EVERY FILE UNTIL SOMEBODY CHOOSES, WORST FIRST.</b> Leaving the good ones out by default would show an empty
/// table on a healthy machine, and nobody could see what had been checked.
/// </summary>
public sealed class MemoryIntegrityFilter : Observable, IRowChoices
{
    private readonly RowChoiceSet<CheckedDriverRow> _which;
    private IReadOnlyList<CheckedDriverRow> _all = [];
    private IReadOnlyList<IReadOnlyList<RowChoice>> _groups;
    private string _searchText = string.Empty;
    private string[] _words = [];

    internal MemoryIntegrityFilter()
    {
        _which = new RowChoiceSet<CheckedDriverRow>((name, count) => Texts.Of("gui.memoryIntegrity.show.counted", name, count), Show);
        _groups = [Offer()];
    }

    /// <inheritdoc />
    public IReadOnlyList<IReadOnlyList<RowChoice>> Groups
    {
        get => _groups;
        private set => Set(ref _groups, value);
    }

    /// <summary>The lines the table shows.</summary>
    public ShownRows<CheckedDriverRow> Rows { get; } = new([]);

    /// <inheritdoc />
    public string Button => Texts.Of("gui.memoryIntegrity.show", _which.Chosen);

    /// <inheritdoc />
    public string Hint => Texts.Of("gui.memoryIntegrity.show.hint");

    /// <inheritdoc />
    public bool Offered => _all.Count > 0;

    /// <inheritdoc />
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!Set(ref _searchText, value ?? string.Empty))
            {
                return;
            }

            _words = RowSearch.Words(_searchText);

            Show();
        }
    }

    /// <inheritdoc />
    public string SearchHint => Texts.Of("gui.memoryIntegrity.search.hint");

    /// <inheritdoc />
    public string SearchTip => Texts.Of("gui.memoryIntegrity.search.tip");

    /// <summary>
    /// How many of the files are on screen while some are not. An empty table is always the search's doing, because
    /// each choice under "Show" leaves something by itself (<see cref="RowChoiceSet{TRow}"/>).
    /// </summary>
    public string Showing =>
        Rows.Count == _all.Count ? string.Empty
        : Rows.Count == 0 ? Texts.Of("gui.memoryIntegrity.search.nothing", RowSearch.Typed(_words))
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

    private void Show()
    {
        Rows.ShowOnly(_all.Where(row => _which.Takes(row) && RowSearch.Finds(row.Said, _words)));

        Raise(nameof(Button));
        Raise(nameof(Showing));
    }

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
