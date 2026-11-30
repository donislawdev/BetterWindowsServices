namespace Bws.Core;

/// <summary>
/// What Windows calls the SID it found for a name - <c>SID_NAME_USE</c>, numbered as Windows numbers it, so every other
/// value arrives as itself: a group is 2, a local group (an alias) 4, and a built-in or virtual account 5, which this
/// tool tells apart by the SID rather than by this number (measured 2026-11-25). Only the two an account a service can
/// run as comes back as are named, because those are the only two anything here asks about.
/// </summary>
public enum AccountUse
{
    /// <summary>SidTypeUser - an ordinary account, and what a domain answers for a managed service account too.</summary>
    User = 1,

    /// <summary>SidTypeComputer - what a domain may answer for a managed service account. NOT MEASURED.</summary>
    Computer = 9
}

/// <summary>An account Windows found by name: its SID, the sort of SID it is, and the domain and name it gave back.</summary>
public sealed record AccountIdentity(string Sid, AccountUse Use, string Domain, string Name);

/// <summary>
/// What a plan needs to know about one entry's account before it changes it - read fresh for the one entry the plan is
/// about, rather than carried on the listing.
/// </summary>
/// <param name="Account">The account the manager holds for the entry, as it spells it.</param>
/// <param name="Interactive">
/// Whether the entry carries the flag letting it interact with the desktop (<c>SERVICE_INTERACTIVE_PROCESS</c>).
/// Not in the listing, because nothing showed it before an account change needed it - 2 of 315 services on the
/// owner's machine carry it, Spooler and PrintNotify.
/// </param>
public sealed record EntryLogon(string Account, bool Interactive);

/// <summary>
/// The questions about accounts a plan asks before it changes the one an entry runs as - backlog 555 part (c).
///
/// <b>Only questions</b>: nothing here can change an account, a right or an entry. Trying a password is NOT here,
/// although it changes nothing either, because a wrong one counts towards the account's lockout - that is on
/// <see cref="IScmControl"/>, which the read-only mode of section F does not hold.
///
/// <b>An account of a domain is asked of the domain</b>, which reaches a domain controller - allowed since the owner's
/// decision of 2026-11-25, recorded under ADR-19: a connection to the person's own infrastructure as part of the work
/// they asked for, the preview included.
/// </summary>
public interface IAccountReader
{
    /// <summary>The SID of a name, and what sort of SID it is. Absent when Windows knows no such name (1332).</summary>
    Reading<AccountIdentity> Find(string name);

    /// <summary>
    /// The rights granted to this SID directly - not through a group it belongs to, which the local security authority
    /// does not answer here. Empty when it holds none. Denied with 5 without administrator rights (measured
    /// 2026-11-25 under a restricted token).
    /// </summary>
    Reading<IReadOnlyList<string>> RightsOf(string sid);

    /// <summary>The account and the interactive flag of one entry now.</summary>
    Reading<EntryLogon> ReadLogon(string serviceName);

    /// <summary>
    /// Every service set to run as this SID, whatever it is doing - a stopped one needs the right at its next start as
    /// much as a running one needs it now. Denied when any entry's account could not be read, because a list known to
    /// be short would be read as "nobody", and the step it feeds takes a right away.
    /// </summary>
    Reading<IReadOnlyList<string>> SetToRunAs(string sid);
}

/// <summary>
/// The reader a caller with nothing to ask gets - every answer is "not read", so a plan says what it could not find out
/// rather than guessing.
/// </summary>
public sealed class NoAccountReader : IAccountReader
{
    public static readonly NoAccountReader Instance = new();

    private NoAccountReader()
    {
    }

    public Reading<AccountIdentity> Find(string name) => Reading<AccountIdentity>.NotRead();

    public Reading<IReadOnlyList<string>> RightsOf(string sid) => Reading<IReadOnlyList<string>>.NotRead();

    public Reading<EntryLogon> ReadLogon(string serviceName) => Reading<EntryLogon>.NotRead();

    public Reading<IReadOnlyList<string>> SetToRunAs(string sid) => Reading<IReadOnlyList<string>>.NotRead();
}

/// <summary>The two rights the plan reads and changes, spelled as the local security authority spells them.</summary>
public static class LogonRights
{
    /// <summary>Log on as a service.</summary>
    public const string Service = "SeServiceLogonRight";

    /// <summary>Deny log on as a service, which wins over the right when an account holds both (1069, measured).</summary>
    public const string DenyService = "SeDenyServiceLogonRight";
}
