using System.Text.Json.Nodes;
using Bws.Core.Querying;

namespace Bws.Cli.Mcp;

/// <summary>The language of queries for an assistant: described from the language itself, and read from what was asked.</summary>
internal static class QueryAsks
{
    internal static JsonObject Language() => new()
    {
        ["how"] = Texts.Of("cli.mcp.query.how"),
        ["fields"] = new JsonArray([.. QueryFields.Names.Select(name => Field(name))]),
        ["words"] = McpProtocol.List(QueryFields.ReservedWords),
        ["examples"] = McpProtocol.List(Texts.Of("cli.mcp.query.examples").Split('\n'))
    };

    private static JsonObject Field(string name)
    {
        var field = new JsonObject { ["name"] = name };

        if (QueryFields.ValuesOf(name) is { Count: > 0 } values)
        {
            field["values"] = McpProtocol.List(values);
        }

        return field;
    }

    /// <summary>The query, or a refusal that says what is wrong with it and where the language is described.</summary>
    internal static Query Read(string? text)
    {
        var parsed = QueryParser.Parse(Askable(text));

        return parsed.IsValid
            ? parsed.Query!
            : throw new ToolRefusedException(
                string.Join(" ", parsed.Problems.Select(QueryMessages.Of)) + " " + Texts.Of("cli.mcp.query.see"));
    }

    /// <summary>
    /// The same text, unless it looks for the sign answers show in place of the person's folder. No path on the computer
    /// holds that sign, so the question would find nothing and look answered.
    /// </summary>
    internal static string? Askable(string? text) => text is not null && AssistantVeil.Marks(text)
        ? throw new ToolRefusedException(Texts.Of("cli.mcp.query.home"))
        : text;
}
