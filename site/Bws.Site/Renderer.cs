using System.Globalization;
using System.Text;

namespace Bws.Site;

/// <summary>
/// One page's fragment, wrapped in the head, the header and the footer that every page shares.
///
/// <b>The chrome is written here and nowhere else</b>, which is the site's version of GUI rule 5
/// in CLAUDE.md: a change to the navigation is one change, not fourteen files and a language
/// multiplier. What a page owns is its own words, and it owns all of them - the title and the
/// description come out of the fragment too, so nothing a visitor reads lives in a JSON file
/// that an architecture guard holds to ASCII.
/// </summary>
internal sealed class Renderer
{
    /// <summary>The footer's own groups, in the order they are drawn. Each has its heading under <c>chrome.footer.</c> in every language.</summary>
    internal static readonly string[] FooterGroups = ["product", "problems", "guides"];

    private readonly SiteConfig _site;
    private readonly Translations _words;
    private readonly Tokens _tokens;
    private readonly SwitchTables _switches;
    private readonly Problems _problems;
    private readonly IReadOnlyList<PageDefinition> _pages;
    private readonly Dictionary<(string Id, string Language), PageContent> _contents;

    internal Renderer(
        SiteConfig site,
        Translations words,
        Tokens tokens,
        SwitchTables switches,
        IReadOnlyList<PageDefinition> pages,
        Dictionary<(string Id, string Language), PageContent> contents,
        Problems problems)
    {
        _site = site;
        _words = words;
        _tokens = tokens;
        _switches = switches;
        _pages = pages;
        _contents = contents;
        _problems = problems;
    }

    internal string Render(PageDefinition page, PageContent content)
    {
        var language = content.Language;
        var info = _site.Language(language);
        var url = _site.Origin + page.Url(language, _site);
        var title = _tokens.Resolve(content.Title, language, $"{page.Id}/{language} title");
        var description = _tokens.Resolve(content.Description, language, $"{page.Id}/{language} description");
        var where = $"{page.Id}/{language}";
        var described = _switches.Fill(Outline.Fill(content.Body, _words, language, where, _problems), language, where);
        var body = _tokens.Resolve(described, language, where);

        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");

        // dir is written only when it is not the default. A browser assumes ltr, and an attribute
        // saying so on twenty-one pages would be twenty-one places to be wrong about it.
        var direction = info.Dir == "ltr" ? "" : $" dir=\"{info.Dir}\"";
        html.AppendLine(CultureInfo.InvariantCulture, $"<html lang=\"{info.Tag}\"{direction}>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<title>{Html.Escape(title)}</title>");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta name=\"description\" content=\"{Html.Escape(description)}\">");

        // A page that does not exist must not be indexed under whatever address produced it.
        if (page.IsNotFound)
        {
            html.AppendLine("<meta name=\"robots\" content=\"noindex\">");
        }

        html.AppendLine(CultureInfo.InvariantCulture, $"<link rel=\"canonical\" href=\"{url}\">");
        AppendAlternates(html, page);

        html.AppendLine("<link rel=\"icon\" href=\"/assets/icon.svg\" type=\"image/svg+xml\">");

        // The .ico is for the browsers that ask for one by habit rather than by link,
        // and it is the program's own file copied, not a second drawing.
        html.AppendLine("<link rel=\"icon\" href=\"/assets/favicon.ico\" sizes=\"any\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta name=\"theme-color\" content=\"{_site.ThemeColor}\">");
        AppendOpenGraph(html, page, language, title, description, url);

