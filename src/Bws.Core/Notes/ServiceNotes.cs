namespace Bws.Core.Notes;

/// <summary>What is wrong with a tag or a note somebody asked to keep.</summary>
public enum NotesMistake
{
    /// <summary>A tag with nothing in it but spaces.</summary>
    EmptyTag,

    /// <summary>A tag longer than <see cref="ServiceNotes.LongestTag"/>.</summary>
    TagTooLong,

    /// <summary>More than <see cref="ServiceNotes.MostTags"/> tags on one entry once these are added.</summary>
    TooManyTags,

    /// <summary>A note longer than <see cref="ServiceNotes.LongestNote"/>.</summary>
    NoteTooLong,

    /// <summary>A character that moves the cursor or rings a bell rather than being read.</summary>
    ControlCharacter
}

/// <summary>
/// The tags and the note an administrator pinned to one entry - a person's words about the entry, not
/// something the machine reports, which is why a snapshot does not carry them. Glossary <c>docs/03</c>:
/// tag, note. Backlog 556 (a), owner's decisions D2 and D4 of 2026-12-01.
///
/// <para>
/// <b>Tags compare without regard to case and keep the spelling they were first written in</b>, so
/// <c>Prod</c> added to an entry tagged <c>prod</c> changes nothing, the way a service name is one name
/// however it is typed.
/// </para>
/// <para>
/// <b>The limits are an estimate, not a measurement</b> (<c>docs/PROJEKT-WYGODA-556-20261201.md</c>, 6):
/// long enough for "do not touch before 22:00" and a paragraph of why, short enough that one entry
/// cannot fill the file. They are checked on what a person asks to keep, not on what the file already
/// holds - a file somebody edited by hand is read as it is, and every display passes it through
/// <see cref="Printable"/>.
/// </para>
/// </summary>
public sealed class ServiceNotes
{
    public const int LongestTag = 40;

    public const int MostTags = 20;

    public const int LongestNote = 2000;

    public static ServiceNotes Empty { get; } = new([], null);

    public ServiceNotes(IReadOnlyList<string> tags, string? note)
    {
        ArgumentNullException.ThrowIfNull(tags);

        Tags = [.. tags.Distinct(StringComparer.OrdinalIgnoreCase)];
        Note = string.IsNullOrEmpty(note) ? null : note;
    }

    public IReadOnlyList<string> Tags { get; }

    public string? Note { get; }

    public bool IsEmpty => Tags.Count == 0 && Note is null;

    public ServiceNotes WithTags(IEnumerable<string> added) => new([.. Tags, .. added], Note);

    public ServiceNotes WithoutTags(IEnumerable<string> removed)
    {
        var gone = new HashSet<string>(removed, StringComparer.OrdinalIgnoreCase);

        return new([.. Tags.Where(tag => !gone.Contains(tag))], Note);
    }

    public ServiceNotes WithNote(string? note) => new(Tags, note);

    /// <summary>A tag as it will be kept: without the spaces around it.</summary>
    public static string Tidy(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);

        return tag.Trim();
    }

    /// <summary>What is wrong with these tags on top of what the entry has, or null when they can be kept.</summary>
    public NotesMistake? WhyNotTags(IReadOnlyList<string> added)
    {
        ArgumentNullException.ThrowIfNull(added);

        foreach (var tag in added.Select(Tidy))
        {
            if (tag.Length == 0)
            {
                return NotesMistake.EmptyTag;
            }

            if (tag.Length > LongestTag)
            {
                return NotesMistake.TagTooLong;
            }

            if (tag.Any(char.IsControl))
            {
                return NotesMistake.ControlCharacter;
            }
        }

        return WithTags(added.Select(Tidy)).Tags.Count > MostTags ? NotesMistake.TooManyTags : null;
    }

    /// <summary>
    /// What is wrong with this note, or null. A line break and a tab are text in a note - it may say
    /// two things - and every other control character is refused.
    /// </summary>
    public static NotesMistake? WhyNotNote(string note)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (note.Length > LongestNote)
        {
            return NotesMistake.NoteTooLong;
        }

        return note.Any(character => char.IsControl(character) && character is not ('\r' or '\n' or '\t'))
            ? NotesMistake.ControlCharacter
            : null;
    }
}
