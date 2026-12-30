using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>The details beside the list: when they are there, what they follow, and where their links lead.</summary>
public sealed class PagePaneTests : IDisposable
{
    private readonly OpenShell _open = new(
        Rows.Entry("Spooler", "Print Spooler") with
        {
            DependsOn = OfferedActionTests.Names("RpcSs", "http"),
            BinaryPath = Reading<string>.Present(@"C:\Windows\System32\spoolsv.exe"),
            BinaryFile = Reading<string>.Present(@"C:\Windows\System32\spoolsv.exe")
        },
        Rows.Entry("RpcSs"),
        Rows.Driver("http"),
        Rows.Template("UserData"),
        Rows.Instance("UserData_1a2b") with { DependsOn = OfferedActionTests.Names("RpcSs") },
        Rows.Entry("Agent") with
        {
            Description = Reading<string>.Present(string.Join(' ', Enumerable.Repeat("It keeps the files of this computer in step with the server.", 12))),
            BinaryPath = Reading<string>.Present(@"\\server\share\agent.exe"),
            BinaryFile = Reading<string>.Present(@"\\server\share\agent.exe")
        });

    private PagePane Pane => _open.Page.Pane;

    public void Dispose() => _open.Dispose();

    [Fact]
    public void The_details_are_there_where_there_is_room_until_a_person_decides()
    {
        Assert.True(Pane.Here);

        Wide(1000);
        Assert.False(Pane.Here);

        Wide(1440);
        Assert.True(Pane.Here);

        _open.Press("pane");
        Assert.False(Pane.Here);

        // The person's word holds in every width.
        Wide(1500);
        Assert.False(Pane.Here);

        _open.Press("pane");
        Wide(1000);
        Assert.True(Pane.Here);
    }

    [Fact]
    public void They_follow_what_is_picked()
    {
        _open.Pick("Spooler");
        Shows("Spooler");
        Assert.Equal("Print Spooler", _open.Text("paneName"));

        _open.Pick("Spooler", "RpcSs");
        WpfHost.Until(() => _open.Seen("paneSeveral"), "both are summed up");
        Assert.False(_open.Seen("paneName"));

        _open.Press("paneClear");
        Assert.Equal(0, WpfHost.On(() => _open.Page.Table.Rows.Picking.Count));
        WpfHost.Until(() => !_open.Seen("paneSeveral"), "nothing is summed up any more");
    }

    [Fact]
    public void The_cross_closes_them_and_Enter_on_a_row_brings_them_back()
    {
        _open.Pick("Spooler");
        Shows("Spooler");

        _open.Press("paneClose");
        Assert.False(Pane.Here);

        WpfHost.On(() => _open.Page.Table.Rows.Opens!(_open.Model.RowOf("Spooler")!));
        WpfHost.Settled();
        Assert.True(Pane.Here);
        Shows("Spooler");
    }

    /// <summary>
    /// A link to another entry always ends at that entry. A driver is on another list, a search may hide it, and one copy of a
    /// service made for each person is left out of the list by itself.
    /// </summary>
    [Fact]
    public void A_link_leads_to_the_entry_wherever_it_is()
    {
        _open.Do(model => model.QueryText = "name:=Spooler");
        Assert.True(Went("RpcSs"));
        Assert.Empty(_open.Model.QueryText);

        Assert.True(Went("http"));
        Assert.Equal(EntryScope.Drivers, _open.Model.Scope);

        Assert.True(Went("UserData_1a2b"));
        Assert.Equal(EntryScope.Services, _open.Model.Scope);
        Assert.True(_open.Model.ShowingEveryInstance);

        Assert.False(Went("Gone"));

        // A person who looks at everything together stays there.
        _open.Do(model => model.Scope = EntryScope.Everything);
        Assert.True(Went("http"));
        Assert.Equal(EntryScope.Everything, _open.Model.Scope);

        bool Went(string name)
        {
            var went = WpfHost.On(() => Pane.GoTo(name));
            WpfHost.Settled();

            return went;
        }
    }

