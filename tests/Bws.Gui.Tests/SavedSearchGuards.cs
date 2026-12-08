using System.Windows.Input;
using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The searches saved under a name, on the window's side - backlog 556 part b, decisions D11 and D14 of
/// `docs/PROJEKT-WYGODA-556-20261201.md`: the sheet that saves one, the rows under an empty box, Delete on
/// such a row, Ctrl+S, and two windows writing one list. What may be saved is the core's and is checked there
/// (SavedQueryTests). The live window is not checked here - a test cannot hold Control down (KeyPresses).
/// </summary>
public sealed class SavedSearchGuards
{
    private static readonly SavedQuery[] Kept = [new("Print", "name:spooler"), new("Stopped", "status:stopped")];

    private static SavingSearch Sheet(params SavedQuery[] kept) => new() { Kept = () => kept };

    private static Suggesting Under(SavedQuery[] saved, params string[] recent)
    {
        var suggesting = new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), new SteppedClock()).Suggesting;

        suggesting.SavedQueries = () => saved;
        suggesting.RecentQueries = () => recent;

        return suggesting;
    }

    /// <summary>The sheet opens over a search that reads and is not empty, and over nothing else.</summary>
    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("status:", false)]
    [InlineData("stat:running", false)]
    [InlineData("status:running", true)]
    [InlineData("  status:running  ", true)]
    public void The_sheet_opens_only_over_a_search_that_can_be_saved(string query, bool opens)
    {
        var sheet = Sheet(Kept);

        Assert.Equal(opens, sheet.Open(query));
        Assert.Equal(opens, sheet.IsOpen);
    }

    /// <summary>
    /// A search saved already opens under the name it has, so saving it unchanged is nothing - the note says
    /// so and the button is off - rather than a second copy under a name nobody chose.
    /// </summary>
    [Fact]
    public void A_search_saved_already_opens_under_its_name_and_saving_it_unchanged_does_nothing()
    {
        var sheet = Sheet(Kept);

        sheet.Open("name:spooler");

        Assert.Equal("Print", sheet.Name);
        Assert.False(sheet.CanSave);
        Assert.Equal(Texts.Of("gui.save.already", "Print"), sheet.Replacing);
        Assert.Null(sheet.Take());
        Assert.True(sheet.IsOpen);
    }

    /// <summary>A name another search has says what it replaces, and the main button says Replace.</summary>
    [Fact]
    public void A_name_taken_by_another_search_says_what_it_replaces()
    {
        var sheet = Sheet(Kept);

        sheet.Open("status:running");
        Assert.Equal(Texts.Of("gui.save.save"), sheet.Action);

        sheet.Name = "print";

        Assert.True(sheet.CanSave);
        Assert.Equal(Texts.Of("gui.save.replace"), sheet.Action);
        Assert.Equal(Texts.Of("gui.save.replaces", "Print", "name:spooler"), sheet.Replacing);
    }

    /// <summary>
    /// The box goes red for a name over the limit and for a control character inside it, at the limit it does
    /// not, and a name with nothing in it is the button off without a word - there is nothing wrong yet. A
    /// control character at an end is not a mistake: the name is trimmed before it is judged or saved.
    /// </summary>
    [Theory]
    [InlineData(60, "", false)]
    [InlineData(61, "", true)]
    [InlineData(3, "\tx", true)]
    [InlineData(3, "\t", false)]
    [InlineData(0, "  ", false)]
    public void A_name_too_long_or_with_a_control_character_turns_the_box_red(int length, string added, bool red)
    {
        var sheet = Sheet(Kept);
        var name = new string('n', length) + added;

        sheet.Open("status:running");
        sheet.Name = name;

        Assert.Equal(red, sheet.HasErrors);
        Assert.Equal(red, sheet.GetErrors(nameof(SavingSearch.Name)).Cast<string>().Any());
        Assert.Equal(red, sheet.Problem.Length > 0);
        Assert.Equal(!red && name.Trim().Length > 0, sheet.CanSave);
    }

    /// <summary>
    /// A full list is said the moment the sheet opens, because no name can fix it - except a name already on
    /// the list, which replaces rather than adds.
    /// </summary>
    [Fact]
    public void A_full_list_is_said_when_the_sheet_opens_and_a_name_on_it_still_saves()
    {
        SavedQuery[] full = [.. Enumerable.Range(1, SavedQueries.MostKept).Select(number => new SavedQuery("Search " + number, "name:spooler"))];
        var sheet = Sheet(full);

        sheet.Open("status:running");

        Assert.Equal(Texts.Of("gui.save.mistake.full", SavedQueries.MostKept), sheet.Problem);
        Assert.False(sheet.CanSave);

        sheet.Name = "search 7";

        Assert.Empty(sheet.Problem);
        Assert.True(sheet.CanSave);
    }

    /// <summary>Take hands over the tidied search and closes the sheet, once - and Close says whether there was one.</summary>
    [Fact]
    public void Take_hands_over_the_search_and_closes_the_sheet()
    {
        var sheet = Sheet(Kept);

        sheet.Open("  status:running  ");
        sheet.Name = "  Running  ";

        Assert.Equal(new SavedQuery("Running", "status:running"), sheet.Take());
        Assert.False(sheet.IsOpen);
        Assert.Null(sheet.Take());
        Assert.False(sheet.Close());
    }

    /// <summary>The button waits for the model to read what the box says, and for that to be a search that reads.</summary>
    [Theory]
    [InlineData("status:running", "status:running", true)]
    [InlineData("status:running", "status:runnin", false)]
    [InlineData("status:", "status:", false)]
    [InlineData("", "", false)]
    public void The_button_is_on_when_the_model_has_read_a_search_that_can_be_saved(string box, string read, bool on)
    {
        var sheet = Sheet(Kept);

        sheet.Follow(box, QueryAsTyped.Of(read));

        Assert.Equal(on, sheet.CanStart);
    }

    /// <summary>
    /// Under an empty box the saved searches come first, with their names, then the searches made lately under a
    /// heading of their own - leaving out one that is saved already - then the questions. A saved search this
    /// build cannot read stays, marked (D11), where a search made lately that does not read goes.
    /// </summary>
    [Fact]
    public void An_empty_box_offers_the_saved_searches_over_the_searches_made_lately()
    {
        var suggesting = Under([new("Print", "name:spooler"), new("Old", "stat:running")], "name:spooler", "start:auto");

        suggesting.Arrived(string.Empty);

        var offered = suggesting.Offered;

        Assert.Equal(["Print", "Old"], offered.TakeWhile(row => row.IsSaved).Select(row => row.Lead));
        Assert.Equal([false, true], offered.Take(2).Select(row => row.DoesNotRead));
        Assert.Equal(["start:auto"], offered.Where(row => row.IsRecent).Select(row => row.Word));
        Assert.Equal(Texts.Of("gui.suggest.caption.recent"), offered[2].Heading);
        Assert.Equal(Texts.Of("gui.suggest.caption.saved"), suggesting.Caption);
        Assert.Equal(Texts.Of("gui.suggest.keys.saved"), suggesting.Keys);
    }

    /// <summary>The keys under the list follow the chosen row from a saved search to a search made lately.</summary>
    [Fact]
    public void The_keys_name_what_Delete_does_on_the_chosen_row()
    {
        var suggesting = Under([new("Print", "name:spooler")], "start:auto");

        suggesting.Arrived(string.Empty);
        Assert.Equal(Texts.Of("gui.suggest.keys.saved"), suggesting.Keys);

        suggesting.Next();
        Assert.Equal(Texts.Of("gui.suggest.keys.recent"), suggesting.Keys);

        suggesting.Next();
        Assert.Equal(Texts.Of("gui.suggest.keys"), suggesting.Keys);
    }

    /// <summary>
    /// A saved search taken from its row is read finished, the way bws list --saved reads it - CodeRabbit on #149.
    /// <c>status:</c> saved by hand says its mistake instead of running the rest of the line without a word, and
    /// the first key after it brings the typing rules back. CANARY: the same text TYPED reads, so the check can
    /// tell the two readings apart.
    /// </summary>
    [Fact]
    public void A_saved_search_taken_from_its_row_is_read_finished_and_says_its_mistake()
    {
        var window = WpfHost.Window();
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        WpfHost.On(() => model.QueryText = "status:");
        Assert.True(WpfHost.On(() => model.AsTyped().Parsed.IsValid));
        Assert.Empty(model.Says.QueryProblem);

        WpfHost.On(() =>
        {
            model.QueryText = string.Empty;
            window.Search.Box.Text = string.Empty;
            model.Suggesting.SavedQueries = () => [new("Print", "name:spooler"), new("Broken", "status:")];
            model.Suggesting.Arrived(string.Empty);

            for (var step = 0; step < model.Suggesting.Offered.Count && model.Suggesting.Chosen is not { IsSaved: true, Meaning: "Broken" }; step++)
            {
                model.Suggesting.Next();
            }
        });

        Assert.Equal("Broken", model.Suggesting.Chosen?.Meaning);
        Assert.True(WpfHost.On(() => window.Act(Shortcut.TakeSuggestion, out _)));

        Assert.Equal("status:", WpfHost.On(() => model.QueryText));
        Assert.False(WpfHost.On(() => model.AsTyped().Parsed.IsValid));
        Assert.NotEmpty(model.Says.QueryProblem);

        WpfHost.On(() => model.QueryText = "status:r");
        Assert.True(WpfHost.On(() => model.AsTyped().Parsed.IsValid));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The hints say the limits the core holds, from the core - CodeRabbit on #149: a search longer than the limit
    /// turned the save button off and nothing on screen said why.
    /// </summary>
    [Fact]
    public void The_hints_say_the_limits_the_core_holds()
    {
        var saving = new SavingSearch();

        Assert.Contains(SavedQueries.LongestQuery.ToString(System.Globalization.CultureInfo.InvariantCulture), saving.ButtonHint, StringComparison.Ordinal);
        Assert.Contains(SavedQueries.LongestName.ToString(System.Globalization.CultureInfo.InvariantCulture), saving.NameHint, StringComparison.Ordinal);
        Assert.DoesNotContain("{0}", saving.ButtonHint, StringComparison.Ordinal);
    }

    /// <summary>
    /// Ctrl+S is the save shortcut and nothing with another modifier is, and the window hands it on so the
    /// handler after it can answer - the road Ctrl+comma takes. And Escape puts an open sheet away before it
    /// touches the query (MainWindow.Act, Back), or a person backing out of the sheet would lose their search.
    /// </summary>
    [Fact]
    public void Ctrl_S_is_the_save_shortcut_and_the_window_hands_it_on()
    {
        Assert.Equal(Shortcut.SaveSearch, Shortcuts.For(Key.S, ModifierKeys.Control));
        Assert.Equal(Shortcut.None, Shortcuts.For(Key.S, ModifierKeys.Control | ModifierKeys.Shift));
        Assert.Equal(Shortcut.None, Shortcuts.For(Key.S, ModifierKeys.None));

        var file = WpfHost.Nowhere();
        _ = WpfHost.Resources;
        var window = WpfHost.On(() => new MainWindow(file));

        Assert.False(WpfHost.On(() => window.Act(Shortcut.SaveSearch, out _)));

        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        WpfHost.On(() => model.QueryText = "status:running");
        Assert.True(WpfHost.On(() => model.Saving.Open("status:running")));

        Assert.True(WpfHost.On(() => window.Act(Shortcut.Back, out _)));
        Assert.False(model.Saving.IsOpen);
        Assert.Equal("status:running", WpfHost.On(() => model.QueryText));
    }

    /// <summary>
    /// Delete on a saved search chosen in the open list deletes it from the file and says what it was, query
    /// included, since there is no way back. Another key, and Delete on a search made lately, are not this
    /// handler's (RecentSearches has that row) - and the file is left as it is.
    /// </summary>
    [Fact]
    public void Delete_on_a_chosen_saved_search_deletes_it_and_says_its_query()
    {
        var file = WpfHost.Nowhere();
        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), new SteppedClock());
        var kept = new KeptColumns(file);
        _ = WpfHost.Resources;
        var search = WpfHost.On(() => new SearchRow { DataContext = model });

        WpfHost.Settled();
        Assert.Equal(SaveAnswer.Saved, kept.Save(new("Print", "name:spooler"), model.Says));
        Assert.Equal(SaveAnswer.Saved, kept.Save(new("Stopped", "status:stopped"), model.Says));
        model.Suggesting.SavedQueries = () => kept.SavedQueries;
        model.Suggesting.RecentQueries = () => ["start:auto"];
        WpfHost.On(() => model.Suggesting.Arrived(string.Empty));

        Assert.False(WpfHost.On(() => SavedSearches.Delete(Key.Back, search, model, kept)));
        Assert.Equal(["Print", "Stopped"], SavedSearchFileGuards.Names(file));

        Assert.True(WpfHost.On(() => SavedSearches.Delete(Key.Delete, search, model, kept)));
        Assert.Equal(["Stopped"], SavedSearchFileGuards.Names(file));
        Assert.Equal(Texts.Of("gui.save.deleted", "Print", "name:spooler"), model.Says.Done);

        WpfHost.On(() =>
        {
            for (var step = 0; step < model.Suggesting.Offered.Count && model.Suggesting.Chosen is not { IsRecent: true }; step++)
            {
                model.Suggesting.Next();
            }
        });

        Assert.True(model.Suggesting.Chosen?.IsRecent);
        Assert.False(WpfHost.On(() => SavedSearches.Delete(Key.Delete, search, model, kept)));
        Assert.Equal(["Stopped"], SavedSearchFileGuards.Names(file));
    }

    /// <summary>
    /// Ctrl+S opens the sheet over what the box says, a second press with no name does nothing and leaves it
    /// open, and a press with a name saves and says so. Another shortcut is not this handler's.
    /// </summary>
    [Fact]
    public void Ctrl_S_opens_the_sheet_and_a_second_press_saves()
    {
        var file = WpfHost.Nowhere();
        var model = new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), new SteppedClock());
        var kept = new KeptColumns(file);
        _ = WpfHost.Resources;
        var search = WpfHost.On(() => new SearchRow { DataContext = model });

        // The box's binding attaches on the dispatcher, so the row is let settle before anything is typed in it.
        WpfHost.Settled();
        model.Saving.Kept = () => kept.SavedQueries;
        WpfHost.On(() => search.Box.Text = "status:running");
        Assert.True(model.ListOnScreen);

        Assert.True(WpfHost.On(() => SavedSearches.Heard(Shortcut.SaveSearch, search, model, kept)));
        Assert.True(model.Saving.IsOpen);
        Assert.Equal("status:running", model.Saving.Query);

        Assert.True(WpfHost.On(() => SavedSearches.Heard(Shortcut.SaveSearch, search, model, kept)));
        Assert.True(model.Saving.IsOpen);
        Assert.Empty(kept.SavedQueries);

        WpfHost.On(() => model.Saving.Name = "Running");

        Assert.True(WpfHost.On(() => SavedSearches.Heard(Shortcut.SaveSearch, search, model, kept)));
        Assert.False(model.Saving.IsOpen);
        Assert.Equal(["Running"], SavedSearchFileGuards.Names(file));
        Assert.Equal(Texts.Of("gui.save.saved", "Running"), model.Says.Done);
        Assert.False(WpfHost.On(() => SavedSearches.Heard(Shortcut.Settings, search, model, kept)));
    }
}
