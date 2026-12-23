namespace Bws.Site.Tests;

/// <summary>
/// The command line reference: that it says what the program accepts, and that it notices when it does not.
///
/// Each check is proved by a fault put into a copy of the site. A build takes seconds, so faults that do not touch
/// each other go into one copy, and every one of them has to be named.
/// </summary>
public sealed class ReferencePageTests : SiteTestBase
{
    private const string Page = "cli-reference";

    [Fact]
    public void A_line_of_syntax_that_disagrees_with_the_program_is_reported_wherever_it_stands()
    {
        // The fault this was written for: one line for three commands, and one of the three refuses the switch.
        DamagePage(Page, "en", "bws start</span> NAME [--dry-run]", "bws start</span> NAME [--dry-run] [--dependents]");
        Damage("README.md", "bws start NAME [--dry-run]", "bws start NAME [--dry-run] [--dependents]");
        Damage(Path.Combine("src", "Bws.Cli", "Resources", "cli.en.json"), "bws start NAME [--dry-run]", "bws start NAME [--dry-run] [--dependents]");

        // The other way round: a switch and a command the program has and nobody is told about.
        DamagePage(Page, "en", "bws show</span> NAME [--full]", "bws show</span> NAME");
        Damage("README.md", "bws license [--components]", "");
        Damage(Path.Combine("src", "Bws.Cli", "Resources", "cli.en.json"), "bws history [NAME]", "bws histories [NAME]");

        Reports(
            Build(),
            "syntax: cli-reference/en.html shows --dependents beside 'bws start', which refuses it.",
            "syntax: README.md shows --dependents beside 'bws start', which refuses it.",
            "syntax: bws --help shows --dependents beside 'bws start', which refuses it.",
            "syntax: cli-reference/en.html shows 'bws show' without --full, which it takes.",
            "syntax: README.md does not show how 'bws license' is typed.",
            "syntax: bws --help shows 'bws histories [NAME] [--since TIME] [--full] [--json] [--timing]', and the program has no such command.",
            "syntax: bws --help does not show how 'bws history' is typed.");
    }

    [Fact]
    public void A_list_of_commands_that_is_not_where_it_was_is_reported_rather_than_passed()
    {
        Damage("README.md", "## Commands", "## What to type");
        Damage(Path.Combine("src", "Bws.Cli", "Resources", "cli.en.json"), "Usage:", "How to use it:");

        Reports(
            Build(),
            "syntax: README.md has no list of commands where one was expected.",
            "syntax: bws --help has no list of commands where one was expected.");
    }

    [Fact]
    public void The_page_lists_its_own_sections_and_says_each_sentence_about_a_command_twice()
    {
        Assert.Empty(Build());
        var page = File.ReadAllText(Path.Combine(Output, Page, "index.html"));

        // Folded above the page and open beside it, with the commands of a section under it.
        Assert.Equal(2, Count(page, "<li><a href=\"#look\">Look at services</a><ul><li><a href=\"#list\"><code>list</code></a></li>"));

        const string does = "Ask a running service to pause.";
        Assert.Contains($"<tr><td><a href=\"#pause\"><code>pause</code></a></td><td>{does}</td></tr>", page, StringComparison.Ordinal);
        Assert.Contains($"<p class=\"does\">{does}</p>", page, StringComparison.Ordinal);

        // The word after a switch comes from the line of syntax, and the sentence is the one for this command.
        Assert.Contains("<tr><td><code>--timeout SECONDS</code></td>", page, StringComparison.Ordinal);
        Assert.Equal(1, Count(page, "Bring the service back once the process is gone"));
        Assert.Contains("<td><code>--remove</code></td><td class=\"verbs\"><a href=\"#tag\"><code>tag</code></a>, <a href=\"#note\"><code>note</code></a></td>", page, StringComparison.Ordinal);

        // A switch is never broken across two lines, nor is one inside another.
        Assert.Contains("<span class=\"o\">[--restart [--dependents]]</span>", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_place_that_is_not_there_and_a_name_given_twice_are_reported()
    {
        DamagePage(Page, "en", "href=\"#start-type\"><code>start-type</code></a> makes", "href=\"#gone\"><code>start-type</code></a> makes");
        DamagePage(Page, "en", "<h3 id=\"resume\">", "<h3 id=\"pause\">");
        DamagePage("query-language", "en", "href=\"/cli-reference/\"", "href=\"/cli-reference/#nowhere\"");

        Reports(
            Build(),
            "links: cli-reference/index.html points at #gone, and that page has nothing with the id 'gone'.",
            "outline: cli-reference/en has two headings with the id 'pause'",
            "links: query-language/index.html points at /cli-reference/#nowhere, and that page has nothing with the id 'nowhere'.");
    }

    [Fact]
    public void A_switch_nobody_explains_and_a_sentence_nobody_shows_are_reported()
    {
        DamagePage(Page, "en", "{{table:switches:kill}}", "");
        DamagePage(Page, "en", "{{table:switches:resume}}", "{{table:switches:resumed}}");
        Damage(Path.Combine("site", "i18n", "en.json"), "\"switch.force.kill\"", "\"switch.force.stop\"");
        Damage(Path.Combine("site", "i18n", "en.json"), "\"switch.live\"", "\"switch.dead\"");

        Reports(
            Build(),
            "tokens: cli-reference/en says nothing about the switches of 'bws kill'",
            "tokens: cli-reference/en asks for the switches of 'resumed', and the program has no such command.",
            "tokens: i18n has 'switch.force.stop', and no command of the program has a use for it.",
            "tokens: i18n has 'switch.dead', and no command of the program has a use for it.",
            "i18n: en.json has no key 'switch.live'.");
    }

    /// <summary>
    /// The name the code gives a command is not always the word somebody types, and the page printed "setrecovery" for
    /// a day in November 2026. Now a command without a row in the program's own table stops the build.
    /// </summary>
    [Fact]
    public void A_command_is_printed_as_it_is_typed_and_one_without_a_spelling_stops_the_build()
    {
        var recovery = ProductFacts.Read(Copy).Switches.Single(option => option.Name == "--reset");
        Assert.Equal(["recovery"], recovery.Verbs);

        Damage(Path.Combine("src", "Bws.Cli", "Verbs.cs"), "new(CommandKind.SetRecovery, \"recovery\"", "new(CommandKind.SetNothing, \"recovery\"");

        var refused = Assert.Throws<InvalidOperationException>(() => ProductFacts.Read(Copy));
        Assert.Contains("SetRecovery", refused.Message, StringComparison.Ordinal);
    }

    private void Damage(string file, string from, string to)
    {
        var path = Path.Combine(Copy, file);
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace(from, to, StringComparison.Ordinal));
    }

    private static void Reports(IReadOnlyList<string> problems, params string[] expected) =>
        Assert.All(expected, said => Assert.Contains(problems, problem => problem.StartsWith(said, StringComparison.Ordinal)));

    private static int Count(string text, string part) => text.Split(part).Length - 1;
}
