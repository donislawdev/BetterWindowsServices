using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>The page with the list of services: what is said over and under the list, and what its buttons do.</summary>
public sealed class ServicesPageTests : IDisposable
{
    private readonly OpenShell _open = new(
        Rows.Entry("Spooler", "Print Spooler"), Rows.Entry("BITS"), Rows.Stopped("Fax"), Rows.Template("UserData"), Rows.Instance("UserData_1a2b"), Rows.Driver("disk"));

    public void Dispose() => _open.Dispose();

    /// <summary>One picked service is seen in the list itself. From two on the number is what a person wants to know before a stop.</summary>
    [Fact]
    public void How_many_are_picked_is_said_from_two_on()
    {
        _open.Pick("Spooler");
        Assert.Empty(_open.Text("pagePicked"));

        _open.Pick("Spooler", "Fax");
        Assert.Equal(Texts.Of("gui.count.picked", 2), _open.Text("pagePicked"));

        // What a search hides is no longer picked, because nobody sees that it would be touched.
        _open.Do(model => model.QueryText = "name:=Spooler");
        Assert.Empty(_open.Text("pagePicked"));
    }

    [Fact]
    public void A_filter_writes_itself_into_the_search_and_a_second_press_takes_it_out()
    {
        var first = WpfHost.On(() => _open.Page.Chips.Children.OfType<ToggleButton>().First());
        var member = WpfHost.On(() => AutomationProperties.GetAutomationId(first));

        _open.Press(member);
        Assert.Contains(member, _open.Model.QueryText, StringComparison.Ordinal);

        _open.Press(member);
        Assert.Empty(_open.Model.QueryText);
    }

    /// <summary>The panels under the buttons show their choices, and a press on a choice is seen in the list at once.</summary>
    [Fact]
    public void The_columns_and_the_filters_open_under_their_buttons()
    {
        _open.Press("columns");
        var panel = Opened<ColumnsPanel>();
        Assert.NotEmpty(WpfHost.On(() => panel.Groups.Items.Cast<ColumnGroup>().ToList()));

        WpfHost.On(() => _open.Page.Columns.Bar.Choices.First(choice => choice.Id == "account").IsShown = false);
        WpfHost.Settled();
        Assert.DoesNotContain("account", Shown());

        WpfHost.On(() => OpenShell.Press(panel.Restore));
        WpfHost.Settled();
        Assert.Contains("account", Shown());

        _open.Press("moreFilters");
        var filters = Opened<FiltersPanel>();
        _open.Do(model => model.QueryText = "status:running");
        WpfHost.On(() => OpenShell.Press(filters.Clear));
        WpfHost.Settled();
        Assert.Empty(_open.Model.QueryText);
    }

