using System.IO;
using System.Windows;
using System.Windows.Threading;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The way to the settings page, what the page is handed, and what its buttons do -
/// `docs/PROJEKT-USTAWIENIA-20261117.md`.
///
/// <b>A static class beside the window rather than methods of it</b>, the shape RecentSearches.Watch has,
/// because MainWindow stands on the ceiling of methods (tools/margin.ps1) and the page needs the
/// preferences file and the kept layout, which only Arrange holds. For the same reason Ctrl+comma is heard
/// here: the shortcut is named in the one table (Shortcuts), and MainWindow.Act, which stands near its
/// ceiling of forks, answers it with "not mine" so that this handler, after it, can.
/// </summary>
internal static class SettingsDoor
{
    /// <param name="window">The window, its Settings button, its page, and its list.</param>
    /// <param name="model">The window's model - its tabs, its plan and its line for sentences.</param>
    /// <param name="kept">The kept layout, which writes every change.</param>
    /// <param name="file">The preferences file, for where it is.</param>
    /// <param name="handOver">What the window is showing, encoded for the window that replaces it.</param>
    /// <param name="elevate">
    /// The window's restart with administrator rights - the same one as on the status line and the plan sheet,
    /// offered under the box that asks for the rights at start.
    /// </param>
    internal static void Watch(MainWindow window, MainViewModel model, KeptColumns kept, PreferencesFile file, Func<IReadOnlyList<string>> handOver, RoutedEventHandler elevate)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(file);

        var choices = kept.Choices;
        var page = new SettingsPage(
            new SettingsFacts(
                Languages.Found(), Languages.WindowsAsks, Texts.Showing, choices.Language, choices.RememberRecent, file.HasAPlace ? file.Where : null,
                choices.StartAsAdministrator, !model.Says.NotElevated),
            new SettingsHands(
                () => kept.RecentQueries,
                () => model.Planned.Busy,
                code => kept.ChooseLanguage(code, model.Says),
                remember => kept.RememberRecentIs(remember, model.Says),
                file.OnDisk,
                ask => kept.StartAsAdministratorIs(ask, model.Says),
                () => kept.Writes,
                new AssistantHands(
                    file.Assistants, file.AllowAssistants, CommandLine, AppContext.BaseDirectory,
                    model.Says.NotElevated ? null : Environment.UserDomainName + "\\" + Environment.UserName)));

        window.Preferences.DataContext = page;

        // A LANGUAGE KEPT AND NOT USABLE IS SAID AT ONCE, not only on the page - the window opened in another
        // language than the one somebody chose, and the line under it is where the window says such things.
        if (Texts.ChosenButMissing is { } missing)
        {
            model.Says.AboutTheLayout(Texts.Of("gui.settings.language.missing", SettingsPage.NativeName(missing)));
        }

        // AND WHAT BECAME OF THE REQUEST FOR RIGHTS AT START, for the same reason: the window opened without the
        // rights somebody asked for, and only Program.Main saw why (StartupRights). Added to the line rather than
        // written over it, so neither sentence silences the other.
        if (Application.Current is App { RightsAtStart: { } rights })
        {
            model.Says.AboutTheHandOver(rights);
        }

