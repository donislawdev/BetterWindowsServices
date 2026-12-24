using System.Globalization;
using System.Text.RegularExpressions;
using Bws.Core.Querying;

namespace Bws.Site;

/// <summary>
/// What the site says about the program, taken from the program.
///
/// <b>Nothing here is a number somebody typed into a page.</b> This project has paid for a
/// hand-copied figure more than a dozen times, and a website is the worst place for one: it is
/// read by people who cannot check it, and nothing in a build compares prose with code. So the
/// version comes out of Directory.Build.props, the exit codes out of ExitCode.cs, the commands
/// out of Verbs.cs, the switches out of OptionSurface.cs, and the query fields and value
/// spellings out of Bws.Core itself.
///
/// <b>The last two are called and the rest are read as TEXT, and the difference is not
/// laziness.</b> QueryFields.Names and QueryFields.ValuesOf are public API, meant for
/// "anything that offers them to a person", so the site calls them and cannot drift. ExitCode,
/// Verbs and OptionSurface are internal to the command line tool and stay internal - a website is not
/// a reason to widen a shipped assembly's surface - so they are read the way
/// tools/audit/audit.ps1 reads them. That way of reading has a known failure: when the
/// declaration shape changes, the regular expression finds nothing and reports nothing wrong.
/// It happened once in this repository, to that script, when the value names moved to another
/// file. Every reader below therefore FAILS when it finds nothing, rather than returning empty.
///
/// What each code and each switch MEANS is not here: meanings are prose, prose is translated,
/// and translations live in site/i18n. The check runs both ways - a code without a sentence is
/// a problem, and a sentence about a code that no longer exists is a problem too.
/// </summary>
internal sealed class ProductFacts
{
    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(2);

    private ProductFacts(string version, IReadOnlyList<ExitCodeFact> exitCodes, IReadOnlyList<string> verbs, IReadOnlyList<SwitchFact> switches, IReadOnlyList<QueryFieldFact> fields)
    {
        Version = version;
        ExitCodes = exitCodes;
        Verbs = verbs;
        Switches = switches;
        Fields = fields;
    }

    internal string Version { get; }

    internal IReadOnlyList<ExitCodeFact> ExitCodes { get; }

    /// <summary>Every command as somebody types it, in the order of the program's own table.</summary>
    internal IReadOnlyList<string> Verbs { get; }

    internal IReadOnlyList<SwitchFact> Switches { get; }

    internal IReadOnlyList<QueryFieldFact> Fields { get; }

    internal static ProductFacts Read(string root)
    {
        var spellings = ReadVerbs(root);
        return new(ReadVersion(root), ReadExitCodes(root), [.. spellings.Select(verb => verb.Typed)], ReadSwitches(root, spellings), ReadFields());
    }

    /// <summary>Whether a command takes a switch, by the table the parser refuses with.</summary>
    internal bool Accepts(string verb, string option) =>
        Switches.Any(fact => fact.Name == option && fact.Verbs.Contains(verb));

    private static string ReadVersion(string root)
    {
        var path = Path.Combine(root, "Directory.Build.props");
        var match = Regex.Match(File.ReadAllText(path), @"<Version>([^<]+)</Version>", RegexOptions.None, Ceiling);
        return match.Success
            ? match.Groups[1].Value.Trim()
            : throw new InvalidOperationException($"No <Version> in {path}. The shape of that file changed.");
    }

    /// <summary>
    /// The exit codes, as constants rather than as a list. The names are the ones the code uses -
    /// <c>Ok</c>, <c>Runtime</c>, <c>Usage</c> - and they key the sentences in the language files.
    /// </summary>
    private static IReadOnlyList<ExitCodeFact> ReadExitCodes(string root)
    {
        var path = Path.Combine(root, "src", "Bws.Cli", "ExitCode.cs");
        var found = Regex
            .Matches(File.ReadAllText(path), @"internal const int (?<name>\w+)\s*=\s*(?<value>\d+)\s*;", RegexOptions.ExplicitCapture, Ceiling)
            .Select(match => new ExitCodeFact(
                int.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture),
                match.Groups["name"].Value))
            .OrderBy(code => code.Value)
            .ToList();

        return found.Count > 0
            ? found
            : throw new InvalidOperationException($"No exit codes found in {path}. The declaration shape changed.");
    }

    /// <summary>
    /// The name the code has for each command, and the words somebody types for it.
    ///
    /// Several of them differ, and "setstarttype" on a page would be a word nobody can type. This class kept its
    /// own list of those until 2026-12-22, and the reference page printed "setrecovery" for a day because the list
    /// had not heard of it.
    /// </summary>
    private static List<(string Kind, string Typed)> ReadVerbs(string root)
    {
        var path = Path.Combine(root, "src", "Bws.Cli", "Verbs.cs");
        var text = File.ReadAllText(path);
        var found = Regex
            .Matches(text, @"new\(CommandKind\.(?<kind>\w+), ""(?<typed>[^""]+)""", RegexOptions.ExplicitCapture, Ceiling)
            .Select(match => (match.Groups["kind"].Value, match.Groups["typed"].Value))
            .ToList();

        // A row whose spelling is not written out in it would be a command no page is asked about, without a word.
        var rows = Regex.Matches(text, @"new\(CommandKind\.", RegexOptions.None, Ceiling).Count;

        return found.Count > 0 && found.Count == rows
            ? found
            : throw new InvalidOperationException($"{found.Count} of {rows} commands in {path} could be read. The declaration shape changed.");
    }

    /// <summary>The switches and the commands each one belongs to, from the table the parser itself uses.</summary>
    private static IReadOnlyList<SwitchFact> ReadSwitches(string root, List<(string Kind, string Typed)> spellings)
    {
        var path = Path.Combine(root, "src", "Bws.Cli", "OptionSurface.cs");
        var text = File.ReadAllText(path);

        var found = Regex
            .Matches(text, @"\(""(?<name>--[a-z-]+)"",\s*\[(?<verbs>[^\]]*)\]\)", RegexOptions.ExplicitCapture, Ceiling)
            .Select(match => new SwitchFact(
                match.Groups["name"].Value,
                Regex
                    .Matches(match.Groups["verbs"].Value, @"CommandKind\.(\w+)", RegexOptions.None, Ceiling)
                    .Select(verb => Spelling(verb.Groups[1].Value, spellings))
                    .ToList()))
            .ToList();

        return found.Count > 0
            ? found
            : throw new InvalidOperationException($"No switches found in {path}. The declaration shape changed.");
    }

    private static string Spelling(string kind, List<(string Kind, string Typed)> spellings) =>
        spellings.FirstOrDefault(verb => verb.Kind == kind).Typed
        ?? throw new InvalidOperationException($"OptionSurface.cs gives a switch to {kind}, and Verbs.cs has no row saying how that is typed.");

    /// <summary>
    /// Every field of the query language and every spelling it accepts, called rather than read.
    /// The three words every field takes - <c>any</c>, <c>none</c> and <c>?</c> - are deliberately
    /// not inside each field's list, so they are carried once, beside the table.
    /// </summary>
    private static IReadOnlyList<QueryFieldFact> ReadFields() =>
        QueryFields.Names
            .Select(name => new QueryFieldFact(name, QueryFields.ValuesOf(name)))
            .ToList();

    internal static IReadOnlyList<string> ReservedWords => QueryFields.ReservedWords;
}

internal sealed record ExitCodeFact(int Value, string Name);

internal sealed record SwitchFact(string Name, IReadOnlyList<string> Verbs);

internal sealed record QueryFieldFact(string Name, IReadOnlyList<string> Values);
