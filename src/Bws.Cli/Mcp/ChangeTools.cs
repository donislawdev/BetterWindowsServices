using System.Text.Json.Nodes;
using Bws.Core.Assistants;
using Bws.Core.Planning;

namespace Bws.Cli.Mcp;

/// <summary>
/// The tools about changes: work one out, and put one in front of the person.
///
/// <b>Neither changes anything.</b> The first one answers what a change would do. The second one opens the window with
/// the same plan, and the person presses the button there or does not.
/// </summary>
internal static class ChangeTools
{
    internal static IReadOnlyList<AssistantTool> All(AssistantWorld world) =>
    [
        new("plan_change", AssistantReach.Read, ChangeAsk.Fields, call => Planned(world, call)),
        new("propose_change", AssistantReach.Change, ChangeAsk.Fields, call => Proposed(world, call))
    ];

    private static JsonObject Planned(AssistantWorld world, AssistantCall call)
    {
        var plan = Worked(world, call);
        var needs = AssistantRules.Needs(plan);
        var answer = Described(plan);

        answer["changesNothing"] = plan.ChangesNothing;
        answer["needs"] = AssistantReachWords.Of(needs);
        answer["canBeProposed"] = !plan.ChangesNothing && call.Allowed >= needs;
        answer["risks"] = AssistantAnswer.Sentences(Risks(plan));
        answer["next"] = Texts.Of(
            plan.ChangesNothing ? "cli.mcp.plan.nothing"
            : call.Allowed >= needs ? "cli.mcp.plan.propose"
            : "cli.mcp.plan.notAllowed", AssistantReachWords.Of(needs));

        return answer;
    }

    private static JsonObject Proposed(AssistantWorld world, AssistantCall call)
    {
        var plan = Worked(world, call);

        if (plan.ChangesNothing)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.plan.nothing"));
        }

        // As it is now and not as it was when the call came: working the plan out takes a moment, and a window that is
        // open does not close again because the person has changed their mind.
        if (call.AllowedNow() < AssistantRules.Needs(plan))
        {
            throw new ToolRefusedException(string.Join(
                " ", [Texts.Of("cli.mcp.propose.risky"), .. Risks(plan), Texts.Of("cli.mcp.propose.risky.how")]));
        }

        call.Cancelled.ThrowIfCancellationRequested();
        var said = world.Window.Show(AssistantProposal.Of(plan.Action), call.Cancelled);

        if (said.Outcome is not (WindowOutcome.Shown or WindowOutcome.NotSaid))
        {
            throw new ToolRefusedException(Refusal(said, plan));
        }

        var answer = Described(plan);
        answer["onScreen"] = said.Outcome == WindowOutcome.Shown;
        answer["changed"] = false;
        answer["next"] = Texts.Of(said.Outcome == WindowOutcome.Shown ? "cli.mcp.propose.shown" : "cli.mcp.propose.notSaid");

        return answer;
    }

    private static string Refusal(WindowAnswer said, BulkPlan plan) => said.Outcome switch
    {
        WindowOutcome.AnotherWaits => Texts.Of("cli.mcp.propose.anotherWaits"),
        WindowOutcome.TooSoon => Texts.Of("cli.mcp.propose.tooSoon"),
        WindowOutcome.TooLong => Texts.Of("cli.mcp.propose.tooLong"),
        WindowOutcome.NoWindow => ByHand("cli.mcp.propose.noWindow", plan),
        WindowOutcome.NoScreen => ByHand("cli.mcp.propose.noScreen", plan),
        WindowOutcome.NotStarted => Texts.Of("cli.mcp.propose.notStarted", said.Detail ?? string.Empty),
        _ => throw new ArgumentOutOfRangeException(nameof(said), said.Outcome, "This one is not a refusal.")
    };

    /// <summary>Where no window can come up, the person can still type the same thing.</summary>
    private static string ByHand(string key, BulkPlan plan) =>
        Texts.Of(key) + " " + string.Join(Environment.NewLine, EquivalentCommand.For(plan));

    /// <summary>The plan of what was asked, worked out from how things are now. A plan with nothing in it is a refusal that says why.</summary>
    private static BulkPlan Worked(AssistantWorld world, AssistantCall call)
    {
        var action = ChangeAsk.Read(call.Arguments);
        var machine = world.Machine();
        call.Cancelled.ThrowIfCancellationRequested();

        if (action.ServiceNames.FirstOrDefault(name => !machine.Entries.Any(
                entry => string.Equals(entry.ServiceName, name, StringComparison.OrdinalIgnoreCase))) is { } unknown)
        {
            throw ServiceTools.NoSuch(machine, unknown);
        }

        var plan = world.Plans(machine).Build(action);

        return plan.IsRunnable
            ? plan
            : throw new ToolRefusedException(string.Join(" ", plan.Problems.Select(PlanText.Describe).Distinct(StringComparer.Ordinal)));
    }

    private static JsonObject Described(BulkPlan plan)
    {
        var answer = new JsonObject
        {
            [ChangeAsk.Action] = ChangeAsk.Word(plan.Action.Kind),
            [ChangeAsk.Services] = McpProtocol.List(plan.Action.ServiceNames)
        };

        AssistantAnswer.Head(answer, "steps", [.. plan.Steps], PlanJson.Step);
        answer["alsoAffected"] = McpProtocol.List(plan.Extra);
        AssistantAnswer.Head(answer, "warnings", Sentences(plan.Warnings.Select(PlanText.Describe)), one => JsonValue.Create(one));
        AssistantAnswer.Head(answer, "leftOut", Sentences(plan.Problems.Select(PlanText.Describe)), one => JsonValue.Create(one));
        AssistantAnswer.Head(answer, "commands", EquivalentCommand.For(plan), one => JsonValue.Create(one));

        return answer;
    }

    private static List<string> Sentences(IEnumerable<string> sentences) => [.. sentences.Distinct(StringComparer.Ordinal)];

    private static IEnumerable<string> Risks(BulkPlan plan) => AssistantRules.Risks(plan)
        .Select(found => Texts.Of("cli.mcp.risk." + found.Risk, string.Join(", ", found.ServiceNames)));
}
