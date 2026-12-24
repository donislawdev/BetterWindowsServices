using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// What the settings page is wired to on a built window - `docs/PROJEKT-USTAWIENIA-20261117.md`: its buttons
/// and its switch reach the file, the restart waits for a plan being carried out and the page is told when
/// one starts and ends, the keyboard lands on the marked language, and the languages beside the program are
/// found in their folder. Apart from SettingsGuards, which stands near the crowd line of long test files.
/// </summary>
public sealed class SettingsDoorGuards
{
    /// <summary>
    /// Forget recent searches and the switch reach the file through the window's own kept layout, and a plan
    /// being carried out greys the restart, tells the page so, and keeps a press from starting anything.
    /// </summary>
    [Fact]
    public void The_page_reaches_the_file_and_the_restart_waits_for_a_run()
    {
        var file = WpfHost.Nowhere();

        new KeptColumns(file).Remember("status:running", new Says());

        _ = WpfHost.Resources;
        var window = WpfHost.On(() => new MainWindow(file));
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);
        var page = WpfHost.On(() => (SettingsPage)window.Preferences.DataContext);
        var told = new List<string?>();
        var started = new List<string>();

        // A file this window writes, so the page promises what the next start does.
        Assert.False(WpfHost.On(() => page.SaysNotSaved));

        WpfHost.On(() => window.Preferences.ForgetRecent.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

        Assert.Empty(new KeptColumns(file).RecentQueries);

        WpfHost.On(() => page.RememberRecent = false);

        Assert.False(file.PeekChoices()?.RememberRecent);

        WpfHost.On(() => page.PropertyChanged += (_, changed) => told.Add(changed.PropertyName));
        WpfHost.On(model.Planned.Starting);

        Assert.Contains(nameof(SettingsPage.CanRestart), told);
        Assert.False(WpfHost.On(() => page.CanRestart));

        WpfHost.On(() => SettingsDoor.Restart(window, model, new KeptColumns(file), () => ["carried"], carried =>
        {
            started.AddRange(carried);
            return null;
        }));

        Assert.Empty(started);

        WpfHost.On(model.Planned.NoLongerRunning);

        Assert.True(WpfHost.On(() => page.CanRestart));
    }

    /// <summary>
    /// The page has its own way back, as every view that stands where the list was has - no tab is marked while it is
    /// up, so until 2026-12-23 nothing on the page said how to leave it (UX-GUI-032).
    /// </summary>
    [Fact]
    public void Back_to_the_list_puts_the_page_away()
    {
        var window = WpfHost.Window();
        var model = WpfHost.On(() => (MainViewModel)window.DataContext);

        WpfHost.On(() => model.Tabs.ShowingSettings = true);

        Assert.Equal(Visibility.Visible, WpfHost.On(() => window.Preferences.Visibility));

        WpfHost.On(() => window.Preferences.Back.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

        Assert.False(WpfHost.On(() => model.Tabs.ShowingSettings));
        Assert.Equal(Visibility.Collapsed, WpfHost.On(() => window.Preferences.Visibility));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The keyboard lands on the marked language, and on the first line when none is marked - a kept language
    /// this window cannot open in marks nothing.
    /// </summary>
    [Theory]
    [InlineData("pl", "pl")]
    [InlineData("de", null)]
    public void The_keyboard_lands_on_the_marked_language(string kept, string? landing)
    {
        _ = WpfHost.Resources;

        var landed = WpfHost.On(() =>
        {
            var view = new SettingsView
            {
                DataContext = new SettingsPage(
                    new SettingsFacts(["en", "pl"], "en", "en", kept, RememberRecent: true, File: null, StartAsAdministrator: false, Elevated: true),
                    new SettingsHands(() => [], () => false, _ => { }, _ => { }, () => (false, false), _ => { }, () => true, SettingsGuards.NoAssistants))
            };

            view.Measure(new Size(900, 900));
            view.Arrange(new Rect(0, 0, 900, 900));
            view.UpdateLayout();
            view.TakeTheKeyboard();

            return view.Landing()?.DataContext as LanguageOption;
        });

        // NOT VACUOUS: a list that was never drawn has no line to land on, and would fail here.
        Assert.NotNull(landed);
        Assert.Equal(landing, landed.Code);
    }

    /// <summary>
    /// A window over a file from a newer schema leaves the file alone, and its page says that changes made there
    /// are not saved - CodeRabbit on #150. The page is told by the window's own kept layout, not by a guess.
    /// </summary>
    [Fact]
    public void A_window_that_leaves_the_file_alone_tells_its_page()
    {
        var file = WpfHost.Nowhere();
        var next = (ColumnLayout.CurrentSchemaVersion + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        File.WriteAllText(file.Where, $$"""{ "columns": [], "schemaVersion": {{next}} }""");

        _ = WpfHost.Resources;
        var window = WpfHost.On(() => new MainWindow(file));
        var page = WpfHost.On(() => (SettingsPage)window.Preferences.DataContext);

        Assert.True(WpfHost.On(() => page.SaysNotSaved));

        WpfHost.On(window.Close);
    }

    /// <summary>
    /// The language files in a folder by their names, and nothing from a folder that is not there - the
    /// listing a session without administrator rights reads beside the program (S-9).
    /// </summary>
    [Fact]
    public void The_languages_beside_the_program_are_listed_from_their_folder()
    {
        var folder = Path.Combine(Path.GetDirectoryName(WpfHost.Nowhere(seenTheOverview: false).Where)!, "languages");

        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "gui.de.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "gui.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "notes.txt"), string.Empty);

        Assert.Equal(new[] { "de", "en" }, Languages.Found([], Languages.BesideFiles(folder)));
        Assert.Empty(Languages.BesideFiles(Path.Combine(folder, "missing")));
    }
}
