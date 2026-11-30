using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.Security.Authentication.Identity;
using Windows.Win32.System.Services;
using Bws.Core.Planning;

namespace Bws.Core;

/// <summary>
/// Changing the account a service runs as - the Log On tab of services.msc, spec `C6`, backlog 555 part (c), the
/// owner's decisions of 2026-11-25.
///
/// <b>A file of its own, and the summary of the class still holds</b>: everything this tool can do to a machine is in
/// the files of this one class. This is the sixth thing, and the first that changes the machine's security policy -
/// who may log on as a service - and the first that tries a password, which counts towards an account's lockout when
/// it is wrong. Every answer below was measured on the throwaway machine that day
/// (<c>tools/vm-service/account-probe.ps1</c>).
/// </summary>
public sealed partial class WindowsScmControl
{
    /// <summary>
    /// One network logon with the password, and the token let go at once once it is seen to be the account's own -
    /// nothing is done as the account. A network logon because it asks the least of the account: it needs no right to
    /// log on locally or as a service, and an account of a domain is answered by its domain.
    /// </summary>
    public unsafe ControlAnswer CheckPassword(ServiceAccount account, AccountPassword password)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(password);

        var (domain, user) = Split(account.Name);
        HANDLE token;

        fixed (char* secret = password.Terminated)
        fixed (char* named = user)
        fixed (char* within = domain)
        {
            if (!PInvoke.LogonUser(new PCWSTR(named), new PCWSTR(within), new PCWSTR(secret),
                    LOGON32_LOGON.LOGON32_LOGON_NETWORK, LOGON32_PROVIDER.LOGON32_PROVIDER_DEFAULT, &token))
            {
                return Refusal();
            }
        }

        using var owned = new SafeFileHandle((nint)token.Value, ownsHandle: true);

