using Bws.Core.History;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Which lines of the change history the table shows - owner's decision J2-b of 2026-10-20, and the
/// window's answer to backlog 578.
///
/// <b>THREE QUESTIONS, THREE GROUPS IN ONE MENU.</b> The first is how: identical changes together on one
/// line, or each change on its own. The second is whose and what: every change, the ones not made by
/// SYSTEM, installations, start type changes. The third, since 2026-12-22, is when: any time, or the last
/// day, week or month, counted back from the moment the log was read - "what happened here last night" is
/// the question somebody opens this with, and typing a date into the search only answers it for one day.
/// Measured on the owner's machine that day: 328 changes, 262
/// of them Windows switching three services by itself, 56 one driver installed again by a Python tool.
/// Together they make 21 lines, and without SYSTEM fewer still.
///
/// <b>IDENTICAL CHANGES TOGETHER BY DEFAULT, AND EVERY ACCOUNT.</b> Grouping hides no change - a line
/// says how many it stands for and between when - so it is not the "nothing hidden until somebody
/// chooses" rule of the comparison (W2-b) being broken. Leaving SYSTEM out by default would be, and the
/// owner chose against it. While lines stand for more changes than there are lines, or a choice leaves
/// changes out, <see cref="Showing"/> says so - rule 8.
///
/// <b>"Not by SYSTEM" is literal</b>: the account S-1-5-18, the one Windows changes itself under. Not
/// "not by Windows", because an installation SYSTEM carried out may well have been somebody's
/// installer, and a filter promising more than the log says would be a guess.
///
/// <b>Filtered first - the tick, then the search - and grouped last</b>, so a line never counts changes
/// the table is not showing. The counts in the menu are the whole reading's: a choice says how many
/// changes it stands for, not how many of them the search has left.
/// </summary>
public sealed class HistoryFilter : Observable, IRowChoices
{
    /// <summary>The account Windows changes itself under - well known, the same on every machine.</summary>
    internal const string SystemSid = "S-1-5-18";

    /// <summary>How far back the third group reaches, in days, and what each step is called.</summary>
    private static readonly (int Days, Func<string> Name)[] Periods =
    [
        (1, () => Texts.Of("gui.history.show.day")),
        (7, () => Texts.Of("gui.history.show.week")),
        (30, () => Texts.Of("gui.history.show.month"))
    ];

    private readonly RowChoiceSet<ServiceChange> _whose;
    private readonly RowChoiceSet<ServiceChange> _when;
    private readonly RowChoice _together;
    private IReadOnlyList<ServiceChange> _all;
    private IReadOnlyList<IReadOnlyList<RowChoice>> _groups;
    private RowChoice _arranged;
    private int _ticked;
    private int _shown;
    private string _searchText = string.Empty;
    private string[] _words = [];

    /// <summary>
    /// What each change says, in the order of <see cref="_all"/> - worked out once per reading rather
    /// than on every keystroke, because the words of a change are the same until the log is read again.
    /// </summary>
    private string[] _said;

    /// <param name="read">When the log was read, which the last day, week and month are counted back from.</param>
    internal HistoryFilter(IReadOnlyList<ServiceChange> all, DateTimeOffset read)
    {
        ArgumentNullException.ThrowIfNull(all);

        _all = all;
        _said = Said(all);
        _whose = new RowChoiceSet<ServiceChange>((name, count) => Texts.Of("gui.history.show.counted", name, count), Show);
        _when = new RowChoiceSet<ServiceChange>((name, count) => Texts.Of("gui.history.show.counted", name, count), Show);
        _together = new RowChoice(Texts.Of("gui.history.show.together"), Texts.Of("gui.history.show.together"), Arrange);

        var each = new RowChoice(Texts.Of("gui.history.show.each"), Texts.Of("gui.history.show.each"), Arrange);

        _groups = Grouped([_together, each], WhoseOf(all), WhenOf(all, read));

        _arranged = _together;
        _arranged.Mark(chosen: true);

        Rows = new ShownRows<HistoryRow>(Made());
    }

