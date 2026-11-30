namespace Bws.Core.Planning;

/// <summary>
/// The four steps of an account change - backlog 555 part (c), the owner's decisions of 2026-11-25. Each is done when
/// its call returns, like a start type, and each reads what it needs just before it acts and never works the plan out
/// again.
/// </summary>
public sealed partial class PlanRunner
{
    /// <summary>
    /// ERROR_LOGON_TYPE_NOT_GRANTED - the account may not log on this way, which Windows answers only once it has found
    /// the name and the password to match. A network logon refused for that reason is a password that works.
    /// NOT MEASURED that a wrong password never gets this answer - measured only with a right one, on a logon of the
    /// service kind, 2026-11-25.
    /// </summary>
    private const int LogonTypeNotGranted = 1385;

    /// <summary>Whether a step is one of the four account steps.</summary>
    private static bool Relogs(StepOperation operation) =>
        operation is StepOperation.CheckPassword or StepOperation.GrantLogonRight
            or StepOperation.SetAccount or StepOperation.RemoveLogonRight;

    /// <summary>One account step, and where the entry is once it is done.</summary>
    private StepResult Relog(PlanStep step, TimeSpan started, Halt halt, AccountPassword? password)
    {
        var account = step.Account!;

        var (skip, answer) = step.Operation switch
        {
            StepOperation.CheckPassword => (null, Tried(account.Account, password)),
            StepOperation.GrantLogonRight => Granting(account.Account, halt, step.Reason),
            StepOperation.RemoveLogonRight => Removing(account.Account, halt, step.Reason),
            StepOperation.SetAccount => (null, account.Account.NeedsPassword && password is null
                ? ControlAnswer.Refused(0, NoPassword)
                : control.ConfigureAccount(step.ServiceName, account, account.Account.NeedsPassword ? password : null)),
            _ => throw new ArgumentOutOfRangeException(nameof(step), step.Operation, EquivalentCommand.Unhandled)
        };

        var seen = control.Read(step.ServiceName);

        if (skip is { } because)
        {
            return Skipped(step, because, Where(seen), Holding(seen), Elapsed(started));
        }

        return answer!.Worked
            ? Result(step, StepOutcome.Succeeded, Where(seen), Holding(seen), Elapsed(started))
            : Refused(step, answer, Where(seen), Holding(seen), started);
    }

    /// <summary>
    /// The password tried, with an answer that counts 1385 as a password that works. No password is a refusal in our
    /// own words - neither interface lets a plan needing one run without it, so this is a shape rather than a moment.
    /// </summary>
    private ControlAnswer Tried(ServiceAccount account, AccountPassword? password)
    {
        if (password is null)
        {
            return ControlAnswer.Refused(0, NoPassword);
        }

        var answer = control.CheckPassword(account, password);

        return answer.ErrorCode == LogonTypeNotGranted ? ControlAnswer.Done() : answer;
    }

    /// <summary>
    /// The right granted - or, when the account already holds it directly, nothing done and the step "already there",
    /// which is what tells a run that granted it from one that did not. An unreadable right is granted all the same:
    /// granting one already held changes nothing (measured), and the local security authority says no on its own.
    /// </summary>
    private (SkipReason? Skip, ControlAnswer? Answer) Granting(ServiceAccount account, Halt halt, StepReason reason)
    {
        if (control.ReadLogonRight(account.Sid) is { IsPresent: true, Value: true })
        {
            return (SkipReason.AlreadyThere, null);
        }

        // The last look at Stop, after the reading - the rule RunStep keeps before a request (logic report R09).
        return halt.Unasked(reason) ? (SkipReason.Cancelled, null) : (null, control.GrantLogonRight(account.Sid));
    }

    /// <summary>
    /// The right taken back, when no service is set to run as the account now - asked again here, of the machine as it
    /// is, because the answer the plan was built on may be minutes old. A service using it, or a list that cannot be
    /// read in full, refuses in our own words and leaves the right where it is: a service that cannot start is worse
    /// than a right nobody uses.
    /// </summary>
    private (SkipReason? Skip, ControlAnswer? Answer) Removing(ServiceAccount account, Halt halt, StepReason reason)
    {
        var users = control.ReadSetToRunAs(account.Sid);

        if (!users.IsPresent)
        {
            return (null, ControlAnswer.Refused(users.ErrorCode, UsersNotReadAgain));
        }

        if (users.Value!.Count > 0)
        {
            return (null, ControlAnswer.Refused(0, string.Concat(Listed([.. users.Value]), StillSetToIt)));
        }

        if (control.ReadLogonRight(account.Sid) is { IsPresent: true, Value: false })
        {
            return (SkipReason.AlreadyThere, null);
        }

        return halt.Unasked(reason) ? (SkipReason.Cancelled, null) : (null, control.RemoveLogonRight(account.Sid));
    }

    private const string NoPassword =
        "No password was given for this account, so nothing was tried and nothing was written.";

    private const string UsersNotReadAgain =
        "Which services are set to run as this account could not be read in full just before taking its right away, "
        + "so the right was left where it is.";

    private const string StillSetToIt =
        " - set to run as this account now, so it keeps the right to log on as a service.";
}
