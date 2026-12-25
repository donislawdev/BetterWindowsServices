using System.Text.RegularExpressions;

namespace Bws.Site;

/// <summary>
/// The list of what the program can do, on the front page.
///
/// <b>Why one list has a reader of its own.</b> A visitor who comes from an answer of a search engine
/// or of an AI assistant often reads the front page and nothing else, and so does the program that
/// wrote the answer. So the whole list stands there, it is repeated in the page's structured data,
/// and it is held against the same list in README.md - a feature somebody adds to one of the two and
/// forgets in the other is named by the build.
/// </summary>
internal static class Features
{
    private const string Heading = "**What it can do**";

    private static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(5);

    private static readonly Regex Section = new(
        @"<section[^>]* id=""features"">(?<inner>.*?)</section>",
        RegexOptions.Singleline | RegexOptions.ExplicitCapture,
        Ceiling);

    private static readonly Regex Item = new(
        @"<li><strong>(?<name>.*?)</strong>(?<text>.*?)</li>",
        RegexOptions.Singleline | RegexOptions.ExplicitCapture,
        Ceiling);

    private static readonly Regex Point = new(
        @"^- \*\*(?<name>.+?)\*\* - ",
        RegexOptions.Multiline | RegexOptions.ExplicitCapture,
        Ceiling);

    /// <summary>A sentence or two per feature, as a reader sees them, with the name in front.</summary>
    internal static IReadOnlyList<string> Sentences(string body) =>
        [.. Items(body).Select(item => StructuredData.Plain(item.Groups["name"].Value + item.Groups["text"].Value))];

    /// <summary>The two lists have to name the same features. Their sentences may differ.</summary>
    internal static void CheckReadme(string root, string body, Problems problems)
    {
        var path = Path.Combine(root, "README.md");
        var text = File.Exists(path) ? File.ReadAllText(path) : "";
        var start = text.IndexOf(Heading, StringComparison.Ordinal);
        var end = start < 0 ? -1 : text.IndexOf("\n## ", start, StringComparison.Ordinal);
        var readme = start < 0 || end < 0 ? [] : Point.Matches(text[start..end]).Select(point => Name(point.Groups["name"].Value)).ToList();
        var page = Items(body).Select(item => Name(item.Groups["name"].Value)).ToList();

        if (readme.Count == 0 || page.Count == 0)
        {
            problems.Add($"features: README.md lists {readme.Count} under '{Heading}' and the front page lists {page.Count}. Neither may be empty.");
            return;
        }

        foreach (var missing in readme.Except(page, StringComparer.Ordinal))
        {
            problems.Add($"features: README.md names '{missing}' and the front page does not.");
        }

        foreach (var missing in page.Except(readme, StringComparer.Ordinal))
        {
            problems.Add($"features: the front page names '{missing}' and README.md does not.");
        }
    }

    private static IEnumerable<Match> Items(string body) => Item.Matches(Section.Match(body).Groups["inner"].Value);

    /// <summary>Without the marks around code, which differ, and without the full stop the page ends a name with.</summary>
    private static string Name(string written) => StructuredData.Plain(written).Replace("`", "", StringComparison.Ordinal).TrimEnd('.');
}