    [Fact]
    public void The_links_of_the_details_reach_the_list()
    {
        _open.Pick("Spooler");
        Shows("Spooler");

        var needed = WpfHost.On(() => OpenShell.Under(Pane.Panel.Single.Tied).OfType<ButtonBase>().First(one => one.DataContext is TiedService { ServiceName: "RpcSs" }));
        WpfHost.On(() => OpenShell.Press(needed));
        WpfHost.Settled();
        Assert.Equal("RpcSs", WpfHost.On(() => _open.Page.Table.Rows.Picking.CurrentRow!.ServiceName));

        _open.Pick("Spooler", "RpcSs");
        WpfHost.Until(() => _open.Seen("paneOnly"), "both are summed up");
        _open.Press("paneOnly");
        Assert.Equal(["RpcSs", "Spooler"], WpfHost.On(() => _open.Model.Rows.Select(row => row.ServiceName).Order(StringComparer.Ordinal).ToArray()));
    }

    /// <summary>
    /// Under the pointer the list keeps its rows where they are. Somebody who follows a link asks for other ones, and gets them
    /// also then.
    /// </summary>
    [Fact]
    public void A_link_brings_its_rows_also_while_the_pointer_rests_on_the_list()
    {
        _open.Do(model => model.QueryText = "name:=Spooler");
        _open.Do(model => model.Interacting = true);
        Assert.True(WpfHost.On(() => Pane.GoTo("RpcSs")));

        // Nobody asked for the copies, so they stay folded.
        Assert.False(_open.Model.ShowingEveryInstance);

        _open.Do(model => model.Interacting = true);
        var rows = _open.Model.RowOf;
        var tie = PaneTie.NeededBy(rows("RpcSs")!, new Ties([rows("RpcSs")!, rows("Spooler")!, rows("UserData_1a2b")!]));
        WpfHost.On(() => Pane.Panel.Single.Lists!(tie));
        WpfHost.Settled();
        Assert.Equal(["Spooler", "UserData_1a2b"], WpfHost.On(() => _open.Model.Rows.Select(row => row.ServiceName).Order(StringComparer.Ordinal).ToArray()));
    }

    /// <summary>A service that starts or stops changes a few words. The buttons stay the same ones, so the keyboard stays where it is.</summary>
    [Fact]
    public void The_buttons_stay_while_the_service_stops_and_starts()
    {
        _open.Pick("Spooler");
        Shows("Spooler");
        var before = Buttons();
        Assert.True(before.Length > 4);

        _open.Machine.Stop("Spooler");
        _open.Do(model => _ = model.LoadAsync());
        WpfHost.Until(() => _open.Model.RowOf("Spooler")!.Entry.Status == EntryStatus.Stopped, "the service has stopped");
        WpfHost.Settled();

        Assert.Equal(before, Buttons());

        ButtonBase[] Buttons() => WpfHost.On(() => OpenShell.Under(Pane.Panel.Single.Facts).Concat(OpenShell.Under(Pane.Panel.Single.Tied)).OfType<ButtonBase>()
            .Where(button => button.DataContext is TiedService or PaneFact { Action: not null }).ToArray());
    }

    /// <summary>The account of a service and of its copies cannot be changed at once, and a press on the button says so.</summary>
    [Fact]
    public void What_cannot_be_changed_is_said_when_somebody_presses()
    {
        var asked = 0;
        WpfHost.On(() => _open.Page.Actions.Opens = (_, _) =>
        {
            asked++;
            return Task.CompletedTask;
        });
        _open.Pick("UserData");
        Shows("UserData");
        WpfHost.On(() => { _ = _open.Page.Actions.AskAt(OfferedActions.Account, _open.Find<ButtonBase>("paneNotes")); });
        WpfHost.Settled();

        Assert.Equal(0, asked);
        Assert.Contains(Texts.Of("gui.action.rowOfCopies"), WpfHost.On(() => _open.Find<Message>("said").Text), StringComparison.Ordinal);

        // Tags and a note belong to the service itself, copies or not.
        _open.Press("paneNotes");
        Assert.Equal(1, asked);
    }

