using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>
/// The drawn list used by hand: keys, the mouse, letters, the small words over a cell, a heading carried to another
/// place, and the same done by a reader of the screen. No mouse and no key is really pressed, so nothing here depends
/// on what else the machine is doing.
/// </summary>
[Collection(nameof(Look))]
public sealed class DrawnListHandsTests : IDisposable
{
    private readonly LookHost _host;
    private readonly EntryTable _table;
    private readonly RowTyping _hands;
    private readonly List<string> _opened = [];

    public DrawnListHandsTests()
    {
        var rows = new RowList();
        var held = Rows.Entry("svc001") with { Account = Reading<string>.Present("NT AUTHORITY\\LocalService") };
        var broken = Rows.Stopped("svc002") with { BinaryOnDisk = Reading<bool>.Present(false), AcceptsStop = Reading<bool>.Absent() };
        rows.ResetTo(
            [.. Enumerable.Range(0, 200).Select(at => EntryRow.Of(at switch
            {
                1 => held,
                2 => broken,
                _ => Rows.Entry($"svc{at:000}"),
            }))],
            nothingToPreserve: true);

        (_host, _table) = LookHost.Of(() =>
        {
            var table = new EntryTable();
            table.Reapply(new ColumnPlan(
                new ColumnLayout(
                    [.. new[] { "displayName", "status", "startType", "serviceName", "account" }.Select(id => new KeptColumn(id, Shown: true, Width: null))],
                    Sort: null),
                [],
                NoneWasShown: false));
            table.Watch(rows, "Services");
            table.Rows.Opens = row => _opened.Add(row.ServiceName);

            return table;
        });
        _hands = WpfHost.On(() => new RowTyping(_table.Rows));
    }

    public void Dispose() => _host.Dispose();

    [Theory]
    [InlineData(Key.Down, 51)]
    [InlineData(Key.Up, 49)]
    [InlineData(Key.Home, 0)]
    [InlineData(Key.End, 199)]
    public void A_key_goes_where_it_goes_in_every_list(Key key, int expected)
    {
        WpfHost.On(() => _table.Rows.Picking.Go(50));

        Assert.True(Press(key));
        Assert.Equal(expected, Current);
        Assert.Equal([expected], Picked);
        Assert.Contains(expected, InSight);
    }

    [Fact]
    public void A_page_is_as_long_as_the_list_is_tall_and_ends_where_the_list_ends()
    {
        WpfHost.On(() => _table.Rows.Picking.Go(0));
        var page = InSight.Count;

        Press(Key.PageDown);
        Assert.InRange(Current, page - 3, page);

        Press(Key.PageUp);
        Assert.Equal(0, Current);

        for (var press = 0; press < 40; press++)
        {
            Press(Key.PageDown);
        }

        Assert.Equal(199, Current);
    }

    [Fact]
    public void Shift_takes_everything_on_the_way_and_ctrl_only_looks()
    {
        WpfHost.On(() => _table.Rows.Picking.Go(10));

        Press(Key.Down, ModifierKeys.Shift);
        Press(Key.Down, ModifierKeys.Shift);
        Assert.Equal([10, 11, 12], Picked);

        Press(Key.Down, ModifierKeys.Control);
        Assert.Equal((13, 3), (Current, Picked.Count));

        Press(Key.Space, ModifierKeys.Control);
        Assert.Equal([10, 11, 12, 13], Picked);

        Press(Key.A, ModifierKeys.Control);
        Assert.Equal(200, Picked.Count);
    }

    [Fact]
    public void Enter_opens_the_row_and_what_belongs_to_the_window_is_left_to_it()
    {
        WpfHost.On(() => _table.Rows.Picking.Go(3));

        Assert.True(Press(Key.Enter));
        Assert.Equal(["svc003"], _opened);

        Assert.False(Press(Key.Enter, ModifierKeys.Control));
        Assert.False(Press(Key.Down, ModifierKeys.Alt));
        Assert.False(Press(Key.F5));
        Assert.False(Press(Key.Space));

        WpfHost.On(() => _table.Watch([], "Services"));
        Assert.False(Press(Key.Down));
    }

    [Fact]
    public void Letters_typed_together_are_one_beginning()
    {
        Assert.False(Type(" "));

        foreach (var letter in "svc15")
        {
            Assert.True(Type(letter.ToString()));
        }

        Assert.Equal(150, Current);
        Assert.Contains(150, InSight);

        // Nothing begins like this, so the list stays where it is.
        Assert.True(Type("x"));
        Assert.Equal(150, Current);
        Assert.False(Type("\b"));
    }

