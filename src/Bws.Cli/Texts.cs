using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Bws.Core;
using Bws.Core.Sentences;

namespace Bws.Cli;

/// <summary>
/// Every string a person reads, in one place.
///
/// The command line tool ships in English only, by decision: translating it would cost
/// upkeep with nobody to serve. The strings still live outside the code, because text
/// scattered through source cannot be reviewed, and reviewing it is the whole point.
/// Part 5 of the glossary says what good text looks like, and that judgement needs
/// somewhere to look.
///
/// The file is embedded rather than shipped alongside. It removes a way for the tool to
/// arrive broken, and it keeps working when the CLI is published as a single native file.
/// </summary>
internal static class Texts
{
    private const string ResourceName = "Bws.Cli.Resources.cli.en.json";

    private static readonly Dictionary<string, string> Strings = Load();

    /// <summary>
    /// The text for a key. An unknown key returns the key itself rather than throwing:
    /// a missing string should look wrong on screen, not take the tool down mid-run.
    /// </summary>
    internal static string Of(string key) =>
        Strings.TryGetValue(key, out var text) ? text : key;

    /// <remarks>
    /// The invariant culture, and the window uses the machine's. Deliberate, and nowhere written
    /// down until 2026-08-03: a terminal writes into pipes, where a thousands separator that
    /// appears on one install and not on another is something a script has to cope with. A window
    /// shows text to the person sitting at it, and there the machine's culture reads better.
    ///
    /// <b>EVERY TEXT VALUE GOES THROUGH <see cref="Printable"/> ON THE WAY IN, SINCE 2026-10-05</b>
    /// (stability report C-4). This is the one door a name, a path, a description, a value from a
    /// snapshot file or a sentence from the manager walks through into a line a person reads - the
    /// report of `show`, the comparison and the plan all build their lines here - so a control
    /// character in any of them is written out here rather than handed to the terminal. Checked on
    /// the day it was added: no value passed here is meant to break a line. Five templates break
    /// lines on purpose and none of them is ever passed as a value to another, so a caller that
    /// wanted to hand a whole paragraph in as an argument would find its line breaks written out -
    /// which is the right failure, visible at once, rather than the old one, invisible until a
    /// hostile file arrived.
    /// </remarks>
    internal static string Of(string key, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, Of(key), [.. values.Select(Shown)]);

    /// <summary>A sentence the core chose, in this program's own words.</summary>
    internal static string Said(Sentence sentence) => Of("cli." + sentence.Name, sentence.Facts);

    private static object Shown(object value) => value is string text ? Printable.Of(text) : value;

    private static Dictionary<string, string> Load()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Naming the alternatives turns "it is missing" into "it is called something else",
        // which is the difference between a puzzle and a fix. Learned the hard way: the
        // first version said only that the resource was absent, and the build was green.
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded text resource '{ResourceName}' is missing. " +
                $"The assembly carries: [{string.Join(", ", assembly.GetManifestResourceNames())}].");

        using var document = JsonDocument.Parse(stream);

        var strings = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var property in document.RootElement.EnumerateObject())
        {
            // Anything that is not a plain string is metadata about the file itself.
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                strings[property.Name] = property.Value.GetString()!;
            }
        }

        return strings;
    }
}
