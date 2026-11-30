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
            StepOperation.SetAccount => Writing(step, halt, password),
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
    /// which is what tells a run that granted it from one that did not.
    ///
    /// <b>A right that cannot be read is not granted</b>: Windows answers success for a right already held (measured),
    /// so a grant made blind would look like a right this run gave, and the way back would take away a right somebody
    /// else had granted. Refused in our own words, before anything is written.
    /// </summary>
    private (SkipReason? Skip, ControlAnswer? Answer) Granting(ServiceAccount account, Halt halt, StepReason reason)
    {
        var held = control.ReadLogonRight(account.Sid);

        if (!held.IsPresent)
        {
            return (null, ControlAnswer.Refused(held.ErrorCode, RightNotReadAgain));
        }

        if (held.Value)
        {
            return (SkipReason.AlreadyThere, null);
        }

        // The last look at Stop, after the reading - the rule RunStep keeps before a request (logic report R09).
        return halt.Unasked(reason) ? (SkipReason.Cancelled, null) : (null, control.GrantLogonRight(account.Sid));
    }

    /// <summary>
    /// The account written - after one more look at what the entry runs as, so an account somebody changed after the
    /// preview is refused rather than written over, the rule recovery keeps (logic report R05): written over, their
    /// change would be gone unseen, and the way back would put back what the preview found rather than what was there.
    ///
    /// <b>Nothing to compare when the step carries nothing read for the preview</b>, and then the write goes ahead the
    /// way a recovery write with nothing read does. A plan built here always carries it.
    /// </summary>
    private (SkipReason? Skip, ControlAnswer? Answer) Writing(PlanStep step, Halt halt, AccountPassword? password)
    {
        var account = step.Account!;

        if (account.Account.NeedsPassword && password is null)
        {
            return (null, ControlAnswer.Refused(0, NoPassword));
        }

        if (account.From is not null)
        {
            var now = control.ReadLogon(step.ServiceName);

            if (!now.IsPresent || Changed(account, now.Value!))
            {
                return (null, now.IsPresent
                    ? ControlAnswer.Refused(0, AccountChangedSince)
                    : ControlAnswer.Refused(now.ErrorCode, AccountNotReadAgain));
            }

            // The last look at Stop, after the reading - the rule RunStep keeps before a request (logic report R09).
            if (halt.Unasked(step.Reason))
            {
                return (SkipReason.Cancelled, null);
            }
        }

        return (null, control.ConfigureAccount(step.ServiceName, account, account.Account.NeedsPassword ? password : null));
    }

    /// <summary>
    /// Whether the entry is no longer what the plan was built on: another account, or the interactive flag changed where
    /// the new account cannot keep it. The account by its spelling - the manager keeps the spelling it is given
    /// (measured 2026-11-25), so any write by somebody else shows.
    /// </summary>
    private static bool Changed(AccountStep step, EntryLogon now) =>
        !string.Equals(now.Account, step.From, StringComparison.OrdinalIgnoreCase)
        || (step.Account.Kind != AccountKind.LocalSystem && now.Interactive != step.DropsInteractive);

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

    private const string RightNotReadAgain =
        "Whether this account already has the right to log on as a service could not be read just before granting it, "
        + "so it was not granted and the account was not written. Ask again.";

    private const string AccountChangedSince =
        "The account this entry runs as changed after the plan was built, so nothing was written over it. "
        + "Ask again to build a plan against the machine as it is now.";

    private const string AccountNotReadAgain =
        "The account this entry runs as could not be read just before writing it, so nothing was written. Ask again.";
}
