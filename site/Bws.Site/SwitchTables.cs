using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Bws.Site;

/// <summary>
/// The switches on the reference page: a table under each command, and one list at the end saying which command
/// takes which.
///
/// <b>A switch is explained beside the command it is typed after</b>, because that is where somebody reads about it.
/// Until 2026-12-22 there was one table of thirty for the whole page, and <c>--force</c> needed two sentences in it,
/// one for each command that means something else by the word.
///
/// Which switches a command takes comes from the program, what each one does comes from site/i18n, and the word after
/// it - <c>--timeout SECONDS</c> - comes from the line of syntax above the table.
/// </summary>
internal sealed class SwitchTables
{
    internal const string IndexToken = "table:switch-index";
    internal const string CommonToken = "table:switches:common";
    private const string TablePrefix = "table:switches:";
    private const string KeyPrefix = "switch.";

    /// <summary>Said once for the whole page. Sixteen commands take both, and sixteen tables would end in the same two rows.</summary>
    private static readonly string[] Common = ["--json", "--timing"];

    private static readonly Regex Token = new(
        @"\{\{(?<name>table:switch(?:es:[a-z-]+|-index))\}\}", RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(2));

    private static readonly Regex Section = new(
        @"<h3 id=""(?<id>[^""]+)"".*?(?=<h[23] id=|\z)", RegexOptions.ExplicitCapture | RegexOptions.Singleline, TimeSpan.FromSeconds(5));

    private readonly ProductFacts _facts;
    private readonly Translations _words;
    private readonly Problems _problems;

    internal SwitchTables(ProductFacts facts, Translations words, Problems problems)
    {
        _facts = facts;
        _words = words;
        _problems = problems;
    }

    internal string Fill(string body, string language, string where)
    {
        if (!Token.IsMatch(body))
        {
            return body;
        }

        var lines = SyntaxCheck.LinesOf(body, _facts);
        var asked = new HashSet<string>(StringComparer.Ordinal);
        var filled = Token.Replace(body, match =>
        {
            var name = match.Groups["name"].Value;
            asked.Add(name);
            return name switch
            {
                IndexToken => Index(body, language, where),
                CommonToken => Table(_facts.Switches.Where(option => Common.Contains(option.Name)), "", lines, language),
                _ => OfACommand(name[TablePrefix.Length..], lines, language, where)
            };
        });

        foreach (var verb in _facts.Verbs.Where(verb => Own(verb).Any() && !asked.Contains(TablePrefix + Slug(verb))))
        {
            _problems.Add($"tokens: {where} says nothing about the switches of 'bws {verb}' - no {{{{{TablePrefix}{Slug(verb)}}}}}.");
        }

        CheckWords();
        return filled;
    }

    private string OfACommand(string slug, List<SyntaxLine> lines, string language, string where)
    {
        if (_facts.Verbs.FirstOrDefault(verb => Slug(verb) == slug) is not { } verb)
        {
            _problems.Add($"tokens: {where} asks for the switches of '{slug}', and the program has no such command.");
            return "";
        }

        return Table(Own(verb), verb, lines.Where(line => line.Verbs.Contains(verb)).ToList(), language);
    }

    private string Table(IEnumerable<SwitchFact> options, string verb, List<SyntaxLine> lines, string language)
    {
        var rows = new StringBuilder();
        foreach (var option in options)
        {
            var after = lines.Select(line => line.Switches.GetValueOrDefault(option.Name, "")).FirstOrDefault(word => word.Length > 0);
            var typed = after is null ? option.Name : option.Name + " " + after;
            rows.Append(CultureInfo.InvariantCulture, $"<tr><td><code>{typed}</code></td><td>{Sentence(option.Name, verb, language)}</td></tr>");
        }

        return $"<div class=\"table-wrap\"><table class=\"switches\"><thead><tr><th>{_words.Get(language, "table.head.switch", _problems)}</th>"
            + $"<th>{_words.Get(language, "table.head.what", _problems)}</th></tr></thead><tbody>{rows}</tbody></table></div>";
    }

    /// <summary>A sentence of its own for a switch that means something else after this command, and the shared one otherwise.</summary>
    private string Sentence(string option, string verb, string language)
    {
        var own = KeyPrefix + option.TrimStart('-') + "." + Slug(verb);
        return _words.Get(language, _words.Has(language, own) ? own : KeyPrefix + option.TrimStart('-'), _problems);
    }

    private string Index(string body, string language, string where)
    {
        // Which section describes a command is read off the page: the one whose syntax shows it.
        var places = Section.Matches(body).Cast<Match>()
            .SelectMany(section => SyntaxCheck.LinesOf(section.Value, _facts)
                .SelectMany(line => line.Verbs)
                .Select(verb => (Verb: verb, Id: section.Groups["id"].Value)))
            .DistinctBy(place => place.Verb)
            .ToDictionary(place => place.Verb, place => place.Id, StringComparer.Ordinal);

        var rows = new StringBuilder();
        foreach (var option in _facts.Switches.OrderBy(option => option.Name, StringComparer.Ordinal))
        {
            var links = option.Verbs.Select(verb =>
            {
                if (places.TryGetValue(verb, out var id))
                {
                    return $"<a href=\"#{id}\"><code>{Html.Escape(verb)}</code></a>";
                }

                _problems.Add($"tokens: {where} has no section describing 'bws {verb}', which takes {option.Name}.");
                return $"<code>{Html.Escape(verb)}</code>";
            });
            rows.Append(CultureInfo.InvariantCulture, $"<tr><td><code>{option.Name}</code></td><td class=\"verbs\">{string.Join(", ", links)}</td></tr>");
        }

        return $"<div class=\"table-wrap\"><table class=\"switch-index\"><thead><tr><th>{_words.Get(language, "table.head.switch", _problems)}</th>"
            + $"<th>{_words.Get(language, "table.head.where", _problems)}</th></tr></thead><tbody>{rows}</tbody></table></div>";
    }

    /// <summary>A sentence nothing on the page can show: its switch is gone, or its command does not take it, or every command has its own.</summary>
    private void CheckWords()
    {
        foreach (var key in _words.Keys.Where(key => key.StartsWith(KeyPrefix, StringComparison.Ordinal)))
        {
            var parts = key[KeyPrefix.Length..].Split('.');
            var option = _facts.Switches.FirstOrDefault(option => option.Name == "--" + parts[0]);
            var used = option is not null && (parts.Length == 1
                ? option.Verbs.Any(verb => !_words.Keys.Contains(key + "." + Slug(verb), StringComparer.Ordinal))
                : option.Verbs.Any(verb => Slug(verb) == parts[1]));
            if (!used)
            {
                _problems.Add($"tokens: i18n has '{key}', and no command of the program has a use for it.");
            }
        }
    }

    private IEnumerable<SwitchFact> Own(string verb) =>
        _facts.Switches.Where(option => option.Verbs.Contains(verb) && !Common.Contains(option.Name));

    private static string Slug(string verb) => verb.Replace(' ', '-').ToLowerInvariant();
}
