namespace Bws.Core.Querying;

/// <summary>
/// Which sentence a mistake in a query calls for, and the facts that fill it, in the order of its holes.
///
/// <b>The words are not here.</b> The window and the command line each look <paramref name="Name"/> up in a language
/// file of their own, so the two can say the same mistake differently. What they share is this table, because which
/// facts belong to which mistake is true of the mistake and not of the place it is shown in.
/// </summary>
/// <param name="Name">The last part of the key both language files know the sentence by.</param>
/// <param name="Facts">What stands in the sentence's holes: what was written, and what would have worked.</param>
public sealed record QueryProblemSentence(string Name, params object[] Facts)
{
    /// <summary>Enough of a value to recognise it, for the one sentence whose value can be enormous.</summary>
    private const int LongestExcerpt = 40;

    public static QueryProblemSentence Of(QueryProblem problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var field = problem.Field ?? string.Empty;

        return problem.Kind switch
        {
            QueryProblemKind.UnknownField => new("unknownField", problem.Text, Accepted(problem)),
            QueryProblemKind.LeadingMinus => new("leadingMinus", problem.Text, field),
            QueryProblemKind.UnknownValue when problem.Nearest is { } nearest =>
                new("unknownValueNearest", problem.Text, field, nearest, Accepted(problem)),
            QueryProblemKind.UnknownValue => new("unknownValue", problem.Text, field, Accepted(problem)),
            QueryProblemKind.BadPattern => new("badPattern", problem.Text, problem.Detail ?? string.Empty),
            QueryProblemKind.UnclosedQuote => new("unclosedQuote", problem.Text),

            // Its own sentence rather than the number one. Somebody who wrote memory:>500 wrote a perfectly good
            // number and left off the unit, and being told their number is not a number would send them to check
            // the digits.
            QueryProblemKind.BadSize => new("badSize", problem.Text, field),

            // Its own sentence, because "there is nothing here" is not a kind of typo and naming it one would
            // send somebody looking at characters that are correct.
            QueryProblemKind.EmptyTerm => new("emptyTerm", problem.Text),

            // Shortened, unlike every other one: the text that causes this is about two thousand characters long,
            // so echoing it whole would bury the one sentence that says what to do about it. The engine's own
            // words are left out, because they are about the size of an automaton, which explains nothing to
            // anybody who did not pick the engine.
            QueryProblemKind.PatternTooComplex => new("patternTooComplex", Excerpt(problem.Text)),

            // Its own sentence rather than the one for a bad expression: the engine never saw this, and what
            // somebody needs is the way to close it - or to search for the slash itself.
            QueryProblemKind.UnclosedPattern => new("unclosedPattern", problem.Text),

            _ => new("badNumber", problem.Text, field)
        };
    }

    private static string Accepted(QueryProblem problem) => string.Join(", ", problem.Alternatives);

    private static string Excerpt(string text) =>
        text.Length <= LongestExcerpt ? text : text[..LongestExcerpt] + "...";
}