    /// <inheritdoc />
    public IReadOnlyList<IReadOnlyList<RowChoice>> Groups
    {
        get => _groups;
        private set => Set(ref _groups, value);
    }

    /// <summary>The lines the table shows.</summary>
    public ShownRows<HistoryRow> Rows { get; }

    /// <summary>
    /// The words on the button, naming what is shown - whose changes, and the period too once one is
    /// chosen. The export writes this line, so a file of one week says that it is one.
    /// </summary>
    public string Button => Texts.Of(
        "gui.history.show",
        _when.Chosen == Texts.Of("gui.history.show.anyTime")
            ? _whose.Chosen
            : _whose.Chosen + Texts.Of("gui.cell.list.separator") + _when.Chosen);

    /// <inheritdoc />
    public string Hint => Texts.Of("gui.history.show.hint");

    /// <summary>A log with no change in it has no table, and no button over one.</summary>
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
    public string SearchHint => Texts.Of("gui.history.search.hint");

    /// <inheritdoc />
    public string SearchTip => Texts.Of("gui.history.search.tip");

    /// <inheritdoc />
    public string Showing
    {
        get
        {
            // AN EMPTY TABLE IS A SENTENCE, `docs/11` 3.8, and the sentence is about what emptied it. Each
            // tick leaves something by itself (RowChoiceSet) and two of them together may not - and then
            // emptying the search would bring nothing back. Never over an empty log: the sentences above the
            // table already say there is nothing.
            if (_shown == 0 && _all.Count > 0)
            {
                return _ticked == 0
                    ? Texts.Of("gui.history.show.nothing", Texts.Of("gui.history.show.all"), Texts.Of("gui.history.show.anyTime"))
                    : Texts.Of("gui.history.search.nothing", RowSearch.Typed(_words));
            }

            var narrowed = _shown < _all.Count;
            var gathered = Rows.Count < _shown;
            var oneLine = Rows.Count == 1;

            // Each key whole at its own call - TextKeyGuards finds a key by the call it stands in, and
            // CountedWordGuards asks for both halves of every pair, so both are written out.
            if (narrowed && gathered)
            {
                return oneLine
                    ? Texts.Of("gui.history.showing.narrowedGrouped.one", _shown, _all.Count, Rows.Count)
                    : Texts.Of("gui.history.showing.narrowedGrouped.many", _shown, _all.Count, Rows.Count);
            }

            if (narrowed)
            {
                return _all.Count == 1
                    ? Texts.Of("gui.history.showing.narrowed.one", _shown, _all.Count)
                    : Texts.Of("gui.history.showing.narrowed.many", _shown, _all.Count);
            }

            if (!gathered)
            {
                return string.Empty;
            }

            return oneLine
                ? Texts.Of("gui.history.showing.grouped.one", _shown, Rows.Count)
                : Texts.Of("gui.history.showing.grouped.many", _shown, Rows.Count);
        }
    }

    /// <summary>
    /// The log read again - F5, or the view opened again - with the table and every tick kept.
    ///
    /// <b>The same collection, so the order somebody sorted the table into stays</b> - GUI rule 3 of the
    /// project notes: nothing resets on a refresh. The second and the third group are made again, because
    /// their counts are this reading's, and each tick goes back to the choice of the same name - or to
    /// every change, when this reading no longer offers it.
    /// </summary>
    internal void Renew(IReadOnlyList<ServiceChange> all, DateTimeOffset read)
    {
        ArgumentNullException.ThrowIfNull(all);

        _all = all;
        _said = Said(all);

        Groups = Grouped(Groups[0], WhoseOf(all), WhenOf(all, read));

        Show();
        Raise(nameof(Offered));
    }

