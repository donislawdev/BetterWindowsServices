using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// What another window wrote, merged into this one's layout before every write - the settings page's
/// choices (decision E3) and the searches saved under a name (schema 8, decision D14) - and the choices and
/// the saved list themselves. A file of its own because KeptColumns.cs stood near the length the size ratchet
/// counts (tools/margin.ps1), and this is one subject: the part of the file that is not one window's word.
/// </summary>
internal sealed partial class KeptColumns
{
    /// <summary>
    /// Whether THIS window holds a choice of the settings page that is not on disk yet - the language, the
    /// switch over recent searches, or the request for rights at start. Raised whenever the page hands a change
    /// out, lowered by the write that puts it there. From then on the file is the newer word: every write takes
    /// the choices from it first, so a choice made later in another window is not undone when this one writes
    /// again or closes - decision E3, KeptChoices says why. A write the file refused leaves the mark up, and the
    /// next write tries again.
    ///
    /// <b>Raised even when this window's copy already holds the value - CodeRabbit on #150.</b> The copy takes
    /// another window's choices in at every write while the page goes on showing this window's own, so the two
    /// can differ, and a change equal to the copy is still the person's newest word. The page hands a change out
    /// only when what it shows changes, so this marks nothing that nobody chose.
    /// </summary>
    private bool _languageChosen;

    private bool _rememberChosen;

    private bool _startAsAdministratorChosen;

    /// <summary>
    /// What this window saved (a query) or deleted (none) since its last write that reached the disk, in the
    /// order it happened - replayed on the list read from the file at every write, then cleared. A write the
    /// file refused leaves it standing, so the next write tries again, the way the settings page's marks do.
    /// </summary>
    private readonly List<(string Name, string? Query)> _savedSince = [];

    /// <summary>
    /// The list the newest save or delete was applied to at the last write: the file's list with this window's
    /// earlier changes replayed (<see cref="Replayed"/>), or this window's own list when the file was not read.
    /// What "replaced" is judged against - this window's list can be older than the file.
    /// </summary>
    private IReadOnlyList<SavedQuery> _landedOn = [];

    /// <summary>The searches saved under a name, in the order they were saved - schema 8.</summary>
    internal IReadOnlyList<SavedQuery> SavedQueries => _layouts.SavedQueries;

    /// <summary>
    /// Saves a search under its name, in the place of the one under the same name, and writes it at once - the
    /// reason <see cref="TheOverviewWasSeen"/> gives. Bws.Core.Querying.SavedQueries holds what may be saved.
    /// </summary>
    /// <returns>
    /// <b>Judged against the list that was written, not the one this window held</b> - CodeRabbit on #149. Another
    /// window may have saved the same name since (then this replaced it), deleted it (then this added it), or
    /// filled the list (then this was not kept: With refuses a new name on a full list, and the sheet had room
    /// when it was confirmed). <see cref="SaveAnswer.NotOnDisk"/> when the file refused the write - said by then -
    /// or when the file is one this window promised at startup to leave alone, which the caller says.
    /// </returns>
    internal SaveAnswer Save(SavedQuery search, Says says)
    {
        ArgumentNullException.ThrowIfNull(search);

        if (!KeepTheSaved(search.Name, search.Query, says))
        {
            return SaveAnswer.NotOnDisk;
        }

        return Bws.Core.Querying.SavedQueries.Named(SavedQueries, search.Name) is null ? SaveAnswer.Full
            : Bws.Core.Querying.SavedQueries.Named(_landedOn, search.Name) is null ? SaveAnswer.Saved
            : SaveAnswer.Replaced;
    }

    /// <summary>Takes the search saved under this name off the list and writes it - Delete on its row.</summary>
    /// <returns>Whether the list on disk is without it now - the same three answers as <see cref="Save"/>.</returns>
    internal bool Unsave(string name, Says says) => KeepTheSaved(name, null, says);

    /// <summary>Whether a write from here would reach the file - false once it is left alone or handed over.</summary>
    internal bool Writes => !_reading.LeftAlone && !_left;

    /// <summary>
    /// Turns the request for administrator rights at start on or off. It takes effect the next time the window
    /// opens - Program.Main reads it before anything else, and this window already has whatever rights it has.
    /// </summary>
    internal void StartAsAdministratorIs(bool ask, Says says)
    {
        _startAsAdministratorChosen = true;
        KeepTheChoice(_layouts with { StartAsAdministrator = ask }, says);
    }

