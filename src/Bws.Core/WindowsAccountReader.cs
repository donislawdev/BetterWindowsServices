using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.Security.Authentication.Identity;
using Bws.Core.Planning;

namespace Bws.Core;

/// <summary>
/// The questions about accounts, asked of this machine's local security authority and service manager - backlog 555
/// part (c). Every answer here was measured on the throwaway machine 2026-11-25
/// (<c>tools/vm-service/account-probe.ps1</c>) and on the owner's machine under both tokens
/// (<c>tools/scm-probe/logon-right-read.ps1</c>).
/// </summary>
public sealed class WindowsAccountReader : IAccountReader
{
    /// <summary>ERROR_NONE_MAPPED - no account by that name.</summary>
    private const int NoneMapped = 1332;

    /// <summary>ERROR_INSUFFICIENT_BUFFER - the size probe's ordinary answer.</summary>
    private const int TooSmall = 122;

    /// <summary>ERROR_FILE_NOT_FOUND - what an account holding no right at all answers, rather than an empty list.</summary>
    private const int NoRights = 2;

    /// <summary>The flag letting a service interact with the desktop. Not offered by the generator's enumeration of types.</summary>
    internal const uint Interactive = 0x100;

    /// <summary>
    /// The SID of a name. Two calls, the first asking for the size - the documented shape of
    /// <c>LookupAccountName</c>, whose probe always fails, so only 122 lets the second call go.
    /// </summary>
    public unsafe Reading<AccountIdentity> Find(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        uint sidSize = 0;
        uint domainSize = 0;

        var probed = PInvoke.LookupAccountName(null!, name, default, ref sidSize, Span<char>.Empty, ref domainSize, out _);
        var probeError = Marshal.GetLastWin32Error();

        if (!probed && probeError == NoneMapped)
        {
            return Reading<AccountIdentity>.Absent();
        }

        if (probed || probeError != TooSmall || sidSize == 0)
        {
            return Denied<AccountIdentity>(probed ? (int)WIN32_ERROR.ERROR_INVALID_DATA : probeError);
        }

        var sid = new byte[sidSize];
        var domain = new char[domainSize];

        fixed (byte* pinned = sid)
        {
            if (!PInvoke.LookupAccountName(null!, name, new PSID(pinned), ref sidSize, domain, ref domainSize, out var use))
            {
                var code = Marshal.GetLastWin32Error();

                return code == NoneMapped ? Reading<AccountIdentity>.Absent() : Denied<AccountIdentity>(code);
            }

            // After a success the count is the domain's length without its terminating zero.
            return Reading<AccountIdentity>.Present(new AccountIdentity(
                new SecurityIdentifier(sid, 0).Value,
                (AccountUse)(int)use,
                new string(domain, 0, (int)Math.Min(domainSize, (uint)domain.Length)),
                NamePart(name)));
        }
    }

    /// <summary>
    /// The rights granted to a SID directly. The policy is opened to look accounts up and nothing more - the narrowest
    /// handle the call documents - and an account holding no right answers 2, which is an empty list rather than a
    /// refusal.
    /// </summary>
    public unsafe Reading<IReadOnlyList<string>> RightsOf(string sid)
    {
        using var policy = Policy(PInvoke.POLICY_LOOKUP_NAMES, out var refused);

        if (policy is null)
        {
            return Denied<IReadOnlyList<string>>(refused);
        }

        var bytes = Bytes(sid);

        fixed (byte* pinned = bytes)
        {
            var status = PInvoke.LsaEnumerateAccountRights(policy, new PSID(pinned), out var rights, out var count);
            var code = (int)PInvoke.LsaNtStatusToWinError(status);

            if (code == NoRights)
            {
                return Reading<IReadOnlyList<string>>.Present([]);
            }

            if (code != 0)
            {
                return Denied<IReadOnlyList<string>>(code);
            }

            try
            {
                return Reading<IReadOnlyList<string>>.Present(Named(rights, count));
            }
            finally
            {
                // Handing the memory back. A failure to free has nothing a caller could act on.
                _ = PInvoke.LsaFreeMemory(rights);
            }
        }
    }

    /// <summary>The rights the authority handed back, as names - each a counted string, in bytes, with no terminating zero.</summary>
    private static unsafe List<string> Named(LSA_UNICODE_STRING* rights, uint count)
    {
        var held = new List<string>((int)count);

        for (var index = 0; index < count; index++)
        {
            held.Add(new string(rights[index].Buffer.Value, 0, rights[index].Length / sizeof(char)));
        }

        return held;
    }