    /// <summary>Identical changes together, or each on its own - the first group's tick.</summary>
    private void Arrange(RowChoice choice)
    {
        if (!Groups[0].Contains(choice))
        {
            return;
        }

        _arranged.Mark(chosen: false);
        _arranged = choice;
        _arranged.Mark(chosen: true);

        Show();
    }

    /// <summary>
    /// The groups the menu draws. A history no period would narrow - an empty one, or one all from today -
    /// has no third group, because "any time" alone is a question with one answer.
    /// </summary>
    private static IReadOnlyList<IReadOnlyList<RowChoice>> Grouped(IReadOnlyList<RowChoice> how, List<RowChoice> whose, List<RowChoice> when) =>
        when.Count > 1 ? [how, whose, when] : [how, whose];

    private void Show()
    {
        Rows.ShowOnly(Made());

        Raise(nameof(Button));
        Raise(nameof(Showing));
    }

    /// <summary>The lines for the ticks and the search as they stand, in the history's own order - newest first.</summary>
    private List<HistoryRow> Made()
    {
        var ticked = Enumerable.Range(0, _all.Count).Where(at => _whose.Takes(_all[at]) && _when.Takes(_all[at])).ToList();
        var shown = ticked.Where(at => RowSearch.Finds(_said[at], _words)).Select(at => _all[at]).ToList();

        _ticked = ticked.Count;
        _shown = shown.Count;

        var groups = ReferenceEquals(_arranged, _together) ? ChangeGroup.Of(shown) : ChangeGroup.Each(shown);

        return [.. groups.Select(group => new HistoryRow(group))];
    }

    /// <summary>
    /// What a change says as the search reads it: the time, the entry and its display name, the change,
    /// the account by name and by SID - the words of the table, and the two names the table leaves out.
    /// </summary>
    private static string[] Said(IReadOnlyList<ServiceChange> all) =>
    [
        .. all.Select(change => RowSearch.Said(
            HistoryWords.When(change.At),
            HistoryWords.Entry(change),
            change.DisplayName,
            HistoryWords.What(change),
            HistoryWords.Who(change.By),
            change.By?.Sid))
    ];

    /// <summary>
    /// Whose and what, after every change: the changes SYSTEM did not make, installations, startup type
    /// changes. Which of them are offered is <see cref="RowChoiceSet{TRow}"/>'s rule, the comparison's too.
    ///
    /// <b>"Not by SYSTEM" takes only a change whose account the log names</b> - since 2026-10-27, logic
    /// report H03. A change the log records without an account may have been SYSTEM's, so leaving it in
    /// would make a missing name read as a finding about who did it. It stays under every change, and the
    /// line over the table says the choice left changes out.
    /// </summary>
    private List<RowChoice> WhoseOf(IReadOnlyList<ServiceChange> all) => _whose.Offered(
        all,
        Texts.Of("gui.history.show.all"),
        [
            (Texts.Of("gui.history.show.notSystem"), change => change.By is { } by && !string.Equals(by.Sid, SystemSid, StringComparison.Ordinal)),
            (Texts.Of("gui.history.show.installed"), change => change.Kind == ChangeKind.Installed),
            (Texts.Of("gui.history.show.startType"), change => change.Kind == ChangeKind.StartTypeChanged)
        ]);

    /// <summary>
    /// When, after any time: the last day, week and month. A change the log holds no time for is in each of
    /// them, the rule <c>bws history --since</c> has too (<see cref="ServiceChange.MayBeSince"/>).
    /// </summary>
    private List<RowChoice> WhenOf(IReadOnlyList<ServiceChange> all, DateTimeOffset read) => _when.Offered(
        all,
        Texts.Of("gui.history.show.anyTime"),
        Periods.Select(period => (period.Name(), Within(read, period.Days))));

    private static Func<ServiceChange, bool> Within(DateTimeOffset read, int days) => change => change.MayBeSince(read.AddDays(-days));
}
