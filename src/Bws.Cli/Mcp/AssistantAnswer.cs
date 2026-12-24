using System.Text.Json.Nodes;

namespace Bws.Cli.Mcp;

/// <summary>
/// The sizes of answers. An assistant pays for every character it reads and some apps cut a long answer without saying
/// so, while the whole list of services is over a megabyte (measured 2026-12-24). So lists come in pages, and a page
/// says how much is left and how to ask for it.
/// </summary>
internal static class AssistantAnswer
{
    /// <summary>How many characters of items one page holds.</summary>
    internal const int PageBudget = 16 * 1024;

    /// <summary>The most characters any answer may have. Only a plan over many services comes near.</summary>
    internal const int Longest = 48 * 1024;

    internal const int UsualLimit = 50;

    internal static AssistantField Offset { get; } = new("offset", FieldKind.Whole);

    internal static AssistantField Limit { get; } = new("limit", FieldKind.Whole) { Range = (1, 200) };

    /// <summary>Puts one page of a list into an answer: how many there are, where the page starts, its items, and where the next one starts.</summary>
    /// <param name="answer">The answer so far.</param>
    /// <param name="member">What the list is called.</param>
    /// <param name="items">All of it.</param>
    /// <param name="call">The call, for the page it asks for.</param>
    /// <param name="written">Writes one item.</param>
    /// <param name="ready">Reads what the items of the page still lack, for all of them together: many share one file.</param>
    internal static void Page<T>(
        JsonObject answer,
        string member,
        IReadOnlyList<T> items,
        AssistantCall call,
        Func<T, JsonNode> written,
        Func<IReadOnlyList<T>, IReadOnlyList<T>>? ready = null)
    {
        var from = call.Arguments.Whole(Offset.Name, 0);
        var most = call.Arguments.Whole(Limit.Name, UsualLimit);
        var page = new JsonArray();
        var left = PageBudget;
        IReadOnlyList<T> chosen = [.. items.Skip(from).Take(most)];

        foreach (var item in ready is null ? chosen : ready(chosen))
        {
            call.Cancelled.ThrowIfCancellationRequested();

            var node = written(item);
            left -= AsciiJson.Readable(node).Length;

            // The first one always goes, however long: a page with nothing on it would never let anybody past it.
            if (left < 0 && page.Count > 0)
            {
                break;
            }

            page.Add(node);
        }

        answer["total"] = items.Count;
        answer["offset"] = from;
        answer[member] = page;

        // Always there, so an answer cut short is told apart from a whole one by a value and not by a missing one.
        answer["nextOffset"] = from + page.Count < items.Count ? from + page.Count : null;
    }

    /// <summary>
    /// Puts the beginning of a list into an answer, for a list nobody asks for in pages, and says how much was left
    /// out when it is not all of it.
    /// </summary>
    internal static void Head<T>(JsonObject answer, string member, IReadOnlyList<T> items, Func<T, JsonNode?> written)
    {
        var shown = new JsonArray();
        var left = PageBudget / 2;

        foreach (var item in items)
        {
            var node = written(item);
            left -= node is null ? 0 : AsciiJson.Readable(node).Length;

            if (left < 0 && shown.Count > 0)
            {
                answer[member + "NotShown"] = items.Count - shown.Count;
                break;
            }

            shown.Add(node);
        }

        answer[member] = shown;
    }

    /// <summary>Sentences that go with an answer: what could not be read, and what it does not cover.</summary>
    internal static JsonArray Sentences(IEnumerable<string> sentences) => McpProtocol.List(sentences);
}
