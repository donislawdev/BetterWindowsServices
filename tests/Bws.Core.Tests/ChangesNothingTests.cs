using Bws.Core.Planning;

using static Bws.Core.Tests.Fakes.AccountRuns;
using static Bws.Core.Tests.Fakes.DependencyChain;

namespace Bws.Core.Tests;

/// <summary>
/// Whether carrying a plan out would leave the machine as it is. The window puts "Nothing to do" in place of the steps
/// and turns the button off on this answer, so a yes over a plan that does something would take that something away.
/// </summary>
public sealed class ChangesNothingTests
{
    [Theory]
    [InlineData(ActionKind.Stop, "sppsvc", true)]
    [InlineData(ActionKind.Start, "Spooler", true)]
    [InlineData(ActionKind.Start, "sppsvc", false)]
    [InlineData(ActionKind.Stop, "Spooler", false)]
    [InlineData(ActionKind.Restart, "sppsvc", false)]
    public void A_plan_changes_nothing_when_the_entry_is_already_where_it_was_asked_to_be(ActionKind kind, string name, bool nothing) =>
        Assert.Equal(nothing, Plan(kind, name).ChangesNothing);

    /// <summary>The setting stays and the entry is stopped all the same, so the sentence about the setting is not the answer.</summary>
    [Fact]
    public void A_setting_that_stays_with_a_stop_beside_it_still_does_something()
    {
        var disabled = Rebuild(Chain(), "Spooler", entry => entry with { StartType = Reading<StartType>.Present(StartType.Disabled) });
        var ask = new ServiceAction(ActionKind.SetStartType, "Spooler", To: StartSetting.Disabled);
        var builder = new PlanBuilder(disabled.ReadAll(), disabled);

        Assert.True(builder.Build(ask).ChangesNothing);

        var both = builder.Build(ask with { AlsoStop = true });

        Assert.Contains(both.Warnings, warning => warning.Kind == PlanWarningKind.AlreadyThere);
        Assert.False(both.ChangesNothing);
    }

    /// <summary>The account stays, and the entry loses its access to the desktop in the same write.</summary>
    [Fact]
    public void An_account_that_stays_and_takes_the_desktop_away_still_does_something()
    {
        var same = Machine().RunningAs(Lab, @"NT AUTHORITY\LocalService");

        Assert.True(Plan(same, new AccountChange("LocalService")).ChangesNothing);

        var interactive = Machine().RunningAs(Lab, @"NT AUTHORITY\LocalService", interactive: true);

        Assert.False(Plan(interactive, new AccountChange("LocalService")).ChangesNothing);
    }

    /// <summary>One entry of a selection with something to do is enough, and a refusal beside it changes nothing either way.</summary>
    [Fact]
    public void A_selection_changes_nothing_only_when_none_of_its_plans_does()
    {
        Assert.True(Stopping("sppsvc").ChangesNothing);
        Assert.True(Stopping("sppsvc", "amduw23g-202073-df09ebb6").ChangesNothing);
        Assert.False(Stopping("sppsvc", "Spooler").ChangesNothing);

        // Nothing planned at all is a refusal, which has a sentence of its own.
        Assert.False(Stopping("amduw23g-202073-df09ebb6").ChangesNothing);
    }

    private static BulkPlan Stopping(params string[] names)
    {
        var catalog = Chain();

        return new BulkPlanBuilder(catalog.ReadAll(), catalog).Build(new BulkAction(ActionKind.Stop, names));
    }
}
