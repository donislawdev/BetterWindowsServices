using Bws.Core.Querying;

namespace Bws.Screens;

/// <summary>
/// What the panel asks of the reading when it opens on an entry that lacks the expensive families -
/// UX-GUI-005. <c>Readings</c> answers, and the argument for the whole mechanism is there.
/// </summary>
internal interface IEntryReads
{
    /// <summary>
    /// The families this row still lacks and the window can read, marked as asked for so a family
    /// that comes back unread is asked for once per listing rather than on every refresh of the row.
    /// </summary>
    ExtraRead Claim(EntryRow row);

    /// <summary>Reads those families for this one entry and puts them into its row. Never throws - a failure is kept for <see cref="FailureOf"/>.</summary>
    Task ReadAsync(EntryRow row, ExtraRead families);

    /// <summary>Why the reading of this entry failed in the current listing, in the system's words, or nothing.</summary>
    string FailureOf(EntryRow row);

    /// <summary>Whether the last reading found this entry on the machine, which a list held still cannot answer.</summary>
    bool Found(EntryRow row);

    /// <summary>Every row of the last reading, shown or not.</summary>
    IReadOnlyList<EntryRow> Everything { get; }
}

/// <summary>
/// The entry the window is looking at, and everything the window says about that one entry.
///
/// <b>A seam the details panel asked for, and the size ratchet insisted on - 2026-08-13.</b>
/// <c>MainViewModel</c> stood at exactly five hundred lines, which is one line short of
/// being a long file with all three allowances already spent, so the panel could not add a single
/// property there. The seam it found is real rather than convenient: that class is about the LIST -
/// what the query selects, what the machine says, what may rearrange itself - and none of those
/// questions are about the one row somebody is pointing at.
///
/// <b>The chosen row and the panel are one subject rather than two.</b> The panel shows the chosen
/// row, the copy items copy the chosen row, and both need the same answer to "which one". Holding
/// them apart would be two objects that have to agree, which is the shape this project pays for
/// most often.
///
/// <b>Public, because the panel binds to it.</b> WPF cannot see an internal property from outside
/// this assembly, and finding that out costs a blank panel with nothing in the build to say so -
/// the same reason <see cref="DetailLine"/> is public.
/// </summary>
public sealed class Chosen : Observable
{
    private readonly IEntryReads? _reads;
    private readonly IEntryHistory? _history;
    private EntryRow? _row;
    private bool _showing;
    private bool _gone;
    private IReadOnlyList<DetailSection> _sections = [];

    /// <summary>A panel that reads nothing of its own - what a test of the panel alone needs.</summary>
    public Chosen()
    {
    }

    /// <summary>
    /// A panel that reads what its entry lacks, the moment it opens - UX-GUI-005 - and, since 2026-10-20,
    /// shows the entry's change history as its last section (J2-c), from the one reading of the log the
    /// whole window shares.
    /// </summary>
    internal Chosen(IEntryReads reads, IEntryHistory? history = null)
    {
        _reads = reads;
        _history = history;

        if (history is not null)
        {
            history.Changed += HistoryRead;
        }
    }

    /// <summary>
    /// Another one that reads the same machine. The details beside the list have their own, so a plan that puts away the panel
    /// of the one does not touch the other.
    /// </summary>
    internal Chosen Another() => _reads is null ? new() : new(_reads, _history);

    /// <summary>Every row of the last reading, shown or not.</summary>
    internal IReadOnlyList<EntryRow> Everything => _reads?.Everything ?? [];

    /// <summary>Whether something about the entry on show is being read now.</summary>
    internal bool IsReading => _followed is not null && ReferenceEquals(_readingFor, _followed);

    /// <summary>What the log of Windows says of the entry on show. Null where no log is read.</summary>
    internal DetailSection? Changes => _followed is { } row ? _history?.SectionFor(row.ServiceName) : null;

    /// <summary>
    /// A reading of the log came back, so a section built from the one before - or from none, saying
    /// "reading" - is out of date. Only while the panel is up: a closed panel builds nothing.
    /// </summary>
    private void HistoryRead(object? sender, EventArgs e)
    {
        if (Showing)
        {
            Rebuild();
        }
    }

