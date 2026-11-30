namespace Bws.Core.Planning;

/// <summary>
/// The sentences an account change produces before it runs - each one a fact the throwaway machine showed on
/// 2026-11-25 that the manager itself would not say until a start failed.
/// </summary>
internal static partial class AccountPlan
{
    /// <summary>
    /// What the new account's rights say about the step granting one: already there, denied beside it, or unknown.
    ///
    /// <b>Only rights granted directly</b> - the local security authority answers nothing about a right held through a
    /// group here, so an account holding it that way is granted it again directly. Harmless, and the step says it
    /// grants rather than that the account lacked it.
    /// </summary>
    private static void AddRightWarnings(List<PlanWarning> warnings, ScmEntry target, ServiceAccount account, IAccountReader reader)
    {
        var rights = reader.RightsOf(account.Sid);

        if (rights.Outcome is ReadOutcome.Denied or ReadOutcome.NotRead)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightUnreadable, target.ServiceName, [account.Name]));

            return;
        }

        var held = rights.IsPresent ? rights.Value! : [];

        if (held.Contains(LogonRights.Service, StringComparer.OrdinalIgnoreCase))
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightHeld, target.ServiceName, [account.Name]));
        }

        if (held.Contains(LogonRights.DenyService, StringComparer.OrdinalIgnoreCase))
        {
            warnings.Add(new PlanWarning(PlanWarningKind.LogonRightDenied, target.ServiceName, [account.Name]));
        }
    }

    /// <summary>The sentences about the write itself and what surrounds it.</summary>
    private static void AddWarnings(List<PlanWarning> warnings, Relog relog, IReadOnlyList<ScmEntry> entries)
    {
        var (target, account, found, before, same) = (relog.Target, relog.Account, relog.Found, relog.Now.Before, relog.Same);

        if (same)
        {
            // The account is the same one, so the only thing a write can change is the password it starts with - a
            // rotation, which is legal and common, or nothing at all.
            warnings.Insert(0, new PlanWarning(
                account.NeedsPassword ? PlanWarningKind.PasswordOnly : PlanWarningKind.AlreadyThere, target.ServiceName));
        }

        if (relog.Drops)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.InteractiveDropped, target.ServiceName));
        }

        if (!same && Neighbours(target, entries) is { Count: > 0 } neighbours)
        {
            warnings.Add(new PlanWarning(PlanWarningKind.NeighboursKeepOldAccount, target.ServiceName, neighbours));
        }

        if (account.NeedsLogonRight && found is not null && !AccountSpelling.IsThisComputer(found.Domain, relog.Computer))
        {
            warnings.Add(new PlanWarning(PlanWarningKind.DomainPolicyMayReplace, target.ServiceName, [account.Name]));
        }

        if (!same && before is { NeedsPassword: true })
        {
            warnings.Add(new PlanWarning(PlanWarningKind.WayBackAsksPassword, target.ServiceName, [before.Name]));
        }
    }

    /// <summary>
    /// The entries living in the same process as this one, which run as the account it has now - by the process number
    /// the listing read, so an entry not running has none.
    /// </summary>
    private static List<string> Neighbours(ScmEntry target, IReadOnlyList<ScmEntry> entries)
    {
        if (target.ProcessId is not { IsPresent: true, Value: > 0 } held)
        {
            return [];
        }

        return
        [
            .. entries
                .Where(entry => entry.ProcessId is { IsPresent: true } other && other.Value == held.Value
                    && !string.Equals(entry.ServiceName, target.ServiceName, StringComparison.OrdinalIgnoreCase))
                .Select(entry => entry.ServiceName)
        ];
    }
}
