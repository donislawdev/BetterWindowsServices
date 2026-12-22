using System.ComponentModel;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// One view at a time where the list was, and the newer one wins - <see cref="Middle"/>, asked over every pair
/// of views rather than over the pairs somebody thought of.
/// </summary>
public sealed class MiddleTests
{
    /// <summary>Every view, by the way a person opens it. The comparison needs a file and is asked in SnapshottingTests.</summary>
    private static readonly Dictionary<MiddleView, Action<MainViewModel>> Openings = new()
    {
        [MiddleView.Overview] = model => model.OverviewScreen.Showing = true,
        [MiddleView.SnapshotForm] = model => model.Snapshotting.Prepare(),
        [MiddleView.History] = model => _ = model.History.Open(),
        [MiddleView.Notes] = model => Assert.True(model.OpenNotes([model.Rows[0]])),
        [MiddleView.Check] = model => model.OpenTheCheck()
    };

    public static TheoryData<MiddleView, MiddleView> EveryPair()
    {
        var pairs = new TheoryData<MiddleView, MiddleView>();

        foreach (var first in Openings.Keys)
        {
            foreach (var second in Openings.Keys.Where(view => view != first))
            {
                pairs.Add(first, second);
            }
        }

        return pairs;
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public async Task The_newer_view_puts_the_older_one_away(MiddleView first, MiddleView second)
    {
        var model = await Ready();
        var listSeen = new List<bool>();

        Openings[first](model);

        Assert.Equal(first, model.Middle.Stands);

        model.Middle.PropertyChanged += (_, _) => listSeen.Add(model.ListOnScreen);
        Openings[second](model);

        Assert.Equal([second], Standing(model));

        // Told once, with the older one gone and the list never on screen in between - a window arranges
        // itself on every notice, so a second one would draw the list for an instant.
        Assert.Equal([false], listSeen);

        Assert.True(model.Middle.PutAway() || second == MiddleView.Overview);
    }

    /// <summary>
    /// Every view the enumeration names has an opening here or is the list or the comparison, so a new view
    /// that nobody added to the pairs above is a red test rather than a pair nobody asked about.
    /// </summary>
    [Fact]
    public void Every_view_is_asked_about() =>
        Assert.Equal(
            Enum.GetValues<MiddleView>().Except([MiddleView.List, MiddleView.Comparison]).Order(),
            Openings.Keys.Order());

    /// <summary>
    /// Escape takes away what somebody opened over the list, and leaves the overview - it is the first screen of a
    /// new profile and goes by its own two buttons, a tab or a question.
    /// </summary>
    [Theory]
    [InlineData(MiddleView.Overview, false)]
    [InlineData(MiddleView.SnapshotForm, true)]
    [InlineData(MiddleView.History, true)]
    [InlineData(MiddleView.Notes, true)]
    [InlineData(MiddleView.Check, true)]
    public async Task Escape_takes_a_view_away_and_leaves_the_overview(MiddleView view, bool goes)
    {
        var model = await Ready();

        Openings[view](model);

        Assert.Equal(goes, model.PutAwayAView());
        Assert.Equal(goes, model.ListOnScreen);
    }

    /// <summary>A page of the bar arriving takes every view with it, the overview too.</summary>
    [Theory]
    [InlineData(MiddleView.Overview)]
    [InlineData(MiddleView.SnapshotForm)]
    [InlineData(MiddleView.History)]
    [InlineData(MiddleView.Notes)]
    [InlineData(MiddleView.Check)]
    public async Task A_page_arriving_clears_the_middle(MiddleView view)
    {
        var model = await Ready();

        Openings[view](model);
        model.Tabs.ShowingTools = true;

        Assert.Empty(Standing(model));

        model.Tabs.ShowingTools = false;

        Assert.True(model.ListOnScreen);
    }

    /// <summary>
    /// The canary: a view nobody handed to the row stands beside another one, which is what this rule exists to
    /// prevent - so the pairs above are green because of the row, not because two views could never meet.
    /// </summary>
    [Fact]
    public void A_view_left_out_of_the_row_is_not_put_away()
    {
        var (known, forgotten) = (new View(MiddleView.History), new View(MiddleView.Notes));
        var middle = new Middle([known], () => { });

        forgotten.Show(true);
        known.Show(true);

        Assert.Equal(MiddleView.History, middle.Stands);
        Assert.Equal(MiddleView.Notes, forgotten.Stands);

        var both = new Middle([known, forgotten], () => { });

        forgotten.Show(false);
        forgotten.Show(true);

        Assert.Equal(MiddleView.Notes, both.Stands);
        Assert.Equal(MiddleView.List, known.Stands);
    }

    private static MiddleView[] Standing(MainViewModel model) =>
    [
        .. new IMiddleView[] { model.Snapshotting, model.History, model.Notes, model.Checking, model.OverviewScreen }
            .Select(view => view.Stands)
            .Where(stands => stands != MiddleView.List)
    ];

    private static async Task<MainViewModel> Ready()
    {
        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler", "Print Spooler")), new SteppedClock());

        await model.LoadAsync();

        return model;
    }

    private sealed class View(MiddleView shows) : IMiddleView
    {
        private bool _up;

        public event PropertyChangedEventHandler? PropertyChanged;

        public MiddleView Stands => _up ? shows : MiddleView.List;

        internal void Show(bool up)
        {
            _up = up;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        }

        public bool PutAway()
        {
            var was = _up;

            Show(false);

            return was;
        }
    }
}
