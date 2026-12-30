using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>
/// The drawn list while something about it is on its way: the wheel, a pulled edge, a row that leaves, a page that was
/// closed when the look changed, and what another program is told of all that.
/// </summary>
[Collection(nameof(Look))]
public sealed class DrawnListMovingTests
{
    private static RowList Many(int count)
    {
        var list = new RowList();
        list.ResetTo([.. Enumerable.Range(0, count).Select(at => EntryRow.Of(Rows.Entry($"svc{at:000}")))], nothingToPreserve: true);

        return list;
    }

    private static ColumnPlan Plan(params string[] columns) => new(
        new ColumnLayout([.. columns.Select(id => new KeptColumn(id, Shown: true, Width: null))], Sort: null),
        [],
        NoneWasShown: false);

    private static EntryTable Made(RowList rows)
    {
        var table = new EntryTable();
        table.Reapply(Plan("displayName", "status", "startType", "serviceName", "account"));
        table.Watch(rows, "Services");

        return table;
    }

    /// <summary>The bars follow the rows. When a bar was heard as if somebody had pulled it, the rows stopped after a third of the way.</summary>
    [Fact]
    public void One_turn_of_the_wheel_goes_the_whole_way()
    {
        var (host, table) = LookHost.Of(() => Made(Many(300)));
        using var _ = host;
        var wanted = WpfHost.On(() =>
        {
            table.Rows.Scroll.Turn(-120, table.Rows.Looks.Height);

            return SystemParameters.WheelScrollLines < 0
                ? table.Rows.Scroll.Room.Height
                : SystemParameters.WheelScrollLines * table.Rows.Looks.Height;
        });

        WpfHost.Until(() => table.Rows.Scroll.Down >= wanted - 1, "the list went as far as the wheel said");
        Assert.Equal(wanted, Down(), 1.0);
        Assert.Equal(wanted, WpfHost.On(() => Bar(table).Value), 1.0);

        // And a bar that somebody pulls moves the rows.
        WpfHost.On(() => Bar(table).Value = 0);
        Assert.Equal(0, Down());

        double Down() => WpfHost.On(() => table.Rows.Scroll.Down);
    }

    [Fact]
    public void An_edge_stays_in_the_hand_that_pulls_it_even_when_another_column_leaves()
    {
        var (host, table) = LookHost.Of(() => Made(Many(5)));
        using var _ = host;

        WpfHost.On(() =>
        {
            var pulled = Edge(table, "displayName");
            var heading = table.HeadingOf(Column(table, "displayName"));

            for (var step = 0; step < 12; step++)
            {
                pulled.RaiseEvent(new DragDeltaEventArgs(50, 0));
                Assert.Same(pulled, Edge(table, "displayName"));
            }

            Assert.Same(heading, table.HeadingOf(Column(table, "displayName")));
            Assert.True(table.Rows.Shown.Count < 5, "Nothing had to make room, so this proved half of it.");
            Assert.Equal(table.Rows.Shown.Count, table.Rows.Shown.Count(column => table.HeadingOf(column) is not null));
        });
    }

    [Fact]
    public void The_keyboard_always_stands_on_a_row_and_picks_none_by_coming()
    {
        var rows = Many(100);
        var (host, table) = LookHost.Of(() => Made(rows));
        using var _ = host;

        WpfHost.On(() =>
        {
            table.Rows.Scroll.To(0, 40 * table.Rows.Looks.Height);
            table.Rows.Place.Stand(here: true);
            Assert.Equal((40, 0), (table.Rows.Picking.Current, table.Rows.Picking.Count));

            // Coming back, it stands where it stood. A pointer that brings it does not make the list move under itself.
            table.Rows.Scroll.To(0, 0);
            table.Rows.Place.Stand(here: false);
            table.Rows.Place.Stand(here: true, byKeys: false);
            Assert.Equal((40, 0), (table.Rows.Picking.Current, table.Rows.Scroll.Down));
            table.Rows.Place.Stand(here: true);
            Assert.Contains(40, table.Rows.InSight);

            table.Watch([], "Services");
            table.Rows.Place.Stand(here: true);
            Assert.Equal(-1, table.Rows.Picking.Current);
        });
    }

