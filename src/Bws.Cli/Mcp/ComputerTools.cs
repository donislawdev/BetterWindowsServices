using System.Text.Json.Nodes;
using Bws.Core.Assistants;
using Bws.Core.History;
using Bws.Core.Tools;

namespace Bws.Cli.Mcp;

/// <summary>The tools about the computer as a whole: what is allowed, who changed what, which drivers are in the way, and the ready fixes.</summary>
internal static class ComputerTools
{
    internal static IReadOnlyList<AssistantTool> All(AssistantWorld world) =>
    [
        // The one tool that answers while nothing is allowed, because it says how to allow something. It tells nothing
        // about the computer.
        new("get_status", AssistantReach.Off, [], call => Status(world, call)),
        new(
            "change_history",
            AssistantReach.Read,
            [
                new AssistantField("name", FieldKind.Text),
                new AssistantField("since", FieldKind.Text),
                AssistantAnswer.Offset,
                AssistantAnswer.Limit
            ],
            call => Changes(world, call)),
        new(
            "check_memory_integrity",
            AssistantReach.Read,
            [AssistantAnswer.Offset, AssistantAnswer.Limit],
            call => Drivers(world, call)),
        new("list_quick_fixes", AssistantReach.Read, [], _ => Fixes())
    ];

    private static JsonObject Status(AssistantWorld world, AssistantCall call)
    {
        var access = world.Access();
        var answer = new JsonObject
        {
            ["program"] = "Better Windows Services",
            ["version"] = Release.Number,
            ["allowed"] = AssistantReachWords.Of(call.Allowed),
            ["means"] = Texts.Of("cli.mcp.reach." + AssistantReachWords.Of(call.Allowed)),
            ["change"] = Texts.Of("cli.mcp.reach.change.how")
        };

        if (access.Fault is { } fault)
        {
            answer["fault"] = Texts.Of("cli.mcp.reach.fault", fault);
        }

        if (call.Allowed > AssistantReach.Off)
        {
            answer["administrator"] = world.Elevated;
            answer["snapshotFolder"] = world.Snapshots.Length == 0 ? null : world.Snapshots;
            answer["planWaits"] = world.Window.Waits;

            if (!world.Elevated)
            {
                answer["notes"] = AssistantAnswer.Sentences([Texts.Of("cli.mcp.note.rights.whole")]);
            }
        }

        return answer;
    }

    private static JsonObject Changes(AssistantWorld world, AssistantCall call)
    {
        var name = call.Arguments.Text("name");
        DateTimeOffset? since = null;

        if (call.Arguments.Text("since") is { } typed)
        {
            since = HistoryPeriod.Since(typed, world.Clock.Now)
                ?? throw new ToolRefusedException(Texts.Of("cli.history.badSince", typed));
        }

        var history = world.History.Read();
        call.Cancelled.ThrowIfCancellationRequested();

        if (name is not null && history.Of(name).Count == 0)
        {
            var machine = world.Machine();

            if (!machine.Entries.Any(entry => string.Equals(entry.ServiceName, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw ServiceTools.NoSuch(machine, name);
            }
        }

        var asked = since is { } from ? history.Since(from) : history;
        var shown = name is null ? asked.Changes : asked.Of(name);
        var groups = ChangeGroup.Of(shown);

        var answer = JsonNode.Parse(HistoryJson.Render(history.Log, []))!.AsObject();
        answer.Remove("changes");
        AssistantAnswer.Page(answer, "changes", groups, call, Written);
        answer["notes"] = AssistantAnswer.Sentences(HistoryText.Admissions(asked, shown, name, since));

        return answer;
    }

    /// <summary>One change with the fields of <c>bws history --json</c>, and how often it happened when it was more than once.</summary>
    private static JsonNode Written(ChangeGroup group)
    {
        var change = HistoryJson.One(group.Latest);

        if (group.Times > 1)
        {
            change["times"] = group.Times;
            change["first"] = group.First;
        }

        return change;
    }

    private static JsonObject Drivers(AssistantWorld world, AssistantCall call)
    {
        var report = world.Machine().CheckDrivers(world.MemoryIntegrity);
        call.Cancelled.ThrowIfCancellationRequested();

        // The drivers nothing is wrong with are counted and not listed: there are hundreds and none is a question.
        var answer = JsonNode.Parse(MemoryIntegrityJson.Render(report))!.AsObject();
        var troubled = answer["drivers"]!.AsArray()
            .Where(driver => McpMessage.TextOf(driver!["finding"]) != nameof(DriverFinding.NoProblemFound))
            .ToList();
        answer.Remove("drivers");
        AssistantAnswer.Page(answer, "drivers", troubled, call, driver => driver!.DeepClone());
        answer["verdict"] = Texts.Said(Core.Sentences.MemoryIntegritySentences.Verdict(report));
        answer["notes"] = AssistantAnswer.Sentences(MemoryIntegrityText.Admissions(report));

        return answer;
    }

    private static JsonObject Fixes() => new()
    {
        ["fixes"] = new JsonArray([.. QuickFixes.All.Select(fix => new JsonObject
        {
            ["name"] = fix.Name,
            ["helpsWhen"] = ToolText.Said(fix),
            ["plan"] = new JsonObject
            {
                ["action"] = ChangeAsk.Word(fix.Ask.Kind),
                ["services"] = new JsonArray(fix.ServiceName),
                ["withDependents"] = fix.Ask.IncludeDependents
            },
            ["command"] = fix.Typed
        })]),
        ["how"] = Texts.Of("cli.mcp.fixes.how")
    };
}
