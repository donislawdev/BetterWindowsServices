using Bws.Core.Querying;

namespace Bws.Screens;

/// <summary>
/// What is wrong with the search in the box, and the one press that mends it when the mending is a guess worth making.
/// </summary>
/// <param name="What">What is wrong.</param>
/// <param name="Meanwhile">What the list under it shows until then.</param>
/// <param name="Mend">What the press says. Empty when there is nothing to offer.</param>
/// <param name="Mended">The whole search with the word changed, for the box.</param>
public sealed record SearchMistake(string What, string Meanwhile, string Mend, string Mended)
{
    /// <summary>The first mistake of a search, and null for a search that reads. One at a time: the next one shows when this is mended.</summary>
    internal static SearchMistake? In(QueryAsTyped typed)
    {
        ArgumentNullException.ThrowIfNull(typed);

        if (typed.Parsed.IsValid || typed.Parsed.Problems.FirstOrDefault() is not { } problem)
        {
            return null;
        }

        var meanwhile = Texts.Of("gui.query.listIsPrevious");

        return Changed(typed.Text, problem) is not { } changed
            ? new SearchMistake(QueryMessages.Of(problem), meanwhile, string.Empty, string.Empty)
            : new SearchMistake(Shortly(problem), meanwhile, Texts.Of("gui.mistake.mend", changed.Member), changed.Whole);
    }

    /// <summary>
    /// The search with the wrong word replaced. Null when there is no word to offer, and null when the search would still not
    /// read in the same place - a press that promises to mend something and does not is worse than none.
    /// </summary>
    private static (string Member, string Whole)? Changed(string text, QueryProblem problem)
    {
        if (problem.At is not { } at || Instead(problem) is not { } instead)
        {
            return null;
        }

        var member = text[at];
        // A value is looked for behind the colon: in "status:stat" the wrong word stands in the name of the field as well.
        var from = problem.Kind == QueryProblemKind.UnknownValue ? member.IndexOf(':', StringComparison.Ordinal) + 1 : 0;
        var wrong = member.IndexOf(problem.Text, from, StringComparison.OrdinalIgnoreCase);

        if (wrong < 0)
        {
            return null;
        }

        var mended = string.Concat(member.AsSpan(0, wrong), instead, member.AsSpan(wrong + problem.Text.Length));

        return QueryAsTyped.Finished(mended).Parsed.IsValid
            ? (mended, string.Concat(text.AsSpan(0, at.Start.GetOffset(text.Length)), mended, text.AsSpan(at.End.GetOffset(text.Length))))
            : null;
    }

    private static string? Instead(QueryProblem problem) => problem.Kind switch
    {
        QueryProblemKind.UnknownField or QueryProblemKind.UnknownValue => problem.Nearest,
        QueryProblemKind.LeadingMinus => "!" + problem.Field,
        _ => null
    };

    /// <summary>
    /// The mistake without the list of everything that is accepted: the word is on the button, and the whole list is one
    /// press away, under the question mark in the box.
    /// </summary>
    private static string Shortly(QueryProblem problem) => problem.Kind switch
    {
        QueryProblemKind.UnknownField => Texts.Of("gui.mistake.field", problem.Text, problem.Nearest!),
        QueryProblemKind.UnknownValue => Texts.Of("gui.mistake.value", problem.Field!, problem.Text, problem.Nearest!),
        _ => QueryMessages.Of(problem)
    };
}
