namespace Bws.Core.Planning;

/// <summary>
/// The way back from an account change - backlog 555 part (c), the owner's decisions of 2026-11-25. A file of its own
/// because <see cref="NetEffect.Tally"/> stands near the length ceiling, and because the answer is a fourth kind: an
/// account and, sometimes, a right.
/// </summary>
public static partial class NetEffect
{
    /// <summary>
    /// For each entry whose account a run wrote or for which it granted a right, the change that puts it back, and the
    /// position it sorts by.
    ///
    /// <b>The account goes back to what the plan found</b>, spelled as the manager held it - when the write landed on
    /// another account. The same account is told by its SID where the plan could read one (rule 3), and by the spelling
    /// where it could not. A write of the same account changed only the password, which no line can put back.
    ///
    /// <b>The right goes back only when THIS run granted it</b> - a grant step that succeeded, not one that found the
    /// right already there. Taking back a right somebody else granted could stop their service starting, which is why
    /// the owner chose to name the account outright: the line carries <c>--remove-logon-right</c> and the account, and
    /// the plan built from it takes the right back only once no service is set to run as that account.
    ///
    /// <b>A right granted and an account NOT written still has a line</b>: the account the entry has now, written over
    /// itself, and the right taken back - the state (T) of the analysis, a run interrupted between the two steps.
    ///
    /// <b>A right this run took away has no line of its own</b>: when the entry leaves that account, the account line
    /// grants it again, and taken from any other account the plan said beforehand that nothing gives it back
    /// (<see cref="PlanWarningKind.LogonRightNoWayBack"/>).
    /// </summary>
    private static List<(string Name, AccountChange Back, int When)> Accounts(IEnumerable<StepResult> results)
    {
        var lines = new List<(string Name, AccountChange Back, int When)>();
        var indexed = results.Select((result, at) => (result, at)).Where(one => one.result.Step.Account is not null).ToList();

        foreach (var entry in indexed.GroupBy(one => one.result.Step.ServiceName, StringComparer.OrdinalIgnoreCase))
        {
            var write = entry.FirstOrDefault(one => one.result.Step.Operation == StepOperation.SetAccount);
            var grant = entry.FirstOrDefault(one =>
                one.result.Step.Operation == StepOperation.GrantLogonRight && one.result.Outcome == StepOutcome.Succeeded);

            if (write.result?.Step.Account is not { From: { } from } wrote)
            {
                continue;
            }

            var landed = write.result.Outcome == StepOutcome.Succeeded && !Same(wrote, wrote.Account);
            // A right granted to the account the entry already ran as is a right that entry needs - a password changed on
            // an account that lacked it. Taking it back would stop the entry starting, so the line leaves it.
            var granted = grant.result is not null && !Same(wrote, grant.result.Step.Account!.Account);

            if (!landed && !granted)
            {
                continue;
            }

            lines.Add((
                entry.Key,
                new AccountChange(from, RemoveLogonRightFrom: granted ? grant.result!.Step.Account!.Account.Name : null),
                landed ? write.at : grant.at));
        }

        return lines;
    }

    /// <summary>Whether an account is the one the entry ran as - by SID when the plan read one, by spelling when not.</summary>
    private static bool Same(AccountStep wrote, ServiceAccount account) => wrote.FromSid is { } sid
        ? sid == account.Sid
        : string.Equals(wrote.From, account.Name, StringComparison.OrdinalIgnoreCase);
}
