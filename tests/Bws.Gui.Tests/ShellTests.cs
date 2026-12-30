using System.Windows;
using System.Windows.Controls.Primitives;
using Bws.Core;

namespace Bws.Gui.Tests;

/// <summary>The window around the pages: the menu on the left, what is said to a person, and the keys that work everywhere.</summary>
public sealed class ShellTests : IDisposable
{
    private readonly OpenShell _open = new(Rows.Entry("Spooler", "Print Spooler"), Rows.Stopped("Fax"), Rows.Driver("disk"));

    public void Dispose() => _open.Dispose();

    [Fact]
    public void The_menu_says_how_many_there_are_and_leads_to_them()
    {
        Assert.Equal(["2", "1"], Counts());
        Assert.Equal(Texts.Of("gui.scope.services"), _open.Text("pageTitle"));

        Go(EntryScope.Drivers);

        Assert.Equal(EntryScope.Drivers, _open.Model.Scope);
        Assert.Equal(Texts.Of("gui.scope.drivers"), _open.Text("pageTitle"));
        Assert.Equal("disk", Assert.Single(_open.Model.Rows).ServiceName);

        // A search does not change what the menu says there is.
        _open.Do(model => model.QueryText = "nothing-has-this-name");
        Assert.Equal(["2", "1"], Counts());

        string[] Counts() => WpfHost.On(() => Lines().Select(line => ((MenuLine)line.DataContext).Count).ToArray());
    }

    [Fact]
    public void The_menu_marks_the_page_that_is_open_also_when_something_else_opened_it()
    {
        Assert.Equal(["services"], Here());

        _open.Do(model => model.Scope = EntryScope.Drivers);
        Assert.Equal(["drivers"], Here());

        // Everything together stands under the services, so that line keeps the mark, and a click on it goes back to them alone.
        _open.Do(model => model.Scope = EntryScope.Everything);
        Assert.Equal(["services"], Here());
        Assert.Equal(EntryScope.Everything, _open.Model.Scope);

        WpfHost.On(() => Lines()[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
        WpfHost.Settled();
        Assert.Equal(EntryScope.Services, _open.Model.Scope);

        string[] Here() => WpfHost.On(() => Lines().Where(line => ((MenuLine)line.DataContext).IsHere).Select(line => ((MenuLine)line.DataContext).Page.Id).ToArray());
    }

    [Fact]
    public void The_menu_folds_by_hand_and_by_itself_where_there_is_no_room()
    {
        Assert.False(Folded());

        _open.Press("navFold");
        Assert.True(Folded());

        _open.Press("navFold");
        Assert.False(Folded());

        WpfHost.On(() => _open.Window.Width = 1000);
        WpfHost.Settled();
        Assert.True(Folded());

        WpfHost.On(() => _open.Window.Width = 1440);
        WpfHost.Settled();
        Assert.False(Folded());

        bool Folded() => WpfHost.On(() => _open.Window.Menu.ActualWidth < 100);
    }

    [Fact]
    public void The_two_pages_of_the_web_are_asked_for_and_a_failure_is_said()
    {
        _open.Press("navGitHub");
        _open.PageTrouble = "The browser did not start.";
        _open.Press("navDonate");

        Assert.Equal([ExternalLinks.Destination.Repository, ExternalLinks.Destination.Support], _open.Opened);
        Assert.Contains("The browser did not start.", Said().Text, StringComparison.Ordinal);
        Assert.Equal(MessageLevel.Problem, Said().Level);
    }

    /// <summary>One line at the bottom says what was done or what failed, and it is put away once nothing is left to say.</summary>
    [Fact]
    public void What_was_done_is_said_and_goes_away_when_the_person_moves_on()
    {
        Assert.False(_open.Seen("said"));

        _open.Do(model => model.Says.Did("Done."));
        Assert.Equal(("Done.", MessageLevel.Done), Said());
        Assert.True(_open.Seen("said"));

        _open.Do(model => model.Says.Moved());
        Assert.False(_open.Seen("said"));
    }

    [Fact]
    public void Escape_goes_back_one_step_at_a_time()
    {
        _open.Do(model =>
        {
            model.QueryText = "status:running";
            model.Saving.Open("status:running");
        });

        Assert.True(Act(Shortcut.Back));
        Assert.False(_open.Model.Saving.IsOpen);
        Assert.Equal("status:running", _open.Model.QueryText);

        Assert.True(Act(Shortcut.Back));
        Assert.Empty(_open.Model.QueryText);

        // Nothing is left to go back from, and the key goes to whoever wants it.
        Assert.False(Act(Shortcut.Back));
    }

    [Fact]
    public void F5_reads_the_machine_again_and_nothing_picked_copies_nothing()
    {
        var before = _open.Machine.FullReads;

        Assert.True(Act(Shortcut.Refresh));
        WpfHost.Until(() => _open.Machine.FullReads > before, "the machine was read again");

        Assert.False(Act(Shortcut.CopyRow));
        Assert.True(Act(Shortcut.FocusQuery));
        Assert.False(Act(Shortcut.None));
    }

    /// <summary>
    /// Until the plan of the new window is built a pressed action says so. The button is there, and one that does nothing
    /// without a word would be the worse of the two.
    /// </summary>
    [Fact]
    public void An_action_that_waits_for_its_plan_says_so()
    {
        _open.Pick("Spooler");
        _open.Press("actionStop");

        Assert.Contains(Texts.Of("gui.shell.notYet"), Said().Text, StringComparison.Ordinal);
        Assert.Equal(MessageLevel.Problem, Said().Level);
    }

    [Fact]
    public void Without_rights_the_window_says_what_is_missing_and_offers_the_way()
    {
        Assert.False(_open.Seen("rights"));

        using var plain = new OpenShell(elevated: false, Rows.Entry("Spooler"));
        var rights = plain.Find<Message>("rights");

        Assert.True(plain.Seen("rights"));
        Assert.Equal((MessageLevel.Warning, Texts.Of("gui.action.elevate")), WpfHost.On(() => (rights.Level, rights.Action)));

        // The one that opens in its place is the same window, and where a person says no this one stays.
        IReadOnlyList<string> given = [];
        WpfHost.On(() => plain.Window.Handing.StartsAgain = arguments =>
        {
            given = arguments;
            return "refused";
        });
        WpfHost.On(() => OpenShell.Press(OpenShell.Under(rights).OfType<ButtonBase>().First(button => button.IsVisible)));
        WpfHost.Settled();
        Assert.Equal(Shell.Asked, given[0]);
        Assert.True(given.Count > 1);
        Assert.True(WpfHost.On(() => plain.Window.IsVisible));
    }

    private bool Act(Shortcut shortcut)
    {
        var did = WpfHost.On(() => _open.Window.Act(shortcut, out _));
        WpfHost.Settled();

        return did;
    }

    private (string Text, MessageLevel Level) Said()
    {
        var said = _open.Find<Message>("said");

        return WpfHost.On(() => (said.Text, said.Level));
    }

    private List<ButtonBase> Lines() => [.. OpenShell.Under(_open.Window.Menu).OfType<ButtonBase>().Where(one => one.DataContext is MenuLine)];

    private void Go(EntryScope scope)
    {
        WpfHost.On(() => OpenShell.Press(Lines().Single(line => ((MenuLine)line.DataContext).Page.Scope == scope)));
        WpfHost.Settled();
    }
}