    /// <summary>A column that was chosen and does not fit is not lost without a word: the button counts it and names it.</summary>
    [Fact]
    public void Columns_without_room_are_counted_and_named_on_the_button()
    {
        var button = _open.Find<Button>("columns");
        Assert.Equal(Texts.Of("gui.columns.button"), WpfHost.On(() => button.Content));

        WpfHost.On(() => _open.Window.Width = 1000);
        _open.Page.Columns.Bar.Choices.ToList().ForEach(choice => WpfHost.On(() => choice.IsShown = true));
        WpfHost.Settled();

        var none = _open.Page.Columns.NoRoom;
        Assert.NotEmpty(none);
        Assert.Equal(Texts.Of("gui.columns.button.noRoom", none.Count), WpfHost.On(() => button.Content));
        Assert.Contains(none[0], WpfHost.On(() => (string)button.ToolTip), StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_of_a_heading_moves_its_column_and_takes_it_off()
    {
        var before = Shown();
        var second = Listed(before[1]);

        Press(MenuOf(second), Texts.Of("gui.columns.moveRight"));
        Assert.Equal([before[0], before[2], before[1]], Shown().Take(3));

        Press(MenuOf(second), Texts.Of("gui.columns.moveLeft"));
        Assert.Equal(before, Shown());

        var hide = WpfHost.On(() => MenuOf(second).Items.OfType<MenuItem>().Last());
        WpfHost.On(() => hide.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
        WpfHost.Settled();
        Assert.DoesNotContain(before[1], Shown());

        // The first column has nothing on its left, and the last way out of an empty list is not offered.
        Assert.False(WpfHost.On(() => MenuOf(Listed(before[0])).Items.OfType<MenuItem>().First(item => (string)item.Header == Texts.Of("gui.columns.moveLeft")).IsEnabled));

        ListedColumn Listed(string id) => WpfHost.On(() => _open.Page.Table.Rows.Shown.First(column => column.Column.Id == id));
    }

    [Fact]
    public void A_search_that_finds_nothing_says_so_and_offers_a_way_back()
    {
        Assert.False(_open.Seen("emptyWhat"));

        _open.Do(model => model.QueryText = "name:=disk");
        Assert.True(_open.Seen("emptyWhat"));
        Assert.NotEmpty(_open.Text("emptyWhat"));

        // It is there, only among the drivers.
        _open.Press("emptyElsewhere");
        Assert.Equal(EntryScope.Everything, _open.Model.Scope);
        Assert.False(_open.Seen("emptyWhat"));

        _open.Do(model => model.QueryText = "name:=nobody");
        _open.Press("emptyClear");
        Assert.Empty(_open.Model.QueryText);
        Assert.False(_open.Seen("emptyWhat"));
    }

    /// <summary>A word that cannot be read keeps the last list, paler, and one press writes the word that was meant.</summary>
    [Fact]
    public void A_mistake_in_the_search_is_explained_over_the_list_and_mended_by_one_press()
    {
        _open.Do(model => model.QueryText = "status:runing");

        var mistake = _open.Find<Message>("mistake");
        Assert.True(_open.Seen("mistake"));
        Assert.NotEmpty(WpfHost.On(() => mistake.Action));
        Assert.True(WpfHost.On(() => _open.Page.Table.Rows.Opacity) < 1);

        WpfHost.On(() => mistake.Asked!());
        WpfHost.Settled();
        Assert.Equal("status:running", _open.Model.QueryText);
        Assert.False(_open.Seen("mistake"));
        Assert.Equal(1, WpfHost.On(() => _open.Page.Table.Rows.Opacity));
    }

    [Fact]
    public void What_the_list_leaves_out_is_said_and_shown_by_one_press()
    {
        Assert.Equal(["BITS", "Fax", "Spooler", "UserData"], Listed());
        Assert.True(_open.Seen("pageLeftOut"));

        WpfHost.On(() => _open.Page.ShowLeftOut.DoClick());
        WpfHost.Settled();
        Assert.Contains("UserData_1a2b", Listed());

        string[] Listed() => WpfHost.On(() => _open.Model.Rows.Select(row => row.ServiceName).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Refresh_reads_the_machine_again()
    {
        var before = _open.Machine.FullReads;

        _open.Press("refresh");

        WpfHost.Until(() => _open.Machine.FullReads > before, "the machine was read again");
    }

    [Fact]
    public void The_file_holds_the_columns_and_the_rows_that_are_on_the_screen()
    {
        var folder = Directory.CreateTempSubdirectory("bws-page-tests");

        try
        {
            var path = Path.Combine(folder.FullName, "list.csv");
            _open.Do(model => model.QueryText = "status:running");
            WpfHost.On(() => _open.Page.Export(path));

            var lines = File.ReadAllLines(path);
            Assert.Equal(1 + _open.Model.Rows.Count, lines.Length);
            Assert.Contains(lines, line => line.Contains("Spooler", StringComparison.Ordinal));
            Assert.DoesNotContain(lines, line => line.Contains("Fax", StringComparison.Ordinal));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void The_buttons_keep_their_words_only_where_there_is_room()
    {
        var button = _open.Find<Button>("export");
        var wide = WpfHost.On(() => button.ActualWidth);

        WpfHost.On(() => _open.Window.Width = 1000);
        WpfHost.Settled();

        // The word is still what a screen reader says.
        Assert.True(WpfHost.On(() => button.ActualWidth) < wide);
        Assert.Equal(Texts.Of("gui.action.export"), WpfHost.On(() => AutomationProperties.GetName(button)));
    }

    private string[] Shown() => WpfHost.On(() => _open.Page.Table.Rows.Shown.Select(column => column.Column.Id).ToArray());

    private ContextMenu MenuOf(ListedColumn column) => WpfHost.On(() => _open.Page.Columns.MenuOf(column));

    private static void Press(ContextMenu menu, string word)
    {
        WpfHost.On(() => menu.Items.OfType<MenuItem>().Single(item => (string)item.Header == word).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)));
        WpfHost.Settled();
    }

    /// <summary>The panel that opened last. It lives in a window of its own, so nothing in the page holds it.</summary>
    private static T Opened<T>()
        where T : FrameworkElement => WpfHost.On(() => PresentationSource.CurrentSources
            .OfType<PresentationSource>()
            .SelectMany(source => source.RootVisual is { } root ? OpenShell.Under(root).Prepend(root) : [])
            .OfType<T>()
            .Last());
}
