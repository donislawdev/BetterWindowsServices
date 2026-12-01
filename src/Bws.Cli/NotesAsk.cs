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

/// <summary>
/// The words after the name and the one switch of the tag and note verbs, read as they go past - a small
/// collector beside <see cref="AccountSwitches"/>, for the reason that one gives.
/// </summary>
internal sealed class NotesSwitches
{
    internal const string Remove = "--remove";

    private readonly List<string> _words = [];
    private bool _remove;

    /// <summary>Takes every bare word after the name, on the two verbs that pin words. False on every other verb.</summary>
    internal bool TakeWord(CommandKind kind, string argument)
    {
        if (kind is not (CommandKind.Tag or CommandKind.Note))
        {
            return false;
        }

        _words.Add(argument);

        return true;
    }

    /// <summary>Takes <c>--remove</c>. False for any other argument.</summary>
    internal bool Take(string argument, List<string> given)
    {
        if (!Arguments.Matches(argument, Remove))
        {
            return false;
        }

        _remove = true;
        given.Add(Remove);

        return true;
    }

    internal NotesAsk Ask() => new([.. _words], _remove);
}
