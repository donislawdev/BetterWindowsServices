using Bws.Core.Notes;

namespace Bws.Cli;

/// <summary>
/// What the tag and note verbs were asked for, as typed - backlog 556 part (a), owner's decision D4 of 2026-12-01.
/// </summary>
/// <param name="Words">Every bare word after the name, in the order typed: the tags, or the text of the note.</param>
/// <param name="Remove">Whether <c>--remove</c> was given - take away instead of adding.</param>
internal sealed record NotesAsk(IReadOnlyList<string> Words, bool Remove)
{
    /// <summary>Nothing asked - every verb but two.</summary>
    internal static NotesAsk None { get; } = new([], Remove: false);

    /// <summary>
    /// The key of the sentence saying what is wrong with the ask, or null - asked before the manager is opened.
    /// A tag verb needs at least one tag either way. A note verb needs its text when it is setting one, and
    /// nothing when it is removing one: <c>bws note Spooler --remove "old text"</c> could mean only part of what
    /// it says.
    /// </summary>
    internal string? Mistake(CommandKind kind) => (kind, Remove, Words.Count) switch
    {
        (CommandKind.Tag, _, 0) => "cli.notes.tagsMissing",
        (CommandKind.Note, false, 0) => "cli.notes.noteMissing",
        (CommandKind.Note, false, > 1) => "cli.notes.noteInOnePiece",
        (CommandKind.Note, true, > 0) => "cli.notes.removeTakesNoText",
        _ => Kept(kind)
    };

    private string? Kept(CommandKind kind) => kind switch
    {
        // The limits the core keeps, asked here too so the mistake is said before the manager is read. The
        // count of tags is asked again against what the entry has, once it is read (NotesCommand).
        CommandKind.Tag when !Remove && ServiceNotes.Empty.WhyNotTags(Words) is { } mistake => "cli.notes.mistake." + mistake,
        CommandKind.Note when !Remove && ServiceNotes.WhyNotNote(Words[0]) is { } mistake => "cli.notes.mistake." + mistake,
        _ => null
    };
}
