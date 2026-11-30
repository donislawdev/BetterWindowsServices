namespace Bws.Core.Planning;

/// <summary>
/// Turns an ask to change the account an entry runs as into the steps that do it, and says what is worth knowing
/// before they run. Spec `C6`, backlog 555 part (c), the owner's decisions of 2026-11-25.
///
/// <b>Its own class for the reason <see cref="RecoveryPlan"/> is one</b>: nothing is in the way of a write, and what
/// this kind needs instead is readings - what the account is, what rights it holds, what the entry runs as now.
///
/// <b>The steps go in the order that makes a failure cheapest</b>: the password is tried first, so a wrong one changes
/// nothing at all, then the right is granted, so an interruption before the write leaves only an unused right, then the
/// account is written. A restart, when asked for, is a restart plan of the same entry laid after them.
/// </summary>
internal static partial class AccountPlan
{
    /// <summary>ERROR_INVALID_DATA - the number an entry holding no account at all is refused with.</summary>
    private const int InvalidData = 13;

    /// <summary>The plan of an account change, or the refusal that stands in for one.</summary>
    /// <param name="restart">
    /// Builds the restart plan of the entry, when one is asked for - <see cref="PlanBuilder.Build"/> itself, so the
    /// restart riding on an account change is exactly the plan <c>bws restart</c> makes, refusals included.
    /// </param>
    internal static OperationPlan Planned(
        ServiceAction action,
        ScmEntry target,
        IReadOnlyList<ScmEntry> entries,
        IAccountReader reader,
        Func<ServiceAction, OperationPlan> restart)
    {
        // THE SAME KIND OF LOUD AS PlanBuilder.ThrowIfNobodyCouldAsk: neither interface sends an account change without
        // an account, so a sentence for it would be text nobody can ever read.
        if (action.Account is not { } asked)
        {
            throw new ArgumentException("An account change needs an account to write.", nameof(action));
        }

        if (target.PerUserRole != PerUserRole.None)
        {
            return Refused(action, new PlanProblem(PlanProblemKind.PerUserAccount, action.ServiceName));
        }

        var computer = Environment.MachineName;
        var (refusal, account, found) = Resolve(asked.Account, target.ServiceName, reader, computer);

        if (refusal is not null)
        {
            return Refused(action, refusal);
        }

        var (unread, now) = Now(target, reader, computer);

        if (unread is not null)
        {
            return Refused(action, unread);
        }

        var relog = new Relog(action, target, account!, found, now!, computer);
        var warnings = new List<PlanWarning>();
        var (removal, steps) = Steps(relog, reader, warnings);

        if (removal is not null)
        {
            return Refused(action, removal);
        }

        AddWarnings(warnings, relog, entries);

        return Restarted(relog, steps, warnings, restart);
    }

    /// <summary>
    /// The password try, the grant and the write, in that order, and the step taking a right back when one is asked
    /// for - or the refusal of the account it names.
    /// </summary>
    private static (PlanProblem? Refusal, List<PlanStep> Steps) Steps(Relog relog, IAccountReader reader, List<PlanWarning> warnings)
    {
        var (target, account) = (relog.Target, relog.Account);
        var steps = new List<PlanStep>();

        if (account.NeedsPassword)
        {
            steps.Add(Step(target, StepOperation.CheckPassword, new AccountStep(account)));
        }

        if (account.NeedsLogonRight)
        {
            steps.Add(Step(target, StepOperation.GrantLogonRight, new AccountStep(account)));
            AddRightWarnings(warnings, target, account, reader);
        }

        steps.Add(Step(target, StepOperation.SetAccount, new AccountStep(account, relog.Now.From, relog.Drops, relog.Now.Before?.Sid)));

        if (relog.Action.Account!.RemoveLogonRightFrom is not { } removing)
        {
            return (null, steps);
        }

        var (refused, taking) = Removal(removing, relog, reader, warnings);

        if (taking is not null)
        {
            steps.Add(taking);
        }

        return (refused, steps);
    }

