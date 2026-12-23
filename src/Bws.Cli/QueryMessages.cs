using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// Turns what the core found wrong with a query into a sentence.
///
/// The split is deliberate. The core reports a kind of problem and the facts around it, down to
/// which facts a sentence about it needs (<see cref="QueryProblemSentence"/>), and the words are
/// this program's own language file, because a core that phrases messages has decided what every
/// interface says.
///
/// Every message names what was written and what would have worked. "Unknown value" on
/// its own leaves somebody guessing, and the list of what is accepted ends the guessing
/// on the spot.
/// </summary>
internal static class QueryMessages
{
    internal static string Of(QueryProblem problem)
    {
        var sentence = QueryProblemSentence.Of(problem);

        return Texts.Of("cli.query." + sentence.Name, sentence.Facts);
    }
}
