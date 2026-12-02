using Bws.Core.Notes;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Changing the tags and the note of one entry from the window - backlog 556 part C, the owner's decisions D8-D10
/// of 2026-12-02. The form stands where the list was, like the form before a snapshot, and is saved straight to
/// the tags and notes file of this machine.
///
/// <b>The work and the state, with no window in it</b> - GUI rule 15. The window opens the form and presses its
/// button. What is written, refused and said about it is decided here, so a test drives all of it without a
/// window and without the real file (the writer is handed in).
///
/// <b>NO PLAN, and that is rule 1 read correctly</b>, the argument Snapshotting makes: a plan stands in front of
/// a change to the machine, and this file is the tool's own. The command line writes it without one too.
///
/// <b>A change somebody else made while the form was open is not overwritten.</b> The save asks the core to
/// change the entry only if it still holds what the form opened with - inside the turn every change takes
/// (NotesFile.Turn), so the comparison and the write are one step - and otherwise starts the form again from
/// what the file holds now and says so. The same rule as R05 for a recovery: read again right before the write.
/// </summary>
public sealed class NotesEditing : Observable
{
    /// <summary>
    /// What a model built for a test writes with: nothing - every save is refused and says so, so no test reaches
    /// the file of the machine it runs on. A test that wants a save hands its own writer in.
    /// </summary>
    internal static readonly Func<string, Func<ServiceNotes, ServiceNotes>, NotesWriting> NoFile =
        (_, _) => new NotesWriting(null, null, NotesFault.Unwritable, "no tags and notes file in a test");

    private readonly Func<string, Func<ServiceNotes, ServiceNotes>, NotesWriting> _write;
    private readonly Func<Says> _says;
    private readonly Func<Task> _reread;
    private readonly Action _moved;
    private NotesForm? _form;

    /// <param name="write">Changes one entry's notes in the file - <see cref="ThisMachine"/> in the window.</param>
    /// <param name="says">The line at the foot of the window, fetched for the reason Snapshotting gives.</param>
    /// <param name="reread">Lists the machine again, so the rows carry what was written.</param>
    /// <param name="moved">Told when the form comes or goes - the list's model says its sentence again then.</param>
    internal NotesEditing(Func<string, Func<ServiceNotes, ServiceNotes>, NotesWriting> write, Func<Says> says, Func<Task> reread, Action? moved = null)
    {
        _write = write;
        _says = says;
        _reread = reread;
        _moved = moved ?? (() => { });
    }

    /// <summary>The form where the list was, or nothing while the list is there.</summary>
    public NotesForm? Form
    {
        get => _form;
        private set
        {
            if (Set(ref _form, value))
            {
                _moved();
            }
        }
    }

    /// <summary>The window's own writer: the tags and notes file in the administrators' folder of this machine.</summary>
    internal static NotesWriting ThisMachine(string serviceName, Func<ServiceNotes, ServiceNotes> change) =>
        NotesFile.Change(Bws.Core.AdministratorsFolder.Home, serviceName, change);

    /// <summary>Whether the form stands where the list was - what ListOnScreen and the window's arrangement ask.</summary>
    internal bool InTheMiddle => Form is not null;

    /// <summary>
    /// Opens the form over one entry, starting from what the listing read for it - the rows carry it already, so
    /// opening asks nothing of the file. The save reads it again, and that is what counts.
    /// </summary>
    internal void Open(EntryRow row, bool elevated)
    {
        ArgumentNullException.ThrowIfNull(row);

        Form = new NotesForm(row.ServiceName, row.DisplayName, row.Entry.Tags, row.Entry.Note, elevated);
    }

    /// <summary>Takes the form away - true when there was one. Escape asks this in line with everything else it backs out of.</summary>
    internal bool PutAway()
    {
        if (Form is null)
        {
            return false;
        }

        Form = null;

        return true;
    }

    /// <summary>
    /// Writes what the form says, or says why not. Off the window's thread, because the change waits for another
    /// one up to NotesFile.Patience and writes a file.
    /// </summary>
    internal async Task SaveAsync()
    {
        if (Form is not { CanSave: true, Wanted: { } wanted, Opened: { } opened } form)
        {
            return;
        }

        form.Saving(true);

        try
        {
            var written = await Task.Run(() => _write(form.ServiceName, now => NotesForm.Same(now, opened) ? wanted : now))
                .ConfigureAwait(true);

            if (written.Fault is { } fault)
            {
                // The form stays open with what was typed, so another try is one more press.
                _says().CouldNotDo(Refused(fault, written.Detail));

                return;
            }

            if (written.Before is { } before && !NotesForm.Same(before, opened))
            {
                form.StartFrom(before);
                _says().CouldNotDo(Texts.Of("gui.notes.changedMeanwhile", form.DisplayName));

                return;
            }

            _says().Did(Texts.Of("gui.notes.saved", form.DisplayName));

            // A form somebody opened afresh while this one was saving is theirs, not this one's.
            if (Form == form)
            {
                Form = null;
            }

            await _reread().ConfigureAwait(true);
        }
        finally
        {
            form.Saving(false);
        }
    }

    /// <summary>
    /// Why nothing was written, in the window's words. The keys are written out rather than built from the fault's
    /// name, because TextKeyGuards finds a key only where it stands in the source.
    /// </summary>
    internal static string Refused(NotesFault fault, string detail) => fault switch
    {
        NotesFault.Unreadable => Texts.Of("gui.notes.fault.unreadable", detail),
        NotesFault.NotTrusted => Texts.Of("gui.notes.fault.notTrusted", detail),
        NotesFault.TooBig => Texts.Of("gui.notes.fault.tooBig"),
        NotesFault.NotUtf8 => Texts.Of("gui.notes.fault.notUtf8", detail),
        NotesFault.NotNotes => Texts.Of("gui.notes.fault.notNotes", detail),
        NotesFault.Newer => Texts.Of("gui.notes.fault.newer", detail),
        NotesFault.Busy => Texts.Of("gui.notes.fault.busy"),
        _ => Texts.Of("gui.notes.fault.unwritable", detail)
    };
}
