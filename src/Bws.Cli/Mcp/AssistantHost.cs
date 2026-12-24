using System.Text.Json.Nodes;
using Bws.Core.Assistants;

namespace Bws.Cli.Mcp;

/// <summary>
/// What this program offers an assistant: the tools, the ready conversations, and the one gate every call goes through.
///
/// <b>What the person allows is read at every call and again before the answer leaves</b>, so turning it down works at
/// once, on a connection that is open and on a question that is being answered. A refusal is an answer too: the one
/// about a name nothing carries offers the names that are there.
/// </summary>
internal sealed class AssistantHost : IMcpHost
{
    private readonly AssistantWorld _world;
    private readonly Dictionary<string, AssistantTool> _tools;

    internal AssistantHost(AssistantWorld world)
    {
        _world = world;

        IReadOnlyList<AssistantTool> all =
        [
            .. ComputerTools.All(world), .. ServiceTools.All(world), .. SnapshotTools.All(world), .. ChangeTools.All(world)
        ];

        _tools = all.ToDictionary(tool => tool.Name, StringComparer.Ordinal);
        Tools = [.. all.Select(tool => tool.Listed())];
    }

    public string Instructions => Texts.Of("cli.mcp.instructions");

    public IReadOnlyList<McpTool> Tools { get; }

    /// <summary>How far each tool needs the person to have let assistants go.</summary>
    internal IReadOnlyDictionary<string, AssistantReach> Needs =>
        _tools.ToDictionary(tool => tool.Key, tool => tool.Value.Needs, StringComparer.Ordinal);

    public IReadOnlyList<McpPrompt> Prompts { get; } =
    [
        Prompt("why_not_working", "service"),
        Prompt("what_changed"),
        Prompt("after_an_update"),
        Prompt("what_if_stopped", "service")
    ];

    public ToolAnswer Call(string name, JsonObject arguments, CancellationToken cancelled)
    {
        var tool = _tools[name];

        try
        {
            var allowed = Allowed(tool);
            var answer = Answered(tool, arguments, allowed, cancelled);

            return Allowed(tool) >= allowed ? answer : ToolAnswer.No(Texts.Of("cli.mcp.reach.wentDown"));
        }
        catch (ToolRefusedException refused)
        {
            return ToolAnswer.No(_world.Veil.Over(refused.Message));
        }
    }

    /// <summary>What the tool says, or why it would not.</summary>
    private ToolAnswer Answered(AssistantTool tool, JsonObject arguments, AssistantReach allowed, CancellationToken cancelled)
    {
        try
        {
            var answer = tool.Run(new AssistantCall(
                new AssistantArguments(arguments, tool.Fields), allowed, () => _world.Access().Reach, cancelled));
            var text = AsciiJson.Readable(_world.Veil.Over(answer)!);

            return text.Length <= AssistantAnswer.Longest
                ? ToolAnswer.Of(text)
                : ToolAnswer.No(Texts.Of("cli.mcp.answer.tooLong", text.Length, AssistantAnswer.Longest));
        }
        catch (ToolRefusedException refused)
        {
            return ToolAnswer.No(_world.Veil.Over(refused.Message));
        }
    }

    public (string? Text, string? Fault) Say(McpPrompt prompt, IReadOnlyDictionary<string, string> blanks)
    {
        if (blanks.Keys.FirstOrDefault(name => prompt.Blanks.All(blank => blank.Name != name)) is { } unknown)
        {
            return (null, Texts.Of("cli.mcp.prompt.unknownBlank", McpText.Short(unknown, 60)));
        }

        var filled = new List<object>();

        foreach (var blank in prompt.Blanks)
        {
            if (!blanks.TryGetValue(blank.Name, out var value) || string.IsNullOrWhiteSpace(value))
            {
                return (null, Texts.Of("cli.mcp.prompt.missingBlank", blank.Name));
            }

            filled.Add(McpText.Short(value.Trim(), 256));
        }

        return (Texts.Of("cli.mcp.prompt." + prompt.Name + ".text", [.. filled]), null);
    }

    /// <summary>How far the person lets assistants go right now, or the refusal when it is not far enough for this tool.</summary>
    private AssistantReach Allowed(AssistantTool tool)
    {
        var access = _world.Access();

        if (access.Reach >= tool.Needs)
        {
            return access.Reach;
        }

        throw new ToolRefusedException(access switch
        {
            { Fault: { } fault } => Texts.Of("cli.mcp.reach.fault", fault) + " " + Texts.Of("cli.mcp.reach.change.how"),
            { Reach: AssistantReach.Off } => Texts.Of("cli.mcp.reach.off") + " " + Texts.Of("cli.mcp.reach.change.how"),
            _ => Texts.Of("cli.mcp.reach.notFarEnough", AssistantReachWords.Of(access.Reach), AssistantReachWords.Of(tool.Needs))
                + " " + Texts.Of("cli.mcp.reach.change.how")
        });
    }

    private static McpPrompt Prompt(string name, params string[] blanks) => new(
        name,
        Texts.Of("cli.mcp.prompt." + name + ".title"),
        Texts.Of("cli.mcp.prompt." + name + ".about"),
        [.. blanks.Select(blank => new McpBlank(blank, Texts.Of("cli.mcp.prompt." + name + "." + blank), Required: true))]);
}
