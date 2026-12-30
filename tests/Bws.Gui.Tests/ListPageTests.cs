using System.ComponentModel;
using System.Globalization;
using Bws.Core;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>What stands around the list: which one it is, how much of it is shown, how old it is, and the ways out of an empty one.</summary>
public sealed class ListPageTests
{
    private readonly SteppedClock _clock = new();

    private async Task<MainViewModel> Showing(params ScmEntry[] entries)
    {
        var model = new MainViewModel(new LiveMachine(entries), _clock);
        await model.LoadAsync();

        return model;
    }

    [Fact]
    public async Task The_head_says_which_list_it_is_and_how_much_of_it_runs()
    {
        var model = await Showing(Rows.Entry("Spooler"), Rows.Stopped("Fax"), Rows.Driver("disk"));
        Assert.Equal(("Services", "2 in all, 1 running"), (model.Says.Page.Head.Title, model.Says.Page.Head.Count));

        model.QueryText = "status:stopped";
        Assert.Equal("1 of 2", model.Says.Page.Head.Count);

        model.QueryText = string.Empty;
        model.Scope = EntryScope.Drivers;
        Assert.Equal(("Drivers", "1 in all, 1 running"), (model.Says.Page.Head.Title, model.Says.Page.Head.Count));

        model.Scope = EntryScope.Everything;
        Assert.Equal(("Services and drivers", "3 in all, 2 running"), (model.Says.Page.Head.Title, model.Says.Page.Head.Count));
    }

    /// <summary>A search that leaves out a copy already folded under its service leaves out nothing a person could see.</summary>
    [Fact]
    public async Task A_folded_copy_is_in_neither_number()
    {
        var model = await Showing(Rows.Template("CDPUserSvc"), Rows.Instance("CDPUserSvc_1a2b3"), Rows.Entry("Spooler"));
        Assert.Equal("2 in all, 1 running", model.Says.Page.Head.Count);

        model.QueryText = "name:CDPUserSvc";
        Assert.Equal("1 of 2", model.Says.Page.Head.Count);

        // A search finds a copy the list folds away, and a part is never larger than the whole it is a part of.
        model.QueryText = "peruser:instance";
        Assert.Equal("1 of 3", model.Says.Page.Head.Count);

        model.QueryText = string.Empty;
        model.ShowingEveryInstance = true;
        Assert.Equal("3 in all, 2 running", model.Says.Page.Head.Count);
    }

