using System.IO;
using System.Text.Json.Nodes;
using Bws.Core;

namespace Bws.Gui.ViewModels;

/// <summary>
/// The settings somebody chooses on the settings page and the preferences file keeps - the language and
/// the switch over recent searches since schema 7 (`docs/PROJEKT-USTAWIENIA-20261117.md`, owner's decisions
/// D2-D4 and E3-E4 of 2026-11-17), and whether the window asks for administrator rights when it opens since
/// schema 9 (`docs/PROJEKT-START-I-ADMIN-20261208.md`, decisions D2 and D3 of 2026-12-08).
///
/// <b>THEIR OWN TYPE, AND IT KNOWS NOTHING ELSE IN THE WINDOW - that is the reason it exists.</b> The
/// language is read inside the static initialiser of <see cref="Texts"/>, before the first sentence
/// exists, so whatever reads it may not touch a type whose own start-up could ask Texts for a word -
/// it would meet Texts half built. <c>PreferencesFile.Read</c> is out for that reason and one more: on a
/// broken file it moves the file aside, which has to stay the window's move, made where it can say so.
/// This reads the same bytes through the same reader (<c>PreferencesDocument.ReadText</c> in the core) and
/// touches nothing. The request for rights is read earlier still, in Program.Main before anything of WPF
/// exists, and for the same reasons it goes through the same <see cref="Peek"/>.
///
/// <b>ONE READER OF EACH KEY FOR BOTH ROADS.</b> <see cref="ColumnLayouts.Read"/> takes these keys
/// through <see cref="From"/>, and so does <see cref="Peek"/> - two readers of one hostile key would drift
/// the first time either was changed. The same goes for the file as a whole: <see cref="FromText"/> and
/// ColumnLayouts.Read both ask <c>PreferencesDocument.Open</c> whether it is a file of ours, and
/// SettingsFileGuards holds the two side by side, so a language is never taken from a file the window then
/// quarantines.
///
/// <b>AND READ AGAIN ON EVERY WRITE, decision E3.</b> Every write puts this window's whole layout back, so
/// a window opened earlier and closed later would quietly undo a language chosen in another one in
/// between. KeptColumns asks <see cref="Peek"/> before it writes and keeps what is on disk for a choice
/// it did not make.
/// </summary>
internal sealed record KeptChoices(string? Language, bool RememberRecent, bool StartAsAdministrator)
{
    /// <summary>What a file says when it says nothing: follow Windows, remember searches, and ask for no rights.</summary>
    internal static KeptChoices Defaults { get; } = new(null, true, false);

    /// <summary>The key of the language, written only when one is chosen - none means "same as Windows".</summary>
    internal const string LanguageKey = "language";

    /// <summary>The key of the switch over recent searches, written only as false - none means "remember".</summary>
    internal const string RememberKey = "rememberRecentQueries";

    /// <summary>The key of the request for administrator rights at start, written only as true - none means "do not ask".</summary>
    internal const string StartAsAdministratorKey = "startAsAdministrator";

    /// <summary>
    /// A language code in the shape this window can use, lowered, or nothing.
    ///
    /// <b>Two or three ASCII letters and nothing else, and the shape is the security rather than a tidy
    /// habit.</b> The code becomes part of a resource name and of a file path beside the program
    /// (<c>languages\gui.&lt;code&gt;.json</c>), and the value comes from a file anybody running as this
    /// account can edit - rule 25. A code of letters cannot climb out of a folder. It is also the only
    /// shape the window ever asks for: the language Windows names arrives as a two-letter ISO code.
    /// </summary>
    internal static string? Shaped(string? code) =>
        code is { Length: >= 2 and <= 3 } && code.All(char.IsAsciiLetter) ? code.ToLowerInvariant() : null;

    /// <summary>The language a file keeps, or nothing when the key is missing or not a code.</summary>
    internal static string? LanguageFrom(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var code) ? Shaped(code) : null;

    /// <summary>
    /// Whether recent searches are remembered. Only a real false turns it off - a key holding anything
    /// else is a file somebody edited into a shape this does not know, and the default is what the
    /// window did before the switch existed.
    /// </summary>
    internal static bool RememberFrom(JsonNode? node) =>
        !(node is JsonValue value && value.TryGetValue<bool>(out var remember) && !remember);

