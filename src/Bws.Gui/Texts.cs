using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Bws.Core;
using Bws.Core.Sentences;

namespace Bws.Gui;

/// <summary>
/// Every string the window shows, in one place, and never a literal in code.
///
/// Rule 13 of the project notes: user-facing text is a key, and the keys are English too.
/// The window is the half of this product that gets translated - the command line stays
/// English by decision, and its own copy of this lives in Bws.Cli.
///
/// <b>Nowhere here is there a list of languages, and that is `ADR-21` rather than an
/// oversight.</b> Languages are discovered: the ones built in come from the assembly's own
/// resources, and anything in a <c>languages</c> folder beside the executable is picked up
/// as well. The moment a pair like "pl" and "en" appears in code as a pair, adding a third
/// becomes a code change and that decision is quietly dead.
/// </summary>
internal static class Texts
{
    /// <summary>How a built-in language is named in the assembly - and by Languages, which finds them.</summary>
    internal const string Prefix = "Bws.Gui.Resources.gui.";

    internal const string Suffix = ".json";

    /// <summary>
    /// What to fall back to, and the only language code this file may name.
    ///
    /// It is not a choice among languages - it is the one the product is written in, so a
    /// missing translation shows English rather than a key.
    /// </summary>
    internal const string Fallback = "en";

    /// <summary>
    /// Which language this session opens in and why - decided once by <see cref="Languages.Pick"/>, before
    /// <see cref="Strings"/>, which is why it stands above it: static fields are initialised in the order
    /// they are written. A host that pinned a language (<see cref="Languages.Pinned"/>) leaves the
    /// preferences file unread.
    /// </summary>
    private static readonly Languages.LanguagePick Picked = Languages.Pick(
        AppContext.GetData(Languages.Pinned) as string,
        AppContext.GetData(Languages.Pinned) is null ? new PreferencesFile().PeekChoices()?.Language : null,
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
        Languages.Found());

    private static readonly Dictionary<string, string> Strings = Load();

    /// <summary>The language this window shows, as a code - English when nothing better was found.</summary>
    internal static string Showing => Picked.Showing;

    /// <summary>The language chosen on the settings page, when this session could open in it.</summary>
    internal static string? Chosen => Picked.Chosen;

    /// <summary>
    /// A language chosen on the settings page that this session could NOT open in, or nothing - a file
    /// beside the program an administrator's window does not read (S-9), or one that is gone. The window
    /// says so rather than quietly opening in another language (rule 8).
    /// </summary>
    internal static string? ChosenButMissing => Picked.Missing;

    /// <summary>
    /// The text for a key. An unknown key comes back as itself rather than throwing: a
    /// missing string should look wrong on screen, not take the window down while somebody
    /// is using it.
    /// </summary>
    internal static string Of(string key) =>
        Strings.TryGetValue(key, out var text) ? text : key;

    internal static string Of(string key, params object[] values) => Formatted(Of(key), values);

    /// <summary>A sentence the core chose, in the window's own words.</summary>
    internal static string Said(Sentence sentence) => Of("gui." + sentence.Name, sentence.Facts);

    /// <summary>
    /// One sentence with its values in it, or the sentence untouched when it cannot hold them.
    ///
    /// <b>Separated from <see cref="Of(string, object[])"/> on 2026-08-26 for the reason
    /// <see cref="Assemble"/> was separated from <c>Load</c>: it could not otherwise be reached by
    /// a test at all.</b> The strings come from a dictionary built in a static initialiser, and
    /// every sentence this build ships is held to its arguments by a guard - so there is no key
    /// that can be asked for to produce the case below. Handing the template in is the only way to
    /// exercise the file a translator wrote rather than the file we ship.
    /// </summary>
    internal static string Formatted(string template, params object[] values)
    {
        try
        {
            // THE MACHINE'S CULTURE, AND THE COMMAND LINE USES THE INVARIANT ONE. That difference
            // is deliberate and was nowhere written down until 2026-08-03, which is how an audit
            // came to ask about it.
            //
            // A window shows text to the person sitting at it, on their machine, so a count reads
            // better as they would write it. A terminal writes into pipes, where a thousands
            // separator that appears on one install and not on another is something a script has
            // to cope with. Same product, two audiences, two right answers.
            return string.Format(CultureInfo.CurrentCulture, template, values);
        }
        catch (FormatException)
        {
            // A TRANSLATION WITH A BROKEN HOLE SHOULD LOOK WRONG, NOT TAKE THE WINDOW DOWN - and
            // this is the rule two lines above, applied to the other way the same file can be
            // wrong. A missing key already comes back as itself for exactly this reason.
            //
            // The file this reads can be dropped beside the program by hand - that is `ADR-21`
            // rather than an accident - so "{0" or a {3} where two values are handed over is a
            // thing a translator can write. It throws where it is used, which is inside a handler
            // or a binding, in the middle of somebody's session.
            //
            // The unformatted sentence is what comes back: it still says what it is about, and
            // the braces standing in it are the report that something is wrong with the file.
            return template;
        }
    }

