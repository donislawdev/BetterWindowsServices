using Bws.Core.Planning;

namespace Bws.Core.Tests.Fakes;

/// <summary>
/// Accounts on the fake machine: who exists, what rights each SID holds, what each entry runs as, and which passwords
/// work - the same machine the plan reads (it is the plan's <see cref="IAccountReader"/> as well) and the run writes
/// to. Since 2026-11-30, backlog 555 part (c). Every default is what the throwaway machine answered on 2026-11-25.
/// </summary>
internal sealed partial class FakeScmControl : IAccountReader
{
    private readonly Dictionary<string, Reading<AccountIdentity>> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<string>> _rights = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Reading<EntryLogon>> _logons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _passwords = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Every password tried, by the account it was tried for, with the characters it carried.</summary>
    internal List<(string Account, string Password)> PasswordTries { get; } = [];

    /// <summary>Every account written, in order, with the password it carried - nothing for an account written without one.</summary>
    internal List<(string Name, AccountStep Step, string? Password)> AccountWrites { get; } = [];

    /// <summary>Every right granted or taken back, in order.</summary>
    internal List<(string Sid, bool Granted)> RightWrites { get; } = [];

    /// <summary>The number the next account write is refused with, or nothing to let it land.</summary>
    internal int? AccountWriteRefusedWith { get; set; }

    /// <summary>The number every password try is answered with, or nothing to compare the password.</summary>
    internal int? PasswordAnswer { get; set; }

    /// <summary>The number the next right write is refused with, or nothing to let it land.</summary>
    internal int? RightRefusedWith { get; set; }

    /// <summary>The number every reading of rights is refused with - 5 without administrator rights, measured.</summary>
    internal int? RightsUnreadableWith { get; set; }

    /// <summary>The number every reading of who runs as whom is refused with.</summary>
    internal int? UsersUnreadableWith { get; set; }

    /// <summary>
    /// An account that exists, under the spelling the plan asks Windows for - <c>.\NAME</c> becomes this computer's
    /// name, as the plan turns it.
    /// </summary>
    internal FakeScmControl WithAccount(string spelled, string sid, AccountUse use = AccountUse.User)
    {
        var asked = AccountSpelling.ForLookup(spelled, Environment.MachineName);
        var slash = asked.IndexOf('\\', StringComparison.Ordinal);

        _names[asked] = Reading<AccountIdentity>.Present(new AccountIdentity(
            sid, use, slash < 0 ? string.Empty : asked[..slash], slash < 0 ? asked : asked[(slash + 1)..]));

        return this;
    }

    /// <summary>The password that works for an account, spelled as a plan writes it.</summary>
    internal FakeScmControl WithPassword(string spelled, string password)
    {
        _passwords[spelled] = password;
        return this;
    }

    /// <summary>A local group (an alias), as Windows numbers it - the product names only the two kinds it asks about.</summary>
    internal const AccountUse Alias = (AccountUse)4;

    /// <summary>A built-in or virtual account, as Windows numbers it.</summary>
    internal const AccountUse WellKnownGroup = (AccountUse)5;

    /// <summary>A name Windows cannot be asked about right now - a domain controller that does not answer, say.</summary>
    internal FakeScmControl WithUnresolvable(string spelled, int errorCode)
    {
        _names[AccountSpelling.ForLookup(spelled, Environment.MachineName)] = Reading<AccountIdentity>.Denied(errorCode, "The trust relationship failed.");
        return this;
    }

    /// <summary>A right held directly.</summary>
    internal FakeScmControl Holding(string sid, string right)
    {
        Rights(sid).Add(right);
        return this;
    }

    /// <summary>What an entry runs as now, and whether it carries the interactive flag.</summary>
    internal FakeScmControl RunningAs(string serviceName, string account, bool interactive = false)
    {
        _logons[serviceName] = Reading<EntryLogon>.Present(new EntryLogon(account, interactive));
        return this;
    }

    /// <summary>An entry whose account cannot be read now, with the number the manager refused it with.</summary>
    internal FakeScmControl LogonUnreadable(string serviceName, int errorCode)
    {
        _logons[serviceName] = Reading<EntryLogon>.Denied(errorCode, "Access is denied.");
        return this;
    }

    /// <summary>Whether a SID holds a right directly now.</summary>
    internal bool Holds(string sid, string right) => Rights(sid).Contains(right);

