using System.Security;
using System.Windows;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;
using static Bws.Gui.Tests.ProposalFixture;

namespace Bws.Gui.Tests;

/// <summary>
/// What the window does with a change an AI assistant asked for: it opens the plan, says who asked, and leaves the
/// decision to the person (ProposalDoor). AssistantProposalTests holds what a proposal may carry.
///
/// Nothing here starts the window as a program. That the argument arrives and the plan comes up from a real
/// <c>bws mcp</c> is checked on the throwaway machine.
/// </summary>
public sealed class ProposalDoorGuards
{
    [Fact]
    public async Task A_plan_an_assistant_asked_for_opens_and_says_who_asked()
    {
        var (window, model) = await Opened(AssistantReach.Change);
        var proposed = AssistantProposal.Of(new BulkAction(ActionKind.Stop, ["spooler"]));
        using var onScreen = new EventWaitHandle(false, EventResetMode.ManualReset, proposed.OnScreen);

        var taking = WpfHost.On(() => window.Proposals.Take(proposed, refused: false));
        WpfHost.Until(() => window.PlanPanel.Visibility == Visibility.Visible, "the plan the assistant asked for opened");

        Assert.True(onScreen.WaitOne(TimeSpan.FromSeconds(5)), "bws was not told that the plan is on the screen.");
        Assert.StartsWith(Texts.Of("gui.proposal.because"), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);
        Assert.Contains(WpfHost.On(() => window.PlanPanel.StepLines), line => line.Contains("Spooler", StringComparison.OrdinalIgnoreCase));

        // The button wakes up a moment later, so a click meant for the list is not taken for a yes.
        await taking;
        Assert.True(WpfHost.On(() => model.Planned.CanCarryOut));

        WpfHost.On(window.Close);
    }

