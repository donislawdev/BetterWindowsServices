using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core;
using Bws.Core.Assistants;

namespace Bws.Cli.Mcp;

/// <summary>What an argument of a tool holds.</summary>
internal enum FieldKind
{
    Text,
    Texts,
    Whole,
    Flag
}

/// <summary>One argument of a tool. The schema an app shows and the check an answer goes through are both made of it, so they cannot disagree.</summary>
internal sealed record AssistantField(string Name, FieldKind Kind, bool Required = false)
{
    /// <summary>The only words it takes, where there is such a list.</summary>
    internal IReadOnlyList<string> Choices { get; init; } = [];

    /// <summary>The smallest and the largest number, or the shortest and the longest list.</summary>
    internal (int Least, int Most) Range { get; init; } = (0, int.MaxValue);

    /// <summary>The longest text it takes. The longest honest one is a query with a few dozen names in it.</summary>
    internal int Longest { get; init; } = 8 * 1024;

    /// <summary>Whether a person is asked to approve what stands in it, so that nothing in it may go unseen.</summary>
    internal bool Approved { get; init; }

    /// <summary>Whether it is a name, which an empty text is not. Elsewhere an empty one can mean to take something away.</summary>
    internal bool Names { get; init; }

    internal JsonObject Schema(string about)
    {
        var schema = Kind switch
        {
            FieldKind.Text => Word(),
            FieldKind.Texts => new JsonObject
            {
                ["type"] = "array", ["items"] = Word(), ["minItems"] = Range.Least, ["maxItems"] = Range.Most
            },
            FieldKind.Whole => new JsonObject { ["type"] = "integer", ["minimum"] = Range.Least, ["maximum"] = Range.Most },
            FieldKind.Flag => new JsonObject { ["type"] = "boolean" },
            _ => throw new ArgumentOutOfRangeException(nameof(about), Kind, "An argument has no other kind.")
        };

        schema["description"] = about;

        return schema;
    }

    private JsonObject Word() => Choices.Count == 0
        ? new JsonObject { ["type"] = "string" }
        : new JsonObject { ["type"] = "string", ["enum"] = McpProtocol.List(Choices) };
}

/// <summary>A tool of this server: what it takes, how far the person must have let assistants go, and what it does.</summary>
/// <param name="Name">What it is called by.</param>
/// <param name="Needs">The step a person must have allowed.</param>
/// <param name="Fields">What it takes.</param>
/// <param name="Run">The work.</param>
internal sealed record AssistantTool(
    string Name, AssistantReach Needs, IReadOnlyList<AssistantField> Fields, Func<AssistantCall, JsonObject> Run)
{
    private string Key => "cli.mcp.tool." + Name;

    internal McpTool Listed()
    {
        var properties = new JsonObject();

        foreach (var field in Fields)
        {
            properties[field.Name] = field.Schema(Texts.Of(Key + "." + field.Name));
        }

        var schema = new JsonObject { ["type"] = "object", ["properties"] = properties, ["additionalProperties"] = false };

        if (Fields.Any(field => field.Required))
        {
            schema["required"] = McpProtocol.List(Fields.Where(field => field.Required).Select(field => field.Name));
        }

        return new McpTool(Name, Texts.Of(Key + ".title"), Texts.Of(Key + ".about"), schema, ReadOnly: Needs <= AssistantReach.Read);
    }
}

/// <summary>One call.</summary>
/// <param name="Arguments">The arguments, already checked.</param>
/// <param name="Allowed">What the person allowed when the call came.</param>
/// <param name="AllowedNow">What the person allows at this moment, for a tool about to do something that stays.</param>
/// <param name="Cancelled">When to give up.</param>
internal sealed record AssistantCall(
    AssistantArguments Arguments, AssistantReach Allowed, Func<AssistantReach> AllowedNow, CancellationToken Cancelled);

/// <summary>
/// A tool cannot do what it was asked, and the message says why in words an assistant can act on. An answer rather than
/// a failure of the program, so it never reaches the log as one.
/// </summary>
internal sealed class ToolRefusedException : Exception
{
    internal ToolRefusedException(string message) : base(message)
    {
    }
}