    /// <summary>What an entry runs as now.</summary>
    internal string? AccountOf(string serviceName) => ReadLogon(serviceName).ValueOr(null)?.Account;

    public Reading<AccountIdentity> Find(string name) =>
        _names.TryGetValue(name, out var found) ? found : Reading<AccountIdentity>.Absent();

    public Reading<IReadOnlyList<string>> RightsOf(string sid) => RightsUnreadableWith is { } refused
        ? Reading<IReadOnlyList<string>>.Denied(refused, "Access is denied.")
        : Reading<IReadOnlyList<string>>.Present([.. Rights(sid)]);

    /// <summary>An entry nobody set an account for runs as LocalSystem, which is most of a real machine.</summary>
    public Reading<EntryLogon> ReadLogon(string serviceName) =>
        _logons.GetValueOrDefault(serviceName, Reading<EntryLogon>.Present(new EntryLogon("LocalSystem", false)));

    public Reading<IReadOnlyList<string>> SetToRunAs(string sid)
    {
        if (UsersUnreadableWith is { } refused)
        {
            return Reading<IReadOnlyList<string>>.Denied(refused, "Access is denied.");
        }

        return Reading<IReadOnlyList<string>>.Present(
        [
            .. _logons
                .Where(pair => pair.Value.IsPresent && SidOf(pair.Value.Value!.Account) == sid)
                .Select(pair => pair.Key)
        ]);
    }

    public ControlAnswer CheckPassword(ServiceAccount account, AccountPassword password)
    {
        var given = new string(password.Terminated[..^1]);

        PasswordTries.Add((account.Name, given));

        if (PasswordAnswer is { } answer)
        {
            return answer == 0 ? ControlAnswer.Done() : ControlAnswer.Refused(answer, "The user name or password is incorrect.");
        }

        return _passwords.TryGetValue(account.Name, out var right) && right == given
            ? ControlAnswer.Done()
            : ControlAnswer.Refused(1326, "The user name or password is incorrect.");
    }

    public Reading<bool> ReadLogonRight(string sid) => RightsUnreadableWith is { } refused
        ? Reading<bool>.Denied(refused, "Access is denied.")
        : Reading<bool>.Present(Holds(sid, LogonRights.Service));

    public ControlAnswer GrantLogonRight(string sid) => WriteRight(sid, grant: true);

    public ControlAnswer RemoveLogonRight(string sid) => WriteRight(sid, grant: false);

    public Reading<IReadOnlyList<string>> ReadSetToRunAs(string sid) => SetToRunAs(sid);

    /// <summary>
    /// Writes the account the way the manager does - including its refusal of any account but LocalSystem beside the
    /// interactive flag (87, measured), so a plan that forgot to drop it fails here as it would on a machine.
    /// </summary>
    public ControlAnswer ConfigureAccount(string serviceName, AccountStep step, AccountPassword? password)
    {
        AccountWrites.Add((serviceName, step, password is null ? null : new string(password.Terminated[..^1])));

        if (AccountWriteRefusedWith is { } refused)
        {
            return ControlAnswer.Refused(refused, "Access is denied.");
        }

        var interactive = ReadLogon(serviceName) is { IsPresent: true } now && now.Value!.Interactive && !step.DropsInteractive;

        if (interactive && step.Account.Kind != AccountKind.LocalSystem)
        {
            return ControlAnswer.Refused(87, "The parameter is incorrect.");
        }

        _logons[serviceName] = Reading<EntryLogon>.Present(new EntryLogon(step.Account.Name, interactive));

        return ControlAnswer.Done();
    }

    private ControlAnswer WriteRight(string sid, bool grant)
    {
        RightWrites.Add((sid, grant));

        if (RightRefusedWith is { } refused)
        {
            return ControlAnswer.Refused(refused, "Access is denied.");
        }

        if (grant)
        {
            Rights(sid).Add(LogonRights.Service);
        }
        else
        {
            Rights(sid).Remove(LogonRights.Service);
        }

        return ControlAnswer.Done();
    }

    private HashSet<string> Rights(string sid)
    {
        if (!_rights.TryGetValue(sid, out var held))
        {
            _rights[sid] = held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        return held;
    }

    private string? SidOf(string spelled) =>
        AccountSpelling.Known(spelled)?.Sid ?? Find(AccountSpelling.ForLookup(spelled, Environment.MachineName)).ValueOr(null)?.Sid;
}
