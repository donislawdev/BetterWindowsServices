using System.Windows;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;
using static Bws.Gui.Tests.PlanFixture;

namespace Bws.Gui.Tests;

/// <summary>
/// "Tags and note..." on a window - an item under "More", the form where the list was, and Escape taking it
/// away (backlog 556 part C, the owner's decisions D8-D10 of 2026-12-02). The model alone is <see cref="NotesFormTests"/>.
/// Nothing touches a file: a model built for a test refuses every save (MainViewModel.Notes).
/// </summary>
public sealed class NotesWindowGuards
{
    /// <summary>
    /// Over two entries the item is off and says why, and a press that arrives anyway - the row menu's, which stays
    /// live - opens nothing and says the same on the status line.
    /// </summary>
    [Fact]
    public async Task Over_two_entries_the_form_is_refused_and_says_why()
    {
        var window = await Ready();
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        Assert.False(WpfHost.On(() => window.Actions.Notes.IsEnabled));
        Assert.Equal(Texts.Of("gui.notes.onlyOne"), WpfHost.On(() => window.Actions.Notes.ToolTip as string));

        WpfHost.On(window.Actions.AskNotes);

        Assert.Null(WpfHost.On(() => model.Notes.Form));
        Assert.Contains(Texts.Of("gui.notes.onlyOne"), WpfHost.On(() => model.Says.Problem), StringComparison.Ordinal);

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// Over one entry the item opens the form where the list was - the list's own controls go, the form comes -
    /// and Escape's middle step gives the list back. The canary half: before the press the list is what stands there.
    /// </summary>
    [Fact]
    public async Task Over_one_entry_the_form_takes_the_middle_and_escape_gives_the_list_back()
    {
        var window = await Ready();
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        WpfHost.On(() =>
        {
            window.Entries.SelectedItems.Clear();
            window.Entries.SelectedItem = model.Rows.First(row => row.ServiceName == "Spooler");
        });
        WpfHost.Settled();

        Assert.True(WpfHost.On(() => window.Actions.Notes.IsEnabled));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.NotesPage.Visibility));

        WpfHost.On(window.Actions.AskNotes);
        WpfHost.Settled();

        Assert.Equal("Spooler", WpfHost.On(() => model.Notes.Form?.ServiceName));
        Assert.False(WpfHost.On(() => model.ListOnScreen));
        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.NotesPage.Visibility));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.Entries.Visibility));

        // Through the key's own handler rather than the step it calls, so a handler that stopped asking for it reddens here.
        Assert.True(WpfHost.On(() => window.Act(Shortcut.Back, out _)));
        WpfHost.Settled();

        Assert.Null(WpfHost.On(() => model.Notes.Form));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.NotesPage.Visibility));
        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.Entries.Visibility));

        WpfHost.On(window.Close);
    }

    /// <summary>"More" stays live over one driver, because a driver can be tagged though no plan can be made for it.</summary>
    [Fact]
    public void Over_one_driver_more_offers_the_tags_and_not_the_two_plans()
    {
        var bar = WpfHost.On(() => new ActionBar());

        WpfHost.On(() => bar.Picked(new Selection([Rows.Driver("disk")])));

        Assert.True(WpfHost.On(() => bar.More.IsEnabled));
        Assert.True(WpfHost.On(() => bar.Notes.IsEnabled));
        Assert.True(WpfHost.On(() => bar.DriverNotesButton.IsEnabled));
        Assert.False(WpfHost.On(() => bar.Under(ActionKind.SetRecovery).IsEnabled));
        Assert.False(WpfHost.On(() => bar.Under(ActionKind.SetAccount).IsEnabled));
    }
}
