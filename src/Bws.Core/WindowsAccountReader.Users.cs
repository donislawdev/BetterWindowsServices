using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Bws.Core.Planning;

namespace Bws.Core;

/// <summary>
/// Which services are set to run as an account - the question asked before the right to log on as a service is taken
/// away, backlog 555 part (c). A file of its own since the review of #139, which made the answer refuse every way it
/// could be short.
/// </summary>
public sealed partial class WindowsAccountReader
{
    /// <summary>
    /// Every entry set to run as this SID - or a refusal whenever the list could be short: the step this feeds takes a
    /// right away, and a list known to be short would read as "nobody".
    ///
    /// <b>The entries the listing leaves out are asked about too</b>: the call that lists entries leaves out, without
    /// an error, every entry this account may not query (Microsoft's page on <c>EnumServicesStatusEx</c>), and the one
    /// left out could be the one set to run as this SID. Any such entry refuses the answer - an entry this account may
    /// not see is one whose account it cannot read either.
    /// </summary>
    public Reading<IReadOnlyList<string>> SetToRunAs(string sid)
    {
        IReadOnlyList<string> names;

        try
        {
            names = [.. new WindowsScmCatalog(NetworkPaths.Skip).ReadStatuses().Select(status => status.ServiceName)];
        }
        catch (Win32Exception refused)
        {
            return Denied<IReadOnlyList<string>>(refused.NativeErrorCode);
        }

        var withheld = WindowsEndingFactsReader.Unlisted(names, RunsAsAnAccount);

        if (withheld is not { IsPresent: true, Value.Count: 0 })
        {
            return withheld.IsPresent
                ? Denied<IReadOnlyList<string>>(AccessDenied)
                : Reading<IReadOnlyList<string>>.Denied(withheld.ErrorCode, withheld.Reason ?? string.Empty);
        }

        using var manager = PInvoke.OpenSCManager(null!, null!, PInvoke.SC_MANAGER_CONNECT);

        if (manager.IsInvalid)
        {
            return Denied<IReadOnlyList<string>>(Marshal.GetLastWin32Error());
        }

        var computer = Environment.MachineName;

        return Matching(sid, names, name => StillThere(Logon(manager, name)), spelled => SidOf(spelled, computer));
    }

    /// <summary>
    /// The entries whose account names this SID, out of the names given - or the first refusal met, of an account or of
    /// a spelling. Each spelling is asked once. A spelling Windows knows no account by cannot be this SID, which Windows
    /// did know. A spelling it could not look up - a domain controller that does not answer - could be, so it refuses
    /// the answer.
    /// </summary>
    internal static Reading<IReadOnlyList<string>> Matching(
        string sid, IEnumerable<string> names, Func<string, Reading<EntryLogon>> logonOf, Func<string, Reading<string>> sidOf)
    {
        var known = new Dictionary<string, Reading<string>>(StringComparer.OrdinalIgnoreCase);
        var users = new List<string>();

        foreach (var name in names)
        {
            var named = SidBehind(logonOf(name), known, sidOf);

            if (named.Outcome is ReadOutcome.Denied or ReadOutcome.NotRead)
            {
                return Reading<IReadOnlyList<string>>.Denied(named.ErrorCode, named.Reason ?? string.Empty);
            }

            if (named.IsPresent && named.Value == sid)
            {
                users.Add(name);
            }
        }

        return Reading<IReadOnlyList<string>>.Present(users);
    }

    /// <summary>
    /// The SID behind one entry's account, each spelling asked once - nothing for an entry holding no account, and a
    /// refusal for one whose account could not be read.
    /// </summary>
    private static Reading<string> SidBehind(Reading<EntryLogon> logon, Dictionary<string, Reading<string>> known, Func<string, Reading<string>> sidOf)
    {
        if (!logon.IsPresent)
        {
            return logon.Outcome == ReadOutcome.Absent
                ? Reading<string>.Absent()
                : Reading<string>.Denied(logon.ErrorCode, logon.Reason ?? string.Empty);
        }

        var spelled = logon.Value!.Account;

        if (!known.TryGetValue(spelled, out var sid))
        {
            sid = sidOf(spelled);
            known[spelled] = sid;
        }

        return sid;
    }

    /// <summary>
    /// The SID a spelling names - the built-in accounts without asking, an empty spelling as no account, and every other
    /// answer of Windows as it came, a refusal included.
    /// </summary>
    private Reading<string> SidOf(string spelled, string computer)
    {
        if (AccountSpelling.Known(spelled) is { } known)
        {
            return Reading<string>.Present(known.Sid);
        }

        if (spelled.Length == 0)
        {
            return Reading<string>.Absent();
        }

        var found = Find(AccountSpelling.ForLookup(spelled, computer));

        return found.Outcome switch
        {
            ReadOutcome.Present => Reading<string>.Present(found.Value!.Sid),
            ReadOutcome.Absent => Reading<string>.Absent(),
            _ => Reading<string>.Denied(found.ErrorCode, found.Reason ?? string.Empty)
        };
    }

    /// <summary>An entry deleted after the listing (1060) is set to run as nothing - every other answer as it came.</summary>
    private static Reading<EntryLogon> StillThere(Reading<EntryLogon> logon) =>
        logon is { Outcome: ReadOutcome.Denied, ErrorCode: (int)WIN32_ERROR.ERROR_SERVICE_DOES_NOT_EXIST } ? Reading<EntryLogon>.Absent() : logon;

    /// <summary>
    /// Whether a key's <c>Type</c> is an entry that runs as an account - a service of its own process or a shared one,
    /// per-user ones included (0x10 and 0x20). A driver runs as no account, a key with no type is no entry, and a type
    /// of another shape is asked about all the same.
    /// </summary>
    internal static bool RunsAsAnAccount(object? type) => type switch
    {
        null => false,
        int bits => (bits & 0x30) != 0,
        _ => true
    };
}