    /// <summary>
    /// Columns that are wider than the list go under the first one and past the edge. What of a cell cannot be seen is no
    /// place for a reader of the screen to point at, and a heading the keyboard comes to is brought into sight.
    /// </summary>
    [Fact]
    public void A_list_moved_sideways_says_what_of_it_is_in_sight()
    {
        var (host, table) = LookHost.Of(() => Made(Many(5)), wide: 600);
        using var _ = host;

        WpfHost.On(() =>
        {
            foreach (var column in table.Room.Columns)
            {
                table.Room.Drag(column, 300, 1);
            }

            table.Reapply(new ColumnPlan(table.Harvest(), [], NoneWasShown: false));
            var row = ((RowsPeer)UIElementAutomationPeer.CreatePeerForElement(table.Rows)).Row(table.Rows.Picking.Rows[0])!;
            // Three columns of 300 in a list of 600, whose last 12 are the bar beside the rows - with five rows too, or every
            // column would move when a filter leaves a few of them.
            Assert.Equal(312, table.Rows.Scroll.MostAcross);
            Assert.Equal([false, false, true], Gone());

            // It does not fit beside the first one, so it is shown from its beginning.
            Reach("startType");
            Assert.Equal(300, table.Rows.Scroll.Across);
            Assert.Equal([false, true, false], Gone());

            // Half of it is under the first column, and the half that is left begins where that one ends.
            table.Rows.Scroll.To(150, 0);
            var (first, half) = (row.Cell(0)!.GetBoundingRectangle(), row.Cell(1)!.GetBoundingRectangle());
            Assert.Equal((first.Right, first.Width / 2), (half.X, half.Width));
            Assert.True(half.Contains(row.Cell(1)!.GetClickablePoint()));

            Reach("status");
            Assert.Equal(0, table.Rows.Scroll.Across);

            bool[] Gone() => [.. row.GetChildren().Select(cell => cell.IsOffscreen() && cell.GetBoundingRectangle().IsEmpty)];
            void Reach(string id) => table.HeadingOf(Column(table, id))!.RaiseEvent(
                new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, null) { RoutedEvent = Keyboard.GotKeyboardFocusEvent });
        });
    }

    /// <summary>
    /// Asked from another program's side of the window. Inside the program every row answers, and outside it a row that was
    /// never in sight used to be nothing at all.
    /// </summary>
    [Fact]
    public void Another_program_finds_a_row_that_is_out_of_sight()
    {
        var (host, table) = LookHost.Of(() => Made(Many(300)));
        using var _ = host;
        var seen = Outside(host);
        WpfHost.On(() =>
        {
            table.Rows.Picking.Go(150);
            table.Rows.Picking.Go(7, also: true);
        });

        var picked = ((SelectionPattern)seen.GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection();
        Assert.Equal(["svc007", "svc150"], picked.Select(row => row.Current.AutomationId));

        var grid = (GridPattern)seen.GetCurrentPattern(GridPattern.Pattern);
        Assert.Equal("svc220", grid.GetItem(220, 3).Current.Name);
        Assert.ThrowsAny<Exception>(() => grid.GetItem(300, 0));

        // Those that were only introduced do not stay among the rows in sight.
        Assert.Equal(InSight(), Found());

        // The list moves, and what is found is what is on the screen then.
        WpfHost.On(() => table.Rows.Scroll.To(0, 200 * table.Rows.Looks.Height));
        WpfHost.Settled();
        Assert.Contains("svc200", InSight());
        Assert.Equal(InSight(), Found());

        List<string> InSight() => WpfHost.On(() => table.Rows.InSight.Select(at => $"svc{at:000}").ToList());
        List<string> Found() => [.. seen.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataItem))
            .Cast<AutomationElement>().Select(row => row.Current.AutomationId).Order(StringComparer.Ordinal)];
    }

    [Fact]
    public void Another_program_is_told_what_was_picked()
    {
        var (host, table) = LookHost.Of(() => Made(Many(300)));
        using var _ = host;
        var seen = Outside(host);
        using var told = new BlockingCollection<string>();
        var last = string.Empty;
        AutomationEventHandler hears = (sender, e) => told.Add(((AutomationElement)sender).Current.AutomationId + " " + e.EventId.ProgrammaticName);

        AutomationEvent[] events =
        [
            SelectionItemPattern.ElementSelectedEvent, SelectionItemPattern.ElementAddedToSelectionEvent,
            SelectionItemPattern.ElementRemovedFromSelectionEvent, SelectionPattern.InvalidatedEvent,
        ];
        Array.ForEach(events, one => Automation.AddAutomationEventHandler(one, seen, TreeScope.Subtree, hears));

        try
        {
            WpfHost.On(() => table.Rows.Picking.Go(150));
            Assert.Equal("svc150 SelectionItemPatternIdentifiers.ElementSelectedEvent", Heard());

            WpfHost.On(() => table.Rows.Picking.Go(151, also: true));
            Assert.Equal("svc151 SelectionItemPatternIdentifiers.ElementAddedToSelectionEvent", Heard());

            WpfHost.On(() => table.Rows.Picking.Go(151, also: true));
            Assert.Equal("svc151 SelectionItemPatternIdentifiers.ElementRemovedFromSelectionEvent", Heard());

            WpfHost.On(() => table.Rows.Picking.Only(table.Rows.Picking.Rows));
            Assert.EndsWith("SelectionPatternIdentifiers.InvalidatedEvent", Heard(), StringComparison.Ordinal);
        }
        finally
        {
            Array.ForEach(events, one => Automation.RemoveAutomationEventHandler(one, seen, hears));
        }

        // The program that speaks is here also the one that listens, and it hears everything twice.
        string Heard()
        {
            var one = last;

            while (one == last)
            {
                one = told.TryTake(out var next, TimeSpan.FromSeconds(10)) ? next : "nothing";
            }

            return last = one;
        }
    }

    [Fact]
    public void A_cell_is_found_again_after_the_columns_were_read_anew()
    {
        var (host, table) = LookHost.Of(() => Made(Many(5)));
        using var _ = host;

        WpfHost.On(() =>
        {
            var row = ((RowsPeer)UIElementAutomationPeer.CreatePeerForElement(table.Rows)).Row(table.Rows.Picking.Rows[0])!;
            Assert.Equal(5, row.GetChildren().Count);

            table.Reapply(Plan("status", "displayName"));

            Assert.Equal(1, ((IGridItemProvider)row.Cell(1)!).Column);
            Assert.Equal("svc000 display name", ((IValueProvider)row.Cell(1)!).Value);
            Assert.False(row.Cell(1)!.GetBoundingRectangle().IsEmpty);
        });
    }

    [Fact]
    public void A_column_that_was_hidden_while_the_letters_grew_has_room_for_them()
    {
        var (host, table) = LookHost.Of(() => Made(Many(5)));
        using var _ = host;
        var before = WpfHost.On(() => Column(table, "startType").Asks);
        Assert.True(before > 0);

        WpfHost.On(() => table.Choose("startType", shown: false));
        WpfHost.On(() => Look.Use(Look.Now with { Text = 1.5 }));
        WpfHost.On(() => table.Choose("startType", shown: true));

        Assert.True(WpfHost.On(() => Column(table, "startType").Asks) > before * 1.3);
    }

    /// <summary>The rows live as long as the program, so whoever listens to them does too.</summary>
    [Fact]
    public void A_list_that_is_on_no_page_listens_to_nobody()
    {
        var rows = Many(50);
        var (host, table) = LookHost.Of(() => Made(rows));
        using var _ = host;
        host.Leave();

        WpfHost.On(() =>
        {
            table.Watch(rows, "Services");
            table.Choose("account", shown: false);
            Assert.Empty(table.Rows.InSight);
        });

        host.Return(table);
        Assert.NotEmpty(WpfHost.On(() => table.Rows.InSight.ToList()));
    }

    [Fact]
    public void What_was_closed_when_the_look_changed_catches_up_once()
    {
        var told = 0;
        var (host, part) = LookHost.Of(() =>
        {
            var made = new Border();
            Look.Follow(made, () => told++);

            return made;
        });
        using var _ = host;
        Assert.Equal(0, told);

        host.Leave();
        WpfHost.On(() => Look.Use(Look.Now with { Whole = 1.25 }));
        Assert.Equal(0, told);

        host.Return(part);
        Assert.Equal(1, told);

        host.Leave();
        host.Return(part);
        Assert.Equal(1, told);
    }

    private static AutomationElement Outside(LookHost host) =>
        host.FromOutside().FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.DataGrid));

    private static ScrollBar Bar(EntryTable table) => table.Children.OfType<ScrollBar>().Single(bar => bar.Orientation == Orientation.Vertical);

    private static ListedColumn Column(EntryTable table, string id) => table.Room.Columns.Single(column => column.Column.Id == id);

    /// <summary>The edge stands right after its heading.</summary>
    /// <summary>The layout is written to a file, so a pulled edge is told of once, when it is let go, and not at every step.</summary>
    [Fact]
    public void A_pulled_edge_is_told_of_when_it_is_let_go()
    {
        var (host, table) = LookHost.Of(() => Made(Many(5)));
        using var _ = host;
        var told = 0;
        WpfHost.On(() => table.Arranged += (_, _) => told++);

        WpfHost.On(() => Edge(table, "displayName").RaiseEvent(new DragDeltaEventArgs(10, 0)));
        WpfHost.On(() => Edge(table, "displayName").RaiseEvent(new DragDeltaEventArgs(10, 0)));
        Assert.Equal(0, told);

        WpfHost.On(() => Edge(table, "displayName").RaiseEvent(new DragCompletedEventArgs(20, 0, canceled: false)));
        Assert.Equal(1, told);

        // Pressed and let go without a move is no change.
        WpfHost.On(() => Edge(table, "displayName").RaiseEvent(new DragCompletedEventArgs(0, 0, canceled: false)));
        Assert.Equal(1, told);
    }

    private static Thumb Edge(EntryTable table, string id)
    {
        var heading = table.HeadingOf(Column(table, id))!;
        var line = (Panel)VisualTreeHelper.GetParent(heading);

        return (Thumb)line.Children[line.Children.IndexOf(heading) + 1];
    }
}