    /// <summary>The account and the interactive flag of one entry, through the listing's own configuration query.</summary>
    public Reading<EntryLogon> ReadLogon(string serviceName)
    {
        using var manager = PInvoke.OpenSCManager(null!, null!, PInvoke.SC_MANAGER_CONNECT);

        if (manager.IsInvalid)
        {
            return Denied<EntryLogon>(Marshal.GetLastWin32Error());
        }

        using var service = PInvoke.OpenService(manager, serviceName, PInvoke.SERVICE_QUERY_CONFIG);

        if (service.IsInvalid)
        {
            return Denied<EntryLogon>(Marshal.GetLastWin32Error());
        }

        var configuration = WindowsScmCatalog.Queried(service);

        return configuration.Account.Outcome switch
        {
            ReadOutcome.Present => Reading<EntryLogon>.Present(
                new EntryLogon(configuration.Account.Value!, (configuration.ServiceType & Interactive) != 0)),
            ReadOutcome.Absent => Reading<EntryLogon>.Absent(),
            _ => Reading<EntryLogon>.Denied(configuration.Account.ErrorCode, configuration.Account.Reason ?? string.Empty)
        };
    }

    /// <summary>
    /// Every entry set to run as this SID. Each spelling is turned into a SID once, and a spelling that names no account
    /// cannot be this one, which did. Any entry whose account cannot be read makes the whole answer a refusal: the
    /// step this feeds takes a right away, and a list known to be short would read as "nobody".
    /// </summary>
    public Reading<IReadOnlyList<string>> SetToRunAs(string sid)
    {
        IReadOnlyList<ScmStatus> statuses;

        try
        {
            statuses = new WindowsScmCatalog(NetworkPaths.Skip).ReadStatuses();
        }
        catch (Win32Exception refused)
        {
            return Denied<IReadOnlyList<string>>(refused.NativeErrorCode);
        }

        var computer = Environment.MachineName;
        var known = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var users = new List<string>();

        foreach (var status in statuses)
        {
            var logon = ReadLogon(status.ServiceName);

            if (logon.Outcome == ReadOutcome.Denied)
            {
                return Reading<IReadOnlyList<string>>.Denied(logon.ErrorCode, logon.Reason ?? string.Empty);
            }

            if (logon.IsPresent && SidOf(logon.Value!.Account, known, computer) == sid)
            {
                users.Add(status.ServiceName);
            }
        }

        return Reading<IReadOnlyList<string>>.Present(users);
    }

    /// <summary>The SID a spelling names, asked once per spelling, or nothing when it names no account.</summary>
    private string? SidOf(string spelled, Dictionary<string, string?> known, string computer)
    {
        if (known.TryGetValue(spelled, out var sid))
        {
            return sid;
        }

        sid = AccountSpelling.Known(spelled)?.Sid
            ?? (spelled.Length == 0 ? null : Find(AccountSpelling.ForLookup(spelled, computer)).ValueOr(null)?.Sid);

        known[spelled] = sid;

        return sid;
    }

    /// <summary>
    /// The local security authority's policy, opened for the rights named, or nothing with the refusal - zero is
    /// STATUS_SUCCESS, and the handle is owned before the answer is looked at so a refusal that handed one back cannot
    /// leave it open. Internal because the writer opens the same policy for more.
    /// </summary>
    internal static SafeHandle? Policy(int rights, out int refused)
    {
        var attributes = default(LSA_OBJECT_ATTRIBUTES);
        var opened = PInvoke.LsaOpenPolicy(null, in attributes, (uint)rights, out var policy);
        var code = (int)PInvoke.LsaNtStatusToWinError(opened);

        if (code != 0)
        {
            policy.Dispose();
            refused = code;

            return null;
        }

        refused = 0;

        return policy;
    }

    /// <summary>A SID's bytes, for the calls that take one as a pointer.</summary>
    internal static byte[] Bytes(string sid)
    {
        var identifier = new SecurityIdentifier(sid);
        var bytes = new byte[identifier.BinaryLength];

        identifier.GetBinaryForm(bytes, 0);

        return bytes;
    }

    /// <summary>The account half of <c>DOMAIN\NAME</c>, or the whole name when there is no domain.</summary>
    private static string NamePart(string name)
    {
        var slash = name.LastIndexOf('\\');

        return slash < 0 ? name : name[(slash + 1)..];
    }

    private static Reading<T> Denied<T>(int code) => Reading<T>.Denied(code, ManagerTerms.Describe(code));
}
