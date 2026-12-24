using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bws.Core;

/// <summary>
/// JSON written by somebody else, read whole or refused whole: the preferences file, which an account can replace
/// with anything, and a message an assistant app sends to <c>bws mcp</c>.
///
/// <para>
/// <b>A key named twice is refused</b> - backlog 591, owner's decision 2026-10-17. A node tree accepts the repeat and
/// throws ArgumentException at the first look inside the object, which took the window down at every start until that
/// day. Refused rather than read with one of the two values winning: this program never writes a key twice, so a second
/// value is somebody else's edit, and choosing either would be guessing which they meant.
/// </para>
/// <para>
/// <b>And so is an escape that is not text</b>, half of a surrogate pair. It is valid JSON, and System.Text.Json throws
/// InvalidOperationException when it makes one a string: while parsing for a key, at the first read for a value -
/// measured on .NET 10.0.15 for CodeRabbit's review of #149. So every string is read once in here rather than in
/// whichever reader asks for it first. The alternative was a guard at each of the places that read one, and the next
/// place would have been written without it.
/// </para>
/// </summary>
public static class StrictJson
{
    /// <summary>
    /// How deep a document may be nested. The parser's own default, written out so that nobody meets it by
    /// accident: nothing this program reads is deeper than a handful of levels.
    /// </summary>
    public const int Deepest = 64;

    private static readonly JsonDocumentOptions OneValueAKey = new() { AllowDuplicateProperties = false, MaxDepth = Deepest };

    /// <summary>The document as a tree, or why it is not one. A document holding only <c>null</c> reads as no tree and no fault.</summary>
    public static (JsonNode? Tree, string? Fault) Read(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        try
        {
            var tree = JsonNode.Parse(content, documentOptions: OneValueAKey);
            EveryStringDecodes(tree);

            return (tree, null);
        }
        catch (JsonException problem)
        {
            return (null, JsonTrouble.Said(problem));
        }
        catch (InvalidOperationException problem)
        {
            return (null, problem.Message);
        }
    }

    /// <summary>
    /// Makes every string value a string once, so one that is not text throws here. Keys need nothing: parsing has
    /// decoded them. Recursion is bounded by <see cref="Deepest"/>.
    /// </summary>
    private static void EveryStringDecodes(JsonNode? node)
    {
        if (node is JsonValue value && value.GetValueKind() == JsonValueKind.String)
        {
            _ = value.GetValue<string>();
        }

        IEnumerable<JsonNode?> inside = node switch
        {
            JsonObject members => members.Select(member => member.Value),
            JsonArray elements => elements,
            _ => []
        };

        foreach (var child in inside)
        {
            EveryStringDecodes(child);
        }
    }
}
