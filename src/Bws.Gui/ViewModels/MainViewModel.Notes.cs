namespace Bws.Gui.ViewModels;

/// <summary>
/// The tags and note form from the list's side - backlog 556 part C. The form and its saving are
/// <see cref="NotesEditing"/>, which knows nothing about the list. What is here is what only the list's model can
/// do for it: decide whether the picked rows are one entry and put away whatever stood where the list was.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>The tags and note form where the list was, and its saving.</summary>
    public NotesEditing Notes { get; }

    /// <summary>
    /// Opens the form over the one entry picked - true when it opened. One entry, as the owner decided (D10), and
    /// counted the way the action bar counts (a folded per-user row stands for its copies too), so the bar's item
    /// and this answer never disagree.
    ///
    /// <b>The newer thing somebody asked for wins the middle</b>, the rule OpenHistory follows.
    /// </summary>
    internal bool OpenNotes(IReadOnlyList<EntryRow> picked)
    {
        ArgumentNullException.ThrowIfNull(picked);

        if (Picking.Names(picked).Count != 1)
        {
            Says.CouldNotDo(Texts.Of("gui.notes.onlyOne"));

            return false;
        }

        Snapshotting.PutAway();
        History.PutAway();
        ShowingOverview = false;
        Notes.Open(picked[0], elevated: !Says.NotElevated);

        return true;
    }
}