    [Fact]
    public async Task The_button_is_off_while_the_plan_has_only_just_come_up()
    {
        var (window, model) = await Opened(AssistantReach.Change);

        var reason = new SheetReason("Because.");
        var plan = await model.PlanAsync(new BulkAction(ActionKind.Stop, ["Spooler"]));

        reason.Arrived(justNow: true);
        Assert.True(await WpfHost.On(() => window.Plans.OpenProposed(plan, reason)));

        Assert.False(WpfHost.On(() => window.PlanPanel.CarryOut.IsEnabled));
        Assert.Equal(Texts.Of("gui.plan.blocked.justArrived"), WpfHost.On(() => model.Planned.CarryOutTip));

        WpfHost.On(() => reason.Arrived(justNow: false));

        Assert.True(WpfHost.On(() => window.PlanPanel.CarryOut.IsEnabled));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The window looks up for itself what the person allowed: any program of the account can start it with the same
    /// argument. Stopping the antivirus is the same action as stopping the print spooler, and is a risky plan.
    /// </summary>
    [Theory]
    [InlineData(AssistantReach.Off, "Spooler", "gui.proposal.notAllowed")]
    [InlineData(AssistantReach.Read, "Spooler", "gui.proposal.notAllowed")]
    [InlineData(AssistantReach.Change, "WinDefend", "gui.proposal.notRisky")]
    [InlineData(AssistantReach.Risky, "WinDefend", null)]
    public async Task What_the_person_did_not_allow_is_not_opened_and_is_said(AssistantReach allowed, string service, string? refusal)
    {
        var (window, model) = await Opened(allowed);

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.Stop, [service])), refused: false));
        WpfHost.Settled();

        Assert.Equal(refusal is null, WpfHost.On(() => model.Planned.Showing));
        Assert.Equal(refusal is null ? string.Empty : Texts.Of(refusal), WpfHost.On(() => model.Says.Problem));

        if (refusal is null)
        {
            Assert.Contains(
                Texts.Of("gui.proposal.risk.weakensProtection", service), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);
        }

        WpfHost.On(window.Close);
    }

    [Fact]
    public async Task What_cannot_be_read_and_what_has_nothing_to_plan_are_said()
    {
        var (window, model) = await Opened(AssistantReach.Risky);

        await WpfHost.On(() => window.Proposals.Take(null, refused: true));

        Assert.Equal(Texts.Of("gui.proposal.unreadable"), WpfHost.On(() => model.Says.Problem));
        Assert.False(WpfHost.On(() => model.Planned.Showing));

        WpfHost.On(window.Close);
    }

    /// <summary>One plan waits at a time, held by a name bws looks for, and the name is free again once somebody decided.</summary>
    [Fact]
    public async Task One_plan_waits_at_a_time_until_the_sheet_is_closed()
    {
        var (window, model) = await Opened(AssistantReach.Change);
        var proposed = AssistantProposal.Of(new BulkAction(ActionKind.Stop, ["Spooler"]));

        await WpfHost.On(() => window.Proposals.Take(proposed, refused: false));
        Assert.True(Waits());

        var (other, theOther) = await Opened(AssistantReach.Change);

        await WpfHost.On(() => other.Proposals.Take(proposed, refused: false));

        Assert.False(WpfHost.On(() => theOther.Planned.Showing));
        Assert.Equal(Texts.Of("gui.proposal.another"), WpfHost.On(() => theOther.Says.Problem));
        Assert.True(Waits());

        Assert.True(WpfHost.On(model.Planned.Hide));
        Assert.False(Waits());
        Assert.Null(WpfHost.On(() => window.Proposals.Now));

        // And a window closed over a plan nobody decided about lets the name go as well.
        await WpfHost.On(() => window.Proposals.Take(proposed, refused: false));
        Assert.True(Waits());

        WpfHost.On(window.Close);
        WpfHost.On(other.Close);

        Assert.False(Waits());
    }

    /// <summary>
    /// The list stays usable beside the sheet, so a person may ask for a plan of their own over an assistant's. That
    /// plan is theirs: a restart may not say an assistant asked for it, and the next proposal has nothing to wait for.
    /// </summary>
    [Fact]
    public async Task A_plan_of_the_person_over_it_is_not_an_assistants()
    {
        var (window, model) = await Opened(AssistantReach.Change);

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.Stop, ["Spooler"])), refused: false));
        Assert.NotNull(WpfHost.On(() => window.Proposals.Now));

        Assert.True(await WpfHost.On(() => window.Plans.Preview(ActionKind.Stop)));

        Assert.True(WpfHost.On(() => model.Planned.Showing));
        Assert.DoesNotContain(Texts.Of("gui.proposal.because"), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);
        Assert.Null(WpfHost.On(() => window.Proposals.Now));
        Assert.False(Waits());

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// A restart takes along what is on the sheet: the same change, still said to be an assistant's, with what the
    /// person switched on in it meanwhile.
    /// </summary>
    [Fact]
    public async Task A_restart_takes_the_plan_along_as_it_stands_on_the_sheet()
    {
        var (window, _) = await Opened(AssistantReach.Change);

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.SetStartType, ["W32Time"], To: StartSetting.Disabled)), refused: false));

        Assert.True(await WpfHost.On(() => window.Plans.TakeTheOffer(PlanOffer.AlsoStop)));
        Assert.StartsWith(Texts.Of("gui.proposal.because"), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);

        var handed = WpfHost.On(() => window.HandOverNow());
        var arguments = handed.Arguments(WpfHost.On(() => window.Proposals.Now));
        var (carried, refused) = HandOver.Read(arguments);
        var (proposed, unread) = AssistantProposal.Read(arguments);

        Assert.False(refused);
        Assert.False(unread);
        Assert.Equal(["W32Time"], carried!.Picked);

        // Asked once, and by the argument that can carry every kind of change.
        Assert.Null(carried.Asked);
        Assert.Equal(ActionKind.SetStartType, proposed!.Action.Kind);
        Assert.Equal(StartSetting.Disabled, proposed.Action.To);
        Assert.True(proposed.Action.AlsoStop);

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// An account opens its form with everything filled in but the password, which no proposal can carry, and the
    /// right that is to be taken back crosses with it.
    /// </summary>
    [Fact]
    public async Task An_account_opens_its_form_filled_in_and_waits_for_the_password()
    {
        var (window, model) = await Opened(AssistantReach.Risky);
        var asked = new AccountChange(@".\Printing", Restart: true, RemoveLogonRightFrom: @".\Old");

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.SetAccount, ["Spooler"], IncludeDependents: true, Account: asked)), refused: false));

        var form = WpfHost.On(() => model.Planned.Question!.Account!);

        Assert.True(WpfHost.On(() => form.IsNamed && form.Restart));
        Assert.Equal(@".\Printing", WpfHost.On(() => form.AccountText));
        Assert.False(WpfHost.On(() => form.HasPassword));
        Assert.False(WpfHost.On(() => model.Planned.CanCarryOut));
        Assert.StartsWith(Texts.Of("gui.proposal.because"), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);

        var carried = WpfHost.On(() => window.Proposals.Now!.Action);

        Assert.Equal(asked, carried.Account);
        Assert.True(carried.IncludeDependents);

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The plan could run, and the one thing missing is the password, which only the person can type. With an account
    /// reader, because without one the plan is refused and the button is off for that reason.
    /// </summary>
    [Fact]
    public async Task Only_the_password_stands_between_an_account_and_the_button()
    {
        var (window, model) = await Opened(AssistantReach.Risky);

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.SetAccount, ["Spooler"], Account: new AccountChange(@".\Printing"))), refused: false));

        var plan = WpfHost.On(() => model.Planned.Plan!);

        Assert.True(plan.IsRunnable);
        Assert.Contains(plan.Steps, step => step.Operation == StepOperation.CheckPassword);
        Assert.False(WpfHost.On(() => model.Planned.CanCarryOut));
        Assert.Equal(Texts.Of("gui.plan.blocked.password"), WpfHost.On(() => model.Planned.CarryOutTip));

        using var typed = new SecureString();

        typed.AppendChar('x');
        WpfHost.On(() => model.Planned.Question!.Account!.Keep(typed));

        Assert.True(WpfHost.On(() => model.Planned.CanCarryOut));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The form comes up before its plan does, and a person may close it in between. <c>bws</c> is not told then that
    /// the plan is on the screen, because the assistant would send the person to look at it.
    /// </summary>
    [Fact]
    public async Task A_form_closed_before_its_plan_came_is_not_reported_as_on_the_screen()
    {
        var (window, model) = await Opened(AssistantReach.Risky);
        var proposed = AssistantProposal.Of(new BulkAction(ActionKind.SetAccount, ["Spooler"], Account: new AccountChange("LocalService")));
        using var onScreen = new EventWaitHandle(false, EventResetMode.ManualReset, proposed.OnScreen);

        var taking = WpfHost.On(() => window.Proposals.Take(proposed, refused: false));

        WpfHost.Until(() => model.Planned.Question is not null, "the form of the account opened");
        Assert.True(WpfHost.On(() => model.Planned.Plan is null && model.Planned.Hide()));
        await taking;

        Assert.False(onScreen.WaitOne(TimeSpan.Zero));
        Assert.False(Waits());
        Assert.Equal(string.Empty, WpfHost.On(() => model.Says.Problem));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// A person may have a form of the same kind open over another service when the plan comes. Left where it was, its
    /// fields would stand over steps they have nothing to do with, and a key in one of them would replace the plan.
    /// </summary>
    [Fact]
    public async Task A_form_the_person_had_open_does_not_stay_over_an_assistants_plan()
    {
        var (window, model) = await Opened(AssistantReach.Risky);

        Assert.True(WpfHost.On(() => window.Plans.AskForm(ActionKind.SetRecovery)));
        Assert.Equal(["W32Time"], WpfHost.On(() => model.Planned.Question!.Asking.ServiceNames));

        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.SetRecovery, ["Spooler"], Recovery: Telling)), refused: false));

        Assert.Equal(["Spooler"], WpfHost.On(() => model.Planned.Plan!.Action.ServiceNames));
        Assert.Null(WpfHost.On(() => model.Planned.Question));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// Every way to write a built-in account opens the option of that account. As a name of somebody's own it would
    /// ask for a password that the account does not have.
    /// </summary>
    [Theory]
    [InlineData("LocalSystem", "LocalSystem")]
    [InlineData("localservice", "LocalService")]
    [InlineData("NetworkService", "NetworkService")]
    [InlineData(@"NT AUTHORITY\LocalService", "LocalService")]
    [InlineData(@"NT SERVICE\Spooler", @"NT SERVICE\Spooler")]
    [InlineData(@".\Printing", null)]
    [InlineData(@"NT SERVICE\Fax", null)]
    public void A_built_in_account_opens_its_own_option(string asked, string? written)
    {
        var form = AccountForm.Proposed("Spooler", Reading<string>.Present("LocalSystem"), new AccountChange(asked));

        Assert.Equal(written is null, form.IsNamed);
        Assert.Equal(written ?? asked, form.Change!.Account);
    }

    /// <summary>A recovery opens as a plan to read, with the program Windows would run spelled out in it.</summary>
    [Fact]
    public async Task A_recovery_opens_as_a_plan_that_spells_out_the_program()
    {
        var (window, _) = await Opened(AssistantReach.Risky);
        await WpfHost.On(() => window.Proposals.Take(
            AssistantProposal.Of(new BulkAction(ActionKind.SetRecovery, ["Spooler"], Recovery: Telling)), refused: false));

        Assert.Contains(
            Texts.Of("gui.proposal.risk.runsAProgram", "Spooler"), WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);
        Assert.Equal(Telling.To.List.Command, WpfHost.On(() => window.Proposals.Now!.Action.Recovery!.To.List.Command));

        WpfHost.On(window.Close);
    }

    /// <summary>A recovery that has Windows run a program.</summary>
    private static readonly RecoveryChange Telling = new(
        RecoveryParts.Actions | RecoveryParts.Command,
        new RecoverySettings(
            new RecoveryList([new RecoveryItem(RecoveryAction.RunProgram, TimeSpan.Zero)], TimeSpan.Zero) { Command = @"C:\Tools\tell.exe now" }, false));
}
