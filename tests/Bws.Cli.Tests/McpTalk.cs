using System.Text;
using System.Text.Json.Nodes;
using Bws.Cli.Mcp;

namespace Bws.Cli.Tests;

/// <summary>A server that offers two tools and a prompt of its own, so the protocol is tested without a computer behind it.</summary>
internal sealed class PretendHost : IMcpHost
{
    /// <summary>What the tool called <c>work</c> does. Echoes its arguments unless a test says otherwise.</summary>
    internal Func<JsonObject, CancellationToken, ToolAnswer> Work { get; init; } =
        (arguments, _) => ToolAnswer.Of(arguments.ToJsonString());

    public string Instructions => "Say hello first.";

    public IReadOnlyList<McpTool> Tools { get; } =
    [
        new("work", "Work", "Does what it is told.", new JsonObject { ["type"] = "object" }, ReadOnly: true),
        new("refuse", "Refuse", "Never does anything.", new JsonObject { ["type"] = "object" }, ReadOnly: false)
    ];

    public IReadOnlyList<McpPrompt> Prompts { get; } =
        [new("greet", "Greet", "Says hello to somebody.", [new McpBlank("name", "Whom to greet.", Required: true)])];

    public ToolAnswer Call(string name, JsonObject arguments, CancellationToken cancelled) =>
        name == "refuse" ? ToolAnswer.No("This one always says no.") : Work(arguments, cancelled);

    public (string? Text, string? Fault) Say(McpPrompt prompt, IReadOnlyDictionary<string, string> blanks) =>
        blanks.TryGetValue("name", out var name) ? ("Hello, " + name, null) : (null, "The name is missing.");
}

/// <summary>A clock that stands still, so how fast a test runs decides nothing.</summary>
internal sealed class StoppedClock : TimeProvider
{
    public override long GetTimestamp() => 0;
}

/// <summary>The three pipes between an app and the server it started.</summary>
internal sealed record McpPipes(Stream From, Stream To, Stream Said)
{
    /// <summary>
    /// How long the server waits for running calls once the app has closed. Far longer than in the program, because
    /// these conversations send everything at once and close, and a busy computer must not lose their answers.
    /// </summary>
    internal TimeSpan AnswersWithin { get; init; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// One whole conversation: every line goes in, the far side closes, and what came back is read.
/// </summary>
internal static class McpTalk
{
    internal const string Meta =
        "\"_meta\":{\"io.modelcontextprotocol/protocolVersion\":\"2026-07-28\",\"io.modelcontextprotocol/clientCapabilities\":{}}";

    /// <summary>A request the way the newest version writes one.</summary>
    internal static string Ask(string id, string method, string more = "") =>
        "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"method\":\"" + method + "\",\"params\":{" + Meta
        + (more.Length == 0 ? "" : "," + more) + "}}";

    internal static string Initialize(string version = "2025-11-25") =>
        "{\"jsonrpc\":\"2.0\",\"id\":\"open\",\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"" + version
        + "\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test\",\"version\":\"1\"}}}";

    internal static IReadOnlyList<JsonObject> Of(params string[] lines) => With(new PretendHost(), lines);

    internal static IReadOnlyList<JsonObject> With(IMcpHost host, params string[] lines) =>
        Bytes(host, Encoding.UTF8.GetBytes(string.Join('\n', lines) + "\n")).Answers;

    internal static (IReadOnlyList<JsonObject> Answers, string Log) Bytes(IMcpHost host, byte[] sent)
    {
        using var from = new MemoryStream(sent);
        using var to = new MemoryStream();
        using var said = new MemoryStream();

        Serve(host, new McpPipes(from, to, said));

        var answers = Encoding.UTF8.GetString(to.ToArray())
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonNode.Parse(line)!.AsObject())
            .ToList();

        return (answers, Encoding.UTF8.GetString(said.ToArray()));
    }

    internal static void Serve(IMcpHost host, McpPipes pipes, int room = 1000)
    {
        using var answers = new McpOutbox(pipes.To, room);
        using var log = new McpOutbox(pipes.Said, McpLog.Room);

        new McpServer(host, answers, new McpLog(log, () => DateTimeOffset.UnixEpoch), new StoppedClock())
        {
            AnswersWithin = pipes.AnswersWithin
        }.Serve(pipes.From);
        log.End(TimeSpan.FromSeconds(1));
    }

    internal static JsonObject To(this IReadOnlyList<JsonObject> answers, string id) =>
        Assert.Single(answers, answer => answer["id"]?.ToJsonString() == id);

    internal static int Code(this JsonObject answer) => answer["error"]!["code"]!.GetValue<int>();

    internal static string Said(this JsonObject answer) => answer["result"]!["content"]![0]!["text"]!.GetValue<string>();
}