    [Fact]
    public async Task The_time_is_when_everything_was_read_and_not_when_the_states_were()
    {
        static string At(DateTimeOffset when) =>
            Texts.Of("gui.count.read", when.ToLocalTime().ToString("t", CultureInfo.CurrentCulture));

        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), _clock);
        Assert.Equal((string.Empty, string.Empty), (model.Says.Page.Head.Count, model.Says.Page.Head.Read));

        await model.LoadAsync();
        var first = _clock.Now;
        Assert.Equal(At(first), model.Says.Page.Head.Read);

        _clock.Advance(TimeSpan.FromMinutes(7));
        await model.RefreshAsync();
        Assert.Equal(At(first), model.Says.Page.Head.Read);

        await model.LoadAsync();
        Assert.Equal(At(first.AddMinutes(7)), model.Says.Page.Head.Read);
        Assert.Contains(_clock.Now.ToLocalTime().ToString("T", CultureInfo.CurrentCulture), model.Says.Page.Head.ReadHint, StringComparison.Ordinal);
    }

    [Fact]
    public void What_is_read_from_the_files_later_does_not_make_the_settings_younger()
    {
        var index = new RowIndex(_clock);
        index.Absorb([Rows.Entry("Spooler")]);
        var read = index.TakenAt;

        _clock.Advance(TimeSpan.FromSeconds(9));
        index.Absorb([Rows.Entry("Spooler")], filled: true);

        Assert.Equal(read, index.TakenAt);
    }

    /// <summary>The other list shows the copies of a user's service under one line, so that is how they are counted.</summary>
    [Fact]
    public async Task What_the_other_list_folds_away_is_not_promised()
    {
        var model = await Showing(Rows.Driver("disk"), Rows.Template("CDPUserSvc"), Rows.Instance("CDPUserSvc_1a2b3"));
        model.Scope = EntryScope.Drivers;
        model.QueryText = "CDPUserSvc";

        Assert.Equal("Show 1 matching service", model.Says.Page.Empty?.Elsewhere);
    }

    [Fact]
    public async Task A_second_that_moves_nothing_moves_nothing_on_the_page()
    {
        var model = await Showing(Rows.Entry("Spooler"), Rows.Entry("Fax"));
        var told = new List<string?>();
        ((INotifyPropertyChanged)model.Says).PropertyChanged += (_, e) => told.Add(e.PropertyName);

        await model.RefreshAsync();

        Assert.DoesNotContain(nameof(Says.Page), told);
    }

    [Fact]
    public async Task While_the_list_is_on_its_way_nothing_is_offered()
    {
        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), _clock);
        Assert.NotNull(model.Says.Page.Empty);
        Assert.True(model.Says.Page.Empty.Reading);
        Assert.False(model.Says.Page.Empty.Again || model.Says.Page.Empty.Clears || model.Says.Page.Empty.Elsewhere.Length > 0);

        await model.LoadAsync();
        Assert.Null(model.Says.Page.Empty);
    }

    [Fact]
    public async Task A_list_that_could_not_be_read_says_why_and_offers_to_try_again()
    {
        var machine = new LiveMachine(Rows.Entry("Spooler")) { FailNext = new InvalidOperationException("The RPC server is unavailable.") };
        var model = new MainViewModel(machine, _clock);
        await model.LoadAsync();

        Assert.NotNull(model.Says.Page.Empty);
        Assert.Equal(Texts.Of("gui.empty.unread"), model.Says.Page.Empty.What);
        Assert.Contains("The RPC server is unavailable.", model.Says.Page.Empty.Why, StringComparison.Ordinal);
        Assert.True(model.Says.Page.Empty is { Again: true, Clears: false, Elsewhere: "" });
    }

    [Fact]
    public async Task A_search_that_finds_something_on_the_other_list_leads_there()
    {
        var model = await Showing(Rows.Entry("Spooler"), Rows.Driver("disk"), Rows.Driver("diskette"));

        model.QueryText = "disk";
        Assert.True(model.Says.Page.Empty is { Clears: true, Again: false, Elsewhere: "Show 2 matching drivers" });

        model.QueryText = "diskette";
        Assert.Equal("Show 1 matching driver", model.Says.Page.Empty?.Elsewhere);

        model.Scope = EntryScope.Drivers;
        model.QueryText = "Spooler";
        Assert.Equal("Show 1 matching service", model.Says.Page.Empty?.Elsewhere);

        // Nowhere on the machine, and on the list of everything there is no other list.
        model.QueryText = "nothing-has-this-name";
        Assert.Equal(string.Empty, model.Says.Page.Empty?.Elsewhere);
        model.Scope = EntryScope.Everything;
        Assert.True(model.Says.Page.Empty is { Clears: true, Elsewhere: "" });
    }

    [Fact]
    public async Task A_machine_without_drivers_blames_no_search()
    {
        var model = await Showing(Rows.Entry("Spooler"));
        model.Scope = EntryScope.Drivers;

        Assert.True(model.Says.Page.Empty is { Clears: false, Again: true });
        Assert.Equal(Texts.Of("gui.empty.noDrivers"), model.Says.Page.Empty?.What);
    }

    /// <summary>The menu, the list and the name over the page are one table, so every list has exactly one page and every page its words.</summary>
    [Fact]
    public void Every_list_has_a_page_and_every_page_its_words()
    {
        Assert.Equal(Enum.GetValues<EntryScope>().Order(), ScreenPages.All.Select(page => page.Scope!.Value).Order());
        Assert.Equal(ScreenPages.All.Count, ScreenPages.All.Select(page => page.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.All(ScreenPages.All, page =>
        {
            Assert.False(string.IsNullOrWhiteSpace(page.Word) || string.IsNullOrWhiteSpace(page.Hint));
            Assert.True(page.Under.Length == 0 || ScreenPages.All.Single(other => other.Id == page.Under).Under.Length == 0, page.Id);
        });
    }
}
