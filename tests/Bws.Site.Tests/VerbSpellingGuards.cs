using System.Text.RegularExpressions;

namespace Bws.Site.Tests;

/// <summary>
/// Every verb the reference page prints beside a switch is one the command line reads.
///
/// <b>Written on 2026-11-25, when the page was found printing "setrecovery"</b> - a word nobody can type -
/// on all 22 languages for a day: the recovery verb arrived and the page's own spelling table did not
/// learn it. The page reads the switch table out of OptionSurface.cs as text, so this reads the table of verbs
/// out of Verbs.cs the same way, and the two cannot be checked by a compiler.
/// </summary>
public sealed class VerbSpellingGuards
{
    [Fact]
    public void Every_verb_beside_a_switch_is_a_word_the_command_line_reads()
    {
        var verbs = Verbs();
        var printed = ProductFacts.Read(Repository.Root()).Switches.SelectMany(fact => fact.Verbs).Distinct().ToList();

        Assert.NotEmpty(printed);
        Assert.All(printed, word => Assert.True(
            verbs.Contains(word.Split(' ')[0]),
            $"The reference page prints '{word}' beside a switch, and the command line has no verb '{word.Split(' ')[0]}'."));
    }

    [Fact]
    public void A_kind_the_spelling_table_does_not_know_comes_out_as_a_word_the_check_refuses()
    {
        // The canary: without it the check above could pass by reading an empty or wrong list.
        Assert.DoesNotContain(ProductFacts.Spelling("SetSomethingNew"), Verbs());
    }

    [Fact]
    public void A_verb_is_read_to_the_end_of_its_word_and_no_further()
    {
        // Read only as far as its letters go, "recovery2" would pass for "recovery" and leave the page out of date.
        var words = WordsOf("new(CommandKind.One, \"recovery2\", OneName), new(CommandKind.Two, \"snapshot diff\", OneName)");

        Assert.Equal(["recovery2", "snapshot"], words.Order(StringComparer.Ordinal));
    }

    private static HashSet<string> Verbs()
    {
        var words = WordsOf(File.ReadAllText(Path.Combine(Repository.Root(), "src", "Bws.Cli", "Verbs.cs")));

        Assert.True(words.Count > 0, "No row of the table of verbs was found in Verbs.cs - its shape changed.");
        Assert.Contains("stop", words);
        return words;
    }

    /// <summary>The first word of every spelling in a table of verbs written the way Verbs.cs writes it.</summary>
    private static HashSet<string> WordsOf(string table) =>
        Regex.Matches(table, @"new\(CommandKind\.\w+, ""(?<spelling>[^""]+)""", RegexOptions.None, TimeSpan.FromSeconds(1))
            .Select(match => match.Groups["spelling"].Value.Split(' ')[0])
            .ToHashSet(StringComparer.Ordinal);
}
