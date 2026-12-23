using System.Text;
using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// What a plan that ends a process says about what comes after it - three warnings and three refusals,
/// since 2026-09-30 (stability report W-3, package B2), and from the same day's backlog 501 the delays of
/// the restarts and the line after a run naming who comes back.
///
/// <b>Its own file, reached from the discard arm of the two switches beside it</b>, so that neither grows:
/// the window's twin of the warning switch stands one fork under the complexity ceiling, and this side is
/// cut the same way so the two stay one shape. The named arms and the refusal at the end are the rule
/// those switches have kept since 2026-09-06 - a kind with no sentence throws rather than borrowing one.
/// </summary>
internal static partial class PlanText
{
    private static string Aftermath(PlanWarning warning) => warning.Kind switch
    {
        PlanWarningKind.RecoveryRestarts => Restarting(warning),

        PlanWarningKind.RecoveryRunsProgram => Texts.Of(
            Count("cli.plan.warning.recoveryRunsProgram", warning),
            warning.ServiceName, warning.Related.Count, Join(warning.Related)),

        PlanWarningKind.RecoveryUnnamed => Texts.Of(
            Count("cli.plan.warning.recoveryUnnamed", warning),
            warning.ServiceName, warning.Related.Count, Join(warning.Related)),

        // What a recovery write says, and the refusal for a kind with no sentence, since 2026-11-24.
        _ => Recovering(warning)
    };

    /// <summary>
    /// The restart warning, with WHEN beside every name since 2026-09-30 (backlog 501) and WHICH FAILURES
    /// since 2026-10-07 (backlog 541, the owner's decision of that day).
    ///
    /// <b>Two shapes, and the old one is untouched.</b> When every entry's list restarts it on every failure the
    /// sentence is the one it always was, ending in the bare name a person copies for sc.exe. When one does not
    /// - Spooler's restart, restart, nothing, 190 of 204 lists on the owner's machine - its name says on which
    /// failures, a clause says when the count starts again, and the sc.exe line goes: sc.exe prints no line for
    /// an item that does nothing, so it shows Spooler's list as two restarts, which reads as "every failure".
    /// </summary>
    private static string Restarting(PlanWarning warning)
    {
        var names = Join([.. warning.Related.Select(name => Phrases.ComingBack.Later(name, warning.Restarts))]);

        return Phrases.ComingBack.Counted(warning.Restarts) is { } counted
            ? Texts.Of(
                Count("cli.plan.warning.recoveryRestarts.some", warning),
                warning.ServiceName,
                warning.Related.Count,
                names,
                Texts.Of("cli.plan.recovery.unsaid", counted))
            : Texts.Of(
                Count("cli.plan.warning.recoveryRestarts", warning),
                warning.ServiceName,
                warning.Related.Count,
                names,
                warning.Related.FirstOrDefault() ?? warning.ServiceName);
    }

    /// <summary>
    /// The four refusals - the fourth since 2026-10-27, neighbours the manager did not list (logic report R04).
    /// <b>An unreadable consequence with no names is the process itself</b> - whether it is critical could not
    /// be read - so it gets a sentence of its own rather than an empty list.
    /// </summary>
    private static string Aftermath(PlanProblem problem) => problem.Kind switch
    {
        PlanProblemKind.ProcessIsCritical => Texts.Of("cli.plan.problem.processIsCritical", problem.ServiceName),

        PlanProblemKind.RecoveryRestartsComputer => Texts.Of(
            problem.Related.Count == 1
                ? "cli.plan.problem.recoveryRestartsComputer.one"
                : "cli.plan.problem.recoveryRestartsComputer.many",
            problem.ServiceName, Join(problem.Related)),

        PlanProblemKind.AftermathUnreadable => Texts.Of(
            problem.Related.Count == 0
                ? "cli.plan.problem.aftermathUnreadable.process"
                : problem.Related.Count == 1
                    ? "cli.plan.problem.aftermathUnreadable.one"
                    : "cli.plan.problem.aftermathUnreadable.many",
            problem.ServiceName, Join(problem.Related)),

        // No names is the list of names itself refused, logic report R04.
        PlanProblemKind.NeighboursUnreadable => Texts.Of(
            problem.Related.Count == 0
                ? "cli.plan.problem.neighboursUnreadable.list"
                : problem.Related.Count == 1
                    ? "cli.plan.problem.neighboursUnreadable.one"
                    : "cli.plan.problem.neighboursUnreadable.many",
            problem.ServiceName, Join(problem.Related)),

        // What a recovery write refuses, and the refusal for a kind with no sentence, since 2026-11-24.
        _ => Recovering(problem)
    };

    /// <summary>
    /// The line after a run that ended a process, naming who Windows starts again and when - nothing when
    /// nobody comes back. Since 2026-09-30, backlog 501: <see cref="PlanRun.ComingBack"/> decides who.
    ///
    /// <b>Its own paragraph under the steps</b>, beside the line about a manager that outran the limit,
    /// because both are about what the steps above did not show. The warnings repeated further down say
    /// what the plan expected, and this says what is still to come once the run is over.
    /// </summary>
    private static void AddComingBack(StringBuilder text, PlanRun? run)
    {
        if (run?.ComingBack is not { Count: > 0 } back)
        {
            return;
        }

        var target = run.Plan.Action.ServiceName;
        var names = Join([.. back.Select(one => Phrases.ComingBack.Later(one.ServiceName, back))]);

        // The same two shapes as the warning, and for the same reason (backlog 541): an entry restarted on
        // some failures only is not "started again" - it is started again if this was one of them.
        var counted = Phrases.ComingBack.Counted(back) is { } clauses ? Texts.Of("cli.run.recovery.unsaid", clauses) : null;

        text.AppendLine();
        text.AppendLine((back.Count, counted) switch
        {
            (1, null) => Texts.Of("cli.run.comesBack.one", target, names),
            (_, null) => Texts.Of("cli.run.comesBack.many", target, back.Count, names),
            (1, { } said) => Texts.Of("cli.run.comesBack.some.one", target, names, said),
            (_, { } said) => Texts.Of("cli.run.comesBack.some.many", target, back.Count, names, said)
        });
    }
}
