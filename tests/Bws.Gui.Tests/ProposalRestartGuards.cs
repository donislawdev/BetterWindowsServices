using Bws.Core.Assistants;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;
using static Bws.Gui.Tests.ProposalFixture;

namespace Bws.Gui.Tests;

/// <summary>
/// A plan an assistant asked for, in a window that replaces another one: what the new window takes the old one's word
/// for, and what it looks up for itself (ProposalDoor). ProposalDoorGuards holds the first window.
/// </summary>
public sealed class ProposalRestartGuards
{
    /// <summary>
    /// After "Restart as admin" the window may run as another account, whose own file allows nothing, and the person has
    /// allowed this and seen the plan already.
    /// </summary>
    [Fact]
    public async Task With_administrator_rights_it_goes_by_what_the_window_before_it_was_allowed()
    {
        var (window, model) = await Opened(AssistantReach.Off);

        await WpfHost.On(() => window.Proposals.Take(Stopping("Spooler"), refused: false, before: AssistantReach.Change));

        Assert.True(WpfHost.On(() => model.Planned.Showing));
        Assert.Equal(AssistantReach.Change, WpfHost.On(() => window.Proposals.Allowed));

        WpfHost.On(window.Close);
    }

    /// <summary>Any program of the account can start a window and say that it replaces one. The file decides there.</summary>
    [Theory]
    [InlineData(AssistantReach.Off, "Spooler", "gui.proposal.notAllowed")]
    [InlineData(AssistantReach.Change, "WinDefend", "gui.proposal.notRisky")]
    public async Task Without_administrator_rights_the_file_decides_whatever_it_was_started_with(
        AssistantReach allowed, string service, string refusal)
    {
        var (window, model) = await Opened(allowed, elevated: false);

        await WpfHost.On(() => window.Proposals.Take(Stopping(service), refused: false, before: AssistantReach.Risky));

        Assert.False(WpfHost.On(() => model.Planned.Showing));
        Assert.Equal(Texts.Of(refusal), WpfHost.On(() => model.Says.Problem));
        Assert.False(Waits());

        WpfHost.On(window.Close);
    }

    /// <summary>The computer moves while a window restarts, so what the person allowed is asked of the new plan.</summary>
    [Fact]
    public async Task A_plan_that_goes_further_than_was_allowed_before_is_refused()
    {
        var (window, model) = await Opened(AssistantReach.Risky, behindTheSpooler: "WinDefend");
        var stopping = AssistantProposal.Of(new BulkAction(ActionKind.Stop, ["Spooler"], IncludeDependents: true));

        await WpfHost.On(() => window.Proposals.Take(stopping, refused: false, before: AssistantReach.Change));

        Assert.False(WpfHost.On(() => model.Planned.Showing));
        Assert.Equal(Texts.Of("gui.proposal.notRisky"), WpfHost.On(() => model.Says.Problem));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// A person who takes an offer on the sheet decides about more services than the assistant named. The sentence over
    /// the steps says so, and the window that replaces this one opens the plan as they left it.
    /// </summary>
    [Fact]
    public async Task An_offer_taken_changes_the_sentence_and_crosses_the_restart()
    {
        var (window, _) = await Opened(AssistantReach.Change, behindTheSpooler: "WinDefend");
        var risk = Texts.Of("gui.proposal.risk.weakensProtection", "WinDefend");

        await WpfHost.On(() => window.Proposals.Take(Stopping("Spooler"), refused: false));

        Assert.DoesNotContain(risk, WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);
        Assert.Equal(AssistantReach.Change, WpfHost.On(() => window.Proposals.Allowed));

        Assert.True(await WpfHost.On(() => window.Plans.TakeTheOffer(PlanOffer.InTheWay)));

        Assert.Contains(risk, WpfHost.On(() => window.PlanPanel.Notice.Text), StringComparison.Ordinal);

        var arguments = WpfHost.On(() => window.Proposals.CarriedBy(window.HandOverNow()));
        var before = HandOver.Read(arguments).Carried!.Allowed;

        Assert.Equal(AssistantReach.Risky, before);
        WpfHost.On(window.Close);

        var (next, model) = await Opened(AssistantReach.Off, behindTheSpooler: "WinDefend");

        await WpfHost.On(() => next.Proposals.Take(AssistantProposal.Read(arguments).Proposed, refused: false, before));

        Assert.Equal(2, WpfHost.On(() => model.Planned.Plan!.Steps.Count()));

        WpfHost.On(next.Close);
    }

    /// <summary>A window that says it replaces one does not get past a plan that waits in another.</summary>
    [Fact]
    public async Task A_plan_that_waits_in_another_window_keeps_it_out()
    {
        var (window, _) = await Opened(AssistantReach.Change);

        await WpfHost.On(() => window.Proposals.Take(Stopping("Spooler"), refused: false));

        var (other, model) = await Opened(AssistantReach.Change, elevated: false);

        await WpfHost.On(() => other.Proposals.Take(Stopping("Spooler"), refused: false, before: AssistantReach.Change));

        Assert.False(WpfHost.On(() => model.Planned.Showing));
        Assert.Equal(Texts.Of("gui.proposal.another"), WpfHost.On(() => model.Says.Problem));

        WpfHost.On(window.Close);
        WpfHost.On(other.Close);

        Assert.False(Waits());
    }

    /// <summary>A restart for another language: the window before this one is still closing, and lets go a moment later.</summary>
    [Fact]
    public async Task The_window_before_it_may_still_be_closing()
    {
        var closing = new Mutex(initiallyOwned: false, AssistantProposal.Waiting);
        var (window, model) = await Opened(AssistantReach.Change, elevated: false);

        var taking = WpfHost.On(() => window.Proposals.Take(Stopping("Spooler"), refused: false, before: AssistantReach.Change));

        Assert.False(WpfHost.On(() => model.Planned.Showing));

        closing.Dispose();
        await taking;

        Assert.True(WpfHost.On(() => model.Planned.Showing));
        Assert.True(Waits());

        WpfHost.On(window.Close);
        Assert.False(Waits());
    }

    /// <summary>With nothing of an assistant's on the sheet there is nothing to say about how far it may go.</summary>
    [Fact]
    public async Task A_plan_of_the_person_carries_no_word_about_assistants()
    {
        var (window, _) = await Opened(AssistantReach.Risky);

        Assert.True(await WpfHost.On(() => window.Plans.Preview(ActionKind.Stop)));
        Assert.Null(WpfHost.On(() => window.HandOverNow()).Allowed);

        WpfHost.On(window.Close);
    }

    private static AssistantProposal Stopping(string service) => AssistantProposal.Of(new BulkAction(ActionKind.Stop, [service]));
}