/// <summary>
/// The arguments of a call, checked against what the tool takes. An argument the tool does not know is refused rather
/// than left out: an assistant that misspelled one would otherwise be told about something it did not ask for.
/// </summary>
internal sealed class AssistantArguments
{
    private readonly JsonObject _given;

    internal AssistantArguments(JsonObject given, IReadOnlyList<AssistantField> fields)
    {
        // A value of null says the same as leaving the argument out. Apps that fill in a form send both.
        foreach (var empty in given.Where(one => one.Value is null).Select(one => one.Key).ToList())
        {
            given.Remove(empty);
        }

        _given = given;

        foreach (var name in given.Select(one => one.Key))
        {
            if (fields.All(field => field.Name != name))
            {
                throw new ToolRefusedException(fields.Count == 0
                    ? Texts.Of("cli.mcp.argument.none", McpText.Short(name, 60))
                    : Texts.Of("cli.mcp.argument.unknown", McpText.Short(name, 60), string.Join(", ", fields.Select(field => field.Name))));
            }
        }

        foreach (var field in fields)
        {
            Check(field);
        }
    }

    internal bool Has(string name) => _given.ContainsKey(name);

    /// <summary>The arguments that were given, by name.</summary>
    internal IEnumerable<string> Names => _given.Select(one => one.Key);

    internal string? Text(string name) => _given[name]?.GetValue<string>();

    internal IReadOnlyList<string> List(string name) =>
        _given[name] is JsonArray list ? [.. list.Select(one => one!.GetValue<string>())] : [];

    internal int Whole(string name, int otherwise) => _given[name] is JsonValue value ? value.GetValue<int>() : otherwise;

    internal bool Flag(string name) => _given[name] is JsonValue value && value.GetValue<bool>();

    private void Check(AssistantField field)
    {
        if (_given[field.Name] is not { } node)
        {
            if (field.Required)
            {
                throw new ToolRefusedException(Texts.Of("cli.mcp.argument.missing", field.Name));
            }

            return;
        }

        if (Wrong(field, node) is { } wrong)
        {
            throw new ToolRefusedException(wrong);
        }
    }

    /// <summary>What is wrong with a value, or null.</summary>
    private static string? Wrong(AssistantField field, JsonNode node) => field.Kind switch
    {
        FieldKind.Text => WrongText(field, node),
        FieldKind.Texts when node is JsonArray list =>
            OutOfRange("cli.mcp.argument.listLength", field, list.Count)
            ?? list.Select(item => WrongText(field, item)).FirstOrDefault(said => said is not null),
        FieldKind.Whole when node is JsonValue number && number.TryGetValue<int>(out var whole) =>
            OutOfRange("cli.mcp.argument.range", field, whole),
        FieldKind.Flag when node.GetValueKind() is JsonValueKind.True or JsonValueKind.False => null,
        _ => OfAnotherKind(field)
    };

    private static string? OutOfRange(string key, AssistantField field, int number) =>
        number < field.Range.Least || number > field.Range.Most
            ? Texts.Of(key, field.Name, field.Range.Least, field.Range.Most, number)
            : null;

    private static string? WrongText(AssistantField field, JsonNode? node)
    {
        if (McpMessage.TextOf(node) is not { } text)
        {
            return OfAnotherKind(field);
        }

        return text.Length > field.Longest ? Texts.Of("cli.mcp.argument.tooLong", field.Name, field.Longest)
            : field.Choices.Count > 0 && !field.Choices.Contains(text, StringComparer.Ordinal)
                ? Texts.Of("cli.mcp.argument.choice", field.Name, McpText.Short(text, 60), string.Join(", ", field.Choices))
            : field.Names && string.IsNullOrWhiteSpace(text) ? Texts.Of("cli.mcp.argument.empty", field.Name)
            : field.Approved && !Printable.ShowsAllOf(text) ? Texts.Of("cli.mcp.argument.unseen", field.Name)
            : null;
    }

    private static string OfAnotherKind(AssistantField field) => Texts.Of("cli.mcp.argument.kind." + field.Kind, field.Name);
}
