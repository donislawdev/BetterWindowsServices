using System.Security;
using Bws.Core;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The account form on the plan sheet, without a window - backlog 555 part c, the owner's decisions of 2026-11-25
/// (`docs/PROJEKT-LUKI-SERVICES-MSC-20261123.md` section 10): five options and "Also restart it", a form that asks
/// nothing until something changes, and a password that is never in the plan but holds the button back.
/// </summary>
public sealed class AccountFormTests
{
    private static readonly BulkAction Asking = new(ActionKind.SetAccount, ["Spooler"]);

    /// <summary>
    /// The form opens on what the entry holds: the window's own table of the three built-in spellings, without
    /// case, the entry's own virtual account, any other account as a named one - and no option when unread.
    /// </summary>
    [Theory]
    [InlineData("localSystem", "LocalSystem")]
    [InlineData(@"NT Authority\LocalService", "LocalService")]
    [InlineData(@"NT AUTHORITY\NetworkService", "NetworkService")]
    [InlineData(@"NT SERVICE\spooler", "Virtual")]
    [InlineData(@".\BwsLab", "Named")]
    [InlineData(@"NT AUTHORITY\Local Service", "Named")]
    public void The_form_opens_on_the_account_the_entry_holds_and_asks_nothing(string held, string option)
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present(held));

        Assert.Equal(option, Picked(form));
        Assert.Equal(option == "Named" ? held : string.Empty, form.AccountText);
        Assert.Null(form.Change);
        Assert.Null(form.Asks(Asking));
        Assert.False(form.HasProblem);
    }

    [Fact]
    public void An_account_that_could_not_be_read_opens_on_no_option_and_says_so()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Denied(5, "Access is denied."));

        Assert.Equal("None", Picked(form));
        Assert.Equal(Texts.Of("gui.account.form.now.unread"), form.Now);
        Assert.Null(form.Change);
    }

    /// <summary>
    /// A press asks once, with the spelling the command line takes - and the option WPF unticks on the way says
    /// false, which must change nothing. The canary half: a false that moved the choice would leave none picked.
    /// </summary>
    [Fact]
    public void An_option_pressed_asks_once_and_the_one_unticked_on_the_way_changes_nothing()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));
        var told = 0;
        form.Edited += (_, _) => told++;

        form.IsLocalService = true;
        form.IsLocalSystem = false;

        Assert.Equal("LocalService", Picked(form));
        Assert.Equal(1, told);
        Assert.Equal(new AccountChange("LocalService"), form.Change);
        Assert.Equal(Asking with { Account = new AccountChange("LocalService") }, form.Asks(Asking));
    }

    [Fact]
    public void The_virtual_option_writes_the_entrys_own_virtual_account()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));

        form.IsVirtual = true;

        Assert.Equal(new AccountChange(@"NT SERVICE\Spooler"), form.Change);
        Assert.Equal(Texts.Of("gui.account.form.virtual", @"NT SERVICE\Spooler"), form.VirtualLabel);
    }

    /// <summary>Typing an account picks "This account", and an empty one is marked, not asked.</summary>
    [Fact]
    public void Typing_picks_this_account_and_an_empty_one_is_marked_rather_than_asked()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));

        form.AccountText = @" .\BwsLab ";

        Assert.Equal("Named", Picked(form));
        Assert.Equal(new AccountChange(@".\BwsLab"), form.Change);

        form.AccountText = "  ";

        Assert.True(form.HasProblem);
        Assert.True(form.HasErrors);
        Assert.Equal([Texts.Of("gui.account.form.name.problem")], form.GetErrors(nameof(AccountForm.AccountText)).Cast<string>());
        Assert.Null(form.Change);
    }

    [Fact]
    public void Also_restart_it_goes_into_the_change()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));
        var told = 0;
        form.Edited += (_, _) => told++;

        form.IsNetworkService = true;
        form.Restart = true;

        Assert.Equal(new AccountChange("NetworkService", Restart: true), form.Change);
        Assert.Equal(2, told);
    }

    /// <summary>
    /// The tick alone asks nothing - a tick that asked would write the account the entry already runs as, and on a
    /// named account hold the button for a password nobody meant to change - and a pick after it carries it.
    /// </summary>
    [Fact]
    public void Also_restart_it_alone_asks_nothing_and_goes_with_the_account_picked_after_it()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present(@".\svc"));
        var told = 0;
        form.Edited += (_, _) => told++;

        form.Restart = true;

        Assert.Equal(0, told);
        Assert.Null(form.Change);
        Assert.Null(form.Asks(Asking));

        form.IsNetworkService = true;

        Assert.Equal(new AccountChange("NetworkService", Restart: true), form.Change);
    }

    /// <summary>
    /// The password holds the button back while the plan checks one - and only then: a plan that checks no
    /// password is never held. Both halves, so a form that always or never held it reddens one of them.
    /// </summary>
    [Fact]
    public void A_plan_that_checks_a_password_is_held_until_one_is_typed()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));
        form.AccountText = @".\BwsLab";

        Assert.Equal(Texts.Of("gui.plan.blocked.password"), form.Withholds(PlanWith(StepOperation.CheckPassword)));
        Assert.Null(form.Withholds(PlanWith(StepOperation.SetAccount)));
        Assert.Null(form.Withholds(null));

        using var typed = Typed("s3cret!");
        form.Keep(typed);

        Assert.True(form.HasPassword);
        Assert.Null(form.Withholds(PlanWith(StepOperation.CheckPassword)));
    }

    /// <summary>The run's password holds exactly what was typed, and the form lets its copy go when it leaves.</summary>
    [Fact]
    public void The_password_reaches_the_run_as_typed_and_goes_when_the_form_leaves()
    {
        var form = AccountForm.Of("Spooler", Reading<string>.Present(@".\BwsLab"));

        Assert.Null(form.Password());

        using var typed = Typed("s3cret!");
        form.Keep(typed);

        using (var password = form.Password())
        {
            Assert.NotNull(password);
            Assert.True(password.Holds("s3cret!"));
        }

        // Left in the box after another option was picked, it belongs to no account the run writes.
        form.IsLocalService = true;

        Assert.Null(form.Password());

        form.IsNamed = true;
        form.Forget();

        Assert.False(form.HasPassword);
        Assert.Null(form.Password());
    }

    /// <summary>
    /// The first key of a password on the account the entry already runs as is a question - a new password for the
    /// same account. On any other option a password asks nothing by itself.
    /// </summary>
    [Fact]
    public void A_password_alone_on_the_held_account_asks_for_that_account()
    {
        var same = AccountForm.Of("Spooler", Reading<string>.Present(@".\BwsLab"));
        var other = AccountForm.Of("Spooler", Reading<string>.Present("LocalSystem"));

        using var typed = Typed("s3cret!");
        same.Keep(typed);
        other.Keep(typed);

        Assert.Equal(new AccountChange(@".\BwsLab"), same.Change);
        Assert.Null(other.Change);
    }

    private static string Picked(AccountForm form) =>
        form.IsLocalSystem ? "LocalSystem"
        : form.IsLocalService ? "LocalService"
        : form.IsNetworkService ? "NetworkService"
        : form.IsVirtual ? "Virtual"
        : form.IsNamed ? "Named"
        : "None";

    private static SecureString Typed(string text)
    {
        var typed = new SecureString();

        foreach (var character in text)
        {
            typed.AppendChar(character);
        }

        return typed;
    }

    private static BulkPlan PlanWith(StepOperation operation) => new()
    {
        Action = Asking,
        Plans =
        [
            new OperationPlan
            {
                Action = new ServiceAction(ActionKind.SetAccount, "Spooler"),
                Steps = [new PlanStep("Spooler", "Print Spooler", operation, StepReason.Requested)],
                Warnings = [],
                Problems = []
            }
        ],
        Problems = []
    };
}
