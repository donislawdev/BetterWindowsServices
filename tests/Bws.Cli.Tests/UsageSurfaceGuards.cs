using System.Text.RegularExpressions;

namespace Bws.Cli.Tests;

/// <summary>
/// That the help mentions everything this tool actually accepts.
///
/// <b>Written 2026-09-06 to make a sentence true that had been false for a package.</b>
/// <c>UsageContractTests</c> in the integration tests holds a hand-written list of switches and
/// checks the help against it in both directions, and its own comment promised that adding a
/// switch to the tool without adding it there would fail. Nothing compared that list against the
/// tool. So <c>--restart</c> arrived in the parser, in the switch table and in a plan the core
/// renders, with the help saying nothing about it and every check green.
///
/// <b>Derived here on purpose, where that file is hand-written on purpose, and both are right.</b>
/// A list somebody maintains is what catches a switch that exists and is undocumented in
/// <c>docs/02</c> - a derived one would agree with the code whatever the code did. What a derived
/// check catches is the opposite fault: a surface that grew and a help that did not. Two questions,
/// two mechanisms, and the one this file asks needs to see <c>OptionSurface</c>, which only the
/// command line's own tests can.
///
/// <b>It reads the text rather than running the tool</b>, because the help is a resource string and
/// the process would add a second of nothing. The integration file already runs the real thing.
/// </summary>
public sealed class UsageSurfaceGuards
{
    [Fact]
    public void Every_switch_this_tool_accepts_is_mentioned_in_the_help()
    {
        var usage = Texts.Of("cli.usage");

        var missing = OptionSurface.Surface
            .Select(entry => entry.Option)
            .Where(option => !usage.Contains(option, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            missing.Length == 0,
            "These switches are accepted and the help says nothing about them, so somebody can only "
            + "find them by reading the source: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_verb_this_tool_accepts_is_mentioned_in_the_help()
    {
        var usage = Texts.Of("cli.usage");

        // The word as somebody types it, which is not the name of the enumeration value - see
        // Verbs.Spelling for the time that difference sent people looking for a command
        // called "snapshotcreate".
        var missing = Verbs.Words
            // A WHOLE WORD, NOT A SUBSTRING AND NOT "bws " AND THE VERB. The help writes two
            // of them on one line - bws stop|restart NAME - so demanding the tool name in
            // front of each would report a verb that is documented. And a bare substring would
            // let "start" be satisfied by "start-type", which is a different command.
            .Where(verb => !Regex.IsMatch(
                usage, @"(?<![\w-])" + Regex.Escape(verb) + @"(?![\w-])", RegexOptions.None,
                TimeSpan.FromSeconds(5)))
            .ToArray();

        Assert.True(
            missing.Length == 0,
            "These verbs exist and the help does not show how to use them: " + string.Join(", ", missing));
    }

    /// <summary>
    /// The other way round: no line of the help offers a switch its command refuses. <c>--dependents</c> stood beside
    /// <c>bws start</c> until 0.7.0, which has always refused it.
    /// </summary>
    [Fact]
    public void Every_switch_the_help_shows_beside_a_command_is_one_that_command_takes()
    {
        var shown = Shown(Texts.Of("cli.usage"));

        // NOT VACUOUS, and the canary is the line as it stood when it was wrong.
        Assert.Contains((CommandKind.Stop, "--dependents"), shown);
        Assert.Contains((CommandKind.SetAccount, "--remove-logon-right"), shown);
        Assert.Equal(["Start --dependents"], Refused(Shown("Usage:\n  bws start NAME [--dry-run] [--dependents]\n")));
        Assert.Equal(["Fixes --json"], Refused(Shown("Usage:\n  bws tool fix [--json]\n")));
        Assert.Equal(
            ["Start --dependents"],
            Refused(Shown("Examples:\n  bws start Spooler --dependents    not beside --timeout\n\nUsage:\n  bws tool\n")));

        // The examples of the real help on their own, so that a heading spelled another way cannot leave them unread.
        Assert.Contains((CommandKind.Check, "--expect"), Shown(Texts.Of("cli.usage").Split("Usage:")[0]));

        Assert.Empty(Refused(shown));
    }

    private static string[] Refused(IEnumerable<(CommandKind Command, string Option)> shown) =>
    [
        .. shown
            .Where(one => !OptionSurface.Surface.Any(entry => entry.Option == one.Option && entry.Verbs.Contains(one.Command)))
            .Select(one => $"{one.Command} {one.Option}")
    ];

    /// <summary>The lines under one heading of the help, up to the first one that is not indented.</summary>
    private static IEnumerable<string> Block(string usage, string heading) =>
        usage.IndexOf(heading, StringComparison.Ordinal) is var at && at < 0
            ? []
            : usage[at..].Split('\n').Skip(1).TakeWhile(line => line.StartsWith("  ", StringComparison.Ordinal));

    /// <summary>
    /// Every command of the examples and of the usage lines with every switch beside it. A line further in goes on with
    /// the one above. An example is read up to the gap in front of what it says about itself.
    /// </summary>
    private static List<(CommandKind Command, string Option)> Shown(string usage)
    {
        var found = new List<(CommandKind, string)>();
        CommandKind[] commands = [];

        var examples = Block(usage, "Examples:").Select(line => "  " + line.Trim().Split("  ")[0]);

        foreach (var line in examples.Concat(Block(usage, "Usage:")))
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (words[0] == "bws")
            {
                var named = words.Length > 3 && words[3][0] is not ('[' or '-');

                commands = [.. words.ElementAtOrDefault(1)?.Split('|').Select(word => Command(word, words.ElementAtOrDefault(2) ?? string.Empty, named)) ?? []];
            }

            found.AddRange(
                from command in commands
                where command != CommandKind.None
                from Match option in Regex.Matches(line, "--[a-z-]+", RegexOptions.None, TimeSpan.FromSeconds(5))
                select (command, option.Value));
        }

        return found;
    }

    private static CommandKind Command(string word, string next, bool named) => word switch
    {
        "snapshot" => Verbs.AfterSnapshot(next),

        // "tool fix" lists the fixes and "tool fix NAME" runs one, two commands to the program - Verbs says why.
        "tool" when Verbs.AfterTool(next) == CommandKind.Fixes && named => CommandKind.Fix,
        "tool" => Verbs.AfterTool(next),
        "mcp" => Verbs.AfterMcp(next),
        _ => Verbs.Typed(word)
    };

    [Fact]
    public void The_help_was_actually_read()
    {
        // A GUARD THAT FINDS NOTHING MUST GO RED RATHER THAN GREEN. Both checks above pass happily
        // against an empty string, and an empty string is exactly what Texts.Of hands back for a key
        // nobody wrote - so a renamed resource would leave this file reporting no problems.
        var usage = Texts.Of("cli.usage");

        Assert.NotEqual("cli.usage", usage);
        Assert.Contains("bws list", usage, StringComparison.Ordinal);
    }
}