        if (_site.SearchConsoleToken.Length > 0)
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<meta name=\"google-site-verification\" content=\"{Html.Escape(_site.SearchConsoleToken)}\">");
        }

        html.AppendLine("<link rel=\"stylesheet\" href=\"/assets/style.css\">");
        AppendStructuredData(html, page, language, description, body);
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        AppendHeader(html, page, language);
        html.AppendLine("<main id=\"main\">");
        html.AppendLine(body);
        AppendRelated(html, page, language);
        html.AppendLine("</main>");
        AppendFooter(html, language);
        html.AppendLine("</body>");
        html.AppendLine("</html>");
        return html.ToString();
    }

    /// <summary>
    /// The same page in the other languages, plus <c>x-default</c> for a visitor whose language
    /// is neither. Every alternate names every language INCLUDING this one - search engines take
    /// the set as a whole and a page that leaves itself out is a set that does not agree with
    /// itself. The not-found page gets none: it is one address for many missing pages.
    /// </summary>
    private void AppendAlternates(StringBuilder html, PageDefinition page)
    {
        if (page.IsNotFound)
        {
            return;
        }

        foreach (var language in _site.Languages)
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<link rel=\"alternate\" hreflang=\"{_site.Language(language).Tag}\" href=\"{_site.Origin}{page.Url(language, _site)}\">");
        }

        html.AppendLine(CultureInfo.InvariantCulture, $"<link rel=\"alternate\" hreflang=\"x-default\" href=\"{_site.Origin}{page.Url(_site.DefaultLanguage, _site)}\">");
    }

    private void AppendOpenGraph(StringBuilder html, PageDefinition page, string language, string title, string description, string url)
    {
        html.AppendLine("<meta property=\"og:type\" content=\"website\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:site_name\" content=\"{Html.Escape(_site.Product)}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:locale\" content=\"{_site.Language(language).Locale}\">");
        foreach (var other in _site.Languages.Where(other => other != language))
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:locale:alternate\" content=\"{_site.Language(other).Locale}\">");
        }

        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:title\" content=\"{Html.Escape(title)}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:description\" content=\"{Html.Escape(description)}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:url\" content=\"{url}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:image\" content=\"{_site.Origin}{_site.SocialImage.Path}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:image:width\" content=\"{_site.SocialImage.Width}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:image:height\" content=\"{_site.SocialImage.Height}\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<meta property=\"og:image:alt\" content=\"{Html.Escape(_site.SocialImage.Alt)}\">");
        html.AppendLine("<meta name=\"twitter:card\" content=\"summary_large_image\">");

        // og:type is "website" everywhere, so the front page is the only one that also says what
        // the thing on it is. Repeating the software block on every page would tell an indexer
        // there are fourteen programs here.
        _ = page;
    }

    /// <summary>
    /// Structured data, on the two pages where there is something true to say: the front page
    /// describes the program, and the questions page marks its questions up as questions.
    /// Nowhere else - marking a guide up as software would be a claim about a thing that is not
    /// on that page. An unrecognised value is a problem rather than silence, because a typo
    /// would otherwise leave a page without the markup it asked for and say nothing.
    /// </summary>
    private void AppendStructuredData(StringBuilder html, PageDefinition page, string language, string description, string body)
    {
        var where = $"{page.Id}/{language}";
        switch (page.Schema)
        {
            case null:
                break;

            case "software":
                var features = Features.Sentences(body);
                if (features.Count == 0)
                {
                    _problems.Add($"schema: {where} describes the program and has no section with the id 'features' and a list in it.");
                }

                html.AppendLine(StructuredData.Software(_site, _tokens.Resolve("{{version}}", language, where), description, features));
                break;

            case "faq":
                if (StructuredData.Questions(body, where, _problems) is { } questions)
                {
                    html.AppendLine(questions);
                }

                break;

            default:
                _problems.Add($"schema: {where} asks for '{page.Schema}', which is not something this generator emits.");
                break;
        }
    }

    private void AppendHeader(StringBuilder html, PageDefinition current, string language)
    {
        html.AppendLine(CultureInfo.InvariantCulture, $"<a class=\"skip\" href=\"#main\">{_words.Get(language, "chrome.skip", _problems)}</a>");
        html.AppendLine("<header class=\"site-header\">");
        html.AppendLine("<div class=\"wrap\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<a class=\"brand\" href=\"{Home(language)}\"><img src=\"/assets/icon.svg\" alt=\"\" width=\"28\" height=\"28\">{Html.Escape(_site.Product)}</a>");
        html.AppendLine(CultureInfo.InvariantCulture, $"<nav class=\"site-nav\" aria-label=\"{_words.Get(language, "chrome.nav", _problems)}\">");

        foreach (var page in _pages.Where(page => page.Nav))
        {
            var here = page.Id == current.Id ? " aria-current=\"page\"" : "";
            html.AppendLine(CultureInfo.InvariantCulture, $"<a href=\"{page.Url(language, _site)}\"{here}>{Html.Escape(NavText(page, language))}</a>");
        }

        html.AppendLine("</nav>");
        AppendLanguageSwitch(html, current, language);
        html.AppendLine("</div>");
        html.AppendLine("</header>");
    }

    /// <summary>
    /// <b>Rewritten 2026-10-21 for twenty-two languages.</b> A row of two-letter links was the
    /// right size for one other language and cannot be for twenty-one: it would be a second
    /// navigation bar. So it is a disclosure - a <c>&lt;details&gt;</c> whose summary shows the
    /// language you are in and whose list holds all of them under their own names. No script,
    /// because the site promises to run none, and <c>&lt;details&gt;</c> is the one control that
    /// opens by keyboard and by touch in every browser without one.
    ///
    /// <b>The price, said out loud:</b> it does not close when you click elsewhere or press
    /// Escape, because that needs script or the popover attribute, which a browser from before
    /// 2024 does not understand and then prints the list in the page. A disclosure that stays
    /// open until you press it again was judged the lesser fault.
    ///
    /// The original reasoning about where the switch sits follows, and still holds.
    ///
    /// The language switch, which is OUTSIDE the navigation and that is the whole point of it
    /// being its own method.
    ///
    /// <b>It was the last link inside the nav until 2026-09-22, and it was never once visible.</b>
    /// Measured on all twenty two pages: the header needed 1075 pixels of content and the page is
    /// 1120 wide with two 24 pixel gutters, so 1072 - the nav overflowed by 24 pixels in English
    /// and 54 in Polish at the widest the site ever gets, by 114 and 151 at a 1024 window, and by
    /// over 500 on a phone. The nav scrolled sideways with <c>scrollbar-width: none</c>, so the
    /// overflow was reachable and invisible at the same time, and on a phone five of the eight
    /// links were gone with nothing to say so. The owner reported it as the language tile being
    /// cut off.
    ///
    /// <b>Two letters rather than the language's name, chosen by the owner.</b> It recovers about
    /// forty pixels and reads as a switch rather than as another menu entry. The full name is
    /// still there for anyone who needs it: the link carries it as its accessible name, so a
    /// screen reader says "Polski" and not "P L", and as its tooltip. <c>lang</c> and
    /// <c>hreflang</c> are unchanged - they are what says the target is in another language.
    /// </summary>
    private void AppendLanguageSwitch(StringBuilder html, PageDefinition current, string language)
    {
        if (_site.Languages.Length < 2)
        {
            return;
        }

        var label = _words.Get(language, "chrome.language", _problems);
        var here = _site.Language(language);

        // The accessible name carries the language you are in as well as the word for "language":
        // a screen reader that said only "Language" would leave you to find out which by opening it.
        html.AppendLine("<details class=\"lang-switch\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<summary aria-label=\"{Html.Escape(label)}: {Html.Escape(here.Name)}\" title=\"{Html.Escape(label)}\">{Html.Escape(here.Short)}</summary>");
        html.AppendLine(CultureInfo.InvariantCulture, $"<ul class=\"lang-list\" aria-label=\"{Html.Escape(label)}\">");

        foreach (var code in _site.Languages)
        {
            var info = _site.Language(code);
            if (code == language)
            {
                html.AppendLine(CultureInfo.InvariantCulture, $"<li><span class=\"lang\" lang=\"{info.Tag}\" aria-current=\"true\">{Html.Escape(info.Name)}</span></li>");
                continue;
            }

            var target = current.IsNotFound ? Home(code) : current.Url(code, _site);
            html.AppendLine(CultureInfo.InvariantCulture, $"<li><a class=\"lang\" href=\"{target}\" lang=\"{info.Tag}\" hreflang=\"{info.Tag}\">{Html.Escape(info.Name)}</a></li>");
        }

        html.AppendLine("</ul>");
        html.AppendLine("</details>");
    }

    /// <summary>Where to go next, at the end of a page. A page that names nobody gets nothing, not an empty heading.</summary>
    private void AppendRelated(StringBuilder html, PageDefinition page, string language)
    {
        // An id nobody has was reported while the definitions were read, so here it is only skipped.
        var related = page.Related.Select(id => _pages.FirstOrDefault(other => other.Id == id)).OfType<PageDefinition>().ToList();
        if (related.Count == 0)
        {
            return;
        }

        html.AppendLine("<section class=\"band band-tight\">");
        html.AppendLine("<div class=\"wrap\">");
        html.AppendLine(CultureInfo.InvariantCulture, $"<h2>{_words.Get(language, "chrome.related", _problems)}</h2>");
        html.AppendLine("<ul class=\"related\">");
        foreach (var other in related)
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<li><a href=\"{other.Url(language, _site)}\">{Html.Escape(NavText(other, language))}</a></li>");
        }

        html.AppendLine("</ul>");
        html.AppendLine("</div>");
        html.AppendLine("</section>");
    }

    private void AppendFooter(StringBuilder html, string language)
    {
        html.AppendLine("<footer class=\"site-footer\">");
        html.AppendLine("<div class=\"wrap\">");
        html.AppendLine("<div class=\"footer-groups\">");

        foreach (var group in FooterGroups)
        {
            html.AppendLine("<div>");
            html.AppendLine(CultureInfo.InvariantCulture, $"<h2>{_words.Get(language, "chrome.footer." + group, _problems)}</h2>");
            html.AppendLine("<ul>");
            foreach (var page in _pages.Where(page => string.Equals(page.Footer, group, StringComparison.Ordinal)))
            {
                html.AppendLine(CultureInfo.InvariantCulture, $"<li><a href=\"{page.Url(language, _site)}\">{Html.Escape(NavText(page, language))}</a></li>");
            }

            html.AppendLine("</ul>");
            html.AppendLine("</div>");
        }

        html.AppendLine("<div>");
        html.AppendLine(CultureInfo.InvariantCulture, $"<h2>{_words.Get(language, "chrome.footer.project", _problems)}</h2>");
        html.AppendLine("<ul>");
        foreach (var (key, href) in new[]
        {
            ("chrome.footer.source", _site.Repo),
            ("chrome.footer.releases", _site.Repo + "/releases"),
            ("chrome.footer.issues", _site.Repo + "/issues"),
            ("chrome.footer.security", _site.Repo + "/blob/main/SECURITY.md"),
            ("chrome.footer.support", _site.Support),
        })
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<li><a href=\"{href}\">{_words.Get(language, key, _problems)}</a></li>");
        }

        html.AppendLine("</ul>");
        html.AppendLine("</div>");
        html.AppendLine("</div>");

        html.AppendLine("<div class=\"footer-legal\">");
        foreach (var key in new[] { "chrome.legal.licence", "chrome.legal.trademark", "chrome.legal.privacy" })
        {
            html.AppendLine(CultureInfo.InvariantCulture, $"<p>{_tokens.Resolve(_words.Get(language, key, _problems), language, key)}</p>");
        }

        html.AppendLine("</div>");
        html.AppendLine("</div>");
        html.AppendLine("</footer>");
    }

    private string Home(string language) => language == _site.DefaultLanguage ? "/" : "/" + language + "/";

    private string NavText(PageDefinition page, string language) =>
        _contents.TryGetValue((page.Id, language), out var content) ? content.NavText : page.Id;
}
