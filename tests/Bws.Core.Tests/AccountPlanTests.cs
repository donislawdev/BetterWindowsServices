using Bws.Core.Planning;
using Bws.Core.Tests.Fakes;

using static Bws.Core.Tests.Fakes.AccountRuns;

namespace Bws.Core.Tests;

/// <summary>
/// The plan of an account change - spec C6, backlog 555 part (c), the owner's decisions of 2026-11-25 - against what the
/// throwaway machine answered that day (tools/vm-service/account-probe.ps1): which steps, which refusals, which sentences.
/// AccountRunTests carries the plans out.
/// </summary>
public sealed class AccountPlanTests
{
    [Fact]
    public void A_user_is_planned_as_a_password_try_then_the_right_then_the_write()
    {
        var plan = Plan(Machine(), new AccountChange(User));

        Assert.Empty(plan.Problems);
        Assert.Equal([StepOperation.CheckPassword, StepOperation.GrantLogonRight, StepOperation.SetAccount], Operations(plan));

        var write = plan.Steps[^1].Account!;

        Assert.Equal(User, write.Account.Name);
        Assert.Equal(UserSid, write.Account.Sid);
        Assert.Equal("LocalSystem", write.From);
        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.RunsAsOldUntilRestart);
        Assert.Equal($"bws account {Lab} \"{User}\"", EquivalentCommand.For(plan.Action));
    }

    [Theory]
    [InlineData("BwsLabAcct", PlanProblemKind.AccountWithoutDomain)]
    [InlineData("BwsLabAcct@HOST", PlanProblemKind.AccountAsUpn)]
    [InlineData(@"NT SERVICE\Spooler", PlanProblemKind.VirtualAccountOfAnother)]
    [InlineData(@".\Nobody", PlanProblemKind.AccountNotFound)]
    [InlineData(@"BUILTIN\Users", PlanProblemKind.NotAnAccount)]
    public void A_spelling_or_an_account_the_manager_would_refuse_or_fail_on_is_refused_naming_it(string typed, PlanProblemKind why)
    {
        var machine = Machine().WithAccount(@"BUILTIN\Users", "S-1-5-32-545", FakeScmControl.Alias);
        var plan = Plan(machine, new AccountChange(typed));

        Assert.Empty(plan.Steps);

        var problem = Assert.Single(plan.Problems);

        Assert.Equal(why, problem.Kind);
        Assert.Equal(typed, Assert.Single(problem.Related));
    }

    [Fact]
    public void A_name_that_cannot_be_looked_up_is_refused_with_the_systems_own_number()
    {
        var plan = Plan(Machine().WithUnresolvable(@"CONTOSO\svc", 1789), new AccountChange(@"CONTOSO\svc"));
        var problem = Assert.Single(plan.Problems);

        Assert.Equal(PlanProblemKind.AccountUnresolvable, problem.Kind);
        Assert.Equal(1789, problem.ErrorCode);
    }

    [Theory]
    [InlineData("localservice", @"NT AUTHORITY\LocalService", AccountKind.LocalService)]
    [InlineData("NetworkService", @"NT AUTHORITY\NetworkService", AccountKind.NetworkService)]
    [InlineData(@"NT AUTHORITY\Local Service", @"NT AUTHORITY\Local Service", AccountKind.LocalService)]
    public void A_built_in_account_is_one_write_with_its_documented_or_typed_spelling(string typed, string written, AccountKind kind)
    {
        var machine = Machine();
        var plan = Plan(machine, new AccountChange(typed));
        var write = Assert.Single(plan.Steps).Account!.Account;

        Assert.Equal(written, write.Name);
        Assert.Equal(kind, write.Kind);

        Assert.True(Run(machine, plan, password: null).Completed);
        Assert.Null(Assert.Single(machine.AccountWrites).Password);
    }

    [Fact]
    public void The_entrys_own_virtual_account_is_one_write_without_a_password()
    {
        var machine = Machine().WithAccount($@"NT SERVICE\{Lab}", "S-1-5-80-11-22-33-44-55", FakeScmControl.WellKnownGroup);
        var write = Assert.Single(Plan(machine, new AccountChange($@"NT SERVICE\{Lab}")).Steps).Account!.Account;

        Assert.Equal(AccountKind.Virtual, write.Kind);
    }

    [Fact]
    public void A_managed_account_of_a_domain_is_granted_the_right_and_written_without_a_password()
    {
        var machine = Machine().WithAccount(@"CONTOSO\gmsa$", "S-1-5-21-9-9-9-1500");
        var plan = Plan(machine, new AccountChange(@"CONTOSO\gmsa$"));

        Assert.Equal([StepOperation.GrantLogonRight, StepOperation.SetAccount], Operations(plan));
        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.DomainPolicyMayReplace);
        Assert.True(Run(machine, plan, password: null).Completed);
    }

    [Fact]
    public void The_same_account_is_already_there_and_the_same_user_changes_only_its_password()
    {
        var builtIn = Machine().RunningAs(Lab, @"NT AUTHORITY\LocalService");

        Assert.Equal(PlanWarningKind.AlreadyThere, Plan(builtIn, new AccountChange("LocalService")).Warnings[0].Kind);

        var user = Machine().RunningAs(Lab, User).Holding(UserSid, LogonRights.Service);
        var plan = Plan(user, new AccountChange(User));

        Assert.Equal(PlanWarningKind.PasswordOnly, plan.Warnings[0].Kind);
        Assert.Empty(Run(user, plan, Secret).Reversal);
    }

    [Fact]
    public void The_interactive_flag_goes_in_the_same_write_and_the_plan_says_so()
    {
        var machine = Machine().RunningAs(Lab, "LocalSystem", interactive: true);
        var plan = Plan(machine, new AccountChange("LocalService"));

        Assert.True(Assert.Single(plan.Steps).Account!.DropsInteractive);
        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.InteractiveDropped);
        Assert.True(Run(machine, plan, password: null).Completed);

        // THE CANARY: the same write without the drop meets the manager's 87, so the fake holds the rule this test is about.
        // Carrying nothing read for the preview, because a step that read the flag and kept it is refused before the
        // write, as a flag that changed since - which the second run shows.
        var again = Machine().RunningAs(Lab, "LocalSystem", interactive: true);
        var kept = plan with { Steps = [plan.Steps[0] with { Account = plan.Steps[0].Account! with { DropsInteractive = false, From = null } }] };

        Assert.Equal(87, Assert.Single(Run(again, kept, password: null).Results).ErrorCode);

        var read = plan with { Steps = [plan.Steps[0] with { Account = plan.Steps[0].Account! with { DropsInteractive = false } }] };

        Assert.Equal(0, Assert.Single(Run(again, read, password: null).Results).ErrorCode);
        Assert.Single(again.AccountWrites);
    }

    [Fact]
    public void A_denial_held_directly_is_said_and_left_alone()
    {
        var plan = Plan(Machine().Holding(UserSid, LogonRights.DenyService), new AccountChange(User));

        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightDenied);
    }

    [Fact]
    public void The_entries_living_in_the_same_process_are_named()
    {
        var neighbour = Entry with { ServiceName = "BwsLabShareB", DisplayName = "Neighbour" };
        var plan = Plan(Machine(), new AccountChange("LocalService"), [Entry, neighbour]);

        Assert.Equal(["BwsLabShareB"], Assert.Single(plan.Warnings, warning => warning.Kind == PlanWarningKind.NeighboursKeepOldAccount).Related);
    }

    [Fact]
    public void An_old_account_with_a_password_is_said_to_be_asked_for_on_the_way_back()
    {
        var plan = Plan(Machine().RunningAs(Lab, Other), new AccountChange("LocalService"));

        Assert.Equal([Other], Assert.Single(plan.Warnings, warning => warning.Kind == PlanWarningKind.WayBackAsksPassword).Related);
    }

    [Fact]
    public void A_restart_rides_after_the_write_and_a_stopped_entry_is_not_restarted()
    {
        var plan = Plan(Machine(), new AccountChange("LocalService", Restart: true));

        Assert.Equal([StepOperation.SetAccount, StepOperation.Stop, StepOperation.Start], Operations(plan));
        Assert.DoesNotContain(plan.Warnings, warning => warning.Kind == PlanWarningKind.RunsAsOldUntilRestart);
        Assert.Equal($"bws account {Lab} LocalService --restart", EquivalentCommand.For(plan.Action));

        var stopped = Plan(Machine(), new AccountChange("LocalService", Restart: true), [Entry with { Status = EntryStatus.Stopped }]);

        Assert.Equal([StepOperation.SetAccount], Operations(stopped));
        Assert.Contains(stopped.Warnings, warning => warning.Kind == PlanWarningKind.NothingToRestart);
    }

    [Fact]
    public void The_right_stays_with_an_account_another_service_runs_as()
    {
        var machine = Machine().RunningAs(Lab, User).RunningAs("Neighbour", User).Holding(UserSid, LogonRights.Service);
        var plan = Plan(machine, new AccountChange("LocalSystem", RemoveLogonRightFrom: User));

        Assert.Equal([StepOperation.SetAccount], Operations(plan));
        Assert.Equal([User, "Neighbour"], Assert.Single(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightKept).Related);
    }

    [Fact]
    public void The_right_is_never_taken_from_a_built_in_account()
    {
        var problem = Assert.Single(Plan(Machine(), new AccountChange("LocalSystem", RemoveLogonRightFrom: "LocalService")).Problems);

        Assert.Equal(PlanProblemKind.LogonRightNotRemovable, problem.Kind);
    }

    /// <summary>
    /// A right taken from the account the entry leaves comes back with the entry. Taken from any other account nothing
    /// gives it back, and the plan says so before it runs.
    /// </summary>
    [Fact]
    public void A_right_taken_from_an_account_the_entry_does_not_leave_is_said_to_have_no_way_back()
    {
        var leaving = Plan(Machine().RunningAs(Lab, User).Holding(UserSid, LogonRights.Service), new AccountChange("LocalSystem", RemoveLogonRightFrom: User));
        var other = Plan(Machine().Holding(OtherSid, LogonRights.Service), new AccountChange("LocalService", RemoveLogonRightFrom: Other));

        Assert.Equal([StepOperation.SetAccount, StepOperation.RemoveLogonRight], Operations(leaving));
        Assert.DoesNotContain(leaving.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightNoWayBack);
        Assert.Equal([StepOperation.SetAccount, StepOperation.RemoveLogonRight], Operations(other));
        Assert.Equal([Other], Assert.Single(other.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightNoWayBack).Related);
    }

    /// <summary>
    /// What the entry runs as now unread is a refusal with the system's number - there would be no way back to name, and
    /// no account for the run to compare before it writes. The listing's account is not taken instead: the interactive
    /// flag is not in it.
    /// </summary>
    [Fact]
    public void An_entry_whose_account_cannot_be_read_now_is_refused()
    {
        var plan = Plan(Machine().LogonUnreadable(Lab, 5), new AccountChange("LocalService"));
        var problem = Assert.Single(plan.Problems);

        Assert.Empty(plan.Steps);
        Assert.Equal((PlanProblemKind.AccountUnread, 5), (problem.Kind, problem.ErrorCode));
    }

    [Fact]
    public void A_per_user_entry_is_refused()
    {
        var plan = Plan(Machine(), new AccountChange("LocalService"), [Entry with { PerUserRole = PerUserRole.Template }]);

        Assert.Equal(PlanProblemKind.PerUserAccount, Assert.Single(plan.Problems).Kind);
    }
}
