using Bws.Core.Assistants;

namespace Bws.Gui.ViewModels;

public static partial class Catalogue
{
    /// <summary>
    /// What the card about AI assistants asks, for the sheet. With data: reading and asking for changes allowed. Empty:
    /// nothing allowed, as it starts, so nothing about an app. Wrong: a file that cannot be used, which marks no line.
    /// Extreme: everything allowed, a window of another account, a path that is longer than the card.
    /// </summary>
    private static readonly Func<string, AssistantHands> AssistantsAre = static state => new AssistantHands(
        () => state switch
        {
            "empty" => new AssistantAccessReading(AssistantReach.Off, null),
            "wrong" => new AssistantAccessReading(AssistantReach.Off, "It is not a file of this program."),
            "extreme" => new AssistantAccessReading(AssistantReach.Risky, null),
            _ => new AssistantAccessReading(AssistantReach.Change, null)
        },
        static _ => null,
        () => state == "extreme"
            ? @"\\fileserver.example.internal\programs$\a.very.long.folder.name.for.a.specimen\Better Windows Services\bws.exe"
            : @"C:\Program Files\Better Windows Services\bws.exe",
        @"C:\Program Files\Better Windows Services",
        state == "extreme" ? @"SPECIMEN\another.administrator" : null);

    /// <summary>
    /// The settings page over models of its own, for the sheet (GUI rule 4) - `docs/PROJEKT-USTAWIENIA-20261117.md`.
    /// Nothing here comes from the machine or the person: the languages, the searches and the paths are
    /// specimens, and every change the page hands out goes nowhere.
    ///
    /// <b>Four cells and no "loading"</b> - the page reads nothing that takes time. With data: a Windows
    /// language that has a translation, searches kept, the file and its folder there, and rights asked for at
    /// start in a window that has them. Empty: an account without a profile, nothing kept, and nothing asked
    /// for in a window without rights. Wrong: a kept language this window cannot open in, and a Windows
    /// language without a translation, both sentences up, and a file this window leaves alone - the sentence
    /// that nothing here is saved, so rights asked for in a window that has none promise nothing (since
    /// CodeRabbit on #150). Extreme: ten languages, a plan being carried out (the restart greyed with its
    /// reason), a choice waiting for the next start, a path longer than the card, a folder and a file that are
    /// not there (Open folder greyed with its reason, the file not written yet), and rights asked for in a
    /// window that has none (the sentence and "Restart as admin" up).
    ///
    /// <b>Whether the file is there is a specimen too</b>, never asked of the disk - the extreme path names a
    /// server, and asking about it would reach for the network from a sheet of components.
    ///
    /// <b>One factory and no methods</b>, for the reason Guiding gives - this type stands near the crowd line
    /// of methods per type in CodeShapeGuards.
    /// </summary>
    private static readonly Func<string, SettingsPage> SettingsIn = static state =>
    {
        const string File = @"D:\Profiles\Specimen\AppData\Roaming\BetterWindowsServices\bws-preferences.json";

        var facts = new SettingsFacts(["en", "pl"], "pl", "pl", null, RememberRecent: true, File, StartAsAdministrator: true, Elevated: true);
        var hands = new SettingsHands(() => ["status:running", "name:sql*"], () => false, static _ => { }, static _ => { }, static () => (true, true), static _ => { }, static () => true, AssistantsAre(state));

        var page = state switch
        {
            "empty" => new SettingsPage(
                facts with { Found = ["en"], WindowsAsks = "en", Showing = "en", File = null, StartAsAdministrator = false, Elevated = false },
                hands with { Recent = () => [] }),
            "wrong" => new SettingsPage(
                facts with { Found = ["en"], WindowsAsks = "fr", Showing = "en", Kept = "de", Elevated = false },
                hands with { Saves = static () => false }),
            "extreme" => new SettingsPage(
                facts with
                {
                    Found = ["cs", "da", "de", "en", "es", "fi", "fr", "it", "pl", "pt"],
                    RememberRecent = false,
                    File = @"\\fileserver.example.internal\profiles$\a.very.long.account.name.for.a.specimen\AppData\Roaming\BetterWindowsServices\bws-preferences.json",
                    Elevated = false
                },
                hands with { Busy = () => true, OnDisk = static () => (false, false) }),
            _ => new SettingsPage(facts, hands)
        };

        // The extreme cell after somebody chose the last language on its list - the sentence and the restart up.
        if (state == "extreme")
        {
            page.Languages[^1].IsOn = true;
        }

        return page;
    };
}
