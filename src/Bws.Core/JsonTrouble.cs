using System.Globalization;
using System.Text.Json;

namespace Bws.Core;

/// <summary>
/// What is wrong with a file of ours that is not the JSON it should be, said to a person - a snapshot, the
/// tags and notes, the kept layout. One place, because a person meets the same damage in all three.
/// </summary>
internal static class JsonTrouble
{
    /// <summary>
    /// Said of a value of the wrong kind and of one that is not there. The reader's own sentence names types
    /// of this program - "could not be converted to System.Collections.Generic.IReadOnlyList`1[...]" - which
    /// tells the person holding the file nothing. The position after it does.
    /// </summary>
    private const string NotOurs = "It holds a value of the wrong kind, or lacks one it needs.";

    /// <summary>
    /// What a parser failure says to a person, which is not what it says to a developer.
    ///
    /// <b>RELEASE-010 of the pre-release audit, 2026-09-09.</b> The reader's own message went
    /// straight to the operator, so pointing at an empty file answered with
    /// <c>"Expected the input to start with a valid JSON token, when isFinalBlock is true. Path: $
    /// | LineNumber: 0 | BytePositionInLine: 0."</c> - two clauses of vocabulary belonging to the
    /// inside of a serializer and one debugging tail, after one sentence that was genuinely useful.
    ///
    /// <b>What is kept is chosen rather than trimmed to taste.</b> The first sentence says WHAT is
    /// wrong and is the half worth reading. The position says WHERE, and in a snapshot of a
    /// thousand entries that is the difference between a fix and a search - so it is kept, in this
    /// tool's own words and counted from one, because a person looking at a file in an editor
    /// counts that way and the reader does not.
    ///
    /// <b>Cut on their own separators rather than on a phrase.</b> <c>" Path: "</c> and
    /// <c>" LineNumber: "</c> are where the reader stops describing the problem and starts describing its
    /// own position in the document - the first when it was building an object, the second when it was
    /// only reading - and cutting there needs no knowledge of which clauses a given version writes.
    /// Matching on <c>isFinalBlock</c> by name would have been a guess about somebody else's
    /// wording, and it would rot silently at the next runtime.
    ///
    /// <b>What this costs, said rather than left to be found:</b> a failure whose second sentence
    /// carries something the first does not would lose it here. Every shape met so far puts the
    /// what in the first sentence and a restatement in the second, and the position - which is the
    /// part that could not be recovered - is kept explicitly for that reason.
    /// </summary>
    internal static string Said(JsonException problem)
    {
        var said = AboutTheText(problem) ? FirstSentence(problem.Message) : NotOurs;

        if (problem.LineNumber is not { } line || problem.BytePositionInLine is not { } column)
        {
            return said;
        }

        // Counted from one, and converted with the invariant culture rather than inside the hole:
        // these are digits in a sentence about a file, and a machine whose culture writes numerals
        // differently would otherwise print a position no editor agrees with.
        var where = (line + 1).ToString(CultureInfo.InvariantCulture);
        var at = (column + 1).ToString(CultureInfo.InvariantCulture);

        return said + " Line " + where + ", position " + at + ".";
    }

    /// <summary>
    /// Whether the failure is about the characters of the file rather than about an object made from them.
    ///
    /// <b>By how the failure arrives, never by its words.</b> Measured on .NET 10.0.16, 2026-12-22, over
    /// fifteen kinds of damage: a failure of the text is a reader's own exception, bare or wrapped in one that
    /// carries a path, and everything else that carries a path is a value that did not fit a type.
    /// </summary>
    private static bool AboutTheText(JsonException problem) => problem.Path is null || problem.InnerException is JsonException;

    private static string FirstSentence(string whole)
    {
        var said = whole;

        foreach (var tail in new[] { " Path: ", " LineNumber: " })
        {
            var at = said.IndexOf(tail, StringComparison.Ordinal);
            said = at < 0 ? said : said[..at];
        }

        var second = said.IndexOf(". ", StringComparison.Ordinal);

        return second < 0 ? said : said[..(second + 1)];
    }
}
