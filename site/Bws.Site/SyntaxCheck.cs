using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bws.Site;

/// <summary>
/// Every place that writes how a command is typed, held against the table the parser itself uses: the
/// reference page, the README and <c>bws --help</c>.
///
/// <b>Written 2026-12-22, when all three were found offering <c>bws start NAME --dependents</c></b>, which
/// the program refuses. One line stood for stop, start and restart, and the switch belongs to two of them.
/// The guards there were asked whether a switch is MENTIONED, and it was.
///
/// It asks both ways round. A switch beside a command that refuses it sends somebody to an error, and a
/// command or a switch that stands on no line is one nobody will find.
/// </summary>
internal static class SyntaxCheck
{
    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(2);

    private static readonly Regex PageBlock = new(
        @"<pre class=""usage""><code>(?<block>.*?)</code></pre>", RegexOptions.ExplicitCapture | RegexOptions.Singleline, Ceiling);

    private static readonly Regex ReadmeBlock = new(
        @"^## Commands\s+```\s*\n(?<block>.*?)^```", RegexOptions.ExplicitCapture | RegexOptions.Singleline | RegexOptions.Multiline, Ceiling);

    private static readonly Regex HelpBlock = new(
        @"^Usage:\n(?<block>.*?)\n\n", RegexOptions.ExplicitCapture | RegexOptions.Singleline | RegexOptions.Multiline, Ceiling);

    private static readonly Regex AnyTag = new("<[^>]*>", RegexOptions.None, Ceiling);

    // A switch and the word saying what goes after it: --timeout SECONDS, --on-error-stops yes|no.
    private static readonly Regex Switch = new(
        @"(?<name>--[a-z][a-z-]*)(?: (?<value>[A-Z]+|[a-z]+(?:\|[a-z]+)+))?", RegexOptions.ExplicitCapture, Ceiling);

    internal static void Run(string root, ProductFacts facts, Dictionary<(string Id, string Language), PageContent> pages, Problems problems)
    {
        var reference = pages.Where(page => PageBlock.IsMatch(page.Value.Body)).ToList();
        if (reference.Count == 0)
        {
            problems.Add("syntax: no page shows how the commands are typed - no <pre class=\"usage\"> was found.");
        }

        foreach (var ((id, language), page) in reference)
        {
            Check($"{id}/{language}.html", LinesOf(page.Body, facts), facts, problems);
        }

        var readme = Path.Combine(root, "README.md");
        CheckBlock("README.md", File.Exists(readme) ? File.ReadAllText(readme) : "", ReadmeBlock, facts, problems);

        using var help = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "src", "Bws.Cli", "Resources", "cli.en.json")));
        CheckBlock("bws --help", help.RootElement.GetProperty("cli.usage").GetString() ?? "", HelpBlock, facts, problems);
    }

    /// <summary>The lines a page shows, for whoever needs to know what is written after a switch.</summary>
    internal static List<SyntaxLine> LinesOf(string body, ProductFacts facts) =>
        PageBlock.Matches(body).Cast<Match>()
            .SelectMany(match => Read(WebUtility.HtmlDecode(AnyTag.Replace(match.Groups["block"].Value, "")), facts.Verbs))
            .ToList();

    private static void CheckBlock(string where, string text, Regex shape, ProductFacts facts, Problems problems)
    {
        var block = shape.Match(text.ReplaceLineEndings("\n"));
        if (!block.Success)
        {
            problems.Add($"syntax: {where} has no list of commands where one was expected. Its shape changed, and nothing in it was checked.");
            return;
        }

        Check(where, Read(block.Groups["block"].Value, facts.Verbs), facts, problems);
    }

    /// <summary>One entry per command line. A line that does not start with bws carries on from the one above it.</summary>
    private static List<SyntaxLine> Read(string block, IReadOnlyList<string> verbs)
    {
        var lines = new List<string>();
        foreach (var line in block.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            if (line.StartsWith("bws ", StringComparison.Ordinal) || lines.Count == 0)
            {
                lines.Add(line);
            }
            else
            {
                lines[^1] += " " + line;
            }
        }

        // bws --help and bws --version name no command.
        return lines
            .Where(line => !line.StartsWith("bws -", StringComparison.Ordinal) && !line.StartsWith("bws [", StringComparison.Ordinal))
            .Select(line => new SyntaxLine(
                line,
                VerbsOf(line, verbs),
                Switch.Matches(line).Cast<Match>()
                    .GroupBy(match => match.Groups["name"].Value, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.First().Groups["value"].Value, StringComparer.Ordinal)))
            .ToList();
    }

    /// <summary>
    /// The commands a line stands for: three of them for <c>bws stop|start|restart NAME</c>. The longest spelling
    /// wins, because <c>bws tool fix NAME</c> also begins with two shorter commands.
    /// </summary>
    private static List<string> VerbsOf(string line, IReadOnlyList<string> verbs)
    {
        var typed = line.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1..];
        return typed[0].Split('|')
            .Select(first => string.Join(' ', typed.Skip(1).Prepend(first)) + " ")
            .Select(rest => verbs.Where(verb => rest.StartsWith(verb + " ", StringComparison.Ordinal)).MaxBy(verb => verb.Length) ?? "")
            .ToList();
    }

    private static void Check(string where, List<SyntaxLine> lines, ProductFacts facts, Problems problems)
    {
        var shown = new HashSet<(string Verb, string Switch)>();
        foreach (var line in lines)
        {
            foreach (var verb in line.Verbs)
            {
                if (verb.Length == 0)
                {
                    problems.Add($"syntax: {where} shows '{line.Text}', and the program has no such command.");
                    continue;
                }

                shown.Add((verb, ""));
                foreach (var option in line.Switches.Keys)
                {
                    shown.Add((verb, option));
                    if (!facts.Accepts(verb, option))
                    {
                        problems.Add($"syntax: {where} shows {option} beside 'bws {verb}', which refuses it.");
                    }
                }
            }
        }

        foreach (var verb in facts.Verbs)
        {
            if (!shown.Contains((verb, "")))
            {
                problems.Add($"syntax: {where} does not show how 'bws {verb}' is typed.");
                continue;
            }

            foreach (var option in facts.Switches.Where(option => option.Verbs.Contains(verb) && !shown.Contains((verb, option.Name))))
            {
                problems.Add($"syntax: {where} shows 'bws {verb}' without {option.Name}, which it takes.");
            }
        }
    }
}

/// <summary>One line of syntax: the commands it stands for, and each switch on it with the word after it, or nothing.</summary>
internal sealed record SyntaxLine(string Text, IReadOnlyList<string> Verbs, IReadOnlyDictionary<string, string> Switches);
