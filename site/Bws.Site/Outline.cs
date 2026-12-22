using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Bws.Site;

/// <summary>
/// What a long page says about itself: its contents, and the table of the commands it describes.
///
/// <b>Both are read off the page rather than written beside it.</b> The reference page has some thirty
/// headings in twenty-two languages, and a hand-written list of them would be a second copy that goes
/// out of date with the first heading anybody moves. So a heading takes part by having an <c>id</c>,
/// and a command by having <c>&lt;p class="does"&gt;</c> under its heading - one sentence, written once
/// and shown in both places.
///
/// It also keeps each switch in a line of syntax whole. The line is wider than most screens and has to break
/// somewhere, and a browser left to choose breaks <c>[--json]</c> after its dashes.
/// </summary>
internal static class Outline
{
    private const string ContentsToken = "{{contents}}";
    private const string CommandsToken = "{{table:commands}}";

    private static readonly Regex Heading = new(
        @"<h(?<level>[23]) id=""(?<id>[^""]+)""[^>]*>(?<text>.*?)</h\k<level>>(?:\s*<p class=""does"">(?<does>.*?)</p>)?",
        RegexOptions.ExplicitCapture | RegexOptions.Singleline,
        TimeSpan.FromSeconds(5));

    // A heading links to itself, so that its address can be copied. Inside a list of links that would be a
    // link in a link, so the anchor goes and what it holds stays.
    private static readonly Regex Anchor = new("</?a[^>]*>", RegexOptions.None, TimeSpan.FromSeconds(2));

    private static readonly Regex AnyTag = new("<[^>]*>", RegexOptions.None, TimeSpan.FromSeconds(2));

    private static readonly Regex Syntax = new(
        @"(?<=<pre class=""usage""><code>).*?(?=</code></pre>)", RegexOptions.Singleline, TimeSpan.FromSeconds(5));

    // One pair of brackets, with at most one pair inside it: [--restart [--dependents]].
    private static readonly Regex Bracketed = new(@"\[(?:[^\[\]]|\[[^\[\]]*\])*\]", RegexOptions.None, TimeSpan.FromSeconds(2));

    internal static string Fill(string body, Translations words, string language, string where, Problems problems)
    {
        body = Syntax.Replace(body, line => Bracketed.Replace(line.Value, "<span class=\"o\">$0</span>"));
        if (!body.Contains(ContentsToken, StringComparison.Ordinal) && !body.Contains(CommandsToken, StringComparison.Ordinal))
        {
            return body;
        }

        var headings = Read(body, where, problems);
        var title = words.Get(language, "chrome.contents", problems);
        var list = Contents(headings);

        // The list twice, and the stylesheet shows one of them: beside the page where there is room for it, and
        // folded above the page where there is not. A list that folds on one screen and stands open on another
        // needs either this or a script, and this site has no scripts.
        var contents = $"<details class=\"contents-fold\"><summary>{title}</summary><nav aria-label=\"{Html.Escape(title)}\">{list}</nav></details>"
            + $"<nav class=\"contents\" aria-label=\"{Html.Escape(title)}\"><p class=\"contents-title\">{title}</p>{list}</nav>";

        return body
            .Replace(ContentsToken, contents, StringComparison.Ordinal)
            .Replace(CommandsToken, Commands(headings, words, language, where, problems), StringComparison.Ordinal);
    }

    /// <summary>The list of a page's sections, with the commands of each under it.</summary>
    private static string Contents(List<PageHeading> headings)
    {
        var html = new StringBuilder("<ul>");
        for (var index = 0; index < headings.Count; index++)
        {
            html.Append(CultureInfo.InvariantCulture, $"<li>{headings[index].Link}");
            var under = headings.Skip(index + 1).TakeWhile(heading => heading.Level == 3).ToList();
            if (under.Count > 0)
            {
                html.Append("<ul>");
                html.AppendJoin("", under.Select(heading => $"<li>{heading.Link}</li>"));
                html.Append("</ul>");
                index += under.Count;
            }

            html.Append("</li>");
        }

        return html.Append("</ul>").ToString();
    }

    /// <summary>Every command of the page with the sentence saying what it does, under the heading of its group.</summary>
    private static string Commands(List<PageHeading> headings, Translations words, string language, string where, Problems problems)
    {
        var rows = new StringBuilder();
        var group = "";
        foreach (var heading in headings)
        {
            if (heading.Level == 2)
            {
                group = heading.Text;
            }
            else if (heading.Does.Length > 0)
            {
                if (group.Length > 0)
                {
                    rows.Append(CultureInfo.InvariantCulture, $"<tr class=\"group\"><th colspan=\"2\" scope=\"colgroup\">{group}</th></tr>");
                    group = "";
                }

                rows.Append(CultureInfo.InvariantCulture, $"<tr><td>{heading.Link}</td><td>{heading.Does}</td></tr>");
            }
        }

        if (rows.Length == 0)
        {
            problems.Add($"outline: {where} asks for a table of commands and describes none - no <p class=\"does\"> under a heading with an id.");
        }

        return $"<div class=\"table-wrap\"><table class=\"commands\"><thead><tr><th>{words.Get(language, "table.head.command", problems)}</th>"
            + $"<th>{words.Get(language, "table.head.what", problems)}</th></tr></thead><tbody>{rows}</tbody></table></div>";
    }

    private static List<PageHeading> Read(string body, string where, Problems problems)
    {
        var found = Heading.Matches(body).Cast<Match>()
            .Select(match => new PageHeading(
                int.Parse(match.Groups["level"].Value, CultureInfo.InvariantCulture),
                match.Groups["id"].Value,
                Anchor.Replace(match.Groups["text"].Value, "").Trim(),
                match.Groups["does"].Value.Trim()))
            .ToList();

        if (found.Count == 0)
        {
            problems.Add($"outline: {where} asks for its contents and has no heading with an id.");
        }

        foreach (var heading in found)
        {
            if (WebUtility.HtmlDecode(AnyTag.Replace(heading.Text, "")).Trim().Length == 0)
            {
                problems.Add($"outline: {where} has a heading '#{heading.Id}' with no words in it.");
            }

            // The table repeats the sentence before the tokens on the page are filled in, so one inside it
            // would reach the visitor as it is typed.
            if (heading.Does.Contains("{{", StringComparison.Ordinal))
            {
                problems.Add($"outline: {where} has a token in the sentence under '#{heading.Id}', and the table of commands repeats that sentence as it stands.");
            }
        }

        foreach (var twice in found.GroupBy(heading => heading.Id, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            problems.Add($"outline: {where} has two headings with the id '{twice.Key}', so a link to it reaches the first one only.");
        }

        return found;
    }

    private sealed record PageHeading(int Level, string Id, string Text, string Does)
    {
        internal string Link => $"<a href=\"#{Id}\">{Text}</a>";
    }
}