    /// <summary>
    /// The plan with the restart laid after the write when one is asked for and the entry is running - and the sentence
    /// offering it, or saying there is nothing to restart, when not.
    /// </summary>
    private static OperationPlan Restarted(
        Relog relog, List<PlanStep> steps, List<PlanWarning> warnings, Func<ServiceAction, OperationPlan> restart)
    {
        var asked = relog.Action.Account!;

        if (!asked.Restart && relog.Running && (!relog.Same || relog.Account.NeedsPassword))
        {
            warnings.Add(new PlanWarning(PlanWarningKind.RunsAsOldUntilRestart, relog.Target.ServiceName));
        }

        if (asked.Restart && !relog.Running)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.NothingToRestart, relog.Target.ServiceName));
        }

        if (asked.Restart && relog.Running)
        {
            var restarting = restart(new ServiceAction(ActionKind.Restart, relog.Target.ServiceName, relog.Action.IncludeDependents));

            if (!restarting.IsRunnable)
            {
                return new OperationPlan { Action = relog.Action, Steps = [], Warnings = [], Problems = restarting.Problems };
            }

            steps.AddRange(restarting.Steps);
            warnings.AddRange(restarting.Warnings);
        }

        CriticalEntries.AddWarnings(warnings, relog.Target, relog.Action, []);

        return new OperationPlan { Action = relog.Action, Steps = steps, Warnings = warnings, Problems = [] };
    }

    /// <summary>
    /// The step taking the right back, the sentence saying why there is none, or the refusal of the account named.
    ///
    /// <b>Asked of the machine after this plan, not before it</b>: the entry is set to the new account once the plan
    /// runs, so it is not counted among the users of the old one - and it IS counted when the new account is the one
    /// named. The run asks the same question again just before the step, of the machine as it is then.
    /// </summary>
    private static (PlanProblem? Refusal, PlanStep? Step) Removal(string typed, Relog relog, IAccountReader reader, List<PlanWarning> warnings)
    {
        var target = relog.Target;
        var (refusal, named, _) = Resolve(typed, target.ServiceName, reader, relog.Computer);

        if (refusal is not null)
        {
            return (refusal, null);
        }

        if (!named!.NeedsLogonRight)
        {
            return (new PlanProblem(PlanProblemKind.LogonRightNotRemovable, target.ServiceName, [typed]), null);
        }

        var users = reader.SetToRunAs(named.Sid);

        if (!users.IsPresent)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightUseUnreadable, target.ServiceName, [named.Name]));
        }
        else if (After(users.Value!, named, relog) is { Count: > 0 } after)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightKept, target.ServiceName, [named.Name, .. after]));

            return (null, null);
        }

        // A right taken from the account the entry leaves comes back with the entry: putting it back grants the right
        // to the account it returns to. Taken from any other account, nothing this tool prints gives it back.
        if (named.Sid != relog.Now.Before?.Sid)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightNoWayBack, target.ServiceName, [named.Name]));
        }

        return (null, Step(target, StepOperation.RemoveLogonRight, new AccountStep(named)));
    }

    /// <summary>The services set to run as the account once the plan has run - the entry left out, or counted when the account is its new one.</summary>
    private static List<string> After(IReadOnlyList<string> users, ServiceAccount named, Relog relog) =>
    [
        .. users.Where(name => !string.Equals(name, relog.Target.ServiceName, StringComparison.OrdinalIgnoreCase)),
        .. named.Sid == relog.Account.Sid ? [relog.Target.ServiceName] : Array.Empty<string>()
    ];

    private static PlanStep Step(ScmEntry target, StepOperation operation, AccountStep account) =>
        PlanSteps.Made(target, operation, StepReason.Requested) with { Account = account };

    private static OperationPlan Refused(ServiceAction action, PlanProblem problem) =>
        new() { Action = action, Steps = [], Warnings = [], Problems = [problem] };

    /// <summary>
    /// The account a typed name stands for, or the refusal that says why there is none - the spelling first, then the
    /// built-in accounts this tool names itself, then Windows.
    /// </summary>
    internal static (PlanProblem? Refusal, ServiceAccount? Account, AccountIdentity? Found) Resolve(
        string typed, string serviceName, IAccountReader reader, string computer)
    {
        var (spelling, written) = AccountSpelling.Written(typed, serviceName);

        if (spelling is { } wrong)
        {
            return (new PlanProblem(wrong, serviceName, [typed]), null, null);
        }

        if (AccountSpelling.Known(written) is { } known)
        {
            return (null, known, null);
        }

        var found = reader.Find(AccountSpelling.ForLookup(written, computer));

        if (found.Outcome == ReadOutcome.Absent)
        {
            return (new PlanProblem(PlanProblemKind.AccountNotFound, serviceName, [typed]), null, null);
        }

        if (!found.IsPresent)
        {
            return (new PlanProblem(PlanProblemKind.AccountUnresolvable, serviceName, [typed], ErrorCode: found.ErrorCode, Error: found.Reason), null, null);
        }

        return AccountSpelling.KindOf(found.Value!, computer) is { } kind
            ? (null, new ServiceAccount(written, found.Value!.Sid, kind), found.Value)
            : (new PlanProblem(PlanProblemKind.NotAnAccount, serviceName, [typed]), null, null);
    }

    /// <summary>
    /// What the entry runs as now and whether it carries the interactive flag, read fresh - or the refusal saying it
    /// could not be, with the system's words.
    ///
    /// <b>No falling back to the listing's account</b>: the flag is not in the listing, and an unread flag read as
    /// "not set" is a write Windows refuses (87) after the password was tried and the right granted. An empty account
    /// is refused the same way, as data no service holds - there is no spelling to name on the way back.
    /// </summary>
    private static (PlanProblem? Unread, EntryNow? Now) Now(ScmEntry target, IAccountReader reader, string computer)
    {
        var logon = reader.ReadLogon(target.ServiceName);

        if (logon.IsPresent)
        {
            var from = logon.Value!.Account;

            return (null, new EntryNow(from, Existing(from, reader, computer), logon.Value.Interactive));
        }

        var code = logon.Outcome == ReadOutcome.Absent ? InvalidData : logon.ErrorCode;

        return (new PlanProblem(PlanProblemKind.AccountUnread, target.ServiceName, [],
            ErrorCode: code, Error: logon.Reason ?? ManagerTerms.Describe(code)), null);
    }

    /// <summary>
    /// The account the entry runs as now, by its SID - or nothing when it cannot be told, and then the plan says nothing
    /// that depends on it. Spelled as the manager holds it, which is a spelling no rule here is asked to refuse.
    /// </summary>
    private static ServiceAccount? Existing(string spelled, IAccountReader reader, string computer)
    {
        if (AccountSpelling.Known(spelled) is { } known)
        {
            return known;
        }

        var found = reader.Find(AccountSpelling.ForLookup(spelled, computer));

        return found.IsPresent && AccountSpelling.KindOf(found.Value!, computer) is { } kind
            ? new ServiceAccount(spelled, found.Value!.Sid, kind)
            : null;
    }

    /// <summary>What the entry runs as when the plan is built: the spelling the manager holds, that account if it could be told, and the interactive flag.</summary>
    private sealed record EntryNow(string From, ServiceAccount? Before, bool Interactive);

    /// <summary>One account change, read once - the ask, the entry, the account it is to run as, and the entry now.</summary>
    /// <param name="Found">What Windows answered for the account, or nothing for a built-in one named without asking.</param>
    private sealed record Relog(ServiceAction Action, ScmEntry Target, ServiceAccount Account, AccountIdentity? Found, EntryNow Now, string Computer)
    {
        /// <summary>Whether the entry already runs as this account, by SID.</summary>
        internal bool Same => Now.Before is not null && Now.Before.Sid == Account.Sid;

        /// <summary>Whether the write takes the interactive flag away - which only LocalSystem may keep.</summary>
        internal bool Drops => Now.Interactive && Account.Kind != AccountKind.LocalSystem;

        /// <summary>Whether the entry is running or on its way to it, so a write leaves it running as the old account.</summary>
        internal bool Running => Target.Status is not (EntryStatus.Stopped or EntryStatus.StopPending);
    }
}
