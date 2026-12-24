using System.Runtime.InteropServices;
using System.Security;
using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The form at the top of an account sheet - the Log On tab of services.msc, for one entry (backlog 555 part c, the
/// owner's decisions of 2026-11-25: Local System, Local Service, Network Service, its own virtual account, or a named
/// account with its password, and "Also restart it").
///
/// <b>It asks nothing until somebody changes something.</b> It opens on what the entry runs as now, and a plan for
/// that would be "already runs as it" - a sheet opening on an answer to a question nobody asked.
///
/// <b>The password never becomes a string and never reaches the plan.</b> The view hands over what the password box
/// holds, as a <see cref="SecureString"/>, on each key, and the run takes it as an <see cref="AccountPassword"/> at
/// the press (<see cref="Password"/>). Typing it changes nothing in the plan - the plan is the same for any password
/// - so it asks for no new plan, except the first key on the account the entry already runs as, which is how a
/// password alone is changed. It decides whether the button may be pressed (<see cref="Withholds"/>).
///
/// <b>The form decides no rule of its own.</b> A bare name, a group, an account Windows does not know are refused
/// by the plan under it, in the words the command line uses.
/// </summary>
public sealed partial class AccountForm : SheetForm
{
    private readonly string _serviceName;
    private readonly Reading<string> _now;
    private AccountChoice _choice;
    private string _accountText;
    private bool _restart;
    private bool _changed;

    /// <summary>Whose right to log on as a service the change also takes back. Only an assistant asks for that here, and the plan has a step for it.</summary>
    private string? _removing;
    private SecureString? _password;

    private AccountForm(string serviceName, Reading<string> now)
    {
        _serviceName = serviceName;
        _now = now;
        (_choice, _accountText) = Held(serviceName, now);
    }

    /// <summary>A form over one entry, opened on the account the listing read for it.</summary>
    internal static AccountForm Of(string serviceName, Reading<string> now)
    {
        ArgumentException.ThrowIfNullOrEmpty(serviceName);

        return new AccountForm(serviceName, now);
    }

    /// <summary>
    /// A form filled in with what an assistant asked for, which asks from the start - the one thing left to the person
    /// is the password, where the account has one, and every part of it can still be changed.
    /// </summary>
    internal static AccountForm Proposed(string serviceName, Reading<string> now, AccountChange asked)
    {
        ArgumentNullException.ThrowIfNull(asked);

        var form = Of(serviceName, now);

        // LocalService and NetworkService are the words the command line and an assistant write. The manager holds both
        // under NT AUTHORITY, and as a name of somebody's own they would open the option that asks for a password.
        var held = @"NT AUTHORITY\" + asked.Account;
        var account = SystemAccounts.KindOf(held) is null ? asked.Account : held;

        (form._choice, form._accountText) = Held(serviceName, Reading<string>.Present(account));
        form._restart = asked.Restart;
        form._removing = asked.RemoveLogonRightFrom;
        form._changed = true;

        return form;
    }

    /// <summary>The account the form would write, spelled as the command line takes it - or nothing yet.</summary>
    public AccountChange? Change => _changed && Written is { Length: > 0 } written ? new AccountChange(written, _restart, _removing) : null;

    /// <inheritdoc/>
    public override bool HasProblem => AccountProblem.Length > 0;

    /// <summary>Whether a password has been typed - never what it is.</summary>
    public bool HasPassword => _password is { Length: > 0 };

    /// <inheritdoc/>
    internal override BulkAction? Asks(BulkAction asking) => Change is { } change ? asking with { Account = change } : null;

    /// <summary>
    /// The plan checks a password and none was typed - the plan cannot say this, because a password is never in it.
    /// </summary>
    internal override string? Withholds(BulkPlan? plan) =>
        !HasPassword && plan is not null && plan.Plans.Any(one => one.Steps.Any(step => step.Operation == StepOperation.CheckPassword))
            ? Texts.Of("gui.plan.blocked.password")
            : null;

    /// <summary>
    /// What the password box holds now, handed over by the view on each key. The form keeps a copy of its own - the
    /// caller still owns and disposes what it handed over.
    /// </summary>
    internal void Keep(SecureString typed)
    {
        ArgumentNullException.ThrowIfNull(typed);

        _password?.Dispose();
        _password = typed.Copy();
        _password.MakeReadOnly();
        Raise(nameof(HasPassword));

        // The first key on the account the entry already runs as is a question: change its password.
        if (!_changed && _choice == AccountChoice.Named && typed.Length > 0)
        {
            Edit();
        }
    }

    /// <summary>
    /// The password for the run, copied into memory the collector never moves and wiped behind it - or nothing when
    /// none was typed, or when another option than "This account" is picked: a password left in the box after the
    /// choice moved belongs to no account the run writes. The caller disposes it.
    /// </summary>
    internal AccountPassword? Password()
    {
        if (_choice != AccountChoice.Named || _password is not { Length: > 0 } typed)
        {
            return null;
        }

        var buffer = GC.AllocateArray<char>(typed.Length, pinned: true);
        var unmanaged = Marshal.SecureStringToGlobalAllocUnicode(typed);

        try
        {
            Marshal.Copy(unmanaged, buffer, 0, typed.Length);

            return AccountPassword.From(buffer);
        }
        finally
        {
            Marshal.ZeroFreeGlobalAllocUnicode(unmanaged);
            Array.Clear(buffer);
        }
    }

    /// <summary>
    /// Lets the password go - the view calls this when the form leaves the sheet. Not <see cref="IDisposable"/>,
    /// because nobody who makes a form holds it to the end: the window hands it to the sheet, and the sheet's view
    /// is the one that sees it leave.
    /// </summary>
    internal void Forget()
    {
        _password?.Dispose();
        _password = null;
        Raise(nameof(HasPassword));
    }

    private string Written => _choice switch
    {
        AccountChoice.LocalSystem => "LocalSystem",
        AccountChoice.LocalService => "LocalService",
        AccountChoice.NetworkService => "NetworkService",
        AccountChoice.Virtual => VirtualAccount,
        AccountChoice.Named => _accountText.Trim(),
        _ => string.Empty
    };

    private string VirtualAccount => @"NT SERVICE\" + _serviceName;

    /// <summary>A choice made by hand: the plan is worked out again for it.</summary>
    private void Choose(AccountChoice choice)
    {
        if (_choice == choice)
        {
            return;
        }

        _choice = choice;
        Raise(nameof(IsLocalSystem));
        Raise(nameof(IsLocalService));
        Raise(nameof(IsNetworkService));
        Raise(nameof(IsVirtual));
        Raise(nameof(IsNamed));
        Edit();
    }

    /// <summary>An edit of any part: the form asks from now on, and the window is told.</summary>
    private void Edit()
    {
        _changed = true;
        Raise(nameof(AccountProblem));
        Raise(nameof(HasProblem));
        RaiseErrors(nameof(AccountText));
        Raise(nameof(Change));
        Tell();
    }

    /// <summary>
    /// The choice and the text the form opens on: one of the three built-in accounts by the window's own table of
    /// their spellings, the entry's own virtual account, any other account as a named one - and no choice at all when
    /// the listing could not read it.
    /// </summary>
    private static (AccountChoice Choice, string Text) Held(string serviceName, Reading<string> now)
    {
        if (now is not { Outcome: ReadOutcome.Present, Value: { Length: > 0 } spelled })
        {
            return (AccountChoice.None, string.Empty);
        }

        return SystemAccounts.KindOf(spelled) switch
        {
            AccountKind.LocalSystem => (AccountChoice.LocalSystem, string.Empty),
            AccountKind.LocalService => (AccountChoice.LocalService, string.Empty),
            AccountKind.NetworkService => (AccountChoice.NetworkService, string.Empty),
            _ when string.Equals(spelled, @"NT SERVICE\" + serviceName, StringComparison.OrdinalIgnoreCase) => (AccountChoice.Virtual, string.Empty),
            _ => (AccountChoice.Named, spelled)
        };
    }
}

/// <summary>Which of the five options the account form holds - none while what the entry runs as could not be read.</summary>
internal enum AccountChoice
{
    None,
    LocalSystem,
    LocalService,
    NetworkService,
    Virtual,
    Named
}
