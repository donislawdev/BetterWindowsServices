using Bws.Core;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// What the sheet says after a forced restart whose polite stop was enough - backlog 539.
///
/// <b>Until 2026-10-07 it said "The entry is not where you asked. What did not is below." over an empty list.</b>
/// The starts that would have put the neighbours back had nothing to give, because nothing took them down,
/// and the run counted them as not arrived - the same verdict that gave <c>bws kill X --restart</c> exit code 3,
/// found by reading the code before the rehearsal on the throwaway machine ran it. The list under the notice
/// holds only steps that failed or ran out of time, so there was nothing to point at. The results here are the
/// ones the rehearsal recorded, written out by hand, because this is about the sheet and not about the runner.
/// </summary>
public sealed class ForcedRestartNoticeGuards
{
    private static readonly PlanStep[] Steps =
    [
        new("ShareA", "Share A", StepOperation.Stop, StepReason.Requested),
        new("ShareB", "Share B", StepOperation.Stop, StepReason.SharesTheProcess),
        new("ShareA", "Share A", StepOperation.Terminate, StepReason.Escalation, ProcessId: 4812, TakesWithIt: ["ShareB"]),
        new("ShareA", "Share A", StepOperation.Start, StepReason.Restore),
        new("ShareB", "Share B", StepOperation.Start, StepReason.Restore)
    ];

    [Fact]
    public void A_forced_restart_whose_polite_stop_worked_reads_done()
    {
        var panel = new Planned { Elevated = true };

        panel.Show(Restarting());
        panel.Finished(Ran(
            panel,
            Done(Steps[0]),
            Skipped(Steps[1], SkipReason.ProcessStays),
            Skipped(Steps[2], SkipReason.AlreadyThere),
            Done(Steps[3]),
            Skipped(Steps[4], SkipReason.NothingToPutBack)));

        Assert.Equal(Texts.Of("gui.plan.notice.done.running.one", "ShareA"), panel.Notice);
        Assert.Empty(panel.Failures);
    }

    /// <summary>
    /// A stop that ran out of time, with the process ended behind it, is told as that - and never as a process
    /// still holding the entry, which the rehearsal of 2026-12-28 read under "Done".
    ///
    /// The neighbour in the same process ran out of time as well, and it went down with that process.
    /// </summary>
    [Fact]
    public void A_stop_that_ran_out_of_time_before_its_process_was_ended_says_the_process_was_ended()
    {
        var panel = new Planned { Elevated = true };

        panel.Show(Restarting());
        panel.Finished(Ran(panel, GaveUp(Steps[0]), GaveUp(Steps[1]), Done(Steps[2]), Done(Steps[3]), Done(Steps[4])));

        Assert.Equal(
            [
                Texts.Of("gui.plan.failure.timedOut.ended", "ShareA", 4812),
                Texts.Of("gui.plan.failure.timedOut.ended", "ShareB", 4812)
            ],
            panel.Failures.Select(failure => failure.Text));
    }

    /// <summary>The canary of the one above: the process was not ended, so it is still what holds the entry.</summary>
    [Fact]
    public void A_stop_that_ran_out_of_time_with_its_process_still_there_names_the_process()
    {
        var panel = new Planned { Elevated = true };

        panel.Show(Restarting());
        panel.Finished(Ran(panel, GaveUp(Steps[0]), Skipped(Steps[1], SkipReason.ProcessStays), GaveUp(Steps[2]), Skipped(Steps[3], SkipReason.NothingToPutBack), Skipped(Steps[4], SkipReason.NothingToPutBack)));

        Assert.Equal(
            Texts.Of("gui.plan.failure.timedOut.process", "ShareA", Texts.Of("gui.plan.operation.stop"), 4812),
            panel.Failures[0].Text);
    }

    /// <summary>
    /// A neighbour that moved to a process of its own before it was asked is still held by that one, whatever the
    /// plan expected to go down with the process it left.
    /// </summary>
    [Fact]
    public void A_neighbour_that_moved_to_another_process_is_not_said_to_have_ended_with_the_old_one()
    {
        var panel = new Planned { Elevated = true };

        panel.Show(Restarting());
        panel.Finished(Ran(panel, GaveUp(Steps[0]), GaveUp(Steps[1], heldBy: 9000), Done(Steps[2]), Done(Steps[3]), Done(Steps[4])));

        Assert.Equal(
            [
                Texts.Of("gui.plan.failure.timedOut.ended", "ShareA", 4812),
                Texts.Of("gui.plan.failure.timedOut.process", "ShareB", Texts.Of("gui.plan.operation.stop"), 9000)
            ],
            panel.Failures.Select(failure => failure.Text));
    }

    private static BulkPlan Restarting() => new()
    {
        Action = new BulkAction(ActionKind.ForceRestart, ["ShareA"]),
        Plans =
        [
            new OperationPlan
            {
                Action = new ServiceAction(ActionKind.ForceRestart, "ShareA"),
                Steps = Steps,
                Warnings = [],
                Problems = []
            }
        ],
        Problems = []
    };

    private static BulkRun Ran(Planned panel, params StepResult[] results) => new()
    {
        Plan = panel.Plan!,
        Runs =
        [
            new PlanRun
            {
                Plan = panel.Plan!.Plans[0],
                Results = results,
                Cancelled = false,
                Ceiling = TimeSpan.FromSeconds(60)
            }
        ]
    };

    private static StepResult Done(PlanStep step) => Result(step) with { Outcome = StepOutcome.Succeeded };

    private static StepResult GaveUp(PlanStep step, int heldBy = 4812) =>
        Result(step) with { Outcome = StepOutcome.TimedOut, ProcessId = Reading<int>.Present(heldBy) };

    private static StepResult Skipped(PlanStep step, SkipReason reason) =>
        Result(step) with { Outcome = StepOutcome.Skipped, SkippedBecause = reason };

    private static StepResult Result(PlanStep step) => new()
    {
        Step = step,
        Outcome = StepOutcome.Succeeded,
        SkippedBecause = null,
        Status = EntryStatus.Unknown,
        ProcessId = Reading<int>.NotRead(),
        ErrorCode = 0,
        Error = null,
        Milliseconds = 0
    };
}