    /// <summary>Every key that was loaded, for a guard that wants to check the markup against them.</summary>
    internal static IReadOnlyCollection<string> Keys => Strings.Keys;

    /// <summary>
    /// Puts every string into a resource dictionary, keyed by its own key.
    ///
    /// This is how text reaches the markup, and it is not the first thing tried. A column
    /// header cannot bind to the view model: columns live outside the visual tree and
    /// inherit no data context, so the obvious binding silently shows nothing. Resources
    /// have no such problem and are resolved by name, which is what a key is.
    /// </summary>
    internal static void PutInto(System.Windows.ResourceDictionary resources)
    {
        foreach (var (key, text) in Strings)
        {
            resources[key] = text;
        }
    }

    private static Dictionary<string, string> Load() =>
        Assemble(Picked.Showing, Embedded, BesideFor(Session.IsElevated()));

    /// <summary>
    /// Where a session looks for a language beside the program - nowhere, when it has administrator
    /// rights. Security report S-9, owner's decision of 2026-10-06.
    ///
    /// <para>
    /// <b>Why.</b> The file is read only when nothing is built in for the machine's language, and the
    /// languages built in are few (<c>Bws.Gui.csproj</c> names them), so on every other Windows the window
    /// asks for <c>languages\gui.&lt;code&gt;.json</c> beside itself at each start - and the words it
    /// would take from there include the plan's warnings and the confirmations in front of what cannot
    /// be undone. A release's signature covers the executable, not the folder beside it, and that
    /// folder is wherever the person put the program: Downloads, a shared tools share.
    /// </para>
    /// <para>
    /// <b>Every administrator session, not only one under User Account Control</b> - and that is a
    /// different line from the one the layout file draws on purpose (rule 12 put to it). Who can write
    /// into a profile depends on the token: only the account itself. Who can write beside the program
    /// depends on where the program lies, and the token says nothing about that.
    /// </para>
    /// <para>
    /// <b>No cost to a shipped translation, said rather than assumed:</b> every translation this project
    /// ships is built in, so this only ever stops a file somebody dropped there, and
    /// <see cref="Assemble"/> reads the built-in one first - this does not touch it.
    /// </para>
    /// </summary>
    internal static Func<string, Stream?> BesideFor(bool elevated)
    {
        if (elevated)
        {
            return static _ => null;
        }

        return Beside;
    }

    /// <summary>
    /// The language file beside the program this session would have read and did not, or nothing -
    /// for the line under the list, because a window that quietly opens in English while a translation
    /// lies next to it is the silence rule 8 forbids. The language asked about is the one this session
    /// asked for (<see cref="Languages.LanguagePick.Asked"/>), so the line is true when it says English.
    /// </summary>
    internal static string? BesideNotRead() =>
        BesideNotRead(Session.IsElevated(), Picked.Asked(Languages.WindowsAsks), Embedded, File.Exists);