        return IsUser(owned.DangerousGetHandle(), account.Sid) ? ControlAnswer.Done() : ControlAnswer.Refused(0, LoggedOnAsAnother);
    }

    /// <summary>
    /// Whether a logon token is the account's own. <b>A logon that worked is not yet a password that works</b>: a
    /// computer that lets every network logon in as Guest (the "Guest only" sharing model, with Guest on) answers any
    /// password with success, and the token then names Guest. Internal so a test can hand it the token of this process.
    /// </summary>
    internal static bool IsUser(nint token, string sid)
    {
        using var identity = new WindowsIdentity(token);

        return string.Equals(identity.User?.Value, sid, StringComparison.OrdinalIgnoreCase);
    }

    public Reading<bool> ReadLogonRight(string sid)
    {
        var rights = new WindowsAccountReader().RightsOf(sid);

        return rights.IsPresent
            ? Reading<bool>.Present(rights.Value!.Contains(LogonRights.Service, StringComparer.OrdinalIgnoreCase))
            : Reading<bool>.Denied(rights.ErrorCode, rights.Reason ?? string.Empty);
    }

    public Reading<IReadOnlyList<string>> ReadSetToRunAs(string sid) => new WindowsAccountReader().SetToRunAs(sid);

    public Reading<EntryLogon> ReadLogon(string serviceName) => new WindowsAccountReader().ReadLogon(serviceName);

    /// <summary>
    /// Grants the right. The policy is opened to look accounts up and to create one, because a SID that never held a
    /// right has no account in the policy yet - the call documents both, and only an administrator is given the second.
    /// </summary>
    public ControlAnswer GrantLogonRight(string sid) =>
        Rights(sid, PInvoke.POLICY_LOOKUP_NAMES | PInvoke.POLICY_CREATE_ACCOUNT, grant: true);

    public ControlAnswer RemoveLogonRight(string sid) => Rights(sid, PInvoke.POLICY_LOOKUP_NAMES, grant: false);

    /// <summary>
    /// Writes the account and its password, and the type without the interactive flag when the step says to - every
    /// other field SERVICE_NO_CHANGE, the rule <see cref="Configure"/> sets out.
    ///
    /// <b>The password by kind</b> (Microsoft's page on <c>ChangeServiceConfigW</c>, read 2026-11-30, and measured):
    /// the three built-in accounts are written with an empty password, a virtual or managed account with none at all -
    /// an empty one is refused 1057 - and an ordinary account with the one given. A switch to another ordinary account
    /// with none keeps the old password and fails at the next start (1069, measured), so one is always written.
    ///
    /// <b>The type is read on the same handle just before</b>, when the flag is to go, so the write changes that one
    /// bit and nothing else, and the right to read configuration is asked only then.
    /// </summary>
    public ControlAnswer ConfigureAccount(string serviceName, AccountStep step, AccountPassword? password)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (step.Account.NeedsPassword && password is null)
        {
            return ControlAnswer.Refused(0, NoPasswordToWrite);
        }

        using var handle = Open(serviceName, step.DropsInteractive ? ChangeConfig | PInvoke.SERVICE_QUERY_CONFIG : ChangeConfig, out var refusal);

        if (handle is null)
        {
            return refusal!;
        }

        var type = NoChange;

        if (step.DropsInteractive)
        {
            var configuration = WindowsScmCatalog.Queried(handle);

            if (configuration.StartType.Outcome == ReadOutcome.Denied)
            {
                return ControlAnswer.Refused(configuration.StartType.ErrorCode, ManagerTerms.Describe(configuration.StartType.ErrorCode));
            }

            type = configuration.ServiceType & ~WindowsAccountReader.Interactive;
        }

        return WriteAccount(handle, type, step.Account, password);
    }

    /// <summary>
    /// The one call - the account, its password by kind, and the type when the flag goes - on a handle that holds the
    /// right to change configuration. The handle is held for the call, so it cannot be closed under it.
    /// </summary>
    private static unsafe ControlAnswer WriteAccount(SafeHandle handle, uint type, ServiceAccount account, AccountPassword? password)
    {
        var added = false;
        handle.DangerousAddRef(ref added);

        try
        {
            fixed (char* name = account.Name)
            fixed (char* empty = string.Empty)
            fixed (char* secret = account.NeedsPassword ? password!.Terminated : default)
            {
                var given = account.Kind switch
                {
                    AccountKind.User => secret,
                    AccountKind.Virtual or AccountKind.Managed => null,
                    _ => empty
                };

                return PInvoke.ChangeServiceConfig(
                    (SC_HANDLE)handle.DangerousGetHandle(),
                    (ENUM_SERVICE_TYPE)type,
                    (SERVICE_START_TYPE)NoChange,
                    (SERVICE_ERROR)NoChange,
                    lpBinaryPathName: default,
                    lpLoadOrderGroup: default,
                    lpdwTagId: null,
                    lpDependencies: default,
                    lpServiceStartName: new PCWSTR(name),
                    lpPassword: new PCWSTR(given),
                    lpDisplayName: default)
                    ? ControlAnswer.Done()
                    : Refusal();
            }
        }
        finally
        {
            if (added)
            {
                handle.DangerousRelease();
            }
        }
    }

    /// <summary>One right granted or taken back, by name - never the form that takes every right at once (1313, measured).</summary>
    private static unsafe ControlAnswer Rights(string sid, int access, bool grant)
    {
        using var policy = WindowsAccountReader.Policy(access, out var refused);

        if (policy is null)
        {
            return ControlAnswer.Refused(refused, ManagerTerms.Describe(refused));
        }

        var bytes = WindowsAccountReader.Bytes(sid);

        fixed (byte* pinned = bytes)
        fixed (char* right = LogonRights.Service)
        {
            var length = (ushort)(LogonRights.Service.Length * sizeof(char));
            var text = new LSA_UNICODE_STRING { Buffer = new PWSTR(right), Length = length, MaximumLength = length };
            var named = new ReadOnlySpan<LSA_UNICODE_STRING>(&text, 1);

            var status = grant
                ? PInvoke.LsaAddAccountRights(policy, new PSID(pinned), named)
                : PInvoke.LsaRemoveAccountRights(policy, new PSID(pinned), false, named);
            var code = (int)PInvoke.LsaNtStatusToWinError(status);

            return code == 0 ? ControlAnswer.Done() : ControlAnswer.Refused(code, ManagerTerms.Describe(code));
        }
    }

    /// <summary>
    /// <c>DOMAIN\NAME</c> as its two halves - <c>.</c> for an account of this computer, which the logon call documents as
    /// "this machine's own account database".
    /// </summary>
    private static (string Domain, string User) Split(string account)
    {
        var slash = account.IndexOf('\\', StringComparison.Ordinal);

        return slash < 0 ? (".", account) : (account[..slash], account[(slash + 1)..]);
    }

    private const string NoPasswordToWrite =
        "No password was given for this account, so nothing was written.";

    private const string LoggedOnAsAnother =
        "Windows let the logon in as an account other than this one - a computer that lets every network logon in as "
        + "Guest does that - so the password was not proven, and nothing was written.";
}
