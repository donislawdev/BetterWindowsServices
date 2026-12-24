using System.Text.Json.Nodes;

namespace Bws.Cli.Mcp;

/// <summary>What a server offers, with nothing in it about how the messages travel.</summary>
internal interface IMcpHost
{
    /// <summary>What an assistant should know before it picks a tool.</summary>
    string Instructions { get; }

    /// <summary>Every tool, always the same ones in the same order, whatever the person allows. What is allowed is asked at each call.</summary>
    IReadOnlyList<McpTool> Tools { get; }

    /// <summary>The ready conversations an app offers its person by name.</summary>
    IReadOnlyList<McpPrompt> Prompts { get; }

    /// <summary>Runs one tool. Called on a thread of its own, several at a time.</summary>
    ToolAnswer Call(string name, JsonObject arguments, CancellationToken cancelled);

    /// <summary>The text of a ready conversation, or null and what is wrong with the blanks.</summary>
    (string? Text, string? Fault) Say(McpPrompt prompt, IReadOnlyDictionary<string, string> blanks);
}

/// <summary>What a tool came to.</summary>
/// <param name="Text">The answer, or why there is none, in words the assistant can act on.</param>
/// <param name="Refused">Whether it is the second.</param>
internal sealed record ToolAnswer(string Text, bool Refused)
{
    internal static ToolAnswer Of(string text) => new(text, Refused: false);

    internal static ToolAnswer No(string why) => new(why, Refused: true);
}

/// <summary>A tool as <c>tools/list</c> describes it.</summary>
/// <param name="Name">What it is called by. A public contract, like a field of <c>--json</c>.</param>
/// <param name="Title">What a person sees in the app.</param>
/// <param name="Description">What the assistant reads to decide whether to use it.</param>
/// <param name="Input">The JSON Schema of its arguments.</param>
/// <param name="ReadOnly">Whether it leaves the computer as it was.</param>
internal sealed record McpTool(string Name, string Title, string Description, JsonObject Input, bool ReadOnly)
{
    internal JsonObject Listed() => new()
    {
        ["name"] = Name,
        ["title"] = Title,
        ["description"] = Description,
        ["inputSchema"] = Input.DeepClone(),
        ["annotations"] = new JsonObject
        {
            ["title"] = Title,
            ["readOnlyHint"] = ReadOnly,

            // Nothing a tool here does by itself destroys anything: a change waits in a window for a person, and a new
            // snapshot never lands on an old one.
            ["destructiveHint"] = false,
            ["idempotentHint"] = ReadOnly,
            ["openWorldHint"] = false
        }
    };
}

/// <summary>A blank in a ready conversation.</summary>
internal sealed record McpBlank(string Name, string Description, bool Required);

/// <summary>A ready conversation, as <c>prompts/list</c> describes it.</summary>
internal sealed record McpPrompt(string Name, string Title, string Description, IReadOnlyList<McpBlank> Blanks)
{
    internal JsonObject Listed() => new()
    {
        ["name"] = Name,
        ["title"] = Title,
        ["description"] = Description,
        ["arguments"] = new JsonArray([.. Blanks.Select(blank => new JsonObject
        {
            ["name"] = blank.Name,
            ["description"] = blank.Description,
            ["required"] = blank.Required
        })])
    };
}
