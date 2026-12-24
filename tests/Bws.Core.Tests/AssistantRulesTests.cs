using Bws.Core.Assistants;
using Bws.Core.Planning;
using Bws.Core.Tests.Fakes;

namespace Bws.Core.Tests;

/// <summary>
/// Which plans an assistant may offer only where a person allowed risky ones. A promise about somebody's security, so
/// every rule is asked from both sides: the plan it is about, and the closest one it is not.
/// </summary>
public sealed class AssistantRulesTests
{
    [Theory]
    [InlineData(ActionKind.Stop)]
    [InlineData(ActionKind.Start)]
    [InlineData(ActionKind.Restart)]
    [InlineData(ActionKind.Pause)]
    [InlineData(ActionKind.Resume)]
    [InlineData(ActionKind.SetStartType)]
    public void An_ordinary_change_of_an_ordinary_service_is_not_a_risky_one(ActionKind kind)
    {
        var plan = Asked(new BulkAction(kind, ["Printing"], To: StartSetting.Disabled), Step("Printing", StepOperation.Stop));

        Assert.Empty(AssistantRules.Risks(plan));
        Assert.Equal(AssistantReach.Change, AssistantRules.Needs(plan));
    }

    [Theory]
    [InlineData(ActionKind.ForceStop, AssistantRisk.EndsAProcess)]
    [InlineData(ActionKind.ForceRestart, AssistantRisk.EndsAProcess)]
    [InlineData(ActionKind.SetAccount, AssistantRisk.ChangesTheAccount)]
    [InlineData((ActionKind)999, AssistantRisk.Unknown)]
    public void Some_kinds_of_change_are_always_risky(ActionKind kind, AssistantRisk risk)
    {
        var plan = Asked(new BulkAction(kind, ["Printing"]));

        var found = Assert.Single(AssistantRules.Risks(plan));
        Assert.Equal(risk, found.Risk);
        Assert.Equal(["Printing"], found.ServiceNames);
        Assert.Equal(AssistantReach.Risky, AssistantRules.Needs(plan));
    }

    [Fact]
    public void A_kind_of_change_added_later_is_risky_until_somebody_decides_otherwise()
    {
        ActionKind[] decided =
        [
            ActionKind.Stop, ActionKind.Start, ActionKind.Restart, ActionKind.SetStartType, ActionKind.ForceStop,
            ActionKind.ForceRestart, ActionKind.SetRecovery, ActionKind.Pause, ActionKind.Resume, ActionKind.SetAccount
        ];

        Assert.Equal(decided.Order(), Enum.GetValues<ActionKind>().Order());
    }

    [Theory]
    [InlineData("WinDefend", "Stop", AssistantRisk.WeakensProtection)]
    [InlineData("windefend", "Pause", AssistantRisk.WeakensProtection)]
    [InlineData("mpssvc", "SetStartType Disabled", AssistantRisk.WeakensProtection)]
    [InlineData("EventLog", "SetStartType Manual", AssistantRisk.WeakensProtection)]
    [InlineData("EventLog", "SetRecovery", AssistantRisk.WeakensProtection)]
    [InlineData("VSS", "SetStartType Disabled", AssistantRisk.WeakensProtection)]
    [InlineData("webthreatdefusersvc_764c0", "Stop", AssistantRisk.WeakensProtection)]
    [InlineData("webthreatdefusersvc", "SetStartType Disabled", AssistantRisk.WeakensProtection)]
    [InlineData("CDPUserSvc_764c0", "Stop", null)]
    [InlineData("_WinDefend", "Stop", null)]
    [InlineData("WinDefend", "Start", null)]
    [InlineData("WinDefend", "SetStartType Automatic", null)]
    [InlineData("RpcSs", "Stop", AssistantRisk.WindowsNeedsIt)]
    [InlineData("RpcSs", "Start", null)]
    [InlineData("RemoteRegistry", "Start", AssistantRisk.OpensToOthers)]
    [InlineData("WinRM", "SetStartType Automatic", AssistantRisk.OpensToOthers)]
    [InlineData("WinRM", "SetStartType Manual", AssistantRisk.OpensToOthers)]
    [InlineData("RemoteRegistry", "Stop", null)]
    [InlineData("RemoteRegistry", "SetStartType Disabled", null)]
    public void What_a_step_does_to_a_known_service_decides(string name, string does, AssistantRisk? risk)
    {
        // The operation, and after a space the start type it writes.
        var words = does.Split(' ');
        var step = Step(name, Enum.Parse<StepOperation>(words[0]));
        var plan = Asked(
            new BulkAction(ActionKind.Stop, [name]),
            words.Length > 1 ? step with { To = Enum.Parse<StartSetting>(words[1]) } : step);

        Assert.Equal(risk is { } expected ? [expected] : [], AssistantRules.Risks(plan).Select(found => found.Risk));
    }