    /// <summary>
    /// The row somebody has chosen, or nothing.
    ///
    /// <b>Handed in at the moment it is needed rather than bound to the list, and that is a
    /// repair.</b> It was a two way binding on SelectedItem for one afternoon, and the window
    /// journey turned flaky inside it - passages reporting a grid that disagreed with its own count
    /// line, with the window saying it was holding still. A binding into a list that reconciles
    /// itself once a second is another party in the middle of `A10`.
    ///
    /// Setting it does NOT open the panel. The list is a tool for searching - `docs/11` opens with
    /// that sentence - and a panel that appeared on every click would take half the width of the
    /// list away from anybody who was only scrolling.
    /// </summary>
    public EntryRow? Row
    {
        get => _row;

        // The panel follows whatever it was opened on rather than following the selection, so nothing here touches it.
        // Choosing a different row while it is open leaves it where it was - Enter is what moves it, which is the same key
        // that opened it.
        set => Set(ref _row, value);
    }

    /// <summary>
    /// Whether the details panel is on screen.
    ///
    /// Closed when the window opens, and it stays that way until somebody asks - the layout file of
    /// `S6d3` deliberately does not remember it, because that would be a change to a schema frozen
    /// a day earlier.
    /// </summary>
    public bool Showing
    {
        get => _showing;
        private set => Set(ref _showing, value);
    }

    /// <summary>Everything the window knows about the shown entry, in the picker's own order.</summary>
    public IReadOnlyList<DetailSection> Sections
    {
        get => _sections;
        private set => Set(ref _sections, value);
    }

    /// <summary>
    /// Whether the shown entry has left the listing while the panel was open.
    ///
    /// <b>Rule 8 where a details panel breaks it most easily.</b> A service somebody deletes, or one
    /// that Windows removes with an update, leaves the list - and a panel that carried on showing
    /// the last reading would be answering questions about a service that is not there, with
    /// nothing on screen to say so.
    /// </summary>
    public bool Gone
    {
        get => _gone;
        private set
        {
            if (Set(ref _gone, value))
            {
                Raise(nameof(Notice));
            }
        }
    }

    /// <summary>
    /// The sentence about the whole panel: the entry has gone, or - since 2026-09-24 - the panel's
    /// own reading of THIS entry failed. Gone first, because a failure to read an entry that no
    /// longer exists is not the news. Rule 8: the lines stay "not read", which is true, and this
    /// says it was tried rather than letting them imply nobody looked.
    ///
    /// <b>Asked of the readings for the entry on screen, since the review of PR #16</b> - a failure
    /// held here belonged to the panel rather than to the entry, so it followed the panel to the next
    /// entry and was gone when the failed one was opened again. See Readings._failures.
    /// </summary>
    public string Notice => Gone
        ? Texts.Of("gui.details.gone")
        : _followed is { } row && _reads?.FailureOf(row) is { Length: > 0 } why
            ? Texts.Of("gui.details.readFailed", why)
            : string.Empty;

    /// <summary>
    /// The name of the shown entry, which is the identity rather than the label - `ADR-14`.
    ///
    /// Both are on screen: the display name reads as the heading because it is the one somebody
    /// recognises, and the internal name is under it because it is the one they will type into a
    /// command. Neither stands alone.
    /// </summary>
    public string ShownName { get; private set; } = string.Empty;

    /// <inheritdoc cref="ShownName"/>
    public string ShownLabel { get; private set; } = string.Empty;

    /// <summary>
    /// Opens the panel on the chosen row, and says whether it did anything.
    ///
    /// <b>The answer matters rather than being a courtesy.</b> A key press marked handled by
    /// something that decided to do nothing is a key that silently stops working for whatever
    /// needed it next - the same reasoning <c>MainViewModel.ClearQuery</c> carries.
    ///
    /// Opening it again on another row moves it, which is why this is not a toggle: Enter means
    /// "show me this one" every time, and Escape is the way out.
    /// </summary>
    internal bool Show()
    {
        if (Row is not { } row)
        {
            return false;
        }

        // ASKED OF THE READING RATHER THAN TAKEN FROM THE LIST ON SCREEN, since 2026-12-23. The list holds
        // still while somebody points at it (A10), so the row they pressed Enter on may be a service that has
        // already gone - and a tick that finds nothing moved asks the panel nothing, so it went on describing
        // that service with no word about it. Found by WindowActionsPropertyTests. And it is a new opening, so
        // the sentence of the last one never carries over.
        Gone = _reads is not null && !_reads.Found(row);

        // The log is read the first time any panel opens, not when the window does - see HistoryReading.
        _history?.Need();

        Follow(row);

        Showing = true;

        // AFTER Showing, so a view that scrolls itself to the top on this has a panel to scroll.
        // Raised here and nowhere else: a refresh of the followed row rebuilds the sections and
        // leaves the scroll where it was, because a person reading a description does not want
        // it snatched back to the top once a second - GUI rule 3. What does want the top is a
        // DIFFERENT entry, and this is the only road one arrives by.
        Opened?.Invoke(this, EventArgs.Empty);

        Keep();

        return true;
    }

