using System.Text.RegularExpressions;

namespace Bws.Site;

/// <summary>
/// Every <c>href</c>, <c>src</c> and <c>poster</c> the built site carries, held against what the
/// site actually contains. A poster is loaded like a src, so it is refused from another host the
/// same way.
///
/// <b>A dead internal link is the failure this site is most likely to have</b>, because the
/// addresses are written by hand in fragments while the pages they point at are declared in JSON,
/// and nothing else would notice. GitHub Pages cannot redirect, so a wrong address is a 404 for
/// as long as it stands.
///
/// <b>An external host outside the allowed list fails too</b>, and that is a promise rather than
/// tidiness: the product never talks to the internet, and the site says it sets no cookies and
/// loads nothing from anywhere else. A stylesheet or a script from another host would make that
/// sentence false, and a link to a host nobody listed is usually a typo in a domain.
///
/// <b>So does a link to a place on a page that is not there.</b> A browser says nothing about one: it opens the
/// page at its top, and the visitor is left to find the paragraph. Checked since 2026-12-22, when the reference
/// page got a list of links to its own sections.
/// </summary>
internal static class LinkCheck
{
    // Every spelling HTML takes: the name in any case, space around the equals sign, and the value
    // in double quotes, single quotes or none. The pages are written by hand, and a check that
    // reads one spelling passes the others without a word - which is the failure it exists for.
    //
    // WHITESPACE BEFORE THE NAME, NOT \b. An attribute starts after whitespace, and \b also stands
    // between the hyphen and the name in data-src and data-href - which read their values as
    // addresses and failed a strict build on whatever a page keeps there.
    private static readonly Regex Reference = new(
        @"(?<=\s)(?<what>href|src|poster)\s*=\s*(?:""(?<target>[^""]+)""|'(?<target>[^']+)'|(?<target>[^\s""'=<>`]+))",
        RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(5));

    private static readonly Regex Named = new(
        @"(?<=\s)id=""(?<id>[^""]+)""", RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    internal static void Run(string outputRoot, SiteConfig site, Problems problems)
    {
        var pages = Directory.EnumerateFiles(outputRoot, "*.html", SearchOption.AllDirectories)
            .ToDictionary(file => "/" + Path.GetRelativePath(outputRoot, file).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal);
        var places = pages.ToDictionary(
            page => page.Key,
            page => Named.Matches(page.Value).Select(match => match.Groups["id"].Value).ToHashSet(StringComparer.Ordinal),
            StringComparer.Ordinal);
        var present = pages.Keys.ToHashSet(StringComparer.Ordinal);

        foreach (var asset in Directory.EnumerateFiles(Path.Combine(outputRoot, "assets"), "*", SearchOption.AllDirectories))
        {
            present.Add("/" + Path.GetRelativePath(outputRoot, asset).Replace('\\', '/'));
        }

        foreach (var (address, text) in pages)
        {
            var where = address[1..];
            foreach (var match in Reference.Matches(text).Cast<Match>())
            {
                var target = match.Groups["target"].Value;
                Check(target, where, match.Groups["what"].Value, present, site, problems);
                CheckPlace(target, address, places, problems);
            }
        }
    }

    /// <summary>The part of an address after its hash, on this site's own pages. A page that is not there is <see cref="Check"/>'s to say.</summary>
    private static void CheckPlace(string target, string address, Dictionary<string, HashSet<string>> places, Problems problems)
    {
        var hash = target.IndexOf('#', StringComparison.Ordinal);
        if (hash < 0 || (hash > 0 && !target.StartsWith('/')))
        {
            return;
        }

        var page = hash == 0 ? address : FileOf(target[..hash]);
        if (places.TryGetValue(page, out var named) && !named.Contains(target[(hash + 1)..]))
        {
            problems.Add($"links: {address[1..]} points at {target}, and that page has nothing with the id '{target[(hash + 1)..]}'.");
        }
    }

    private static string FileOf(string path) => path.EndsWith('/') ? path + "index.html" : path;

    private static void Check(string target, string where, string what, HashSet<string> present, SiteConfig site, Problems problems)
    {
        if (target.StartsWith('#') || target.StartsWith("mailto:", StringComparison.Ordinal))
        {
            return;
        }

        if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            // Reported rather than thrown: an exception here stopped the whole build on the first
            // bad address and named none of the others.
            if (!Uri.TryCreate(target, UriKind.Absolute, out var uri))
            {
                problems.Add($"links: {where} has the address '{target}', which is not an address a browser can follow.");
                return;
            }

            var host = uri.Host;
            if (!site.LinkHosts.Contains(host, StringComparer.OrdinalIgnoreCase))
            {
                problems.Add($"links: {where} points at {host}, which site.json does not list under link_hosts.");
            }

            if (!string.Equals(what, "href", StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"links: {where} loads {target} from another host. This site loads nothing from anywhere else.");
            }

            return;
        }

        if (!target.StartsWith('/'))
        {
            problems.Add($"links: {where} has the relative address '{target}'. Addresses on this site start at the root, because a page at /a/b/ and one at /a/ would read it differently.");
            return;
        }

        var wanted = FileOf(target.Split('#')[0].Split('?')[0]);
        if (!present.Contains(wanted))
        {
            problems.Add($"links: {where} points at {target}, and the built site has no {wanted}.");
        }
    }
}