    /// <summary>The same question with every fact handed in, which is what a test can do.</summary>
    internal static string? BesideNotRead(
        bool elevated, string wanted, Func<string, Stream?> embedded, Func<string, bool> exists)
    {
        ArgumentNullException.ThrowIfNull(embedded);
        ArgumentNullException.ThrowIfNull(exists);

        if (!elevated || string.Equals(wanted, Fallback, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // A language built in wins over the file anyway (Assemble), so nothing was given up.
        using (var built = embedded(wanted))
        {
            if (built is not null)
            {
                return null;
            }
        }

        var file = BesidePath(wanted);

        return exists(file) ? file : null;
    }

    private static string BesidePath(string code) =>
        Path.Combine(AppContext.BaseDirectory, "languages", "gui." + code + Suffix);

    /// <summary>
    /// Builds the strings for one language code, from whatever the two lookups can find.
    ///
    /// <b>Separated from <see cref="Load"/> on 2026-08-10 so that it could be tested at all, and
    /// the reason it had to be is worth keeping.</b> Everything below was decided in `ADR-21`,
    /// written at S6a and never once executed by a test: the language a machine asks for, an
    /// unfinished translation, a file dropped beside the program. The whole mechanism was a
    /// claim in a comment - in a product where a binding has compiled and painted nothing five
    /// times.
    ///
    /// It could not be reached before because the choice lived inside a static initialiser
    /// reading the machine's own culture, so a test could only ever exercise the one language
    /// the machine happened to be set to.
    ///
    /// The two lookups are passed in rather than called directly for the same reason, and their
    /// ORDER IS THE BEHAVIOUR: embedded wins, and a file beside the program is consulted only
    /// when nothing is built in for that code. `ADR-21` left that precedence open and the code
    /// answered it here - so a shipped translation cannot be overridden from outside.
    /// </summary>
    internal static Dictionary<string, string> Assemble(
        string wanted,
        Func<string, Stream?> embedded,
        Func<string, Stream?> beside)
    {
        var strings = new Dictionary<string, string>(StringComparer.Ordinal);

        // English first, then the chosen language on top of it. A translation that is missing
        // a key falls back to a sentence rather than showing the key - an unfinished
        // translation should be usable, not a punishment.
        using (var fallback = embedded(Fallback))
        {
            Merge(strings, fallback);
        }

        if (!string.Equals(wanted, Fallback, StringComparison.OrdinalIgnoreCase))
        {
            using var chosen = embedded(wanted) ?? beside(wanted);

            Merge(strings, chosen);
        }

        return strings;
    }

    /// <summary>A language built into the assembly, or null when there is none.</summary>
    private static Stream? Embedded(string code) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + code + Suffix);

    /// <summary>
    /// A language somebody dropped beside the executable. This is the half of `ADR-21` that
    /// lets a translation arrive without anybody compiling anything.
    /// </summary>
    private static Stream? Beside(string code)
    {
        var file = BesidePath(code);

        try
        {
            // READ WHOLE, HERE, SINCE 2026-10-05 - G-9. Handed over as an open file, the reading
            // itself happened later inside Merge, where a share going away mid-file threw an
            // IOException nothing caught. Here the two catches below already answer for it.
            return File.Exists(file) ? new MemoryStream(File.ReadAllBytes(file)) : null;
        }
        catch (IOException)
        {
            // A FILE THAT CANNOT BE OPENED IS ONE THIS BUILD DOES NOT HAVE A TRANSLATION IN, and
            // until 2026-08-26 it was the window not starting. This is read from a static
            // initialiser, so anything thrown here arrives as a TypeInitializationException at the
            // first mention of Texts - which is in OnStartup, before there is a window to say
            // anything in. What a person got was the runtime's own crash box.
            //
            // Narrow rather than broad, and the two named are the whole list: the file is locked
            // or on a share that went away, or the account may not read it. Both are ordinary
            // facts about somebody's machine, and neither is a reason to have no program.
            //
            // NOTHING IS SAID ABOUT IT, which is a silence this project would normally refuse. The
            // window opens in English and that is the only report there is. Named in the backlog
            // rather than left to be discovered.
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads one language file into the dictionary. Does not own the stream.
    ///
    /// Ownership sits with the caller, which is the reverse of how this was first written, and
    /// the change is not cosmetic. Disposing something handed in means every call site has to
    /// know that this one does - and the site that mattered picked between two streams with a
    /// null coalescing operator, where an analyser could no longer tell which of them was going
    /// to be closed. Owning it at the point where it is chosen is the version a reader can
    /// check in one line.
    /// </summary>
    private static void Merge(Dictionary<string, string> into, Stream? source)
    {
        if (source is null)
        {
            return;
        }

        foreach (var (key, text) in Sentences(source))
        {
            into[key] = text;
        }
    }

    /// <summary>
    /// Every sentence of a language file, or none of them when any part of it cannot be read.
    ///
    /// <b>A language file that is not one leaves the program in English rather than leaving nobody a
    /// program</b> - 2026-08-26. `ADR-21` lets anybody drop a file beside the executable, which means a half
    /// written or truncated one is a thing that happens, and this runs inside a static initialiser: whatever
    /// is thrown arrives as a TypeInitializationException at the first mention of Texts, in OnStartup, and the
    /// window never appears. Three shapes of that were found one after another: text that does not parse, a
    /// file that parses and holds no object (G-9 of the external stability report of 2026-09-29), and a
    /// sentence that is not text - an escape that is half of a character, or a file saved in the machine's own
    /// code page instead of UTF-8, which is what an old editor does with the first Polish letter
    /// (2026-12-23, found by LanguageFilePropertyTests).
    ///
    /// <b>None rather than what it read so far.</b> English is already in the dictionary these go into, so
    /// returning nothing leaves every key answered by the sentence this build ships rather than by half a
    /// translation.
    /// </summary>
    private static Dictionary<string, string> Sentences(Stream source)
    {
        var read = new Dictionary<string, string>(StringComparer.Ordinal);

        try
        {
            using var document = JsonDocument.Parse(source);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return read;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                // Anything that is not a plain string describes the file rather than being
                // one of its strings.
                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    read[property.Name] = property.Value.GetString()!;
                }
            }

            return read;
        }

        // JsonDocument throws the second when it makes a string of what is not text - the parsing has passed
        // by then.
        catch (Exception refused) when (refused is JsonException or InvalidOperationException)
        {
            return [];
        }
    }
}
