namespace Bws.Gui.ViewModels;

/// <summary>
/// Which rows of a comparison the table shows - `D2` "filtrowalne", owner's decision W2-b of
/// 2026-10-15: a button with a menu, the way Columns opens its own.
///
/// <b>TWO QUESTIONS, TWO GROUPS, since 2026-12-22</b>, the change history's arrangement. The first is how
/// much of an entry: a new program file on one line, or every field that differs. The second is which
/// rows. The first is there only when it would change anything.
///
/// <b>THE CHOICES ARE MADE FROM THIS COMPARISON, NOT FROM A LIST OF EVERY FIELD.</b> Each carries the
/// number of rows it would show, and only the ones that narrow anything are offered - a choice that
/// shows nothing teaches that the menu lies, and one that shows every row is "All rows" said twice.
/// The parts of the comparison first - settings, program files, running state - and then the fields in
/// them, because the parts are what somebody asks for: of 276 entries that differed on the owner's
/// machine on 2026-12-22 after a Windows update, 15 had a setting changed.
///
/// <b>WHAT THE TABLE OPENS WITHOUT IS COUNTED.</b> Only what another row of the same entry already says is
/// left out, and <see cref="LeftOut"/> says how many and what brings them back - rule 8, the reason
/// <see cref="Showing"/> says how much a choice hides. The sentences above the table are not rows and no
/// choice hides them.
///
/// <b>The collection stays and its contents are replaced in one notification</b> (<see cref="ShownRows{TRow}"/>).
/// Staying is what keeps the order somebody sorted the table into - the grid sorts a view over this
/// collection, and a collection swapped for another would take the sort with it. One notification
/// rather than one per row since a review of 2026-10-15: the first version removed and inserted row by
/// row, and the list measured a notification per row at about 285 ms for 810 rows (RowList), which a
/// comparison of two different machines reaches.
/// </summary>
public sealed class DiffFilter : Observable, IRowChoices
{
    private readonly RowChoiceSet<DiffLine> _choices;

    /// <summary>
    /// The two arrangements of one comparison, each with what its rows say as the search reads them - worked
    /// out once, because a comparison never changes.
    /// </summary>
    private readonly (IReadOnlyList<DiffLine> Rows, string[] Said) _brief;
    private readonly (IReadOnlyList<DiffLine> Rows, string[] Said) _each;

    private readonly IReadOnlyList<RowChoice> _arrangements;
    private IReadOnlyList<IReadOnlyList<RowChoice>> _groups;
    private (IReadOnlyList<DiffLine> Rows, string[] Said) _all;
    private string _searchText = string.Empty;
    private string[] _words = [];

    /// <param name="brief">The rows without what another one already says - what the table opens with.</param>
    /// <param name="each">Every row there is, or nothing when the two would be the same table.</param>
    internal DiffFilter(IReadOnlyList<DiffLine> brief, IReadOnlyList<DiffLine>? each = null)
    {
        _brief = (brief, Said(brief));
        _each = each is null || each.SequenceEqual(brief) ? _brief : (each, Said(each));
        _all = _brief;
        _choices = new RowChoiceSet<DiffLine>((name, count) => Texts.Of("gui.diff.show.counted", name, count), Show);
        _arrangements = Arrangements();
        _groups = Grouped();

        Rows = new ShownRows<DiffLine>(brief);
    }

    /// <summary>Which rows can be asked for in this arrangement, "All rows" first - the last group of <see cref="Groups"/>.</summary>
    public IReadOnlyList<RowChoice> Choices => Groups[^1];

    /// <inheritdoc />
    public IReadOnlyList<IReadOnlyList<RowChoice>> Groups
    {
        get => _groups;
        private set => Set(ref _groups, value);
    }

    /// <summary>The rows the table shows - every row of the arrangement until somebody chooses otherwise.</summary>
    public ShownRows<DiffLine> Rows { get; }

    /// <summary>The words on the button, naming what is shown.</summary>
    public string Button => Texts.Of("gui.diff.show", _choices.Chosen);

    /// <inheritdoc />
    public string Hint => Texts.Of("gui.diff.show.hint");

    /// <summary>A comparison that found nothing has no table under it, and no button over one.</summary>
    public bool Offered => Total > 0;

    /// <summary>How many rows this arrangement has when nothing narrows it.</summary>
    internal int Total => _all.Rows.Count;

    /// <summary>
    /// How many rows this arrangement goes without because another row says the same, and what shows them -
    /// or empty when it goes without none.
    /// </summary>
    internal string LeftOut => (_each.Rows.Count - Total) switch
    {
        <= 0 => string.Empty,
        1 and var one => Texts.Of("gui.diff.show.leftOut.one", one, _arrangements[^1].Name),
        var many => Texts.Of("gui.diff.show.leftOut.many", many, _arrangements[^1].Name)
    };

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
    public string SearchHint => Texts.Of("gui.diff.search.hint");

    /// <inheritdoc />
    public string SearchTip => Texts.Of("gui.diff.search.tip");

    /// <summary>
    /// How many of the rows are on screen while some are not, and what the arrangement leaves out - or
    /// empty when the table is everything there is.
    ///
    /// <b>What is left out is said over a search that finds nothing too</b>: a file hash typed into the
    /// search is exactly what this arrangement does not show.
    /// </summary>
    public string Showing => string.Join(" ", new[] { Narrowed(), LeftOut }.Where(sentence => sentence.Length > 0));

