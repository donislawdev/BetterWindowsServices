namespace Bws.Gui.ViewModels;

/// <summary>
/// One row under the search box: what would be typed, what it means, and the edit it stands for.
/// </summary>
/// <remarks>
/// <see cref="Replaces"/> and <see cref="Written"/> rather than the finished text, so the window
/// can write it THROUGH THE SELECTION - which the text box can undo - rather than by replacing its
/// text, which it cannot. Decision 13 of the design.
/// </remarks>
/// <param name="Word">What would be typed, as the language spells it.</param>
/// <param name="Meaning">What that means, in the reader's language. Empty when nothing has a sentence for it.</param>
/// <param name="Replaces">The range of the box's text it stands in for.</param>
/// <param name="Written">What goes into that range.</param>
/// <param name="IsQuestion">One of the questions to start from: it leads with its sentence.</param>
/// <param name="IsRecent">A search made lately (RecentQueries): it leads with the query, a mark beside it says so, and Delete forgets it.</param>
/// <param name="Heading">The name of the group this row opens, drawn over it - only on the first row of a group that does not open the list.</param>
/// <param name="IsSaved">A search saved under a name (SavedQueries): its <see cref="Meaning"/> is the name and leads, the query follows, and Delete deletes it.</param>
/// <param name="DoesNotRead">A saved search this build cannot read - kept and offered all the same, with a mark, because a person named it.</param>
public sealed record Suggestion(
    string Word, string Meaning, Range Replaces, string Written, bool IsQuestion = false, bool IsRecent = false, string? Heading = null,
    bool IsSaved = false, bool DoesNotRead = false)
{
    /// <summary>
    /// What the row leads with: the sentence for a question, the word for a completion. A person
    /// completing a word is looking for the word they started - a person who has typed nothing is
    /// looking for something to read, and the syntax teaches itself in the second column. The
    /// owner's fifth remark of 2026-09-16, decision D1 of the packet. A saved search leads with its
    /// name, for the same reason: it is the word the person chose to find it by.
    /// </summary>
    public string Lead => SentenceLeads ? Meaning : Word;

    /// <summary>What follows the lead - the other of the two.</summary>
    public string Trail => SentenceLeads ? Word : Meaning;

    /// <summary>Whether the words lead and the syntax follows - a question or a saved search. The row's two faces swap on it.</summary>
    public bool SentenceLeads => IsQuestion || IsSaved;
}
