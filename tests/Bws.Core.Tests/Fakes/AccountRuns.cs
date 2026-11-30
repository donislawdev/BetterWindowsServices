using Bws.Core.Planning;

namespace Bws.Core.Tests.Fakes;

/// <summary>
/// The machine, the entry and the two helpers both account test classes use - an own-process service running as
/// LocalSystem, two ordinary accounts with passwords that work, and a plan and a run against the same fake machine.
/// Since 2026-11-30 (backlog 555 part c), the measured answers of 2026-11-25 as the fake's defaults.
/// </summary>
internal static class AccountRuns
{
    internal const string Lab = "BwsLab";
    internal const string User = @".\BwsLabAcct";
    internal const string UserSid = "S-1-5-21-1000-2000-3000-1001";
    internal const string Other = @".\BwsLabAcct2";
    internal const string OtherSid = "S-1-5-21-1000-2000-3000-1002";
    internal const string Secret = "right-one";

    internal static readonly ScmEntry Entry = Entries.Any with
    {
        ServiceName = Lab,
        DisplayName = "Bws lab",
        Status = EntryStatus.Running,
        EntryType = EntryType.OwnProcess,
        ProcessId = Reading<int>.Present(4321),
        Account = Reading<string>.Present("LocalSystem")
    };

    internal static FakeScmControl Machine() => new FakeScmControl()
        .At(Lab, EntryStatus.Running)
        .WithAccount(User, UserSid).WithPassword(User, Secret)
        .WithAccount(Other, OtherSid).WithPassword(Other, "other-one")
        .RunningAs(Lab, "LocalSystem");

    internal static OperationPlan Plan(FakeScmControl machine, AccountChange asked, IReadOnlyList<ScmEntry>? entries = null)
    {
        var catalog = new FakeScmCatalog(entries ?? [Entry]);

        return new PlanBuilder(catalog.ReadAll(), catalog, accounts: machine)
            .Build(new ServiceAction(ActionKind.SetAccount, Lab, Account: asked));
    }

    internal static PlanRun Run(FakeScmControl machine, OperationPlan plan, string? password)
    {
        using var given = password is null ? null : AccountPassword.From(password);

        return new PlanRunner(machine, new FakeClock()).Run(
            plan, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken, password: given);
    }

    internal static List<StepOperation> Operations(OperationPlan plan) => [.. plan.Steps.Select(step => step.Operation)];
}