    [Fact]
    public void A_press_picks_a_row_and_the_right_button_keeps_what_was_picked()
    {
        Click(2);
        Assert.Equal([2], Picked);

        Click(4, modifiers: ModifierKeys.Control);
        Click(6, modifiers: ModifierKeys.Control | ModifierKeys.Shift);
        Assert.Equal([2, 4, 5, 6], Picked);

        // The menu is for all of them.
        RightClick(5);
        Assert.Equal([2, 4, 5, 6], Picked);

        // And here it is for the one under the pointer.
        RightClick(8);
        Assert.Equal([8], Picked);

        Click(3, twice: true);
        Assert.Equal(["svc003"], _opened);
    }

    [Fact]
    public void A_press_under_the_last_row_changes_nothing()
    {
        Click(2);
        WpfHost.On(() => _hands.Pressed(new Point(20, 100_000), MouseButton.Left, ModifierKeys.None, twice: true));

        Assert.Equal([2], Picked);
        Assert.Empty(_opened);
    }

    /// <summary>The same by way of what Windows sends, because a list that hears nothing passes every test above.</summary>
    [Fact]
    public void What_windows_sends_arrives()
    {
        WpfHost.On(() =>
        {
            var (rows, source) = (_table.Rows, PresentationSource.FromVisual(_table.Rows)!);
            rows.Picking.Go(3);

            Assert.True(Sent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Down) { RoutedEvent = Keyboard.KeyDownEvent }));
            Assert.Equal(4, rows.Picking.Current);

            Assert.True(Sent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, rows, "s"))
            {
                RoutedEvent = TextCompositionManager.TextInputEvent,
            }));
            Assert.Equal(5, rows.Picking.Current);

            Assert.True(Sent(new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -120) { RoutedEvent = Mouse.MouseWheelEvent }));

            // Wherever the pointer really is, these end in nothing worse than another row under it.
            Sent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseMoveEvent });
            Sent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Middle) { RoutedEvent = Mouse.MouseDownEvent });
            Sent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseLeaveEvent });
            Assert.Equal(5, rows.Picking.Current);

            bool Sent(RoutedEventArgs e)
            {
                rows.RaiseEvent(e);

                return e.Handled;
            }
        });

        WpfHost.Until(() => _table.Rows.Scroll.Down > 0, "the wheel moved the list");
    }

    [Fact]
    public void The_small_words_say_only_what_cannot_be_read_already()
    {
        Assert.Null(Over(0, "displayName"));
        Assert.Null(Over(0, "status"));
        Assert.Null(Over(0, "startType"));
        Assert.Equal(Texts.Of("gui.cell.held", "NT AUTHORITY\\LocalService"), Over(1, "account"));
        Assert.Equal(Texts.Of("gui.start.mark.missing"), Over(2, "startType"));
        Assert.Equal(Texts.Of("gui.against.mark.yes"), Over(2, "status"));

        WpfHost.On(() => Edge("displayName").RaiseEvent(new DragDeltaEventArgs(-1000, 0)));
        Assert.Equal("svc000 display name", Over(0, "displayName"));
        Assert.Null(WpfHost.On(() => new RowTip(_table.Rows).Over(new Point(10, -5))));
        Assert.Null(WpfHost.On(() => new RowTip(_table.Rows).Over(new Point(5000, 5))));
    }

    [Fact]
    public void A_heading_is_carried_to_another_place_and_letting_go_of_it_does_not_sort()
    {
        var told = 0;
        WpfHost.On(() => _table.Arranged += (_, _) => told++);

        // A hand that trembles while it clicks carries nothing.
        Assert.False(Carry("serviceName", by: 2));
        Assert.Equal("displayName status startType serviceName account", Order);

        Assert.True(Carry("serviceName", by: -Left("serviceName")));
        Assert.Equal("serviceName displayName status startType account", Order);

        Assert.True(Carry("serviceName", by: 5000));
        Assert.Equal("displayName status startType account serviceName", Order);
        Assert.Equal(2, told);
        Assert.Null(WpfHost.On(() => _table.Harvest().Sort));
    }

    [Fact]
    public void An_edge_is_pulled_and_the_width_is_kept()
    {
        var before = WpfHost.On(() => Column("displayName").Shown);

        WpfHost.On(() => Edge("displayName").RaiseEvent(new DragDeltaEventArgs(40, 0)));

        Assert.Equal(before + 40, WpfHost.On(() => Column("displayName").Shown), 1.0);
        Assert.NotNull(WpfHost.On(() => _table.Harvest().Columns.Single(column => column.Id == "displayName").Width));
    }

    [Fact]
    public void A_reader_of_the_screen_picks_and_scrolls_like_a_hand_does()
    {
        WpfHost.On(() =>
        {
            var table = (RowsPeer)UIElementAutomationPeer.CreatePeerForElement(_table.Rows);
            ISelectionItemProvider Row(int at) => table.Row(_table.Rows.Picking.Rows[at])!;

            Row(1).Select();
            Row(3).AddToSelection();
            Row(3).AddToSelection();
            Assert.Equal([1, 3], _table.Rows.Picking.Picked.Select(_table.Rows.Picking.IndexOf));
            Row(1).RemoveFromSelection();
            Row(1).RemoveFromSelection();
            Assert.Equal([3], _table.Rows.Picking.Picked.Select(_table.Rows.Picking.IndexOf));
            Assert.Equal((true, false), (((ISelectionProvider)table).CanSelectMultiple, ((ISelectionProvider)table).IsSelectionRequired));

            IScrollProvider scroll = table;
            scroll.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 100);
            Assert.Equal(199, _table.Rows.InSight.Last());
            Assert.Equal(100, scroll.VerticalScrollPercent, 0.5);
            scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.LargeDecrement);
            Assert.True(_table.Rows.InSight.Last() < 199);
            scroll.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 0);
            scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallIncrement);
            Assert.Equal(1, _table.Rows.InSight.First());
            scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallDecrement);
            Assert.Equal(0, _table.Rows.InSight.First());

            ((IScrollItemProvider)Row(120)).ScrollIntoView();
            Assert.Contains(120, _table.Rows.InSight);
        });
    }

    [Fact]
    public void A_reader_of_the_screen_finds_a_cell_where_it_is_drawn()
    {
        WpfHost.On(() =>
        {
            var table = (RowsPeer)UIElementAutomationPeer.CreatePeerForElement(_table.Rows);
            var row = table.Row(_table.Rows.Picking.Rows[2])!;
            var (place, cells) = (row.GetBoundingRectangle(), row.GetChildren());

            Assert.Equal(5, cells.Count);
            Assert.All(cells, cell => Assert.True(Rect.Inflate(place, 1, 1).Contains(cell.GetBoundingRectangle())));
            Assert.Equal(cells.Select(cell => cell.GetBoundingRectangle().X).Order(), cells.Select(cell => cell.GetBoundingRectangle().X));
            Assert.True(place.Contains(row.GetClickablePoint()));
            Assert.Equal(5, ((IGridProvider)table).ColumnCount);
            Assert.Empty(((ITableProvider)table).GetRowHeaders());
            Assert.Equal(_table.Rows.InSight.Count(), table.GetChildren().Count);
            Assert.Null(row.Cell(5));

            var cell = (IValueProvider)row.Cell(0)!;
            Assert.True(cell.IsReadOnly);
            Assert.Throws<InvalidOperationException>(() => cell.SetValue("x"));

            // One that is far below is not where it would be drawn, it is out of sight.
            Assert.True(table.Row(_table.Rows.Picking.Rows[199])!.IsOffscreen());
        });
    }

    private int Current => WpfHost.On(() => _table.Rows.Picking.Current);

    private List<int> Picked => WpfHost.On(() => _table.Rows.Picking.Picked.Select(_table.Rows.Picking.IndexOf).ToList());

    private List<int> InSight => WpfHost.On(() => _table.Rows.InSight.ToList());

    private string Order => WpfHost.On(() => string.Join(' ', _table.Rows.Shown.Select(column => column.Column.Id)));

    private bool Press(Key key, ModifierKeys modifiers = ModifierKeys.None) => WpfHost.On(() => _hands.Key(key, modifiers));

    private bool Type(string letters) => WpfHost.On(() => _hands.Letter(letters));

    private void Click(int row, ModifierKeys modifiers = ModifierKeys.None, bool twice = false) =>
        WpfHost.On(() => _hands.Pressed(In(row, "displayName"), MouseButton.Left, modifiers, twice));

    private void RightClick(int row) => WpfHost.On(() => _hands.Pressed(In(row, "displayName"), MouseButton.Right, ModifierKeys.None));

    private string? Over(int row, string column) => WpfHost.On(() => new RowTip(_table.Rows).Over(In(row, column))?.Words);

    private ListedColumn Column(string id) => _table.Rows.Shown.Single(column => column.Column.Id == id);

    private Point In(int row, string column) =>
        new(_table.Rows.Shown.TakeWhile(one => one.Column.Id != column).Sum(one => one.Shown) + 5, ((row + 0.5) * _table.Rows.Looks.Height) - _table.Rows.Scroll.Down);

    private double Left(string id) => WpfHost.On(() => In(0, id).X);

    /// <summary>Takes a heading by its left end and lets go of it this far away.</summary>
    private bool Carry(string id, double by)
    {
        var from = Left(id);

        return WpfHost.On(() =>
        {
            var headings = _table.Children.OfType<EntryHeadings>().Single();
            headings.Press(new Point(from, 10));
            headings.Drag(Column(id), new Point(from + by, 10));

            return headings.LetGo(new Point(from + by, 10));
        });
    }

    /// <summary>The edge stands right after its heading.</summary>
    private Thumb Edge(string id)
    {
        var heading = _table.HeadingOf(Column(id))!;
        var line = (System.Windows.Controls.Panel)VisualTreeHelper.GetParent(heading);

        return (Thumb)line.Children[line.Children.IndexOf(heading) + 1];
    }
}
