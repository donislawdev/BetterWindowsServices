using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>
/// The list whose rows are drawings. What is asked here is what somebody sees and hears of it, measured on the picture
/// and through the door a reader of the screen uses, because a drawing can be wrong without any error anywhere.
/// </summary>
[Collection(nameof(Look))]
public sealed class DrawnListTests
{
    private static readonly string[] Usual = ["displayName", "status", "startType", "serviceName", "account"];

    private static RowList Many(int count)
    {
        var list = new RowList();
        list.ResetTo([.. Enumerable.Range(0, count).Select(at => EntryRow.Of(at % 2 == 0 ? Rows.Entry($"svc{at:000}") : Rows.Stopped($"svc{at:000}")))], nothingToPreserve: true);

        return list;
    }

    private static (LookHost Host, EntryTable Table) Shown(RowList rows, string[]? columns = null, LookChoice? choice = null) =>
        LookHost.Of(
            () =>
            {
                var table = new EntryTable();
                table.Reapply(new ColumnPlan(
                    new ColumnLayout([.. (columns ?? Usual).Select(id => new KeptColumn(id, Shown: true, Width: null))], Sort: null),
                    [],
                    NoneWasShown: false));
                table.Watch(rows, "Services");

                return table;
            },
            choice: choice);

    private static List<string> Names(EntryTable table) => WpfHost.On(() => table.Rows.Picking.Rows.Select(row => row.ServiceName).ToList());

    private static Rect Cell(EntryTable table, int row, string column) => WpfHost.On(() =>
    {
        var left = table.Rows.Shown.TakeWhile(one => one.Column.Id != column).Sum(one => one.Shown);
        var at = table.Rows.TranslatePoint(new Point(left, (row * table.Rows.Looks.Height) - table.Rows.Scroll.Down), (UIElement)table.Parent);

        return new Rect(at, new Size(table.Rows.Shown.Single(one => one.Column.Id == column).Shown, table.Rows.Looks.Height));
    });

    [Fact]
    public void Only_the_rows_in_sight_are_drawn_and_only_they_are_listened_to()
    {
        var rows = Many(800);
        var (host, table) = Shown(rows);
        using var _ = host;

        var room = WpfHost.On(() => table.Rows.ActualHeight / table.Rows.Looks.Height);
        Assert.InRange(WpfHost.On(() => table.Rows.InSight.Count()), room - 1, room + 2);

        WpfHost.On(() => table.Rows.Scroll.To(0, 400 * table.Rows.Looks.Height));
        Assert.Equal(400, WpfHost.On(() => table.Rows.InSight.First()));
        Assert.InRange(WpfHost.On(() => table.Rows.InSight.Count()), room - 1, room + 2);
        Assert.InRange(rows.Count(Listened), room - 1, room + 2);

        WpfHost.On(() => table.Rows.Scroll.To(0, double.MaxValue));
        Assert.Equal(799, WpfHost.On(() => table.Rows.InSight.Last()));
    }

