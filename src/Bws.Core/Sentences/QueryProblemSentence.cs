using Bws.Core.Querying;

namespace Bws.Core.Sentences;

/// <summary>
/// Which sentence a mistake in a query calls for: what was written, and what would have worked. The words are each
/// interface's own (<see cref="Sentence"/>).
/// </summary>
public static class QueryProblemSentence
{
    /// <summary>Enough of a value to recognise it, for the one sentence whose value can be enormous.</summary>
    private const int LongestExcerpt = 40;

    public static Sentence Of(QueryProblem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var field = problem.Field ?? string.Empty;

        return problem.Kind switch
        {
            QueryProblemKind.UnknownField when problem.Nearest is { } nearest =>
                new("query.unknownFieldNearest", problem.Text, nearest, Accepted(problem)),
            QueryProblemKind.UnknownField => new("query.unknownField", problem.Text, Accepted(problem)),
            QueryProblemKind.LeadingMinus => new("query.leadingMinus", problem.Text, field),
            QueryProblemKind.UnknownValue when problem.Nearest is { } nearest =>
                new("query.unknownValueNearest", problem.Text, field, nearest, Accepted(problem)),
            QueryProblemKind.UnknownValue => new("query.unknownValue", problem.Text, field, Accepted(problem)),
            QueryProblemKind.BadPattern => new("query.badPattern", problem.Text, problem.Detail ?? string.Empty),
            QueryProblemKind.UnclosedQuote => new("query.unclosedQuote", problem.Text),

            // Its own sentence rather than the number one. Somebody who wrote memory:>500 wrote a perfectly good
            // number and left off the unit, and being told their number is not a number would send them to check
            // the digits.
            QueryProblemKind.BadSize => new("query.badSize", problem.Text, field),

            // Its own sentence, because "there is nothing here" is not a kind of typo and naming it one would
            // send somebody looking at characters that are correct.
            QueryProblemKind.EmptyTerm => new("query.emptyTerm", problem.Text),

            // Shortened, unlike every other one: the text that causes this is about two thousand characters long,
            // so echoing it whole would bury the one sentence that says what to do about it. The engine's own
            // words are left out, because they are about the size of an automaton, which explains nothing to
            // anybody who did not pick the engine.
            QueryProblemKind.PatternTooComplex => new("query.patternTooComplex", Excerpt(problem.Text)),

            // Its own sentence rather than the one for a bad expression: the engine never saw this, and what
            // somebody needs is the way to close it - or to search for the slash itself.
            QueryProblemKind.UnclosedPattern => new("query.unclosedPattern", problem.Text),

            _ => new("query.badNumber", problem.Text, field)
        };
    }

    private static string Accepted(QueryProblem problem) => string.Join(", ", problem.Alternatives);

    private static string Excerpt(string text) =>
        text.Length <= LongestExcerpt ? text : text[..LongestExcerpt] + "...";
}