    /// <summary>
    /// The panel has just been opened on an entry - the same one again, or another.
    ///
    /// <b>An event rather than a property the view watches, because the thing that changed is
    /// not a value.</b> Opening the panel on the entry it already shows changes no property at
    /// all, and it still means "start reading from the top". Found on the owner's own capture of
    /// 2026-09-16: a panel opened on a new entry with its first lines above the fold, because the
    /// scroll position survived the swap of sections underneath it.
    /// </summary>
    internal event EventHandler? Opened;

    /// <summary>
    /// Closes the panel, and says whether there was one to close.
    ///
    /// <b>The answer is what puts Escape in the right order.</b> Escape closes the panel first and
    /// clears the query only when there is no panel - decided in `docs/04` rather than here,
    /// because one press doing two things at once loses somebody their query while they were
    /// reaching for the panel.
    /// </summary>
    internal bool Hide()
    {
        if (!Showing)
        {
            return false;
        }

        Stop();

        Showing = false;
        Gone = false;
        Raise(nameof(Notice));

        return true;
    }

    /// <summary>
    /// Asks whether the shown entry is still in the listing.
    ///
    /// <b>Against the WHOLE listing rather than against the rows on screen, and the difference is
    /// the whole point.</b> A row leaves the visible list whenever a query stops selecting it,
    /// which is an ordinary thing that happens on every keystroke - saying "this is gone" then
    /// would be the window being confidently wrong about a service that is running perfectly well.
    /// </summary>
    internal void StillIn(IReadOnlyCollection<EntryRow> everything)
    {
        ArgumentNullException.ThrowIfNull(everything);

        // ABOUT THE ROW THE PANEL IS FOLLOWING, NOT THE ROW THAT HAPPENS TO BE SELECTED - fixed
        // 2026-08-26, and it had been the wrong one since this was written.
        //
        // The panel deliberately does not follow the selection: opening it is Enter, and clicking
        // elsewhere afterwards leaves it where it was. Two lines of this class say so. This method
        // then asked its question about Row, which is the selection - so the moment somebody
        // clicked another row, the only thing the panel can say about the entry it is showing was
        // being answered about a different entry.
        //
        // The clearest way it broke was the scope switch, which sets Row to nothing: this returned
        // at the door and the panel simply stopped being able to notice its service had gone -
        // silently, and for the rest of the session.
        if (!Showing || _followed is not { } row)
        {
            return;
        }

        Gone = !everything.Contains(row);
    }

    /// <summary>
    /// Follows one row, so the panel moves when the list does.
    ///
    /// <b>The panel refreshes because it listens, not because anything refreshes it.</b> A row
    /// keeps its identity for the life of the window and its cells move underneath it - see
    /// <see cref="EntryRow"/> - so a panel built once from the entry would show whatever was true
    /// at the moment somebody pressed Enter and would never say otherwise.
    /// </summary>
    private void Follow(EntryRow row)
    {
        Stop();

        _followed = row;
        _followed.PropertyChanged += Moved;

        Rebuild();
    }

    /// <summary>
    /// Lets go of whatever row was being followed.
    ///
    /// <b>The teardown case, and it is the one this class would leak through.</b> A row lives as
    /// long as the window does, so a handler left on it keeps this object alive and keeps
    /// rebuilding four sections for a panel nobody is looking at - once per second, for as long as
    /// the window is open.
    /// </summary>
    private void Stop()
    {
        if (_followed is not null)
        {
            _followed.PropertyChanged -= Moved;
            _followed = null;
        }
    }

    private EntryRow? _followed;

    /// <summary>
    /// The panel's own reading, while one is out - finished otherwise. Kept rather than started and
    /// walked away from, which BackgroundWorkGuards forbids: the tests and the component catalogue
    /// await it, and it is not meant to fault, because the readings keep every failure as a sentence
    /// about the entry it happened to - see <see cref="Notice"/>. <b>Nothing in the product awaits
    /// it</b> (G-4 of the external stability report), so a fault nobody foresaw reaches the window
    /// only through Mishaps, and only once the collector finds the task.
    /// </summary>
    internal Task CatchingUp { get; private set; } = Task.CompletedTask;

    /// <summary>Which families are being read right now, and for which row - so only that row's lines say so.</summary>
    private ExtraRead _reading;

