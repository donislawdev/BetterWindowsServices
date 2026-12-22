namespace Bws.Core.Querying;

/// <summary>Why a text cannot say what every checked entry should be like (<see cref="CheckExpectation"/>).</summary>
public enum ExpectationFault
{
    /// <summary>There is nothing in it.</summary>
    Empty,

    /// <summary>It does not read as a query - <see cref="CheckExpectation.Problems"/> says what is wrong.</summary>
    Mistaken,

    /// <summary>
    /// A word in it names no field, so it would be searched across names and descriptions -
    /// <see cref="CheckExpectation.WordsWithoutAField"/> has the words.
    /// </summary>
    WordsWithoutAField
}

/// <summary>
/// What every entry of a check should be like, read from the text somebody wrote - <c>--expect</c> of
/// <c>bws check</c>, and the box of the window's check. One reading for both, so the two cannot disagree about
/// what may be asked.
/// </summary>
/// <remarks>
/// <b>Every word in it has to name a field.</b> <c>--expect running</c> is how the specification first wrote
/// this, and in the query language a bare word searches names and descriptions - so that line would run, pass on
/// any entry with "running" in its description, and answer a question nobody asked. A refusal naming the word
/// costs one retry. Loosening this later is an addition, where tightening it after people had scripts on it would
/// not be.
/// </remarks>
public sealed class CheckExpectation
{
    private CheckExpectation(ExpectationFault? fault, Query? query, IReadOnlyList<QueryProblem> problems)
    {
        Fault = fault;
        Query = fault is null ? query : null;
        Problems = problems;
        WordsWithoutAField = query?.WordsWithoutAField ?? [];
    }

    /// <summary>Why it cannot be checked against, or null when it can.</summary>
    public ExpectationFault? Fault { get; }

    /// <summary>The expectation, ready to be judged by - null exactly when there is a <see cref="Fault"/>.</summary>
    public Query? Query { get; }

    /// <summary>What is wrong with a text that does not read, and nothing otherwise.</summary>
    public IReadOnlyList<QueryProblem> Problems { get; }

    /// <summary>The words that name no field, as they were written.</summary>
    public IReadOnlyList<string> WordsWithoutAField { get; }

    /// <summary>Reads what somebody wrote, as a finished text - a member half written is a mistake here.</summary>
    public static CheckExpectation Read(string? text)
    {
        var parsed = QueryParser.Parse(text);

        if (!parsed.IsValid)
        {
            return new CheckExpectation(ExpectationFault.Mistaken, null, parsed.Problems);
        }

        var query = parsed.Query!;

        ExpectationFault? fault = query switch
        {
            { IsEmpty: true } => ExpectationFault.Empty,
            { WordsWithoutAField.Count: > 0 } => ExpectationFault.WordsWithoutAField,
            _ => null
        };

        return new CheckExpectation(fault, query, []);
    }
}
