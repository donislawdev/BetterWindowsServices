using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// Which filters stand in the row, since 2026-12-23 (UX-GUI-024 and 025, the owner's decision D3): the state and the
/// startup type always, the rest behind "More filters", and none that can find nothing on the list on screen.
///
/// <b>What every rule here gives way to is a filter that is on.</b> One narrowing the list with nothing on screen to
/// press off would leave somebody in front of a short list and no reason for it.
/// </summary>
public sealed class FilterBarTests
{
    [Fact]
    public async Task Two_groups_stand_in_the_row_and_the_rest_come_with_more_filters()
    {
        var model = await Over(EntryScope.Services);

        Assert.Equal([Texts.Of("gui.filter.group.state"), Texts.Of("gui.filter.group.start")], Shown(model));

        model.FilterBar.Expanded = true;

        Assert.Equal(model.FilterBar.Groups.Select(group => group.Label), Shown(model));
        Assert.True(model.FilterBar.Groups.Count > 2, "There is nothing behind More filters, so the button opens nothing.");

        model.FilterBar.Expanded = false;

        Assert.Equal(2, Shown(model).Length);
    }

    /// <summary>
    /// A filter that answers an empty list on this tab is not there, and is there on the tab where it finds something.
    /// Windows starts only drivers at boot, and only services wait for a trigger or a pause. Either can be on its way
    /// somewhere: a driver stays half stopped for as long as something holds it open.
    /// </summary>
    [Fact]
    public async Task A_filter_that_can_find_nothing_on_this_list_is_not_offered_on_it()
    {
        var model = await Over(EntryScope.Services);
        model.FilterBar.Expanded = true;

        string[] ofDrivers = ["start:boot", "start:system"];
        string[] ofServices = ["status:paused", "start:delayed", "trigger:any"];

        Assert.DoesNotContain(Offered(model), ofDrivers.Contains);
        Assert.All(ofServices, member => Assert.Contains(member, Offered(model)));
        Assert.Contains("status:pending", Offered(model));

        model.Scope = EntryScope.Drivers;

        Assert.Contains("status:pending", Offered(model));

        Assert.DoesNotContain(Offered(model), ofServices.Contains);
        Assert.All(ofDrivers, member => Assert.Contains(member, Offered(model)));

        model.Scope = EntryScope.Everything;

        Assert.All([.. ofDrivers, .. ofServices], member => Assert.Contains(member, Offered(model)));
    }

    /// <summary>Typed by hand or carried over from another tab, a filter that is on has a chip to press off.</summary>
    [Fact]
    public async Task A_filter_that_is_on_stands_in_the_row_wherever_it_belongs()
    {
        var model = await Over(EntryScope.Services);

        Assert.DoesNotContain("signed:no", Offered(model));
        Assert.DoesNotContain("start:boot", Offered(model));

        model.QueryText = "signed:no start:boot";

        Assert.Contains("signed:no", Offered(model));
        Assert.Contains("start:boot", Offered(model));
        Assert.Contains(Texts.Of("gui.filter.group.signature"), Shown(model));

        model.QueryText = string.Empty;

        Assert.DoesNotContain("signed:no", Offered(model));
        Assert.DoesNotContain("start:boot", Offered(model));
    }

    private static async Task<MainViewModel> Over(EntryScope scope)
    {
        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler"), Rows.Driver("disk")), new SteppedClock());

        await model.LoadAsync();
        model.Scope = scope;

        return model;
    }

    private static string[] Offered(MainViewModel model) =>
        [.. model.FilterBar.Groups.SelectMany(group => group.Chips).Where(chip => chip.IsShown).Select(chip => chip.Member)];

    private static string[] Shown(MainViewModel model) =>
        [.. model.FilterBar.Groups.Where(group => group.IsShown).Select(group => group.Label)];
}
