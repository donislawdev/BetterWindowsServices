namespace Bws.Gui.ViewModels;

/// <summary>
/// What stands where the list was, and the bar of tabs, as far as the list's model is concerned.
///
/// <b>Little, on purpose.</b> Each view keeps its own state and knows nothing about the list, and which of them
/// is up is <see cref="ViewModels.Middle"/>. What is here is what only the list's model can do for them: say
/// whether the list is on screen, name an entry from every row the window holds, and turn a question asked
/// elsewhere into this list's query.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>Who has the middle of the window - one view at a time, and the newer one wins.</summary>
    public Middle Middle { get; }

    /// <summary>The summary of the machine a new profile opens on.</summary>
    public OverviewScreen OverviewScreen { get; }

    /// <summary>Taking and comparing snapshots, and the comparison when one is on screen.</summary>
    public Snapshotting Snapshotting { get; }

    /// <summary>Reading the System log, the view of the whole machine, and each entry's section of the panel.</summary>
    public HistoryReading History { get; }

    /// <summary>The tags and note form where the list was, and its saving.</summary>
    public NotesEditing Notes { get; }

    /// <summary>The check of what the list shows, where the list was.</summary>
    public Checking Checking { get; }

    /// <summary>The bar of tabs - which page is up, and the Tools page.</summary>
    public Tabs Tabs { get; }

    /// <summary>
    /// Whether the list is what the window shows - no view stands in front of it and no other page is up.
    ///
    /// <b>One question for everything that acts on the list</b>: whether the line under the window may speak about
    /// it, whether Ctrl+F may open the suggestions under a box nobody can see, whether the box may take the
    /// keyboard, and whether the list's own controls are drawn at all.
    /// </summary>
    public bool ListOnScreen => Middle.Stands == MiddleView.List && Tabs.OnAList;

    /// <summary>
    /// Escape's middle step: the search over a view's table, then the view, then a page of the bar, then the
    /// panel about one entry - true when any of them went. The more recent thing somebody opened goes first,
    /// and a view replaces the list the panel sits beside.
    ///
    /// <b>Here rather than as more links in the window's chain</b>, because the method holding that
    /// chain counts every <c>||</c> against the shape guard's ceiling.
    ///
    /// <b>THE SEARCH OVER THE VIEW'S TABLE GOES BEFORE THE VIEW, since 2026-10-20 (AS-a).</b> On the list
    /// the query is the last thing Escape takes, because it outlives the panel. A view's search does not
    /// outlive the view - the sheet goes with it - so the cheaper loss comes first: the search, then on
    /// the next press the view.
    /// </summary>
    internal bool PutAwayAView() =>
        TableSearchEmptied() || Middle.PutAway() || Tabs.StepBack() || Chosen.Hide();

    /// <summary>
    /// The choices over the table on screen that is not the list - a view's in the middle, or a tool's on its page.
    /// </summary>
    internal IRowChoices? ChoicesOnScreen => Tabs.Choices ?? Middle.Choices;

    /// <summary>
    /// Empties the search over that table - true when there was one to empty.
    ///
    /// <b>Only a search somebody can see</b>, since a review of #82: a history read again and found
    /// empty keeps what was typed, while the row holding the box is gone (<see cref="IRowChoices.Offered"/>).
    /// Emptying it there spent a press on nothing visible, and the view went only on the second. The
    /// condition is Ctrl+F's own (Finding.Begin).
    /// </summary>
    private bool TableSearchEmptied()
    {
        if (ChoicesOnScreen is not { Offered: true, SearchText.Length: > 0 } choices)
        {
            return false;
        }

        choices.SearchText = string.Empty;

        return true;
    }

    /// <summary>
    /// Opens the tags and note form over the one entry picked - true when it opened. One entry, as the owner
    /// decided (D10), and counted the way the action bar counts (a folded per-user row stands for its copies
    /// too), so the bar's item and this answer never disagree.
    /// </summary>
    internal bool OpenNotes(IReadOnlyList<EntryRow> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);

        if (Picking.Names(picked).Count != 1)
        {
            Says.CouldNotDo(Texts.Of("gui.notes.onlyOne"));

            return false;
        }

        Notes.Open(picked[0], elevated: !Says.NotElevated);

        return true;
    }

    /// <summary>Opens the check over what the list shows now, the tab and the search together (owner's decision CK-1).</summary>
    internal void OpenTheCheck() => Checking.Open(Scope, QueryText);

    /// <summary>
    /// The list of exactly the entries the last check found wanting (owner's decision CK-2) - to stop, start or read
    /// them there. By internal name, so nothing else answers, and the search goes in before the check goes away, for
    /// the reason <see cref="Ask"/> gives.
    /// </summary>
    internal void ShowWhatDidNotPass()
    {
        if (Checking.Form?.Answer is not { HasRows: true } answer)
        {
            return;
        }

        QueryText = Bws.Core.Querying.QueryMembers.Exactly(answer.Rows.Select(row => row.ServiceName));
        Checking.PutAway();
    }

    /// <summary>
    /// The list of drivers, searched for exactly these - from the driver check on the Tools page, whose answer waits
    /// there for coming back. Nothing for no names, which is a line no entry runs.
    /// </summary>
    internal void ShowTheDrivers(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return;
        }

        Scope = EntryScope.Drivers;
        QueryText = Bws.Core.Querying.QueryMembers.Exactly(names);
        Tabs.LeaveThePage();
    }

    /// <summary>
    /// The row of an entry by its name, from every row the window holds rather than the ones a query left on
    /// screen - or nothing when the reading has no such entry. For the title of a sheet, for what a form over a
    /// named entry starts from, and for whether a card on the Tools page has anything to restart.
    /// </summary>
    internal EntryRow? RowOf(string serviceName) =>
        _index.Ordered.FirstOrDefault(row => string.Equals(row.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Asks the question one of the overview's numbers stands for, and puts the overview away.
    ///
    /// <b>The order is the decision.</b> The query goes in first, so the list behind the overview is
    /// already the answer by the time it becomes visible - a person clicking "1 service did not come
    /// up" never sees the whole machine flash past on the way to one row.
    ///
    /// <b>It writes the QUERY rather than filtering by some other route</b>, which is `A5`'s promise
    /// applied to a screen that is not made of chips: the filter you clicked is a query you can
    /// read, edit and learn from.
    /// </summary>
    public void Ask(OverviewLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        // ON A LIST THAT CAN ANSWER IT - G-9 of the external stability report. Every number on this
        // screen is counted over every row, and each line carries its own `!type:driver`, so asked
        // from the Drivers tab the list behind the overview came up empty under a card that had just
        // said three. Moved to the list of everything only when the line asks for what the list on
        // screen leaves out, which is the question Scopes.AsksElsewhere already answers for the
        // sentence about the scope.
        if (Scopes.AsksElsewhere(Scope, Bws.Core.Querying.QueryAsTyped.Of(line.Query)))
        {
            Scope = EntryScope.Everything;
        }

        QueryText = line.Query;

        OverviewScreen.Showing = false;
    }

    /// <summary>What a page of the bar arriving asks for: no view in front of the list, and no panel beside it.</summary>
    private void ClearTheMiddle()
    {
        Middle.Clear();
        Chosen.Hide();
    }
}
