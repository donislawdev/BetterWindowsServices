using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Bws.Site.Tests;

/// <summary>
/// The words on the social card are all there, and the list and the plan on it speak of the same service.
///
/// <b>The drawing tool is outside git and cannot be tested from here, so this tests its input.</b> A
/// missing string would be drawn as an empty box, and a card whose plan is about another service than
/// the row that is picked would tell a stranger nothing - in an image only a stranger ever sees.
/// </summary>
public sealed class SocialCardGuards
{
    /// <summary>
    /// The row the card shows as picked, and the name Windows keeps that service under. The list shows
    /// the one and the plan the other, so only somebody who knows both can say that they belong together.
    /// </summary>
    private const string Picked = "Windows Management Instrumentation";
    private const string PickedService = "Winmgmt";

    private static readonly string[] Spoken =
    [
        "headline", "headline_accent", "badge", "lede", "platform", "licence", "footnote",
        "window_title", "window_count", "query", "plan_heading", "plan_notice", "plan_command", "plan_button",
    ];

    [Fact]
    public void The_words_are_complete_and_speak_of_one_service() => Assert.Empty(Faults(Card()));

    /// <summary>Each of these is a card somebody could save, and each has to be refused for its own reason.</summary>
    [Theory]
    [InlineData("a string that is gone", "plan_notice")]
    [InlineData("a plan about another service", "the plan is about Spooler")]
    [InlineData("a command about another service", "the command")]
    [InlineData("a button about another service", "the button")]
    [InlineData("another row picked", "the row picked")]
    [InlineData("a step without words", "plan_steps has an empty cell")]
    [InlineData("a row of two", "rows has a row that is not three across")]
    public void A_damaged_card_is_refused(string damage, string because)
    {
        var card = Card();
        switch (damage)
        {
            case "a string that is gone":
                card["plan_notice"] = " ";
                break;
            case "a plan about another service":
                card["plan_steps"]!.AsArray()[^1]![1] = "Spooler";
                card["plan_command"] = "bws stop Spooler --dependents";
                card["plan_button"] = "Stop Spooler";
                break;
            case "a command about another service":
                card["plan_command"] = "bws stop WinmgmtTypo --dependents";
                break;
            case "a button about another service":
                card["plan_button"] = "Stop Spooler";
                break;
            case "another row picked":
                card["rows"]!.AsArray()[^1]![0] = "Print Spooler";
                break;
            case "a step without words":
                card["plan_steps"]!.AsArray()[0] = new JsonArray("", "", "");
                break;
            case "a row of two":
                card["rows"]!.AsArray()[0]!.AsArray().RemoveAt(2);
                break;
        }

        Assert.Contains(Faults(card), fault => fault.Contains(because, StringComparison.Ordinal));
    }

    /// <summary>
    /// The number of quick fixes on the card is the number the program has.
    ///
    /// The one number on the card that a change in the program makes false, and nothing else would
    /// say so: the picture is not built, it is drawn once and served for months.
    /// </summary>
    [Fact]
    public void The_card_counts_the_quick_fixes_the_program_has()
    {
        var chip = Texts(Card()["chips"]!).Single(one => one.EndsWith(" quick fixes", StringComparison.Ordinal));
        var source = File.ReadAllText(Path.Combine(Repository.Root(), "src", "Bws.Core", "Tools", "QuickFixes.cs"));
        var fixes = Regex.Count(source, "public static QuickFix [A-Za-z]+ ", RegexOptions.None, TimeSpan.FromSeconds(5));

        Assert.True(fixes > 0, "QuickFixes.cs declares no fix this test can recognise, so it measured nothing.");
        Assert.Equal($"{fixes} quick fixes", chip);
    }

    private static List<string> Faults(JsonNode card) => [.. WordFaults(card), .. TableFaults(card, "rows"), .. TableFaults(card, "plan_steps"), .. ServiceFaults(card)];

    private static IEnumerable<string> WordFaults(JsonNode card)
    {
        foreach (var key in Spoken.Where(key => string.IsNullOrWhiteSpace((string?)card[key])))
        {
            yield return $"{key} is empty, and it is drawn on the card.";
        }

        var chips = Texts(card["chips"]!);
        if (chips.Count is < 6 or > 9 || chips.Exists(string.IsNullOrWhiteSpace))
        {
            yield return $"chips: the card has room for six to nine with words in each, and there are {chips.Count}.";
        }
    }

    /// <summary>Both tables are three across - name, status, startup type, and what is done, to what, why.</summary>
    private static IEnumerable<string> TableFaults(JsonNode card, string table)
    {
        var rows = card[table]!.AsArray().Select(row => Texts(row!)).ToList();
        if (rows.Count < 2)
        {
            yield return $"{table} needs at least two rows to say anything.";
        }

        if (rows.Exists(row => row.Count != 3))
        {
            yield return $"{table} has a row that is not three across.";
        }

        if (rows.Exists(row => row.Exists(string.IsNullOrWhiteSpace)))
        {
            yield return $"{table} has an empty cell.";
        }
    }

    private static IEnumerable<string> ServiceFaults(JsonNode card)
    {
        var picked = Said(card["rows"]!.AsArray()[^1]![0]);
        var heading = Said(card["plan_heading"]);
        if (picked != Picked || !heading.Contains(Picked, StringComparison.Ordinal))
        {
            yield return $"the row picked is '{picked}' and the heading is '{heading}'. Both speak of {Picked}.";
        }

        var asked = Said(card["plan_steps"]!.AsArray()[^1]![1]);
        if (asked != PickedService)
        {
            yield return $"the plan is about {asked}, and the row picked is the service {PickedService}.";
        }

        var command = Said(card["plan_command"]);
        if (command.Split(' ') is not ["bws", "stop", PickedService, ..])
        {
            yield return $"the command is '{command}', and the plan stops {PickedService}.";
        }

        var button = Said(card["plan_button"]);
        if (button != $"Stop {PickedService}")
        {
            yield return $"the button is '{button}', and the plan stops {PickedService}.";
        }
    }

    private static string Said(JsonNode? value) => (string?)value ?? "";

    private static List<string> Texts(JsonNode list) => [.. list.AsArray().Select(one => (string)one!)];

    private static JsonNode Card() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Repository.Root(), "site", "site.json")))!["social_image"]!["card"]!;
}
