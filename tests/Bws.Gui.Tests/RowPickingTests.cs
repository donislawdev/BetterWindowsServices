using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>Which rows are picked, by the rules of the lists of Windows. No window is made here.</summary>
public sealed class RowPickingTests
{
    private static EntryRow[] Many(int count) => [.. Enumerable.Range(0, count).Select(at => EntryRow.Of(Rows.Entry($"svc{at}")))];

    private static RowPicking Of(IReadOnlyList<EntryRow> rows)
    {
        var picking = new RowPicking();
        picking.Follow(rows);

        return picking;
    }

    private static string Picked(RowPicking picking) => string.Join(' ', picking.Picked.Select(picking.IndexOf));

    [Fact]
    public void A_click_picks_one_and_shift_takes_everything_between()
    {
        var picking = Of(Many(10));
        picking.Go(4);
        picking.Go(6);
        Assert.Equal("6", Picked(picking));

        picking.Go(3, through: true);
        Assert.Equal("3 4 5 6", Picked(picking));
        // Still from where the picking began, not from the end of the last one.
        picking.Go(8, through: true);
        Assert.Equal("6 7 8", Picked(picking));
        Assert.Equal(8, picking.Current);
    }

    /// <summary>A service that appears while somebody picks does not move the end they hold.</summary>
    [Fact]
    public void Shift_goes_on_from_where_it_began_after_the_list_changed()
    {
        var rows = Enumerable.Range(0, 12).Select(at => EntryRow.Of(Rows.Entry($"svc{at:00}"))).ToArray();
        var picking = Of(rows);
        picking.Go(5);
        picking.Go(8, through: true);

        picking.Follow([EntryRow.Of(Rows.Entry("new")), .. rows]);
        picking.Go(8, through: true);
        Assert.Equal(["svc05", "svc06", "svc07"], picking.Picked.Select(row => row.ServiceName));

        // The end that was held is gone, so the picking goes on from where the keyboard stands.
        picking.Follow([.. rows.Where(row => row.ServiceName != "svc05")]);
        picking.Go(7, through: true);
        Assert.Equal(["svc07", "svc08"], picking.Picked.Select(row => row.ServiceName));
    }

    [Fact]
    public void Ctrl_adds_one_and_takes_it_back()
    {
        var picking = Of(Many(10));
        picking.Go(4);
        picking.Go(1, also: true);
        picking.Go(7, also: true);
        Assert.Equal("1 4 7", Picked(picking));

        picking.Go(4, also: true);
        Assert.Equal("1 7", Picked(picking));
    }

    [Fact]
    public void The_keyboard_goes_on_and_leaves_what_is_picked_alone()
    {
        var picking = Of(Many(10));
        picking.Go(4);
        picking.Look(6);
        Assert.Equal("4", Picked(picking));

        picking.Go(picking.Current, also: true);
        Assert.Equal("4 6", Picked(picking));
    }

    /// <summary>The keyboard comes to a list on a row and picks none. Shift goes on from that row.</summary>
    [Fact]
    public void Shift_begins_where_the_keyboard_stands_when_nothing_was_picked()
    {
        var picking = Of(Many(10));
        picking.Look(3);
        picking.Go(5, through: true);
        Assert.Equal("3 4 5", Picked(picking));

        picking.Go(2, through: true);
        Assert.Equal("2 3", Picked(picking));
    }

    [Fact]
    public void Everything_is_picked_and_the_keyboard_stays_where_it_stands()
    {
        var picking = Of(Many(10));
        picking.Go(7);
        picking.Only(picking.Rows);
        Assert.Equal((10, 7), (picking.Count, picking.Current));

        picking.Go(8, through: true);
        Assert.Equal("7 8", Picked(picking));

        // It does not stand on a row that is not among them.
        picking.Only([picking.Rows[2], picking.Rows[4]]);
        Assert.Equal(2, picking.Current);
    }

    [Fact]
    public void What_leaves_the_list_is_let_go_of_and_what_stays_stays_picked()
    {
        var rows = Many(6);
        var picking = Of(rows);
        var told = 0;
        picking.Only([rows[1], rows[3], rows[5]]);
        picking.Changed += (_, _) => told++;

        picking.Follow([rows[5], rows[0], rows[1]]);
        Assert.Equal("0 2", Picked(picking));
        Assert.Equal(2, picking.Current);
        Assert.Equal(1, told);

        // The same rows in another order pick nothing else, and nobody is told.
        picking.Follow([rows[1], rows[5], rows[0]]);
        Assert.Equal("0 1", Picked(picking));
        Assert.Equal(1, told);

        picking.Follow([]);
        Assert.Equal(0, picking.Count);
        Assert.Null(picking.CurrentRow);
    }

    [Theory]
    [InlineData("s", "0 3 4 0")]
    [InlineData("sp", "3 3")]
    [InlineData("SPO", "3")]
    [InlineData("x", "-1")]
    public void Letters_go_to_the_row_that_begins_with_them(string typed, string expected)
    {
        string[] names = ["Server", "Audio", "Themes", "Spooler", "Search"];
        var picking = Of(Many(names.Length));
        var went = new List<int>();

        foreach (var _ in expected.Split(' '))
        {
            went.Add(picking.Beginning(typed, row => names[picking.IndexOf(row)]));
            picking.Look(went[^1]);
        }

        Assert.Equal(expected, string.Join(' ', went));
    }

    [Fact]
    public void Letters_find_nothing_in_an_empty_list() => Assert.Equal(-1, Of([]).Beginning("a", row => row.ServiceName));

    /// <summary>Whatever is pressed and whatever comes and goes, only rows of the list are picked, in its order.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_way_of_picking_in_any_list()
    {
        var all = Many(12);
        var step = Gen.Select(Gen.Int[0, 4], Gen.Int[-2, 14], Gen.Bool, Gen.Bool, Gen.Int[0, 4095]);

        step.Array[0, 40].Searched(
            steps =>
            {
                var picking = Of(all);

                return steps.All(one =>
                {
                    Step(picking, one, [.. all.Where((_, at) => (one.Item5 & (1 << at)) != 0)]);

                    return OnlyRowsOfTheList(picking);
                });
            },
            new(2_000));
    }

    private static void Step(RowPicking picking, (int What, int Index, bool Through, bool Also, int Some) one, EntryRow[] some)
    {
        switch (one.What)
        {
            case 0:
                picking.Look(one.Index);
                break;
            case 1:
                picking.Only(some);
                break;
            case 2:
                picking.Follow(some);
                break;
            default:
                picking.Go(one.Index, one.Through, one.Also);
                break;
        }
    }

    private static bool OnlyRowsOfTheList(RowPicking picking)
    {
        var places = picking.Picked.Select(picking.IndexOf).ToList();

        return picking.Current >= -1 && picking.Current < picking.Rows.Count
            && places.Count == picking.Count
            && !places.Contains(-1)
            && places.SequenceEqual(places.Order());
    }
}
