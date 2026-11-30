using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// What a plan says about an account change - its refusals and its sentences. Since 2026-11-30 (backlog 555 part c).
///
/// <b>The last link of the chain of switches</b>, reached from the pause ones: what this one does not know throws, so a
/// kind with no sentence never borrows one. The account a sentence is about is the first name the warning or the
/// refusal carries, and the entry is always the service the plan is for.
/// </summary>
internal static partial class PlanText
{
    private static string Relogging(PlanWarning warning) => warning.Kind switch
    {
        PlanWarningKind.RunsAsOldUntilRestart => Texts.Of("cli.plan.warning.runsAsOldUntilRestart", warning.ServiceName),
        PlanWarningKind.NothingToRestart => Texts.Of("cli.plan.warning.nothingToRestart", warning.ServiceName),
        PlanWarningKind.InteractiveDropped => Texts.Of("cli.plan.warning.interactiveDropped", warning.ServiceName),
        PlanWarningKind.NeighboursKeepOldAccount => Texts.Of(
            Count("cli.plan.warning.neighboursKeepOldAccount", warning), warning.ServiceName, Join(warning.Related)),
        PlanWarningKind.PasswordOnly => Texts.Of("cli.plan.warning.passwordOnly", warning.ServiceName),
        PlanWarningKind.CriticalAccount => Texts.Of("cli.plan.warning.criticalAccount", warning.ServiceName),

        // The account first in Related, and for the right kept the services after it.
        PlanWarningKind.LogonRightKept => Texts.Of(
            warning.Related.Count == 2 ? "cli.plan.warning.logonRightKept.one" : "cli.plan.warning.logonRightKept.many",
            warning.ServiceName, warning.Related[0], Join([.. warning.Related.Skip(1)])),

        PlanWarningKind.LogonRightDenied or PlanWarningKind.LogonRightHeld or PlanWarningKind.LogonRightUnreadable
            or PlanWarningKind.DomainPolicyMayReplace or PlanWarningKind.WayBackAsksPassword
            or PlanWarningKind.LogonRightUseUnreadable or PlanWarningKind.LogonRightNoWayBack => Texts.Of(
                $"cli.plan.warning.{Camel(warning.Kind)}", warning.ServiceName, warning.Related[0]),

        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning.Kind, EquivalentCommand.Unhandled)
    };

    private static string Relogging(PlanProblem problem) => problem.Kind switch
    {
        PlanProblemKind.PerUserAccount => Texts.Of("cli.plan.problem.perUserAccount", problem.ServiceName),

        // Windows' own words and number, for the two refusals that are not ours.
        PlanProblemKind.AccountUnresolvable => Texts.Of(
            "cli.plan.problem.accountUnresolvable", problem.ServiceName, problem.Related[0], problem.Error ?? string.Empty, problem.ErrorCode),
        PlanProblemKind.AccountUnread => Texts.Of(
            "cli.plan.problem.accountUnread", problem.ServiceName, problem.Error ?? string.Empty, problem.ErrorCode),

        PlanProblemKind.AccountWithoutDomain or PlanProblemKind.AccountAsUpn or PlanProblemKind.VirtualAccountOfAnother
            or PlanProblemKind.AccountNotFound or PlanProblemKind.NotAnAccount
            or PlanProblemKind.LogonRightNotRemovable => Texts.Of(
                $"cli.plan.problem.{Camel(problem.Kind)}", problem.ServiceName, problem.Related[0]),

        _ => throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, EquivalentCommand.Unhandled)
    };
}
