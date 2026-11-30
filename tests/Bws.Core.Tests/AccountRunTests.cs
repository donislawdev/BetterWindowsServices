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

    /// <summary>
    /// The try stands before the restart's stop, and a wrong password holds the stop too: a running service is never
    /// taken down for a change that is not going to happen.
    /// </summary>
    [Fact]
    public void A_wrong_password_with_a_restart_asked_stops_nothing()
    {
        var machine = Machine();
        var plan = Plan(machine, new AccountChange(User, Restart: true));
        var run = Run(machine, plan, "wrong");

        Assert.Equal(
            [StepOperation.CheckPassword, StepOperation.GrantLogonRight, StepOperation.SetAccount, StepOperation.Stop, StepOperation.Start],
            Operations(plan));
        Assert.Equal(1326, run.Results[0].ErrorCode);
        Assert.All(run.Results.Skip(1), result => Assert.NotNull(result.SkippedBecause));
        Assert.Empty(machine.Requested);
        Assert.Empty(machine.AccountWrites);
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

    /// <summary>
    /// Rights that cannot be read are said in the plan, and the run does not grant blind: Windows answers success for a
    /// right already held, so a blind grant would read as one this run gave, and the way back would take away a right
    /// somebody else granted. The run looks again and grants once it can read them.
    /// </summary>
    [Fact]
    public void Rights_that_cannot_be_read_are_said_and_the_run_neither_grants_nor_writes_until_it_can_read_them()
    {
        var machine = Machine();
        machine.RightsUnreadableWith = 5;

        var plan = Plan(machine, new AccountChange(User));
        var run = Run(machine, plan, Secret);

        Assert.Contains(plan.Warnings, warning => warning.Kind == PlanWarningKind.LogonRightUnreadable);
        Assert.Equal((StepOutcome.Failed, 5), (run.Results[1].Outcome, run.Results[1].ErrorCode));
        Assert.Empty(machine.RightWrites);
        Assert.Empty(machine.AccountWrites);
        Assert.Empty(run.Reversal);

        machine.RightsUnreadableWith = null;

        Assert.True(Run(machine, plan, Secret).Completed);
        Assert.Equal([(UserSid, true)], machine.RightWrites);
    }

    /// <summary>
    /// The account is read once more just before the write, the way recovery is: changed by somebody after the preview,
    /// it is refused rather than written over, and the way back - which would name what the preview found - is not
    /// printed for a write that did not happen. Unreadable at that moment, it is refused too.
    /// </summary>
    [Fact]
    public void An_account_changed_or_unreadable_after_the_preview_is_not_written_over()
    {
        var machine = Machine();
        var plan = Plan(machine, new AccountChange("LocalService"));

        machine.RunningAs(Lab, Other);

        var changed = Run(machine, plan, password: null);

        Assert.Equal(StepOutcome.Failed, Assert.Single(changed.Results).Outcome);
        Assert.Contains("changed after the plan was built", changed.Results[0].Error, StringComparison.Ordinal);
        Assert.Empty(machine.AccountWrites);
        Assert.Equal(Other, machine.AccountOf(Lab));

        machine.LogonUnreadable(Lab, 5);

        var unread = Run(machine, plan, password: null);

        Assert.Equal((StepOutcome.Failed, 5), (unread.Results[0].Outcome, unread.Results[0].ErrorCode));
        Assert.Empty(machine.AccountWrites);
    }

    /// <summary>
    /// The way back tells the account by SID, not by spelling (rule 3): the same account spelled another way is a
    /// password changed, which no line puts back, and a right granted to it is the right the entry needs.
    /// </summary>
    [Fact]
    public void The_same_account_spelled_another_way_has_no_way_back_and_keeps_its_right()
    {
        var spelledAgain = $@"{Environment.MachineName}\BwsLabAcct";
        var machine = Machine().WithAccount(spelledAgain, UserSid).WithPassword(spelledAgain, Secret).RunningAs(Lab, User);

        var run = Run(machine, Plan(machine, new AccountChange(spelledAgain)), Secret);

        Assert.True(run.Completed);
        Assert.Equal([(UserSid, true)], machine.RightWrites);
        Assert.Empty(run.Reversal);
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
