using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>
/// Who gets how much room in the drawn list. No window is made here: the arithmetic lives in Bws.Screens.
/// </summary>
public sealed class ColumnRoomTests
{
    private static ColumnRoom Of(params (string Id, string? Width)[] columns)
    {
        var room = new ColumnRoom();
        Assert.Empty(room.Take(new ColumnLayout([.. columns.Select(column => new KeptColumn(column.Id, Shown: true, column.Width))])));

        return room;
    }

    private static double Wide(ColumnRoom room, string id) => room.Columns.Single(column => column.Column.Id == id).Shown;

    [Fact]
    public void Every_column_has_a_width_to_start_with_and_every_width_a_column()
    {
        Assert.Empty(Columns.All.Select(column => column.Id).Except(ColumnStarts.Ids));
        Assert.Empty(ColumnStarts.Ids.Except(Columns.All.Select(column => column.Id)));
    }

    [Theory]
    [InlineData("182", 182, false)]
    [InlineData("3*", 3, true)]
    [InlineData("*", 1, true)]
    [InlineData("2.37*", 2.37, true)]
    [InlineData(" 90 ", 90, false)]
    public void A_width_of_0_7_0_is_read_as_it_was_meant(string text, double value, bool share) =>
        Assert.Equal(new ColumnWidth(value, share), ColumnWidth.Parsed(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1e300")]
    [InlineData("99999")]
    [InlineData("NaN")]
    [InlineData("12,5")]
    [InlineData("Auto")]
    [InlineData("**")]
    public void What_is_no_width_is_none(string? text) => Assert.Null(ColumnWidth.Parsed(text));

    [Fact]
    public void A_width_nobody_can_read_is_named_and_the_column_starts_as_a_new_one()
    {
        var room = new ColumnRoom();
        var refused = room.Take(new ColumnLayout([new KeptColumn("status", Shown: true, "wide"), new KeptColumn("displayName", Shown: true, Width: null)]));

        Assert.Equal(["status"], refused);
        Assert.Null(room.Columns[0].Kept);
    }

    [Fact]
    public void A_width_too_narrow_to_take_hold_of_is_widened_and_a_share_is_not()
    {
        var room = Of(("displayName", "3"), ("status", "3*"), ("account", "61"));

        Assert.Equal(["60", "3*", "61"], room.Layout().Columns.Select(column => column.Width));
    }

    [Fact]
    public void The_room_that_is_left_goes_to_the_columns_with_a_share()
    {
        var room = Of(("displayName", null), ("status", null), ("description", null));
        Assert.True(room.Fit(1000, 1));

        Assert.Equal(102, Wide(room, "status"));
        // The name is full at 420 and passes the rest on.
        Assert.Equal(420, Wide(room, "displayName"));
        Assert.Equal(1000 - 102 - 420, Wide(room, "description"));
        Assert.False(room.Fit(1000, 1));
    }

    [Fact]
    public void Where_there_is_no_room_the_description_leaves_first_then_the_account_then_the_service_name()
    {
        var room = Of(("displayName", null), ("status", null), ("startType", null), ("serviceName", null), ("account", null), ("description", null));
        string[] Gone(double wide)
        {
            room.Fit(wide, 1);

            return [.. room.Columns.Where(column => column.Shown == 0).Select(column => column.Column.Id)];
        }

        Assert.Empty(Gone(1000));
        Assert.Equal(["description"], Gone(800));
        Assert.Equal(["account", "description"], Gone(600));
        Assert.Equal(["serviceName", "account", "description"], Gone(500));
        // The rest stays however little there is, and the list is moved sideways.
        Assert.Equal(["serviceName", "account", "description"], Gone(100));
        Assert.Equal(206, Wide(room, "displayName"));
    }

    [Fact]
    public void A_column_of_a_few_words_is_as_wide_as_its_longest_one()
    {
        var room = Of(("displayName", null), ("status", null));
        room.Columns[1].Asks = 171.3;
        room.Fit(900, 1);

        Assert.Equal(171, Wide(room, "status"));
    }

    [Fact]
    public void A_dragged_column_keeps_its_width_and_the_settings_file_says_so()
    {
        var room = Of(("displayName", null), ("status", null), ("description", null));
        room.Fit(1000, 1);
        room.Drag(room.Columns[0], 300.4, 1);
        room.Columns[0].Asks = 900;
        room.Fit(1000, 1);

        Assert.Equal(300, Wide(room, "displayName"));
        Assert.Equal("300", room.Layout().Columns[0].Width);
        Assert.Null(room.Layout().Columns[1].Width);

        room.Drag(room.Columns[0], 3, 1);
        Assert.Equal("60", room.Layout().Columns[0].Width);
    }

    [Fact]
    public void A_width_is_kept_for_words_of_the_usual_size()
    {
        var room = Of(("displayName", null), ("status", null));
        room.Drag(room.Columns[0], 600, 2);

        Assert.Equal("300", room.Layout().Columns[0].Width);
        room.Fit(2000, 2);
        Assert.Equal(600, Wide(room, "displayName"));
    }

    [Fact]
    public void A_column_moves_before_another_and_to_the_end()
    {
        var room = Of(("displayName", null), ("status", null), ("account", null));
        string Order() => string.Join(' ', room.Layout().Columns.Select(column => column.Id));

        Assert.True(room.Move(room.Columns[2], room.Columns[0]));
        Assert.Equal("account displayName status", Order());
        Assert.True(room.Move(room.Columns[0], null));
        Assert.Equal("displayName status account", Order());
        Assert.False(room.Move(room.Columns[0], room.Columns[1]));
        Assert.False(room.Move(room.Columns[0], room.Columns[0]));
        Assert.Equal("displayName status account", Order());
    }

    /// <summary>
    /// Any columns, any widths, any room and any size of words. Nobody is lost, nobody is wider than asked for, and no
    /// room is left over while a column would still take it.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_columns_in_any_room()
    {
        var width = Gen.OneOf(Gen.Const((string?)null), Gen.Double[1, 2000].Select(value => (string?)new ColumnWidth(value, IsShare: false).ToString()),
            Gen.Double[0.1, 9].Select(value => (string?)new ColumnWidth(value, IsShare: true).ToString()));
        var column = Gen.Select(Gen.Bool, width, Gen.Double[0, 400]);

        Gen.Select(column.Array[Columns.All.Count], Gen.Int[1, 1 << 20], Gen.Double[0, 5000], Gen.Double[0.9, 2]).Searched(
            drawn =>
            {
                var (columns, seed, wide, words) = drawn;
                var room = new ColumnRoom();
                var order = Columns.All.OrderBy(known => StringComparer.Ordinal.GetHashCode(known.Id) * (long)seed % 9973).ToList();
                Assert.Empty(room.Take(new ColumnLayout([.. order.Select((known, at) => new KeptColumn(known.Id, columns[at].Item1, columns[at].Item2))])));
                for (var at = 0; at < columns.Length; at++)
                {
                    room.Columns[at].Asks = columns[at].Item3;
                }

                room.Fit(wide, words);
                var chosen = room.Columns.Where(one => one.Chosen).ToList();
                var shown = chosen.Where(one => one.Shown > 0).ToList();

                Assert.All(room.Columns.Where(one => !one.Chosen), one => Assert.Equal(0, one.Shown));
                Assert.Equal(chosen.Count > 0, shown.Count > 0);
                Assert.All(shown, one => Assert.True(one.Shown > one.Least(words) - 1, $"{one.Column.Id} has {one.Shown} of {one.Least(words)}"));
                Assert.All(chosen.Except(shown), one => Assert.True(ColumnStarts.Of(one.Column).Leaves > 0, $"{one.Column.Id} was lost"));

                var taken = shown.Sum(one => one.Shown);
                var least = shown.Sum(one => one.Least(words));
                Assert.True(taken <= Math.Max(wide, least) + 0.001, $"{taken} in {wide}");
                Assert.True(taken > wide - shown.Count - 0.001 || shown.TrueForAll(one => one.Share == 0), $"{wide - taken} left over");

                return true;
            },
            new(2_000));
    }
}
