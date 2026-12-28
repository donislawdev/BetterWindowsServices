using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What a plan that ends a process says about what comes after it - three warnings and three refusals,
/// since 2026-09-30 (stability report W-3, package B2), and from the same day's backlog 501 the delays of
/// the restarts and the sentence after a run naming who comes back.
///
/// <b>Its own file, reached from the discard arm of the two switches beside it</b>, because the warning
/// switch stands one fork under the complexity ceiling and three more arms would have taken it two over.
/// What these two do not know goes on to the pause and resume ones (PlanWords.Pausing), since 2026-11-25.
/// The terminal's PlanText is cut the same way, so the two keep one shape. Each key is written out in full
/// inside the call, for the reason the head of the warning switch gives: a key built as an expression is
/// one TextKeyGuards cannot find.
/// </summary>
internal static partial class PlanWords
{
    private static string Aftermath(PlanWarning warning) => warning.Kind switch
    {
        PlanWarningKind.RecoveryRestarts => Restarting(warning),

        PlanWarningKind.RecoveryRunsProgram => warning.Related.Count == 1
            ? Texts.Of("gui.plan.warning.recoveryRunsProgram.one", warning.ServiceName, warning.Related.Count, Listed(warning.Related))
            : Texts.Of("gui.plan.warning.recoveryRunsProgram.many", warning.ServiceName, warning.Related.Count, Listed(warning.Related)),

        PlanWarningKind.RecoveryUnnamed => warning.Related.Count == 1
            ? Texts.Of("gui.plan.warning.recoveryUnnamed.one", warning.ServiceName, warning.Related.Count, Listed(warning.Related))
            : Texts.Of("gui.plan.warning.recoveryUnnamed.many", warning.ServiceName, warning.Related.Count, Listed(warning.Related)),

        // What a recovery write says, since 2026-11-24 - the terminal's PlanText.Recovery says the same.
        PlanWarningKind.RestartsComputerOnFailure =>
            Texts.Of("gui.plan.warning.restartsComputerOnFailure", warning.ServiceName),

        PlanWarningKind.ProgramRunsAs => warning.Related.Count == 0
            ? Texts.Of("gui.plan.warning.programRunsAs.unread", warning.ServiceName)
            : Texts.Of("gui.plan.warning.programRunsAs", warning.ServiceName, warning.Related[0]),

        PlanWarningKind.CriticalRecovery => Texts.Of("gui.plan.warning.criticalRecovery", warning.ServiceName),
        PlanWarningKind.ProgramUnused => Texts.Of("gui.plan.warning.programUnused", warning.ServiceName),
        PlanWarningKind.RebootMessageUnused => Texts.Of("gui.plan.warning.rebootMessageUnused", warning.ServiceName),
        PlanWarningKind.EveryFailureFirst => Texts.Of("gui.plan.warning.everyFailureFirst", warning.ServiceName),

        _ => Pausing(warning)
    };

    /// <summary>
    /// The restart warning, with WHEN beside every name since 2026-09-30 (backlog 501) and WHICH FAILURES
    /// since 2026-10-07 (backlog 541, the owner's decision of that day). When every entry's list restarts it
    /// on every failure the sentence is the one it always was. When one does not - Spooler's restart, restart,
    /// nothing, 190 of 204 lists on the owner's machine - its name says on which failures, and a clause says
    /// when the count starts again and that Windows does not say which failure this is. The terminal's
    /// PlanText says the same in the same shape.
    /// </summary>
    private static string Restarting(PlanWarning warning)
    {
        var names = Later(warning.Related, warning.Restarts);

        return (warning.Related.Count == 1, Phrases.ComingBack.Counted(warning.Restarts)) switch
        {
            (true, null) => Texts.Of("gui.plan.warning.recoveryRestarts.one", warning.ServiceName, warning.Related.Count, names),
            (false, null) => Texts.Of("gui.plan.warning.recoveryRestarts.many", warning.ServiceName, warning.Related.Count, names),
            (true, { } counted) => Texts.Of(
                "gui.plan.warning.recoveryRestarts.some.one",
                warning.ServiceName,
                warning.Related.Count,
                names,
                Texts.Of("gui.plan.recovery.unsaid", counted)),
            (false, { } counted) => Texts.Of(
                "gui.plan.warning.recoveryRestarts.some.many",
                warning.ServiceName,
                warning.Related.Count,
                names,
                Texts.Of("gui.plan.recovery.unsaid", counted))
        };
    }