    private EntryRow? _readingFor;

    private void Moved(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        // ONLY WHAT THE PANEL SHOWS - G-8 of the external performance report of 2026-09-28. A row
        // raises its shapes and its highlight beside the word for every cell, and the highlight goes
        // out again three seconds later, so one service starting rebuilt the whole panel up to four
        // times. Every line of the panel is read from the entry, which only ever changes with the
        // word for every cell - and the name at the head changes with its own. An empty name means
        // everything changed, by the framework's own convention, so it rebuilds too.
        if (!string.IsNullOrEmpty(e.PropertyName)
            && e.PropertyName is not (EntryRow.EveryCell or nameof(EntryRow.DisplayName)))
        {
            return;
        }

        Rebuild();

        // THE ROW MOVED, AND A FULL READING MAY HAVE BEEN WHAT MOVED IT - which hands the row a fresh
        // entry with none of the expensive families, so an open panel would fall back to "not read"
        // until somebody pressed Enter again. Asking here covers F5, a change in what is installed and
        // a second phase absorbing the list, with one line. Cheap when nothing is owed: Claim looks
        // at three outcomes and a dictionary, once per moved row per second.
        Keep();
    }

    /// <summary>Starts the panel's reading unless one is already out - that one will look again when it finishes.</summary>
    private void Keep()
    {
        if (CatchingUp.IsCompleted)
        {
            CatchingUp = CatchUpAsync();
        }
    }

    /// <summary>
    /// Reads what the followed entry lacks, for as long as it lacks something the window can read -
    /// UX-GUI-005, owner's decision that the panel reads for itself if the cost allows.
    ///
    /// <b>THE COST, MEASURED 2026-09-24 over 797 entries with tools/details-probe:</b> the three
    /// families for one entry, first time in the process, 46.7-66.9 ms for a typical service and
    /// 425-518 ms for the one 98 MB driver on the machine. Every later panel 6-13 ms for a small
    /// file. So it reads on opening, and says "reading..." while it does.
    ///
    /// <b>ONE READING AT A TIME, AND THE LOOP IS WHAT MAKES THAT SAFE.</b> Somebody pressing Enter on
    /// row after row does not start a reading per press: while one is out, a new opening only moves
    /// the panel, and when the reading returns this loop asks again for whatever the panel is on NOW.
    /// The rows skipped in between were never shown for long enough to matter.
    ///
    /// <b>It ends</b> because Claim marks what it hands out: a family that comes back unread - a file
    /// on another machine, which the window does not reach for - is not handed out again until the
    /// list is read afresh.
    /// </summary>
    private async Task CatchUpAsync()
    {
        while (Showing && _reads is not null && _followed is { } row)
        {
            var owed = _reads.Claim(row);

            if (owed == ExtraRead.None)
            {
                return;
            }

            _reading = owed;
            _readingFor = row;
            Rebuild();

            // No catch here: the readings keep a failure against the entry it happened to, and the
            // notice asks for it - see Notice.
            try
            {
                await _reads.ReadAsync(row, owed).ConfigureAwait(true);
            }
            finally
            {
                _reading = ExtraRead.None;
                _readingFor = null;
                Rebuild();
            }
        }
    }

    /// <summary>
    /// Builds the lines again from whatever the followed row now holds.
    ///
    /// Whole rather than in part, because a row says one word when any of its cells move - the
    /// notification is <c>Item[]</c> for all of them at once - so there is nothing finer to react
    /// to. Four sections of twenty-six lines is not a measurement worth making cleverer.
    /// </summary>
    private void Rebuild()
    {
        if (_followed is not { } row)
        {
            return;
        }

        ShownName = row.ServiceName;
        ShownLabel = row.DisplayName;

        // Shown rather than Of: the two names above are the panel's head, and Of would repeat
        // them as the first two lines of the first section - which it did from 2026-08-13 to
        // 2026-09-16. A copy still takes Of, because a copy has no head.
        var sections = Details.Shown(row.Entry, ReferenceEquals(_readingFor, row) ? _reading : ExtraRead.None);

        // THE HISTORY LAST, AFTER EVERYTHING THE ENTRY SAYS ABOUT ITSELF (J2-c): the fields are what the
        // panel is opened for, and the history is the log talking about the entry rather than the entry.
        // By the internal name, which is the identity - rule 3.
        Sections = _history is { } history ? [.. sections, history.SectionFor(row.ServiceName)] : sections;

        Raise(nameof(ShownName));
        Raise(nameof(ShownLabel));
        Raise(nameof(Notice));
    }
}
