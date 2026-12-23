using Bws.Core.Querying;

namespace Bws.Gui;

/// <summary>
/// Turns what the core found wrong with a query into a sentence for the window.
///
/// The command line has a type of the same name and its own language file, so the two can say one
/// mistake differently - and one of them already does: the terminal tells somebody a mistyped query
/// printed nothing, and the window has a list still sitting there. Which facts a sentence needs is
/// the same in both, so that part is the core's (<see cref="QueryProblemSentence"/>).
///
/// Every message names what was written and what would have worked. "Unknown value" on its
/// own leaves somebody guessing at a keyboard, and here they are guessing on every keystroke.
/// </summary>
internal static class QueryMessages
{
    internal static string Of(QueryProblem problem)
    {
        var sentence = QueryProblemSentence.Of(problem);

        return Texts.Of("gui.query." + sentence.Name, sentence.Facts);
    }
}