    /// <summary>
    /// Whether the window asks for administrator rights when it opens. Only a real true turns it on - the
    /// opposite of <see cref="RememberFrom"/>, and for the same reason: a key holding anything else is a file
    /// edited into a shape this does not know, and the default is what the window did before the setting
    /// existed, which is to open without asking.
    /// </summary>
    internal static bool StartAsAdministratorFrom(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<bool>(out var ask) && ask;

    /// <summary>Every choice out of a file's top object - the one reader both roads go through.</summary>
    internal static KeptChoices From(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return new KeptChoices(
            LanguageFrom(root[LanguageKey]), RememberFrom(root[RememberKey]), StartAsAdministratorFrom(root[StartAsAdministratorKey]));
    }

    /// <summary>Writes the language key when there is a choice - between filtersFolded and overviewSeen.</summary>
    internal static void RenderLanguage(JsonObject tree, string? language)
    {
        if (Shaped(language) is { } code)
        {
            tree[LanguageKey] = code;
        }
    }

    /// <summary>Writes the switch only when it is off - between recentQueries and schemaVersion.</summary>
    internal static void RenderRemember(JsonObject tree, bool rememberRecent)
    {
        if (!rememberRecent)
        {
            tree[RememberKey] = false;
        }
    }

    /// <summary>
    /// Writes the request for rights only when it is on - after sort, which makes it the last key of the file:
    /// "so" before "st" in the ordinal order the file keeps.
    /// </summary>
    internal static void RenderStartAsAdministrator(JsonObject tree, bool startAsAdministrator)
    {
        if (startAsAdministrator)
        {
            tree[StartAsAdministratorKey] = true;
        }
    }

    /// <summary>
    /// The choices in a file, or nothing when the file cannot be read as one this build knows -
    /// missing, too big, not text, not JSON, without a schema, or from a schema this build does not read.
    /// Never throws for any of those, never moves the file, never asks Texts for anything.
    /// </summary>
    internal static KeptChoices? Peek(string path) => TextAt(path) is { } text ? FromText(text) : null;

    /// <summary>
    /// The top object of the file, or nothing - for the same files <see cref="Peek"/> refuses, the same way.
    /// The one read KeptColumns makes before a write, so the choices and the saved searches on disk come out
    /// of one reading of one file rather than two readings that could see two different files.
    /// </summary>
    internal static JsonObject? PeekRoot(string path) => TextAt(path) is { } text ? PreferencesDocument.Open(text).Root : null;

    /// <summary>The text of the file, or nothing when there is no file or it cannot be read - both peeks' one read.</summary>
    private static string? TextAt(string path)
    {
        try
        {
            return path.Length > 0 && File.Exists(path) ? PreferencesDocument.ReadText(path) : null;
        }
        // NOTHING IS SAID HERE, AND THE PERSON IS TOLD ANYWAY. At startup the window reads the same file
        // through PreferencesFile.Read a moment later and says in the line under the list why it could not
        // (gui.layout.unopened, gui.layout.unreadable) - this road only decides the language, and a file it
        // cannot read means "same as Windows", which is what that sentence goes on to describe. Before a
        // write, a file that cannot be read now leaves this window's own choices standing, and the write
        // that follows reports its own failure (gui.layout.notKept).
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException or System.Text.DecoderFallbackException)
        {
            return null;
        }
    }
    /// <summary>
    /// The choices in the text of a file, or nothing - the half of <see cref="Peek"/> a test can reach.
    ///
    /// <b>It refuses what ColumnLayouts.Read refuses, a file without its columns included</b>, because both
    /// ask the same question of the core (PreferencesDocument.Open). A file that gave a language here and was
    /// then quarantined by the window's own reader would open the window in a language taken from a file it
    /// goes on to call broken.
    /// </summary>
    internal static KeptChoices? FromText(string content) =>
        PreferencesDocument.Open(content).Root is { } root ? From(root) : null;
}