    /// <summary>
    /// A new program file on one line, or every field - the first group's tick. The second group is made
    /// again, because its counts are of the rows this arrangement has.
    /// </summary>
    private void Arrange(RowChoice choice)
    {
        if (!_arrangements.Contains(choice))
        {
            return;
        }

        foreach (var one in _arrangements)
        {
            one.Mark(chosen: ReferenceEquals(one, choice));
        }

        _all = ReferenceEquals(choice, _arrangements[0]) ? _brief : _each;
        Groups = Grouped();

        Show();
    }

    /// <summary>
    /// The rows the ticks and the search leave, in the comparison's own order - the grid lays its sort
    /// over that.
    /// </summary>
    private void Show()
    {
        var (rows, said) = _all;

        Rows.ShowOnly(rows.Where((line, i) => _choices.Takes(line) && RowSearch.Finds(said[i], _words)));

        Raise(nameof(Button));
        Raise(nameof(Showing));
    }

    /// <summary>
    /// How many of the rows are on screen, or empty while all of them are. The noun counts the whole,
    /// so the pair is chosen by it - one row in all is never narrowed, but the language file cannot
    /// know that and CountedWordGuards asks for both halves.
    ///
    /// <b>A search that finds nothing is a sentence</b> - the one way the rows come out empty, since a
    /// tick in the menu always leaves something (`docs/11` 3.8). The table gives way to it (DiffTable).
    /// </summary>
    private string Narrowed() =>
        _words.Length > 0 && Rows.Count == 0 && Total > 0 ? Texts.Of("gui.diff.search.nothing", RowSearch.Typed(_words))
        : Rows.Count == Total ? string.Empty
        : Total == 1 ? Texts.Of("gui.diff.showing.one", Rows.Count, Total)
        : Texts.Of("gui.diff.showing.many", Rows.Count, Total);

    private static string[] Said(IReadOnlyList<DiffLine> rows) =>
        [.. rows.Select(line => RowSearch.Said(line.ServiceName, line.DisplayName, line.Part, line.What, line.Before, line.After, line.By))];

    private RowChoice[] Arrangements()
    {
        var brief = new RowChoice(Texts.Of("gui.diff.show.brief"), Texts.Of("gui.diff.show.brief"), Arrange);
        var each = new RowChoice(Texts.Of("gui.diff.show.each"), Texts.Of("gui.diff.show.each"), Arrange);

        brief.Mark(chosen: true);

        return [brief, each];
    }

    /// <summary>Two arrangements that read the same are one, so then the menu has the rows to choose from and nothing else.</summary>
    private IReadOnlyList<IReadOnlyList<RowChoice>> Grouped()
    {
        var choices = _choices.Offered(_all.Rows, Texts.Of("gui.diff.show.all"), Narrower(_all.Rows));

        return ReferenceEquals(_brief.Rows, _each.Rows) ? [choices] : [_arrangements, choices];
    }

    /// <summary>
    /// The narrower choices this comparison can offer, in the menu's order: every difference, the parts of
    /// the comparison one by one, what could not be compared, and then the fields. Which of them are
    /// offered is <see cref="RowChoiceSet{TRow}"/>'s rule - and one more of the same kind here: a field that
    /// is all there is to its part is that part said twice.
    ///
    /// <b>A field is named by the words its rows already say</b> - "Startup type" in the menu is what the
    /// table's What column says on each of those rows.
    /// </summary>
    private static IEnumerable<(string Name, Func<DiffLine, bool> Takes)> Narrower(IReadOnlyList<DiffLine> all)
    {
        yield return (Texts.Of("gui.diff.show.differences"), line => line.Kind <= DiffLineKind.RunningState);
        yield return (Texts.Of("gui.diff.show.entries"), line => line.Kind is DiffLineKind.Added or DiffLineKind.Removed);
        yield return (Texts.Of("gui.diff.show.settings"), line => line.Kind == DiffLineKind.Setting);
        yield return (Texts.Of("gui.diff.show.programFiles"), line => line.Kind == DiffLineKind.ProgramFile);
        yield return (Texts.Of("gui.diff.show.runningState"), line => line.Kind == DiffLineKind.RunningState);
        yield return (Texts.Of("gui.diff.show.notCompared"), line => line.Kind >= DiffLineKind.Uncertain);

        if (all.Any(line => line.Kind == DiffLineKind.NotCompared))
        {
            yield return (Texts.Of("gui.diff.show.uncertain"), line => line.Kind == DiffLineKind.Uncertain);
        }

        foreach (var part in all.Where(IsField).GroupBy(line => line.Kind).OrderBy(part => part.Key))
        {
            var fields = part.GroupBy(line => line.What).ToList();

            foreach (var field in fields.Where(_ => fields.Count > 1))
            {
                yield return (field.Key, line => line.Kind == part.Key && line.What == field.Key);
            }
        }
    }

    private static bool IsField(DiffLine line) => line.Kind is DiffLineKind.Setting or DiffLineKind.ProgramFile or DiffLineKind.RunningState;
}