    /// <summary>
    /// Keeps the language chosen on the settings page - a code, or nothing for "same as Windows". It takes
    /// effect at the next start (decision D2): the words of this window were read when it opened.
    /// </summary>
    internal void ChooseLanguage(string? language, Says says)
    {
        _languageChosen = true;
        KeepTheChoice(_layouts with { Language = KeptChoices.Shaped(language) }, says);
    }

    /// <summary>
    /// Turns remembering recent searches on or off. Off forgets the ones kept so far in the same write -
    /// decision E4: somebody who turns it off does not want them left on the disk.
    /// </summary>
    internal void RememberRecentIs(bool remember, Says says)
    {
        _rememberChosen = true;
        KeepTheChoice(_layouts.WithChoices(_layouts.Choices with { RememberRecent = remember }), says);
    }

    /// <summary>
    /// Writes a choice of the settings page every time, even one this window's copy already holds - the file may
    /// not hold it (the mark's summary says how the two part), and KeepTheProfile would find nothing to write.
    /// The page hands a change out only when what it shows changes, so this is a write per click, not per render.
    /// </summary>
    private void KeepTheChoice(ColumnLayouts changed, Says says)
    {
        ArgumentNullException.ThrowIfNull(says);

        _layouts = changed;

        Write(says);
    }

    private bool KeepTheSaved(string name, string? query, Says says)
    {
        ArgumentNullException.ThrowIfNull(says);

        var changed = query is null
            ? Bws.Core.Querying.SavedQueries.Without(SavedQueries, name)
            : Bws.Core.Querying.SavedQueries.With(SavedQueries, name, query);

        // This window's list, until the write reads the file and Replayed says what the change landed on there.
        _landedOn = SavedQueries;
        _savedSince.Add((name, query));
        _layouts = _layouts with { SavedQueries = changed };

        return Write(says) && Writes;
    }

    /// <summary>
    /// This window's layout with what the file holds now taken in: a choice of the settings page this window has
    /// not made is the file's (E3), and the saved searches are the file's with this window's changes replayed.
    /// </summary>
    private ColumnLayouts Merged(System.Text.Json.Nodes.JsonObject onDisk)
    {
        var choices = KeptChoices.From(onDisk);

        return _layouts.WithChoices(new KeptChoices(
            _languageChosen ? _layouts.Language : choices.Language,
            _rememberChosen ? _layouts.RememberRecent : choices.RememberRecent,
            _startAsAdministratorChosen ? _layouts.StartAsAdministrator : choices.StartAsAdministrator)) with
        {
            SavedQueries = Replayed(Bws.Core.Querying.SavedQueries.From(onDisk[Bws.Core.Querying.SavedQueries.Key])),
        };
    }

    /// <summary>
    /// The saved searches on disk with what this window did since replayed on top. A search saved here onto a
    /// list another window has filled to the limit in the meantime is not added (With refuses it the way it
    /// refuses a full list here) - the price of not holding the file open, stated rather than hidden, and the
    /// one way a save can fail to stay. The sheet had room when it was confirmed.
    /// </summary>
    private IReadOnlyList<SavedQuery> Replayed(IReadOnlyList<SavedQuery> onDisk)
    {
        var list = onDisk;

        for (var at = 0; at < _savedSince.Count; at++)
        {
            var (name, query) = _savedSince[at];

            // The newest change is the one the caller of Save is about to describe.
            _landedOn = at == _savedSince.Count - 1 ? list : _landedOn;

            list = query is null
                ? Bws.Core.Querying.SavedQueries.Without(list, name)
                : Bws.Core.Querying.SavedQueries.With(list, name, query);
        }

        return list;
    }
}

/// <summary>What became of a search saved from the sheet, judged against the list that was written.</summary>
internal enum SaveAnswer
{
    /// <summary>Not on disk: the file refused the write, or it is one this window leaves alone.</summary>
    NotOnDisk,

    /// <summary>On disk under a name no search had.</summary>
    Saved,

    /// <summary>On disk in the place of the search saved under the same name.</summary>
    Replaced,

    /// <summary>Not kept: another window filled the list before this write reached it.</summary>
    Full
}
