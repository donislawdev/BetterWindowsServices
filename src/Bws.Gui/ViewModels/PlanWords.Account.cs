using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What a plan says about an account change - its refusals, its sentences, the words of its four steps and their
/// failures. Since 2026-11-30 (backlog 555 part c) - the terminal's PlanText.Account says the same.
///
/// <b>The last link of the chain of switches</b>, reached from the pause ones: what this one does not know throws, so a
/// kind with no sentence never borrows one. Each key is written out inside the call, for the reason the head of the
/// warning switch gives. The account a sentence is about is the first name the warning or the refusal carries.
/// </summary>
internal static partial class PlanWords
{
    private static string Relogging(PlanWarning warning) => warning.Kind switch
    {
        PlanWarningKind.RunsAsOldUntilRestart => Texts.Of("gui.plan.warning.runsAsOldUntilRestart", warning.ServiceName),
        PlanWarningKind.NothingToRestart => Texts.Of("gui.plan.warning.nothingToRestart", warning.ServiceName),
        PlanWarningKind.InteractiveDropped => Texts.Of("gui.plan.warning.interactiveDropped", warning.ServiceName),
        PlanWarningKind.NeighboursKeepOldAccount => warning.Related.Count == 1
            ? Texts.Of("gui.plan.warning.neighboursKeepOldAccount.one", warning.ServiceName, Listed(warning.Related))
            : Texts.Of("gui.plan.warning.neighboursKeepOldAccount.many", warning.ServiceName, Listed(warning.Related)),
        PlanWarningKind.DomainPolicyMayReplace => Texts.Of("gui.plan.warning.domainPolicyMayReplace", warning.ServiceName, warning.Related[0]),
        PlanWarningKind.WayBackAsksPassword => Texts.Of("gui.plan.warning.wayBackAsksPassword", warning.ServiceName, warning.Related[0]),
        PlanWarningKind.PasswordOnly => Texts.Of("gui.plan.warning.passwordOnly", warning.ServiceName),
        PlanWarningKind.CriticalAccount => Texts.Of("gui.plan.warning.criticalAccount", warning.ServiceName),
        _ => Righting(warning)
    };

    /// <summary>
    /// The sentences about the right to log on as a service - the last link of the chain, so what this one does not
    /// know throws.
    /// </summary>
    private static string Righting(PlanWarning warning) => warning.Kind switch
    {
        PlanWarningKind.LogonRightDenied => Texts.Of("gui.plan.warning.logonRightDenied", warning.ServiceName, warning.Related[0]),
        PlanWarningKind.LogonRightHeld => Texts.Of("gui.plan.warning.logonRightHeld", warning.ServiceName, warning.Related[0]),
        PlanWarningKind.LogonRightUnreadable => Texts.Of("gui.plan.warning.logonRightUnreadable", warning.ServiceName, warning.Related[0]),

        // The account first in Related, and the services set to run as it after.
        PlanWarningKind.LogonRightKept => warning.Related.Count == 2
            ? Texts.Of("gui.plan.warning.logonRightKept.one", warning.ServiceName, warning.Related[0], warning.Related[1])
            : Texts.Of("gui.plan.warning.logonRightKept.many", warning.ServiceName, warning.Related[0], Listed([.. warning.Related.Skip(1)])),

        PlanWarningKind.LogonRightUseUnreadable => Texts.Of("gui.plan.warning.logonRightUseUnreadable", warning.ServiceName, warning.Related[0]),
        PlanWarningKind.LogonRightNoWayBack => Texts.Of("gui.plan.warning.logonRightNoWayBack", warning.ServiceName, warning.Related[0]),

        _ => throw new ArgumentOutOfRangeException(nameof(warning), warning.Kind, EquivalentCommand.Unhandled)
    };

    private static string Relogging(PlanProblem problem) => problem.Kind switch
    {
        PlanProblemKind.PerUserAccount => Texts.Of("gui.plan.problem.perUserAccount", problem.ServiceName),
        PlanProblemKind.AccountWithoutDomain => Texts.Of("gui.plan.problem.accountWithoutDomain", problem.ServiceName, problem.Related[0]),
        PlanProblemKind.AccountAsUpn => Texts.Of("gui.plan.problem.accountAsUpn", problem.ServiceName, problem.Related[0]),
        PlanProblemKind.VirtualAccountOfAnother => Texts.Of("gui.plan.problem.virtualAccountOfAnother", problem.ServiceName, problem.Related[0]),
        PlanProblemKind.AccountNotFound => Texts.Of("gui.plan.problem.accountNotFound", problem.ServiceName, problem.Related[0]),

        // Windows' own words and number, for the two refusals that are not ours.
        PlanProblemKind.AccountUnresolvable => Texts.Of(
            "gui.plan.problem.accountUnresolvable", problem.ServiceName, problem.Related[0], problem.Error ?? string.Empty, problem.ErrorCode),
        PlanProblemKind.AccountUnread => Texts.Of(
            "gui.plan.problem.accountUnread", problem.ServiceName, problem.Error ?? string.Empty, problem.ErrorCode),

        PlanProblemKind.NotAnAccount => Texts.Of("gui.plan.problem.notAnAccount", problem.ServiceName, problem.Related[0]),
        PlanProblemKind.LogonRightNotRemovable => Texts.Of("gui.plan.problem.logonRightNotRemovable", problem.ServiceName, problem.Related[0]),

        _ => throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, EquivalentCommand.Unhandled)
    };

    /// <summary>
    /// A failed account step, in a sentence of its own - "Spooler would not try the password" is what the shared
    /// template would make of it. A timeout cannot arrive here: each of the four is done when its call returns.
    /// </summary>
    private static string Relogged(StepResult result) => result.Step.Operation switch
    {
        StepOperation.CheckPassword => Texts.Of(
            "gui.plan.failure.passwordRefused", result.Step.ServiceName, result.Step.Account!.Account.Name, result.Error ?? string.Empty),
        StepOperation.GrantLogonRight => Texts.Of(
            "gui.plan.failure.rightNotGranted", result.Step.ServiceName, result.Step.Account!.Account.Name, result.Error ?? string.Empty),
        StepOperation.RemoveLogonRight => Texts.Of(
            "gui.plan.failure.rightKept", result.Step.ServiceName, result.Step.Account!.Account.Name, result.Error ?? string.Empty),
        _ => Texts.Of(
            "gui.plan.failure.accountNotChanged", result.Step.ServiceName, result.Step.Account!.Account.Name, result.Error ?? string.Empty)
    };

    /// <summary>One account step as the plan lists it - the number, what happens, the entry and the account, the reason.</summary>
    internal static string AccountStep(StepOperation operation, int number, string entry, string account, string reason) => operation switch
    {
        StepOperation.CheckPassword => Texts.Of("gui.plan.step.checkPassword", number, entry, account, reason),
        StepOperation.GrantLogonRight => Texts.Of("gui.plan.step.grantLogonRight", number, entry, account, reason),
        StepOperation.SetAccount => Texts.Of("gui.plan.step.setAccount", number, entry, account, reason),
        StepOperation.RemoveLogonRight => Texts.Of("gui.plan.step.removeLogonRight", number, entry, account, reason),
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, EquivalentCommand.Unhandled)
    };

    /// <summary>Whether a step is one of the four of an account change.</summary>
    private static bool Relogs(StepOperation operation) =>
        operation is StepOperation.CheckPassword or StepOperation.GrantLogonRight
            or StepOperation.SetAccount or StepOperation.RemoveLogonRight;
}
