using Bws.Core;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// What the bar and the menu on a row offer over what somebody picked, and the sentence for what they do not -
/// since 2026-12-23 (UX-GUI-021 to 023).
///
/// <b>The rule is held to the core rather than to a table of its own.</b> An action greyed here is one nobody can
/// reach from the window, so the one mistake that matters is greying something the core would have done - and only
/// the core knows what it would do.
/// </summary>
public sealed class SelectionTests
{
    private static readonly ActionKind[] Verbs =
    [
        ActionKind.Start, ActionKind.Stop, ActionKind.Restart, ActionKind.Pause, ActionKind.Resume, ActionKind.ForceStop, ActionKind.ForceRestart
    ];

    public static TheoryData<EntryStatus, bool> Settled => new()
    {
        { EntryStatus.Running, true }, { EntryStatus.Running, false }, { EntryStatus.Paused, true }, { EntryStatus.Stopped, false }
    };

    /// <summary>
    /// Over an entry standing still, everything on offer has something to do and nothing off would have done it. Two
    /// exceptions, on purpose: the core plans a restart of a stopped entry as a start, and Start is on offer - and it
    /// plans a start of a paused one, which Windows answers with 1056, already running (measured 2026-11-25), so the
    /// bar sends somebody to Resume.
    /// </summary>
    [Theory]
    [MemberData(nameof(Settled))]
    public async Task What_is_on_offer_over_a_settled_entry_is_exactly_what_the_core_would_do(EntryStatus status, bool takesPauses)
    {
        var entry = (status == EntryStatus.Stopped ? Rows.Stopped("Spooler") : Rows.Entry("Spooler")) with
        {
            Status = status, AcceptsPause = Reading<bool>.Present(takesPauses)
        };

        var picked = new Selection([entry]);
        var model = new MainViewModel(new LiveMachine(entry), new SteppedClock());

        await model.LoadAsync();

        foreach (var kind in Verbs)
        {
            var plan = await model.PlanAsync(new BulkAction(kind, ["Spooler"]));
            var does = plan is { IsRunnable: true, ChangesNothing: false };
            var onlyStarts = plan.Steps.All(step => step.Operation == StepOperation.Start);
            var saidElsewhere = onlyStarts && (kind is ActionKind.Restart or ActionKind.ForceRestart || status == EntryStatus.Paused);

            Assert.True(
                picked.Fits(kind) == (does && !saidElsewhere),
                $"{kind} over a {status} entry (takes pauses: {takesPauses}) is {(picked.Fits(kind) ? "on" : "off")} in the window, and the core "
                + $"plans [{string.Join(", ", plan.Steps.Select(step => step.Operation))}], changes nothing: {plan.ChangesNothing}, "
                + $"refuses: [{string.Join(", ", plan.Problems.Select(problem => problem.Kind))}].");
        }
    }

    /// <summary>An entry on its way somewhere is offered every verb but the two about a pause: by the press it has arrived.</summary>
    [Theory]
    [InlineData(EntryStatus.StartPending)]
    [InlineData(EntryStatus.StopPending)]
    [InlineData(EntryStatus.PausePending)]
    [InlineData(EntryStatus.ContinuePending)]
    [InlineData(EntryStatus.Unknown)]
    public void An_entry_on_its_way_or_not_read_is_offered_everything_but_a_pause(EntryStatus status)
    {
        var picked = new Selection([Rows.Entry("Spooler") with { Status = status }]);

        Assert.All(Verbs, kind => Assert.Equal(kind is not (ActionKind.Pause or ActionKind.Resume), picked.Fits(kind)));
    }

    /// <summary>"No" and "not known" are different answers, so an unread one leaves the pause on offer.</summary>
    [Fact]
    public void A_pause_is_off_only_where_the_entry_said_it_takes_none()
    {
        var running = Rows.Entry("Spooler") with { Status = EntryStatus.Running };

        Assert.True(new Selection([running with { AcceptsPause = Reading<bool>.Denied(5, "Access is denied") }]).Fits(ActionKind.Pause));
        Assert.True(new Selection([running with { AcceptsPause = Reading<bool>.Present(true) }]).Fits(ActionKind.Pause));
        Assert.False(new Selection([running with { AcceptsPause = Reading<bool>.Present(false) }]).Fits(ActionKind.Pause));
    }

    /// <summary>
    /// Every action that is off says why, and names the reason somebody can act on - the state last, because
    /// "pick one" over five stopped services is the instruction that can be followed.
    /// </summary>
    [Fact]
    public void An_action_that_is_off_says_the_first_reason_somebody_can_do_something_about()
    {
        var running = Rows.Entry("Spooler") with { Status = EntryStatus.Running, AcceptsPause = Reading<bool>.Present(false) };
        var stopped = Rows.Stopped("BITS");

        string Said(ActionKind kind, params ScmEntry[] picked) => WhyNot.Of(kind, new Selection(picked));

        Assert.Equal(Texts.Of("gui.action.needsPick"), Said(ActionKind.Stop));
        Assert.Equal(Texts.Of("gui.action.onlyDrivers"), Said(ActionKind.Stop, Rows.Driver("disk")));
        Assert.Equal(Texts.Of("gui.action.force.onlyOne"), Said(ActionKind.ForceStop, stopped, stopped));
        Assert.Equal(Texts.Of("gui.action.account.onlyOne"), Said(ActionKind.SetAccount, running, stopped));
        Assert.Equal(Texts.Of("gui.action.stop.stopped.one"), Said(ActionKind.Stop, stopped));
        Assert.Equal(Texts.Of("gui.action.stop.stopped.many"), Said(ActionKind.Stop, stopped, stopped));
        Assert.Equal(Texts.Of("gui.action.restart.stopped.one"), Said(ActionKind.Restart, stopped));
        Assert.Equal(Texts.Of("gui.action.start.running.one"), Said(ActionKind.Start, running));
        Assert.Equal(Texts.Of("gui.action.start.paused"), Said(ActionKind.Start, running with { Status = EntryStatus.Paused }));
        Assert.Equal(Texts.Of("gui.action.pause.notAccepted.one"), Said(ActionKind.Pause, running));
        Assert.Equal(Texts.Of("gui.action.pause.notRunning"), Said(ActionKind.Pause, stopped));
        Assert.Equal(Texts.Of("gui.action.resume.notPaused"), Said(ActionKind.Resume, running));

        // One that fits is enough for the rest: a stopped service beside a running one leaves both verbs on.
        Assert.Empty(Said(ActionKind.Stop, running, stopped));
        Assert.Empty(Said(ActionKind.Start, running, stopped));
        Assert.Empty(Said(ActionKind.Stop, running, Rows.Driver("disk")));
    }

    /// <summary>A row standing for a template and its copies is all of them, so what takes one entry is off over it.</summary>
    [Fact]
    public void A_folded_family_is_as_many_entries_as_it_stands_for()
    {
        var row = EntryRow.Of(Rows.Template("CDPUserSvc"));
        row.StandsAlsoFor([EntryRow.Of(Rows.Instance("CDPUserSvc_7b537"))]);

        var picked = Selection.Of([row]);

        Assert.Equal(2, picked.Count);
        Assert.False(picked.Fits(ActionKind.ForceStop));
        Assert.True(picked.Fits(ActionKind.Stop));
    }
}
