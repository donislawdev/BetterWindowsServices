using Bws.Core.Planning;
using Bws.Core.Tests.Fakes;

using static Bws.Core.Tests.Fakes.AccountRuns;

namespace Bws.Core.Tests;

/// <summary>
/// An account change carried out - the password tried once, the right granted or found, the account written, the way
/// back, and the right taken back only when nobody needs it. Backlog 555 part (c), the owner's decisions of 2026-11-25,
/// against what the throwaway machine answered that day. AccountPlanTests holds the plans themselves.
/// </summary>
public sealed class AccountRunTests
{
    [Fact]
    public void The_right_password_grants_the_right_writes_the_account_and_the_way_back_takes_the_right_back()
    {
        var machine = Machine();
        var run = Run(machine, Plan(machine, new AccountChange(User)), Secret);

        Assert.True(run.Completed);
        Assert.True(machine.Holds(UserSid, LogonRights.Service));
        Assert.Equal(User, machine.AccountOf(Lab));
        Assert.Equal(Secret, Assert.Single(machine.AccountWrites).Password);
        Assert.Equal($"bws account {Lab} LocalSystem --remove-logon-right \"{User}\"", EquivalentCommand.For(Assert.Single(run.Reversal)));
    }

    [Fact]
    public void A_wrong_password_is_tried_once_and_changes_nothing()
    {
        var machine = Machine();
        var run = Run(machine, Plan(machine, new AccountChange(User)), "wrong");

        Assert.Equal(1326, run.Results[0].ErrorCode);
        Assert.All(run.Results.Skip(1), result => Assert.Equal(SkipReason.EarlierStepFailed, result.SkippedBecause));
        Assert.Single(machine.PasswordTries);
        Assert.Empty(machine.RightWrites);
        Assert.Empty(machine.AccountWrites);
        Assert.Empty(run.Reversal);
    }

    [Fact]
    public void An_account_that_may_not_log_on_over_the_network_has_a_password_that_works()
    {
        // 1385 comes only once the name and the password have matched - the logon type is checked after them.
        var machine = Machine();
        machine.PasswordAnswer = 1385;

        Assert.True(Run(machine, Plan(machine, new AccountChange(User)), "anything").Completed);
    }

    [Fact]
    public void No_password_tries_nothing_and_writes_nothing()
    {
        var machine = Machine();
        var run = Run(machine, Plan(machine, new AccountChange(User)), password: null);

        Assert.Equal(StepOutcome.Failed, run.Results[0].Outcome);
        Assert.Empty(machine.PasswordTries);
        Assert.Empty(machine.AccountWrites);
    }

    [Fact]
    public void A_right_already_held_is_said_found_and_left_out_of_the_way_back()
    {
        var machine = Machine().Holding(UserSid, LogonRights.Service);
        var plan = Plan(machine, new AccountChange(User));

        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightHeld);

        var run = Run(machine, plan, Secret);

        Assert.Equal(SkipReason.AlreadyThere, run.Results[1].SkippedBecause);
        Assert.Empty(machine.RightWrites);
        Assert.Equal($"bws account {Lab} LocalSystem", EquivalentCommand.For(Assert.Single(run.Reversal)));
    }

    [Fact]
    public void A_right_granted_and_an_account_not_written_still_names_the_line_that_takes_the_right_back()
    {
        var machine = Machine();
        machine.AccountWriteRefusedWith = 5;

        var run = Run(machine, Plan(machine, new AccountChange(User)), Secret);

        Assert.Equal(StepOutcome.Succeeded, run.Results[1].Outcome);
        Assert.Equal(StepOutcome.Failed, run.Results[2].Outcome);
        Assert.Equal($"bws account {Lab} LocalSystem --remove-logon-right \"{User}\"", EquivalentCommand.For(Assert.Single(run.Reversal)));
    }

    [Fact]
    public void Rights_that_cannot_be_read_are_said_and_the_run_grants_all_the_same()
    {
        var machine = Machine();
        machine.RightsUnreadableWith = 5;

        var plan = Plan(machine, new AccountChange(User));

        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightUnreadable);
        Assert.True(Run(machine, plan, Secret).Completed);
        Assert.Equal([(UserSid, true)], machine.RightWrites);
    }

    [Fact]
    public void The_way_back_line_puts_the_account_back_and_takes_the_right_back()
    {
        var machine = Machine();
        var forward = Run(machine, Plan(machine, new AccountChange(User)), Secret);
        var line = Assert.Single(forward.Reversal).Account!;

        var back = Plan(machine, line, [Entry with { Account = Reading<string>.Present(User) }]);

        Assert.Equal([StepOperation.SetAccount, StepOperation.RemoveLogonRight], Operations(back));
        Assert.True(Run(machine, back, password: null).Completed);
        Assert.Equal("LocalSystem", machine.AccountOf(Lab));
        Assert.False(machine.Holds(UserSid, LogonRights.Service));
    }

    [Fact]
    public void The_run_asks_again_and_keeps_the_right_when_a_service_was_set_to_the_account_since()
    {
        var machine = Machine().RunningAs(Lab, User).Holding(UserSid, LogonRights.Service);
        var plan = Plan(machine, new AccountChange("LocalSystem", RemoveLogonRightFrom: User));

        machine.RunningAs("Newcomer", User);

        var run = Run(machine, plan, password: null);

        Assert.Equal(StepOutcome.Failed, run.Results[^1].Outcome);
        Assert.True(machine.Holds(UserSid, LogonRights.Service));
        Assert.StartsWith("Newcomer", run.Results[^1].Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Who_runs_as_the_account_unreadable_is_said_and_the_run_keeps_the_right()
    {
        var machine = Machine().RunningAs(Lab, User).Holding(UserSid, LogonRights.Service);
        machine.UsersUnreadableWith = 5;

        var plan = Plan(machine, new AccountChange("LocalSystem", RemoveLogonRightFrom: User));

        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightUseUnreadable);
        Assert.Equal(StepOutcome.Failed, Run(machine, plan, password: null).Results[^1].Outcome);
        Assert.True(machine.Holds(UserSid, LogonRights.Service));
    }

    [Fact]
    public void Stop_pressed_while_the_right_is_read_grants_nothing_and_writes_nothing()
    {
        using var interruption = new CancellationTokenSource();
        var machine = Machine();
        var plan = Plan(machine, new AccountChange(User));

        using var password = AccountPassword.From(Secret);
        var run = new PlanRunner(new Interrupting(machine, interruption, Interrupting.Moment.WhileReadingLogonRight), new FakeClock())
            .Run(plan, TimeSpan.FromSeconds(5), interruption.Token, password: password);

        Assert.Equal(SkipReason.Cancelled, run.Results[1].SkippedBecause);
        Assert.Empty(machine.RightWrites);
        Assert.Empty(machine.AccountWrites);
    }

    [Fact]
    public void A_password_is_wiped_when_it_is_let_go()
    {
        var password = AccountPassword.From("abc");

        Assert.True(password.Holds("abc"));

        password.Dispose();

        Assert.True(password.IsWiped);
        Assert.Throws<ObjectDisposedException>(() => password.Holds("abc"));
    }
}
