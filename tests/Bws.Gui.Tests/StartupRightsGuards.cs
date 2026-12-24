using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The box on the settings page that has the window ask Windows for administrator rights when it opens -
/// `docs/PROJEKT-START-I-ADMIN-20261208.md`, owner's decisions D2 and D3 of 2026-12-08: when a start asks,
/// what it hands the start with rights, what the file keeps, and what the page says.
///
/// <b>What no test here reaches, said rather than left to be found:</b> the prompt itself. Elevation.Ask
/// starts a process through the shell's runas verb, which puts a prompt on a screen and waits for a person,
/// so it is out of coverage the way Restart is, and checked on the throwaway machine instead.
/// </summary>
public sealed class StartupRightsGuards
{
    /// <summary>
    /// A start without rights asks only with the box ticked, and never after a restart, after a start that
    /// asked already, or in the catalogue. Each row: the arguments, the box, and whether it asks.
    /// </summary>
    [Theory]
    [InlineData("", true, true)]
    [InlineData("--something-else", true, true)]
    [InlineData("", false, false)]
    [InlineData("--rights-asked", true, false)]
    [InlineData("--carry abc", true, false)]
    [InlineData("--catalogue", true, false)]
    [InlineData("--proposed abc", true, false)]
    public void A_start_asks_only_with_the_box_ticked_and_never_twice(string arguments, bool ticked, bool asks)
    {
        var read = 0;
        string[] words = arguments.Length == 0 ? [] : arguments.Split(' ');

        Assert.Equal(asks, StartupRights.Asks(elevated: false, words, () => ++read > 0 && ticked));

        // The box is a file read, so it is read last and only when it decides.
        Assert.True(read <= 1, $"The box was read {read} times.");
        Assert.True(!asks || read == 1, "A start asked without reading the box.");
    }

    /// <summary>A start that has the rights already never asks, and never reads the box to find that out.</summary>
    [Fact]
    public void A_start_with_rights_neither_asks_nor_reads_the_box()
    {
        var read = 0;

        Assert.False(StartupRights.Asks(elevated: true, [], () => ++read > 0));
        Assert.Equal(0, read);
    }

    /// <summary>The start with rights gets every argument word for word behind the mark, and so never asks again.</summary>
    [Fact]
    public void The_start_with_rights_gets_the_arguments_behind_the_mark_and_does_not_ask_again()
    {
        Assert.Equal(new[] { StartupRights.Argument }, StartupRights.Marked([]));
        Assert.Equal(new[] { StartupRights.Argument, "two words", "quote\"in" }, StartupRights.Marked(["two words", "quote\"in"]));
        Assert.False(StartupRights.Asks(elevated: false, StartupRights.Marked(["x"]), () => true));
    }

    /// <summary>
    /// A start that asked and still came up without rights says so, and no other start does - the sentence is
    /// what tells Windows declining apart from a box that was never read.
    /// </summary>
    [Fact]
    public void Only_a_start_that_asked_and_got_no_rights_says_so()
    {
        Assert.Equal(Texts.Of("gui.rights.notGiven"), StartupRights.Unanswered(elevated: false, [StartupRights.Argument]));
        Assert.Null(StartupRights.Unanswered(elevated: true, [StartupRights.Argument]));
        Assert.Null(StartupRights.Unanswered(elevated: false, []));
    }

    /// <summary>
    /// Only a real true asks. Anything else in the key is the key missing, never the file refused (rule 25), and
    /// both readers agree - the early one Program.Main uses, and the window's own.
    /// </summary>
    [Theory]
    [InlineData("""{ "columns": [], "schemaVersion": 9, "startAsAdministrator": true }""", true)]
    [InlineData("""{ "columns": [], "schemaVersion": 9, "startAsAdministrator": false }""", false)]
    [InlineData("""{ "columns": [], "schemaVersion": 9, "startAsAdministrator": "true" }""", false)]
    [InlineData("""{ "columns": [], "schemaVersion": 9, "startAsAdministrator": 1 }""", false)]
    [InlineData("""{ "columns": [], "schemaVersion": 9, "startAsAdministrator": null }""", false)]
    [InlineData("""{ "columns": [], "schemaVersion": 8 }""", false)]
    public void Only_a_real_true_in_the_file_asks(string file, bool asks)
    {
        Assert.Equal(asks, KeptChoices.FromText(file)?.StartAsAdministrator);
        Assert.Equal(asks, ColumnLayouts.Read(file).Layouts?.StartAsAdministrator);
    }