        OpenedBy(window, model, page);
        Buttons(window, model, kept, page, handOver);
        window.Preferences.Elevate.Click += elevate;
    }

    /// <summary>The whole path of the command line beside this window, which an app with an assistant starts - or nothing when it is not there.</summary>
    private static string? CommandLine()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "bws.exe");

        return File.Exists(path) ? path : null;
    }

    /// <summary>The button, Ctrl+comma, and what the page does when it comes up.</summary>
    private static void OpenedBy(MainWindow window, MainViewModel model, SettingsPage page)
    {
        window.Scope.Settings.Click += (_, _) => model.Tabs.ShowingSettings = true;

        // AFTER the window's own handler, which answers this key with "not mine".
        window.PreviewKeyDown += (_, e) => e.Handled = e.Handled || Heard(Shortcuts.For(e.Key, e.KeyboardDevice.Modifiers), model);

        model.Tabs.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(Tabs.ShowingSettings) && model.Tabs.ShowingSettings)
            {
                page.Rethink();

                // THE KEYBOARD GOES TO THE PAGE, after layout - otherwise it stays on the button in the bar
                // and Tab walks the bar before it reaches anything here (`docs/11` 9.1).
                _ = window.Preferences.Dispatcher.BeginInvoke(DispatcherPriority.Input, window.Preferences.TakeTheKeyboard);
            }
        };

        // SOMEBODY COMING BACK FROM A TERMINAL, where bws mcp allow writes what the card about assistants shows.
        window.Activated += (_, _) =>
        {
            if (model.Tabs.ShowingSettings)
            {
                page.Rethink();
            }
        };

        // Planned.Busy goes up and down while the page may be on screen, and the restart follows it.
        model.Planned.PropertyChanged += (_, changed) =>
        {
            if (changed.PropertyName == nameof(Planned.Busy))
            {
                page.Rethink();
            }
        };
    }

    /// <summary>
    /// Ctrl+comma: opens the page and says it took the press - and not while a plan sheet is up, where the
    /// page would change under the question the sheet is asking. Apart from the handler so that a test can
    /// ask it: a test cannot hold Control down on the real keyboard (KeyPresses).
    /// </summary>
    internal static bool Heard(Shortcut wanted, MainViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        if (wanted != Shortcut.Settings || model.Planned.Showing)
        {
            return false;
        }

        model.Tabs.ShowingSettings = true;

        return true;
    }

    /// <summary>Forget, Open folder and Restart now.</summary>
    private static void Buttons(MainWindow window, MainViewModel model, KeptColumns kept, SettingsPage page, Func<IReadOnlyList<string>> handOver)
    {
        window.Preferences.ForgetRecent.Click += (_, _) =>
        {
            kept.ForgetAll(model.Says);
            page.Rethink();
        };

        window.Preferences.OpenFolder.Click += async (_, _) =>
            await window.OpenPage(ExternalLinks.Destination.SettingsFolder).ConfigureAwait(true);

        window.Preferences.Back.Click += (_, _) => model.Tabs.ShowingSettings = false;
        window.Preferences.Restart.Click += (_, _) => Restart(window, model, kept, handOver, Elevation.Reopen);
    }

    /// <summary>
    /// Starts the window again in the chosen language and closes this one - the order of
    /// MainWindow.RestartAsAdministrator, and for its reason: the layout goes on disk before the new window
    /// exists, nothing is written after it (G-7), and a refusal leaves this window as it was.
    ///
    /// <b>A WRITE THE FILE REFUSED STOPS IT, unlike the restart with administrator rights.</b> The replacement
    /// would open from the file as it was, without what changed here since the last write that went through,
    /// and Leave would stop the write on closing that could still keep it - while the sentence saying why
    /// (gui.layout.notKept) would go with the window. A language is chosen by writing it, so a file that
    /// refuses writes holds no new language either, and the restart would show the same one again. Asking for
    /// administrator rights is different: refusing it over a layout would keep somebody whose profile folder
    /// is locked down from ever reaching them.
    /// </summary>
    internal static void Restart(MainWindow window, MainViewModel model, KeptColumns kept, Func<IReadOnlyList<string>> handOver, Func<IReadOnlyList<string>, string?> reopen)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(handOver);
        ArgumentNullException.ThrowIfNull(reopen);

        if (model.Planned.Busy)
        {
            return;
        }

        var carried = handOver();

        if (!kept.KeepNow(new GridColumns(window.Entries), model.Says))
        {
            return;
        }

        if (reopen(carried) is { } trouble)
        {
            model.Says.CouldNotDo(trouble);
            return;
        }

        kept.Leave();

        window.Close();
    }
}