    /// <summary>"Change" beside a setting asks for the same thing as the button over the list does.</summary>
    [Fact]
    public void Change_beside_a_setting_asks_for_that_setting()
    {
        List<string> asked = [];
        WpfHost.On(() => _open.Page.Actions.Opens = (action, setting) =>
        {
            asked.Add(action.Id + setting);

            return Task.CompletedTask;
        });
        _open.Pick("Spooler");
        Shows("Spooler");

        Change("actionAccount");
        _open.Press("paneNotes");
        Assert.Equal(["actionAccount", "actionNotes"], asked);

        // The start type is a choice of its own, so it opens the choices first and nothing is asked yet.
        Change("actionStartType");
        Assert.Equal(2, asked.Count);

        void Change(string action)
        {
            var button = WpfHost.On(() => OpenShell.Under(Pane.Panel.Single.Facts).OfType<ButtonBase>().First(one => one.DataContext is PaneFact fact && fact.Action?.Id == action));
            WpfHost.On(() => OpenShell.Press(button));
            WpfHost.Settled();
        }
    }

    [Fact]
    public void A_long_description_is_folded_and_a_short_one_offers_nothing()
    {
        var one = Pane.Panel.Single;
        _open.Pick("Spooler");
        Shows("Spooler");
        Assert.False(WpfHost.On(() => one.AboutAll.IsVisible));

        _open.Pick("Agent");
        Shows("Agent");
        Assert.True(WpfHost.On(() => one.AboutAll.IsVisible));
        var folded = WpfHost.On(() => one.About.ActualHeight);

        WpfHost.On(() => OpenShell.Press(one.AboutAll));
        WpfHost.Settled();
        Assert.True(WpfHost.On(() => one.About.ActualHeight) > folded);
        Assert.Equal(Texts.Of("gui.pane.about.less"), WpfHost.On(() => one.AboutAll.Content));

        // The next service starts folded again.
        _open.Pick("Spooler");
        Shows("Spooler");
        _open.Pick("Agent");
        Shows("Agent");
        Assert.Equal(folded, WpfHost.On(() => one.About.ActualHeight));
    }

    [Fact]
    public void The_file_can_be_copied_as_it_is_and_only_a_folder_of_this_computer_opens()
    {
        _open.Pick("Spooler");
        Shows("Spooler");
        Assert.True(_open.Seen("paneOpenFolder"));

        // The path is broken into lines after a separator, and what is copied carries no such marks.
        Assert.Contains((char)0x200B, _open.Text("paneCommand"));
        Assert.Equal(@"C:\Windows\System32\spoolsv.exe", WpfHost.On(() => _open.Find<CopyButton>("paneCopyFile").Copies));

        _open.Pick("Agent");
        Shows("Agent");
        Assert.False(_open.Seen("paneOpenFolder"));
        Assert.True(_open.Seen("paneCopyFile"));
    }

    [Fact]
    public void The_other_values_open_under_one_press()
    {
        _open.Pick("Spooler");
        Shows("Spooler");
        var one = (PaneOne)WpfHost.On(() => Pane.Panel.Single.DataContext);
        Assert.Empty(one.Values);

        _open.Press("paneValues");
        Assert.NotEmpty(one.Values);
        Assert.Equal(Texts.Of("gui.pane.values.hide"), WpfHost.On(() => _open.Find<ToggleButton>("paneValues").Content));

        _open.Press("paneValues");
        Assert.Empty(one.Values);
    }

    /// <summary>The edge is dragged, and neither the list nor the details can be pushed out of the window.</summary>
    [Fact]
    public void The_edge_moves_and_stops_before_either_side_is_gone()
    {
        var usual = Width();

        Drag(-100);
        Assert.Equal(usual + 100, Width());

        Drag(-5000);
        Assert.True(WpfHost.On(() => _open.Page.Table.ActualWidth) > 400);

        Drag(5000);
        Assert.Equal(WpfHost.On(() => Look.Size("WidthDetailsLeast")), Width());

        double Width() => WpfHost.On(() => Pane.Panel.ActualWidth);

        void Drag(double by)
        {
            WpfHost.On(() => _open.Page.PaneEdge.RaiseEvent(new DragDeltaEventArgs(by, 0)));
            WpfHost.Settled();
        }
    }

    private void Wide(double window)
    {
        WpfHost.On(() => _open.Window.Width = window);
        WpfHost.Settled();
    }

    /// <summary>While somebody walks down the list the details wait for a moment of rest, so a test waits for them too.</summary>
    private void Shows(string name)
    {
        WpfHost.Until(() => _open.Seen("paneServiceName") && _open.Text("paneServiceName") == name, "the details show " + name);
        WpfHost.Settled();
    }
}
