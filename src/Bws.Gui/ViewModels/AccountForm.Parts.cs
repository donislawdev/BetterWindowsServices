using Bws.Core;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The parts of the account form as the view binds them - five options, the account box, the restart tick - and what
/// the form says around them. Apart from how an edit becomes a change (AccountForm.cs), the way RecoveryForm is split.
///
/// <b>Each option binds its own property</b>, as the recovery form's two flag options do: a press sets the one
/// pressed, and the option WPF unticks on the way says false, which changes nothing - the choice is one field.
/// </summary>
public sealed partial class AccountForm
{
    public bool IsLocalSystem
    {
        get => _choice == AccountChoice.LocalSystem;
        set => Pick(value, AccountChoice.LocalSystem);
    }

    public bool IsLocalService
    {
        get => _choice == AccountChoice.LocalService;
        set => Pick(value, AccountChoice.LocalService);
    }

    public bool IsNetworkService
    {
        get => _choice == AccountChoice.NetworkService;
        set => Pick(value, AccountChoice.NetworkService);
    }

    public bool IsVirtual
    {
        get => _choice == AccountChoice.Virtual;
        set => Pick(value, AccountChoice.Virtual);
    }

    public bool IsNamed
    {
        get => _choice == AccountChoice.Named;
        set => Pick(value, AccountChoice.Named);
    }

    /// <summary>
    /// The account typed for "This account" - <c>.\name</c> or <c>DOMAIN\name</c>. The box is off under every other
    /// option, and a value set here anyway picks this one, so the text and the choice never disagree.
    /// </summary>
    public string AccountText
    {
        get => _accountText;
        set
        {
            if (!Set(ref _accountText, value ?? string.Empty))
            {
                return;
            }

            if (_choice == AccountChoice.Named)
            {
                Edit();
            }
            else
            {
                Choose(AccountChoice.Named);
            }
        }
    }

    /// <summary>
    /// Whether a running entry is restarted after the write, so it runs as the new account now. The tick alone asks
    /// nothing: it rides on a write, and until an account is picked or a password typed there is none - asking would
    /// write the account the entry already runs as. Once there is a change, the tick goes into it and the plan is
    /// worked out again.
    /// </summary>
    public bool Restart
    {
        get => _restart;
        set
        {
            if (Set(ref _restart, value) && _changed)
            {
                Raise(nameof(Change));
                Tell();
            }
        }
    }

    /// <summary>What the entry runs as now, said once above the options - the spelling the manager holds.</summary>
    public string Now => _now is { Outcome: ReadOutcome.Present, Value: { Length: > 0 } spelled }
        ? Texts.Of("gui.account.form.now", SystemAccounts.LabelOf(spelled) ?? spelled)
        : Texts.Of("gui.account.form.now.unread");

    /// <summary>The entry's own virtual account, named on its option.</summary>
    public string VirtualLabel => Texts.Of("gui.account.form.virtual", VirtualAccount);

    /// <summary>What is wrong with the account box, as a sentence under it - or nothing.</summary>
    public string AccountProblem => _changed && _choice == AccountChoice.Named && _accountText.Trim().Length == 0
        ? Texts.Of("gui.account.form.name.problem")
        : string.Empty;

    public override bool HasErrors => AccountProblem.Length > 0;

    protected override IEnumerable<string> ErrorsOf(string property) =>
        property == nameof(AccountText) && HasErrors ? [AccountProblem] : [];

    /// <summary>An option pressed - the one WPF unticks on the way says false, and that changes nothing.</summary>
    private void Pick(bool value, AccountChoice choice)
    {
        if (value)
        {
            Choose(choice);
        }
    }
}