    [Fact]
    public void A_service_that_only_goes_down_with_the_named_one_counts_as_much_as_the_named_one()
    {
        // The firewall depends on its engine in this machine, so naming the harmless one takes the other down.
        var catalog = new FakeScmCatalog([DependencyChain.Running("Harmless", "Harmless"), DependencyChain.Running("mpssvc", "Firewall")])
            .DependedOnBy("Harmless", "mpssvc");
        var plan = new BulkPlanBuilder(catalog.ReadAll(), catalog)
            .Build(new BulkAction(ActionKind.Stop, ["Harmless"], IncludeDependents: true));

        var found = Assert.Single(AssistantRules.Risks(plan));
        Assert.Equal(AssistantRisk.WeakensProtection, found.Risk);
        Assert.Equal(["mpssvc"], found.ServiceNames);
    }

    [Fact]
    public void Recovery_is_risky_when_it_runs_a_program_or_restarts_the_computer_and_only_then()
    {
        Assert.Empty(Recovering(RecoveryParts.Actions, [RecoveryAction.RestartService, RecoveryAction.Nothing]));
        Assert.Empty(Recovering(RecoveryParts.Command, [], command: null));
        Assert.Equal([AssistantRisk.RunsAProgram], Recovering(RecoveryParts.Actions, [RecoveryAction.RunProgram]));
        Assert.Equal([AssistantRisk.RunsAProgram], Recovering(RecoveryParts.Command, [], command: "calc.exe"));
        Assert.Equal([AssistantRisk.RestartsTheComputer], Recovering(RecoveryParts.Actions, [RecoveryAction.RestartComputer]));

        // What the change does not write, it does not do.
        Assert.Empty(Recovering(RecoveryParts.ResetPeriod, [RecoveryAction.RunProgram], command: "calc.exe"));
    }

    /// <summary>An ask about the time alone, and a step that writes the actions of the service once more with it.</summary>
    [Theory]
    [InlineData(RecoveryAction.RestartComputer, AssistantRisk.RestartsTheComputer)]
    [InlineData(RecoveryAction.RunProgram, AssistantRisk.RunsAProgram)]
    [InlineData(RecoveryAction.RestartService, null)]
    public void Recovery_is_judged_by_what_is_written_and_not_only_by_what_was_asked(RecoveryAction there, AssistantRisk? risk)
    {
        var to = new RecoverySettings(new RecoveryList([], TimeSpan.FromDays(1)), OnNonCrashFailures: false);
        var asked = new RecoveryChange(RecoveryParts.ResetPeriod, to);
        var written = new RecoveryChange(
            RecoveryParts.Actions | RecoveryParts.ResetPeriod, to with { List = to.List with { Items = [new RecoveryItem(there, TimeSpan.Zero)] } });

        var risks = AssistantRules.Risks(Asked(
            new BulkAction(ActionKind.SetRecovery, ["Printing"], Recovery: asked),
            Step("Printing", StepOperation.SetRecovery) with { Recovering = new RecoveryWrite(written, null) }));

        Assert.Equal(risk is { } one ? [one] : [], risks.Select(found => found.Risk));
    }

    private static IEnumerable<AssistantRisk> Recovering(
        RecoveryParts parts, IReadOnlyList<RecoveryAction> actions, string? command = null)
    {
        var to = new RecoverySettings(
            new RecoveryList([.. actions.Select(action => new RecoveryItem(action, TimeSpan.Zero))], TimeSpan.Zero) { Command = command },
            OnNonCrashFailures: false);

        return AssistantRules
            .Risks(Asked(new BulkAction(ActionKind.SetRecovery, ["Printing"], Recovery: new RecoveryChange(parts, to))))
            .Select(found => found.Risk);
    }

    private static BulkPlan Asked(BulkAction action, params PlanStep[] steps) => new()
    {
        Action = action,
        Problems = [],
        Plans =
        [
            new OperationPlan
            {
                Action = new ServiceAction(action.Kind, action.ServiceNames[0]),
                Steps = steps,
                Warnings = [],
                Problems = []
            }
        ]
    };

    private static PlanStep Step(string name, StepOperation operation) => new(name, name, operation, StepReason.Requested);
}
