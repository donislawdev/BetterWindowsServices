using System.Windows;
using System.Windows.Controls;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;
using static Bws.Gui.Tests.PlanFixture;

namespace Bws.Gui.Tests;

/// <summary>
/// "Change account..." on a window - the item under "More", the form on the sheet, the plan the
/// form asks for and the sentence after it runs (backlog 555 part c, 2026-11-30). The model alone is
/// <see cref="AccountFormTests"/>. Nothing touches a machine: the window has no account reader here, so only the
/// built-in accounts are planned, which is what these ask for, and the run is a record made by hand.
/// </summary>
public sealed class AccountWindowGuards
{
    /// <summary>
    /// Over two entries the item is off and says why, and a press that arrives anyway - the row menu's, which
    /// stays live - opens nothing and says the same on the status line.
    /// </summary>
    [Fact]
    public async Task Over_two_entries_the_account_form_is_refused_and_says_why()
    {
        var window = await Ready();
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        Assert.False(WpfHost.On(() => window.Actions.Under(ActionKind.SetAccount).IsEnabled));
        Assert.Equal(Texts.Of("gui.action.account.onlyOne"), WpfHost.On(() => window.Actions.Under(ActionKind.SetAccount).ToolTip as string));

        Assert.False(WpfHost.On(() => window.Plans.AskForm(ActionKind.SetAccount)));
        Assert.Null(WpfHost.On(() => model.Planned.Question));
        Assert.Contains(Texts.Of("gui.action.account.onlyOne"), WpfHost.On(() => model.Says.Problem), StringComparison.Ordinal);

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// Over one entry the item opens the form, asking nothing - and an option picked puts a plan under it. This
    /// window has no account reader, so what the entry runs as now cannot be read again, and the plan refuses
    /// rather than write an account with no way back (<see cref="PlanProblemKind.AccountUnread"/>): the button
    /// stays off and says nothing here can be carried out. The plan that writes is the core's to test, with a
    /// reader (<c>BulkAccountTests</c>), and the throwaway machine's.
    /// </summary>
    [Fact]
    public async Task Change_account_opens_the_form_and_puts_the_plan_it_asks_for_under_it()
    {
        var window = await Ready();
        var panel = WpfHost.On(() => (Planned)window.PlanPanel.DataContext);

        WpfHost.On(() =>
        {
            window.Entries.SelectedItems.Clear();
            window.Entries.SelectedItem = ((MainViewModel)window.DataContext).Rows.First(row => row.ServiceName == "Spooler");
        });
        WpfHost.Settled();

        Assert.True(WpfHost.On(() => window.Actions.Under(ActionKind.SetAccount).IsEnabled));

        WpfHost.On(() => window.Actions.Under(ActionKind.SetAccount).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
        WpfHost.Until(() => panel.Question is { Account: not null }, "the sheet opened on the account form");

        var form = WpfHost.On(() => panel.Question!.Account!);

        Assert.Null(WpfHost.On(() => panel.Plan));
        Assert.False(WpfHost.On(() => panel.CanCarryOut));

        WpfHost.On(() => form.IsNetworkService = true);
        WpfHost.Until(() => panel.Plan is not null && panel.Question is { Outdated: false }, "a plan arrived for what the form says");

        var plan = WpfHost.On(() => panel.Plan!);

        Assert.Equal(new AccountChange("NetworkService"), plan.Action.Account);
        Assert.Equal(PlanProblemKind.AccountUnread, Assert.Single(plan.Problems).Kind);
        Assert.False(WpfHost.On(() => panel.CanCarryOut));
        Assert.Equal(Texts.Of("gui.plan.blocked.nothingToRun"), WpfHost.On(() => panel.CarryOutTip));
        Assert.Same(form, WpfHost.On(() => panel.Question?.Form));

        WpfHost.On(window.Close);
    }
}
