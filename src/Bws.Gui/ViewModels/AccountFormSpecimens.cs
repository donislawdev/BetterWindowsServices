using Bws.Core;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The account form in the states the catalogue draws it in (GUI rule 4, backlog 555 part c, 2026-11-30): another
/// account picked with a restart, an account that could not be read, "This account" left empty, and the longest
/// account the catalogue has. Out of <see cref="Catalogue"/> for the reason <see cref="RecoveryFormSpecimens"/> is.
/// The password box stays empty in every state - nothing here sets a password, as nothing in the window does.
/// </summary>
internal static class AccountFormSpecimens
{
    /// <summary>Spooler moved from Local System to Local Service, restarted after.</summary>
    internal static AccountForm Edited()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));

        form.IsLocalService = true;
        form.Restart = true;

        return form;
    }

    /// <summary>What the entry runs as could not be read, so no option is picked.</summary>
    internal static AccountForm Unread() => AccountForm.Of("Spooler", Reading<string>.Denied(5, "Access is denied."));

    /// <summary>"This account" picked and left empty - the box says what to type.</summary>
    internal static AccountForm Empty()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));

        form.IsNamed = true;

        return form;
    }

    /// <summary>The longest text the catalogue has, as the account the entry runs as now.</summary>
    internal static AccountForm Longest(string longest) => AccountForm.Of("Spooler", Reading<string>.Present(longest));
}
