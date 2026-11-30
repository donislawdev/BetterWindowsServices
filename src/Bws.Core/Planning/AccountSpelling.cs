namespace Bws.Core.Planning;

/// <summary>
/// The rules about how an account is spelled, which need no machine to answer - backlog 555 part (c). What the
/// manager does with each spelling was measured on the throwaway machine 2026-11-25 with
/// <c>tools/vm-service/account-probe.ps1</c>, and every rule here is one of those answers said before the manager
/// says it.
/// </summary>
internal static class AccountSpelling
{
    internal const string SystemSid = "S-1-5-18";
    internal const string LocalServiceSid = "S-1-5-19";
    internal const string NetworkServiceSid = "S-1-5-20";

    /// <summary>The authority of every virtual account, and the SID of all of them together, which is a group.</summary>
    private const string VirtualPrefix = "S-1-5-80-";
    private const string AllServicesSid = "S-1-5-80-0";

    private const string VirtualDomain = @"NT SERVICE\";

    /// <summary>
    /// The three bare words a person types for the built-in accounts, and the spelling Microsoft documents for each
    /// on <c>CreateService</c>. The manager keeps any spelling it is given, so these are the only words changed.
    /// </summary>
    private static readonly (string Word, string Written, string Sid, AccountKind Kind)[] Words =
    [
        ("LocalSystem", "LocalSystem", SystemSid, AccountKind.LocalSystem),
        ("LocalService", @"NT AUTHORITY\LocalService", LocalServiceSid, AccountKind.LocalService),
        ("NetworkService", @"NT AUTHORITY\NetworkService", NetworkServiceSid, AccountKind.NetworkService)
    ];

    /// <summary>
    /// English spellings of the built-in accounts the manager takes and keeps (measured), answered without asking
    /// Windows - <c>LocalSystem</c> because Windows cannot answer it (1332, measured), the rest so that a machine in
    /// another language need not know the English names. A spelling in that language is asked like any other.
    /// </summary>
    private static readonly (string Spelling, string Sid, AccountKind Kind)[] Spellings =
    [
        ("LocalSystem", SystemSid, AccountKind.LocalSystem),
        (@"NT AUTHORITY\SYSTEM", SystemSid, AccountKind.LocalSystem),
        (@"NT AUTHORITY\LocalService", LocalServiceSid, AccountKind.LocalService),
        (@"NT AUTHORITY\Local Service", LocalServiceSid, AccountKind.LocalService),
        (@"NT AUTHORITY\NetworkService", NetworkServiceSid, AccountKind.NetworkService),
        (@"NT AUTHORITY\Network Service", NetworkServiceSid, AccountKind.NetworkService)
    ];

    /// <summary>
    /// The spelling written to the manager, or the reason the manager would refuse it.
    ///
    /// <b>Refused here because the manager's own refusal says nothing useful</b>: a bare name is 1057, "the account
    /// name is invalid or does not exist", for an account that exists, and a name with an at sign is 1355, "the
    /// specified domain either does not exist". Each sentence of ours says how to write it instead.
    /// </summary>
    internal static (PlanProblemKind? Refusal, string Written) Written(string typed, string serviceName)
    {
        ArgumentException.ThrowIfNullOrEmpty(typed);

        foreach (var (word, written, _, _) in Words)
        {
            if (string.Equals(typed, word, StringComparison.OrdinalIgnoreCase))
            {
                return (null, written);
            }
        }

        if (typed.StartsWith(VirtualDomain, StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(typed[VirtualDomain.Length..], serviceName, StringComparison.OrdinalIgnoreCase)
                ? (null, typed)
                : (PlanProblemKind.VirtualAccountOfAnother, typed);
        }

        if (!typed.Contains('\\', StringComparison.Ordinal))
        {
            return (typed.Contains('@', StringComparison.Ordinal) ? PlanProblemKind.AccountAsUpn : PlanProblemKind.AccountWithoutDomain, typed);
        }

        return (null, typed);
    }

    /// <summary>A built-in account this spelling names without asking Windows, or nothing.</summary>
    internal static ServiceAccount? Known(string written)
    {
        foreach (var (spelling, sid, kind) in Spellings)
        {
            if (string.Equals(written, spelling, StringComparison.OrdinalIgnoreCase))
            {
                return new ServiceAccount(written, sid, kind);
            }
        }

        return null;
    }

    /// <summary>
    /// The name Windows is asked for the SID. <c>.\NAME</c> is what the manager writes for an account of this
    /// computer, and the call that finds a SID does not know it (1332, measured) - so the dot becomes the computer's
    /// name, which is the domain of its own accounts.
    /// </summary>
    internal static string ForLookup(string written, string computer) =>
        written.StartsWith(@".\", StringComparison.Ordinal) ? string.Concat(computer, written.AsSpan(1)) : written;

    /// <summary>
    /// What sort of account Windows found, or nothing when it is not one a service can run as.
    ///
    /// <b>The built-in and virtual accounts by SID, the rest by what Windows says the SID is.</b> Windows answers a
    /// built-in or a virtual account as a well-known group (5, measured), so the kind of SID alone would refuse them.
    /// A name ending in a dollar sign outside this computer is a managed service account, which a domain answers as a
    /// user or a computer - NOT MEASURED, the throwaway machine is in no domain.
    /// </summary>
    internal static AccountKind? KindOf(AccountIdentity found, string computer)
    {
        switch (found.Sid)
        {
            case SystemSid:
                return AccountKind.LocalSystem;

            case LocalServiceSid:
                return AccountKind.LocalService;

            case NetworkServiceSid:
                return AccountKind.NetworkService;
        }

        if (found.Sid.StartsWith(VirtualPrefix, StringComparison.Ordinal) && found.Sid != AllServicesSid)
        {
            return AccountKind.Virtual;
        }

        var managed = found.Name.EndsWith('$') && !IsThisComputer(found.Domain, computer);

        return found.Use switch
        {
            AccountUse.User => managed ? AccountKind.Managed : AccountKind.User,
            AccountUse.Computer when managed => AccountKind.Managed,
            _ => null
        };
    }

    /// <summary>Whether a domain Windows named is this computer's own - an account of this machine rather than of a domain.</summary>
    internal static bool IsThisComputer(string domain, string computer) =>
        string.Equals(domain, computer, StringComparison.OrdinalIgnoreCase) || domain == ".";
}
