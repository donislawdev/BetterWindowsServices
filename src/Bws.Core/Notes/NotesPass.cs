namespace Bws.Core.Notes;

/// <summary>
/// Puts what the tags and notes file says about each entry into the entry, right after the listing -
/// every time, not when a query asks, because it is one small file and the window and the command line
/// then answer <c>tag:</c> the same way without either reading it on demand.
///
/// <para>
/// <b>The four states, all real here.</b> No file, or nothing written about an entry: absent, which is
/// an answer - no tags. A file that could not be read or trusted: denied on EVERY entry, never absent,
/// because "no tags" about an entry somebody tagged <c>do-not-touch</c> is the false answer the
/// unbreakable rule 8 forbids. Not read at all: what an entry built anywhere else carries.
/// </para>
/// </summary>
public static class NotesPass
{
    public static IReadOnlyList<ScmEntry> Fill(IReadOnlyList<ScmEntry> entries, NotesReading notes)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(notes);

        return [.. entries.Select(entry => Filled(entry, notes))];
    }

    private static ScmEntry Filled(ScmEntry entry, NotesReading notes)
    {
        if (notes.Fault is not null)
        {
            return entry with
            {
                Tags = Reading<IReadOnlyList<string>>.Denied(notes.ErrorCode, notes.Detail),
                Note = Reading<string>.Denied(notes.ErrorCode, notes.Detail)
            };
        }

        var mine = notes.Book?.For(entry.ServiceName) ?? ServiceNotes.Empty;

        return entry with
        {
            Tags = mine.Tags.Count > 0 ? Reading<IReadOnlyList<string>>.Present(mine.Tags) : Reading<IReadOnlyList<string>>.Absent(),
            Note = mine.Note is { } note ? Reading<string>.Present(note) : Reading<string>.Absent()
        };
    }
}