    /// <summary>
    /// The four refusals - the fourth since 2026-10-27, neighbours the manager did not list (logic report R04).
    /// An unreadable consequence with no names is the process itself - whether it is critical could not be
    /// read - so it has a sentence of its own.
    /// </summary>
    private static string Aftermath(PlanProblem problem) => problem.Kind switch
    {
        PlanProblemKind.ProcessIsCritical => Texts.Of("gui.plan.problem.processIsCritical", problem.ServiceName),

        PlanProblemKind.RecoveryRestartsComputer => problem.Related.Count == 1
            ? Texts.Of("gui.plan.problem.recoveryRestartsComputer.one", problem.ServiceName, Listed(problem.Related))
            : Texts.Of("gui.plan.problem.recoveryRestartsComputer.many", problem.ServiceName, Listed(problem.Related)),

        PlanProblemKind.AftermathUnreadable when problem.Related.Count == 0 =>
            Texts.Of("gui.plan.problem.aftermathUnreadable.process", problem.ServiceName),

        PlanProblemKind.AftermathUnreadable => problem.Related.Count == 1
            ? Texts.Of("gui.plan.problem.aftermathUnreadable.one", problem.ServiceName, Listed(problem.Related))
            : Texts.Of("gui.plan.problem.aftermathUnreadable.many", problem.ServiceName, Listed(problem.Related)),

        // No names is the list of names itself refused, logic report R04.
        PlanProblemKind.NeighboursUnreadable when problem.Related.Count == 0 =>
            Texts.Of("gui.plan.problem.neighboursUnreadable.list", problem.ServiceName),

        PlanProblemKind.NeighboursUnreadable => problem.Related.Count == 1
            ? Texts.Of("gui.plan.problem.neighboursUnreadable.one", problem.ServiceName, Listed(problem.Related))
            : Texts.Of("gui.plan.problem.neighboursUnreadable.many", problem.ServiceName, Listed(problem.Related)),

        // The three refusals of a recovery write, since 2026-11-24.
        PlanProblemKind.RecoveryUnreadable => Texts.Of("gui.plan.problem.recoveryUnreadable", problem.ServiceName),
        PlanProblemKind.RecoveryUnnamed => Texts.Of("gui.plan.problem.recoveryUnnamed", problem.ServiceName),
        PlanProblemKind.NoActionsToReset => Texts.Of("gui.plan.problem.noActionsToReset", problem.ServiceName),

        _ => Pausing(problem)
    };

    /// <summary>
    /// How a finished run reads, followed by who Windows starts again and when - the sentence alone when
    /// nobody comes back. Since 2026-09-30, backlog 501: <see cref="PlanRun.ComingBack"/> decides who.
    ///
    /// <b>A second sentence in the notice rather than a section of its own</b>, because it qualifies the
    /// first: "Done. The entry is where you asked." is true when it is read and stops being true a minute
    /// later, and the sentence saying so belongs directly after it. No new element, so nothing on the sheet
    /// moves - the notice already wraps.
    /// </summary>
    internal static string ThenComingBack(string reported, BulkRun run)
    {
        string[] back = [.. run.Runs.Select(ComingBack).Where(line => line.Length > 0)];

        return back.Length == 0
            ? reported
            : Texts.Of("gui.plan.notice.andAfter", reported, string.Join(" ", back));
    }

    /// <summary>
    /// Who Windows starts again after this run, in the warning's two shapes and for the same reason (backlog
    /// 541): an entry restarted on some failures only is started again if this was one of them.
    /// </summary>
    private static string ComingBack(PlanRun run)
    {
        var back = run.ComingBack;

        if (back.Count == 0)
        {
            return string.Empty;
        }

        var target = run.Plan.Action.ServiceName;
        var names = Later([.. back.Select(one => one.ServiceName)], back);

        return (back.Count == 1, Phrases.ComingBack.Counted(back)) switch
        {
            (true, null) => Texts.Of("gui.plan.notice.comesBack.one", target, names),
            (false, null) => Texts.Of("gui.plan.notice.comesBack.many", target, back.Count, names),
            (true, { } counted) => Texts.Of(
                "gui.plan.notice.comesBack.some.one", target, names, Texts.Of("gui.plan.notice.unsaid", counted)),
            (false, { } counted) => Texts.Of(
                "gui.plan.notice.comesBack.some.many", target, back.Count, names, Texts.Of("gui.plan.notice.unsaid", counted))
        };
    }

    /// <summary>
    /// The names with the delays their recovery lists restart them after, and since 2026-10-07 the failures
    /// they do so on when not every one - a name with none to say stays bare, so a warning built without them
    /// reads as it did before they were read.
    /// </summary>
    private static string Later(IReadOnlyList<string> names, IReadOnlyList<RecoveryRestart> restarts) =>
        Listed([.. names.Select(name => Phrases.ComingBack.Later(name, restarts))]);

    /// <summary>
    /// One failed step in words, next to the rest of its run.
    ///
    /// <b>A stop that ran out of time and whose process was then ended is told as that.</b> The sentence for a
    /// stop nobody answered says the entry may still arrive and that the process holds it, and under a finished
    /// forced stop neither is true any more - the rehearsal of 2026-12-28 read it under "Done". The step stays
    /// among the lines, because it is the reason a process was ended.
    /// </summary>
    internal static string Describe(PlanRun run, StepResult result) =>
        result is { Outcome: StepOutcome.TimedOut, Step.Operation: StepOperation.Stop } && EndedBehind(run, result) is { } process
            ? Texts.Of("gui.plan.failure.timedOut.ended", result.Step.ServiceName, process)
            : Describe(result);

    /// <summary>
    /// The process this run ended under the entry of a step - its own, or one it shares with the entry that was
    /// asked for - or nothing when none was.
    /// </summary>
    private static int? EndedBehind(PlanRun run, StepResult result) => run.Results
        .Where(one => one is { Outcome: StepOutcome.Succeeded, Step.Operation: StepOperation.Terminate })
        .Select(one => one.Step)
        .FirstOrDefault(step => (step.TakesWithIt ?? []).Append(step.ServiceName).Contains(result.Step.ServiceName, StringComparer.OrdinalIgnoreCase))
        ?.ProcessId;
}