    [Fact]
    public void A_page_that_was_left_can_be_forgotten_while_its_services_live_on()
    {
        var rows = Many(50);
        var left = Left(rows);

        for (var attempt = 0; attempt < 5 && left.IsAlive; attempt++)
        {
            WpfHost.Settled();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(left.IsAlive, "Something still holds the list after its page was closed.");
        Assert.DoesNotContain(rows, Listened);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Left(RowList rows)
    {
        var (host, table) = Shown(rows);
        host.Leave();
        host.Dispose();

        return new WeakReference(table);
    }

    [Fact]
    public void A_page_that_is_opened_again_shows_what_changed_meanwhile()
    {
        var rows = Many(4);
        var (host, table) = Shown(rows);
        using var _ = host;
        host.Leave();
        Assert.Empty(WpfHost.On(() => table.Rows.InSight.ToList()));

        host.Return(table);
        Assert.Equal(4, WpfHost.On(() => table.Rows.InSight.Count()));
    }

    [Fact]
    public void A_heading_sorts_and_pressed_again_turns_the_order_round()
    {
        var (host, table) = Shown(Many(4));
        using var _ = host;
        var told = 0;
        WpfHost.On(() => table.Arranged += (_, _) => told++);

        Press(table, "status");
        Assert.Equal(["svc000", "svc002", "svc001", "svc003"], Names(table));
        Assert.Equal(new KeptSort("status", Descending: false), WpfHost.On(() => table.Harvest().Sort));

        Press(table, "status");
        Assert.Equal(["svc001", "svc003", "svc000", "svc002"], Names(table));
        Assert.Equal(new KeptSort("status", Descending: true), WpfHost.On(() => table.Harvest().Sort));
        Assert.Equal(2, told);
        Assert.Equal(Texts.Of("gui.columns.sorted.down"), WpfHost.On(() => Peer(Heading(table, "status")).GetItemStatus()));
        Assert.Equal(string.Empty, WpfHost.On(() => Peer(Heading(table, "displayName")).GetItemStatus()));
    }

    [Fact]
    public void New_rows_come_in_order_and_what_is_picked_stays_picked()
    {
        var rows = Many(4);
        var (host, table) = Shown(rows);
        using var _ = host;
        Press(table, "displayName");
        Press(table, "displayName");
        WpfHost.On(() => table.Rows.Picking.Go(1));
        Assert.Equal(["svc003", "svc002", "svc001", "svc000"], Names(table));

        WpfHost.On(() =>
        {
            rows.Reconcile([rows[0], rows[2], EntryRow.Of(Rows.Entry("svc009"))]);
            table.Follow();
        });

        Assert.Equal(["svc009", "svc002", "svc000"], Names(table));
        Assert.Equal("svc002", WpfHost.On(() => Assert.Single(table.Rows.Picking.Picked).ServiceName));
    }

    [Fact]
    public void A_running_service_has_a_green_mark_and_a_stopped_one_none()
    {
        var (host, table) = Shown(Many(2));
        using var _ = host;

        Assert.True(host.Count(Cell(table, 0, "status"), "MeaningRunning") > 20);
        Assert.Equal(0, host.Count(Cell(table, 1, "status"), "MeaningRunning"));
    }

    [Fact]
    public void A_service_that_changes_is_drawn_again_where_it_stands()
    {
        var rows = Many(3);
        var (host, table) = Shown(rows);
        using var _ = host;
        Assert.Equal(0, host.Count(Cell(table, 1, "status"), "MeaningRunning"));

        WpfHost.On(() => rows[1].Absorb(Rows.Entry("svc001"), DateTimeOffset.UnixEpoch));
        WpfHost.Settled();

        Assert.True(host.Count(Cell(table, 1, "status"), "MeaningRunning") > 20);
        // And its ground says for a moment that something happened here.
        Assert.True(host.Count(Cell(table, 1, "displayName"), "SurfaceControl") > 1000);
    }

    /// <summary>
    /// The list of 0.7.0 showed the answer of the column beside it here: a service that runs although it is disabled was
    /// said to be in order.
    /// </summary>
    [Fact]
    public void Runs_while_disabled_shows_its_own_answer()
    {
        var disabled = Rows.Entry("svc") with { StartType = Reading<StartType>.Present(StartType.Disabled) };
        var rows = new RowList();
        rows.ResetTo([EntryRow.Of(disabled), EntryRow.Of(Rows.Entry("other"))], nothingToPreserve: true);
        var (host, table) = Shown(rows, ["displayName", "runsAgainstItsStartType", "runsWhileDisabled"]);
        using var _ = host;

        Assert.True(host.Count(Cell(table, 0, "runsWhileDisabled"), "MeaningWarning") > 0);
        Assert.Equal(0, host.Count(Cell(table, 1, "runsWhileDisabled"), "MeaningWarning"));
        Assert.Equal(0, host.Count(Cell(table, 0, "runsAgainstItsStartType"), "MeaningWarning"));
    }

    [Fact]
    public void Larger_words_make_higher_rows_in_an_open_window()
    {
        var (host, table) = Shown(Many(100));
        using var _ = host;
        var (height, seen) = WpfHost.On(() => (table.Rows.Looks.Height, table.Rows.InSight.Count()));

        WpfHost.On(() => Look.Use(Look.Now with { Text = 1.5 }));
        WpfHost.Settled();

        Assert.True(WpfHost.On(() => table.Rows.Looks.Height) > height);
        Assert.True(WpfHost.On(() => table.Rows.InSight.Count()) < seen);
        Assert.True(WpfHost.On(() => Heading(table, "status").ActualHeight) > 34);
    }

    [Theory]
    [MemberData(nameof(EveryTheme))]
    public void Every_theme_draws_the_list(string theme)
    {
        var (host, table) = Shown(Many(3), choice: new LookChoice(theme));
        using var _ = host;

        Assert.True(host.Count(Cell(table, 0, "status"), "MeaningRunning") > 20);
        Assert.True(host.Count(Cell(table, 0, "account"), "SurfacePage") > 1000);
    }

    public static TheoryData<string> EveryTheme => [.. Look.Themes];

    [Fact]
    public void A_reader_of_the_screen_finds_every_row_with_its_state_and_every_cell_with_its_heading()
    {
        var (host, table) = Shown(Many(300));
        using var _ = host;

        WpfHost.On(() =>
        {
            var peer = Peer(table.Rows);
            var grid = (IGridProvider)peer.GetPattern(PatternInterface.Grid);
            Assert.Equal(AutomationControlType.DataGrid, peer.GetAutomationControlType());
            Assert.Equal("Services", peer.GetName());
            Assert.Equal((300, 5), (grid.RowCount, grid.ColumnCount));
            Assert.Equal(ScrollPatternIdentifiers.NoScroll, ((IScrollProvider)peer).HorizontalScrollPercent);
            Assert.InRange(((IScrollProvider)peer).VerticalViewSize, 1, 20);

            // Also one that was never in sight.
            var row = ((RowsPeer)peer).Row(table.Rows.Picking.Rows[299])!;
            Assert.StartsWith("svc299 display name, ", row.GetName(), StringComparison.Ordinal);
            Assert.True(row.IsOffscreen());
            Assert.Equal("svc299", row.GetAutomationId());

            var cell = row.Cell(1)!;
            Assert.Equal(row.Row["status"], ((IValueProvider)cell).Value);
            Assert.Single(((ITableItemProvider)cell).GetColumnHeaderItems());
            Assert.Equal((299, 1), (((IGridItemProvider)cell).Row, ((IGridItemProvider)cell).Column));

            ISelectionItemProvider picked = row;
            picked.Select();
            Assert.True(picked.IsSelected);
            Assert.False(row.IsOffscreen());
        });
    }

    [Fact]
    public void A_row_that_is_opened_is_named()
    {
        var (host, table) = Shown(Many(5));
        using var _ = host;
        EntryRow? opened = null;

        WpfHost.On(() =>
        {
            table.Rows.Opens = row => opened = row;
            ((IInvokeProvider)((RowsPeer)Peer(table.Rows)).Row(table.Rows.Picking.Rows[3])!).Invoke();
        });
        WpfHost.Settled();

        Assert.Equal("svc003", opened?.ServiceName);
    }

    [Fact]
    public void Columns_are_moved_one_step_and_shown_and_hidden()
    {
        var (host, table) = Shown(Many(5));
        using var _ = host;

        WpfHost.On(() =>
        {
            string Order() => string.Join(' ', table.Rows.Shown.Select(column => column.Column.Id));
            ListedColumn Of(string id) => table.Room.Columns.Single(column => column.Column.Id == id);

            table.Step(Of("status"), right: true);
            Assert.Equal("displayName startType status serviceName account", Order());
            table.Step(Of("status"), right: false);
            table.Step(Of("status"), right: false);
            Assert.Equal("status displayName startType serviceName account", Order());
            table.Step(Of("status"), right: false);
            Assert.Equal("status displayName startType serviceName account", Order());

            table.Choose("account", shown: false);
            Assert.Equal("status displayName startType serviceName", Order());
        });
    }

    /// <summary>Whether anybody waits to hear that this row changed. The list has no reason to say so itself.</summary>
    private static bool Listened(EntryRow row) => typeof(Observable)
        .GetField(nameof(Observable.PropertyChanged), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
        .GetValue(row) is not null;

    private static Button Heading(EntryTable table, string id) =>
        table.HeadingOf(table.Room.Columns.Single(column => column.Column.Id == id))!;

    private static AutomationPeer Peer(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element);

    private static void Press(EntryTable table, string id) =>
        WpfHost.On(() => Heading(table, id).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
}
