using Bws.Core.Planning;
using Bws.Core.Tests.Fakes;
using static Bws.Core.Tests.Fakes.AccountRuns;

namespace Bws.Core.Tests;

/// <summary>
/// An account change asked through a selection - the road the window's form takes (backlog 555 part c, 2026-11-30):
/// the account reaches the entry's plan, and the password reaches its run beside the plan, never inside it.
/// </summary>
public sealed class BulkAccountTests
{
    /// <summary>
    /// The same steps the single plan has, and the password the run was handed is the one written. The canary half:
    /// the same selection run without a password writes nothing, so a runner that dropped the password on the way
    /// would turn the first half red.
    /// </summary>
    [Fact]
    public void A_selection_carries_the_account_to_its_plan_and_the_password_to_its_run()
    {
        var machine = Machine();
        var plan = Selection(machine, new AccountChange(User));

        Assert.Empty(plan.Problems);
        Assert.Equal(
            [StepOperation.CheckPassword, StepOperation.GrantLogonRight, StepOperation.SetAccount],
            Operations(plan.Plans.Single()));

        using (var given = AccountPassword.From(Secret))
        {
            new BulkRunner(new PlanRunner(machine, new FakeClock())).Run(
                plan, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken, password: given);
        }

        Assert.Equal(User, machine.AccountOf(Lab));
        Assert.Equal(Secret, Assert.Single(machine.AccountWrites).Password);

        var bare = Machine();
        new BulkRunner(new PlanRunner(bare, new FakeClock())).Run(
            Selection(bare, new AccountChange(User)), TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Empty(bare.AccountWrites);
    }

    /// <summary>
    /// The ask the selection was given is the ask its plan answers - a restart offered by the form becomes the
    /// restart steps of the one plan, which is what the window's "Also restart it" leans on.
    /// </summary>
    [Fact]
    public void Also_restart_it_reaches_the_plan_of_the_selection()
    {
        var plan = Selection(Machine(), new AccountChange("LocalService", Restart: true));

        Assert.Contains(StepOperation.Start, Operations(plan.Plans.Single()));
        Assert.Equal(new AccountChange("LocalService", Restart: true), plan.Action.Account);
    }

    private static BulkPlan Selection(FakeScmControl machine, AccountChange asked)
    {
        var catalog = new FakeScmCatalog([Entry]);

        return new BulkPlanBuilder(catalog.ReadAll(), catalog, accounts: machine)
            .Build(new BulkAction(ActionKind.SetAccount, [Lab], Account: asked));
    }
}
