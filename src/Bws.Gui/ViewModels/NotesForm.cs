using Bws.Core;
using Bws.Core.Notes;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The tags and the note of one entry, being changed - backlog 556 part C, the owner's decisions D8-D10 of
/// 2026-12-02: a form where the list was, one entry at a time, saved straight to the tags and notes file of this
/// machine with no plan in front of it, because it changes no service (the argument the form before a snapshot
/// makes for its own file).
///
/// <b>The tags are one line of text, separated by commas.</b> A tag with a comma in it can only come from the
/// command line, so an untouched tags box keeps the list it opened with rather than splitting such a tag in two
/// when only the note changed. Empty pieces - "prod, " - are dropped rather than refused: a trailing comma is how
/// people type a list.
///
/// <b>The limits are the core's</b> (ServiceNotes.WhyNotTags and WhyNotNote), asked on every key, so the box goes
/// red and the sentence under it says why before anybody presses anything.
///
/// <b>What it opened with is kept</b>, because the save compares it with what the file holds at that moment: a
/// change somebody else made in between is shown, not overwritten (NotesEditing).
/// </summary>
public sealed class NotesForm : Checked
{
    private ServiceNotes? _opened;
    private string _tagsText;
    private string _noteText;
    private bool _tagsTouched;
    private bool _busy;

    /// <param name="serviceName">The entry the form changes.</param>
    /// <param name="displayName">What a person calls it, for the title.</param>
    /// <param name="tags">The tags the listing read for it.</param>
    /// <param name="note">The note the listing read for it.</param>
    /// <param name="elevated">Whether this window may write the file.</param>
    internal NotesForm(string serviceName, string displayName, Reading<IReadOnlyList<string>> tags, Reading<string> note, bool elevated)
    {
        ArgumentException.ThrowIfNullOrEmpty(serviceName);

        ServiceName = serviceName;
        DisplayName = string.IsNullOrEmpty(displayName) ? serviceName : displayName;
        Elevated = elevated;

        // Read is either an answer - present or absent - or a refusal on both fields at once (NotesPass).
        var read = tags.Outcome is ReadOutcome.Present or ReadOutcome.Absent && note.Outcome is ReadOutcome.Present or ReadOutcome.Absent;

        _opened = read ? new ServiceNotes(tags.ValueOr(null) ?? [], note.ValueOr(null)) : null;
        Unreadable = read ? string.Empty : Texts.Of("gui.notes.form.unreadable", tags.ErrorCode, tags.Reason ?? string.Empty);
        (_tagsText, _noteText) = Written(_opened);
    }

    /// <summary>The entry the form changes.</summary>
    public string ServiceName { get; }

    /// <summary>What a person calls the entry.</summary>
    public string DisplayName { get; }

    /// <summary>The heading: whose tags these are.</summary>
    public string Title => Texts.Of("gui.notes.form.title", DisplayName);

    /// <summary>Whether this window may write the file - a window without administrator rights may only look.</summary>
    public bool Elevated { get; }

    /// <summary>
    /// Whether the boxes take typing: not in a window that could not save it, and not over a file that could not
    /// be read - empty boxes there would read as "no tags" when nobody knows.
    /// </summary>
    public bool Editable => Elevated && _opened is not null;

    /// <summary>
    /// The same, the way a box's IsReadOnly reads it - and while a save runs as well. The save writes what the
    /// boxes said when Save was pressed and a written save closes the form, so anything typed during the wait
    /// would go without a word.
    /// </summary>
    public bool Locked => !Editable || _busy;

    /// <summary>Why the file could not be read when the list was read - nothing is saved over it then - or nothing.</summary>
    public string Unreadable { get; }

    /// <summary>
    /// Who sees what is written here, and what saving it needs - the sentence under the heading, the way the form
    /// before a snapshot says what rights its reading runs with.
    /// </summary>
    public string Rights => Unreadable.Length > 0
        ? Unreadable
        : Elevated ? Texts.Of("gui.notes.form.elevated") : Texts.Of("gui.notes.form.unelevated");

    /// <summary>Whether the button that starts this tool again as administrator stands on the form.</summary>
    public bool OffersElevation => !Elevated && Unreadable.Length == 0;

    /// <summary>The tags box, as typed: tags separated by commas.</summary>
    public string TagsText
    {
        get => _tagsText;
        set
        {
            if (Set(ref _tagsText, value ?? string.Empty))
            {
                _tagsTouched = true;
                Edited(nameof(TagsText));
            }
        }
    }

    /// <summary>The note box, as typed - line breaks and all.</summary>
    public string NoteText
    {
        get => _noteText;
        set
        {
            if (Set(ref _noteText, value ?? string.Empty))
            {
                Edited(nameof(NoteText));
            }
        }
    }

    /// <summary>The tags as they would be saved - the line under the box, so "prod,,web" is seen as two tags.</summary>
    public string TagsSaid => TagsWanted is { Count: > 0 } tags
        ? Texts.Of("gui.notes.form.tagsSaid", Columns.TagWords(tags))
        : Texts.Of("gui.notes.form.noTags");