    /// <summary>Written only when ticked, as the last key of a file that keeps its keys in ordinal order, and read back.</summary>
    [Fact]
    public void The_box_is_written_only_when_ticked_and_as_the_last_key()
    {
        var off = ColumnLayouts.Default.Render();
        var on = (ColumnLayouts.Default with { StartAsAdministrator = true }).Render();
        var keys = JsonNode.Parse(on)!.AsObject().Select(pair => pair.Key).ToList();

        Assert.DoesNotContain(KeptChoices.StartAsAdministratorKey, off, StringComparison.Ordinal);
        Assert.Contains("\"startAsAdministrator\": true", on, StringComparison.Ordinal);
        Assert.Equal(KeptChoices.StartAsAdministratorKey, keys[^1]);
        Assert.Equal(keys.Order(StringComparer.Ordinal), keys);
        Assert.True(ColumnLayouts.Read(on).Layouts?.StartAsAdministrator);
    }

    /// <summary>Ticked in one window and unticked in another, each survives the other window writing later - decision E3.</summary>
    [Fact]
    public void The_box_changed_in_one_window_is_not_undone_by_another()
    {
        var file = WpfHost.Nowhere();
        var says = new Says();
        var first = new KeptColumns(file);
        var second = new KeptColumns(file);

        second.StartAsAdministratorIs(ask: true, says);
        first.TheFiltersWere(folded: true, says);

        Assert.True(file.PeekChoices()?.StartAsAdministrator);

        first.StartAsAdministratorIs(ask: false, says);
        second.Remember("status:running", says);

        Assert.False(file.PeekChoices()?.StartAsAdministrator);
    }

    /// <summary>
    /// The box on a drawn page: ticking it hands the change out, and only a window without rights then says
    /// that the next start asks and offers the rights now. A window with them has nothing to wait for.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Ticking_the_box_hands_it_out_and_a_window_without_rights_is_told_when(bool elevated, bool told)
    {
        _ = WpfHost.Resources;

        var handed = new List<bool>();
        var page = new SettingsPage(SettingsGuards.English with { Elevated = elevated }, SettingsGuards.Quiet with { StartAsAdministrator = handed.Add });

        var view = WpfHost.On(() =>
        {
            var built = new SettingsView { DataContext = page };

            built.Measure(new Size(900, 900));
            built.Arrange(new Rect(0, 0, 900, 900));

            return built;
        });

        // The bindings of a view outside a window attach on the dispatcher, after the call that built it.
        WpfHost.Settled();

        var offered = WpfHost.On(() =>
        {
            // NOT VACUOUS: a box the markup did not bind would be found and tick nothing into the page.
            ((CheckBox)Named(view, "settingsStartAsAdministrator")!).IsChecked = true;
            view.UpdateLayout();

            return ((FrameworkElement)view.Elevate.Parent).Visibility;
        });

        Assert.Equal(new[] { true }, handed);
        Assert.Equal(told, page.SaysRightsPending);
        Assert.Equal(told ? Visibility.Visible : Visibility.Collapsed, offered);
    }

    /// <summary>The element under a view with this automation identifier, or nothing.</summary>
    private static DependencyObject? Named(DependencyObject node, string id)
    {
        if (AutomationProperties.GetAutomationId(node) == id)
        {
            return node;
        }

        return LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().Select(child => Named(child, id)).FirstOrDefault(found => found is not null);
    }
}