    /// <summary>What is wrong with the tags typed, as a sentence - or nothing.</summary>
    public string TagsProblem => TagsMistake switch
    {
        NotesMistake.TagTooLong => Texts.Of("gui.notes.mistake.tagTooLong", ServiceNotes.LongestTag),
        NotesMistake.TooManyTags => Texts.Of("gui.notes.mistake.tooManyTags", ServiceNotes.MostTags, TagsWanted.Count),
        NotesMistake.ControlCharacter => Texts.Of("gui.notes.mistake.tagControl"),
        _ => string.Empty
    };

    /// <summary>How long the note is against its ceiling - nothing while it is empty.</summary>
    public string NoteSaid => _noteText.Length > 0
        ? Texts.Of("gui.notes.form.noteSaid", _noteText.Length, ServiceNotes.LongestNote)
        : string.Empty;

    /// <summary>What is wrong with the note typed, as a sentence - or nothing.</summary>
    public string NoteProblem => ServiceNotes.WhyNotNote(_noteText) switch
    {
        NotesMistake.NoteTooLong => Texts.Of("gui.notes.mistake.noteTooLong", ServiceNotes.LongestNote),
        NotesMistake.ControlCharacter => Texts.Of("gui.notes.mistake.noteControl"),
        _ => string.Empty
    };

    /// <inheritdoc/>
    public override bool HasErrors => TagsProblem.Length > 0 || NoteProblem.Length > 0;

    /// <summary>
    /// What would be saved - nothing while the file was unreadable or anything typed does not read. Built by the
    /// core's own type, so the tags are tidied and folded exactly as <c>bws tag</c> folds them.
    /// </summary>
    internal ServiceNotes? Wanted => _opened is null || HasErrors ? null : new ServiceNotes(TagsWanted, _noteText);

    /// <summary>What the file held for the entry when the form opened, or nothing when it could not be read.</summary>
    internal ServiceNotes? Opened => _opened;

    /// <summary>Whether the form says anything other than what it opened with.</summary>
    public bool Changed => Wanted is { } wanted && _opened is { } opened && !Same(wanted, opened);

    /// <summary>Whether the save button may be pressed.</summary>
    public bool CanSave => Elevated && Changed && !_busy;

    /// <summary>
    /// Why the save button is off when nothing else on the form says so: it is saving, or nothing changed yet.
    /// The other reasons - rights, an unreadable file, a box in red - stand where they belong already.
    /// </summary>
    public string Withheld => _busy
        ? Texts.Of("gui.notes.form.saving")
        : Elevated && _opened is not null && !HasErrors && !Changed ? Texts.Of("gui.notes.form.unchanged") : string.Empty;

    /// <summary>Whether two sets of notes say the same - the tags in the same order, compared as typed, and the note.</summary>
    internal static bool Same(ServiceNotes first, ServiceNotes second) =>
        first.Tags.SequenceEqual(second.Tags, StringComparer.Ordinal) && string.Equals(first.Note, second.Note, StringComparison.Ordinal);

    /// <summary>Told when the save starts and ends - the button goes off and the boxes stop taking typing for the time it takes.</summary>
    internal void Saving(bool busy)
    {
        if (_busy != busy)
        {
            _busy = busy;
            Raise(nameof(Locked));
            Raise(nameof(CanSave));
            Raise(nameof(Withheld));
        }
    }

    /// <summary>
    /// Starts again from what the file holds now - after a save found that somebody else changed the entry while
    /// the form was open. What was typed goes: the sentence at the foot of the window says why, and the person
    /// types their change again over the newer notes rather than over the older ones.
    /// </summary>
    internal void StartFrom(ServiceNotes now)
    {
        ArgumentNullException.ThrowIfNull(now);

        _opened = now;
        _tagsTouched = false;
        (_tagsText, _noteText) = Written(now);
        Raise(nameof(TagsText));
        Raise(nameof(NoteText));
        Edited(nameof(TagsText));
        Edited(nameof(NoteText));
    }

    /// <inheritdoc/>
    protected override IEnumerable<string> ErrorsOf(string property) => property switch
    {
        nameof(TagsText) when TagsProblem.Length > 0 => [TagsProblem],
        nameof(NoteText) when NoteProblem.Length > 0 => [NoteProblem],
        _ => []
    };

    /// <summary>
    /// The tags the box says: as opened while it is untouched, otherwise split on commas, empty pieces dropped, and
    /// folded by the core's own type - "web, Web" is one tag there, so it is one tag in the line under the box too.
    /// </summary>
    private IReadOnlyList<string> TagsWanted => !_tagsTouched && _opened is { } opened
        ? opened.Tags
        : new ServiceNotes([.. _tagsText.Split(',').Select(ServiceNotes.Tidy).Where(tag => tag.Length > 0)], null).Tags;

    private NotesMistake? TagsMistake => ServiceNotes.Empty.WhyNotTags(TagsWanted);

    /// <summary>Everything that reads one box, said again after it moved.</summary>
    private void Edited(string box)
    {
        RaiseErrors(box);
        Raise(nameof(TagsSaid));
        Raise(nameof(TagsProblem));
        Raise(nameof(NoteSaid));
        Raise(nameof(NoteProblem));
        Raise(nameof(Changed));
        Raise(nameof(CanSave));
        Raise(nameof(Withheld));
    }

    /// <summary>The two boxes as they open over these notes: the tags joined by commas, the note as it is.</summary>
    private static (string Tags, string Note) Written(ServiceNotes? notes) =>
        notes is null ? (string.Empty, string.Empty) : (string.Join(", ", notes.Tags), notes.Note ?? string.Empty);
}
