using System.Text.Json;
using Bws.Core;
using Bws.Core.History;

namespace Bws.Cli.Tests;

/// <summary>
/// The same change made again and again on one line, <c>--full</c>, and <c>--since</c> - owner's decision of
/// 2026-12-22. The document a script reads never gathers, and that is asserted here too.
/// </summary>
[Collection(nameof(SharedConsole))]
public sealed class HistoryGroupingTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_same_change_made_again_is_one_line_with_how_many_and_since_when()
    {
        var (data, said, exit) = Asked([], Changed("BITS", 5), Changed("Spooler", 4), Changed("BITS", 1));
        var rows = Rows(data);

        Assert.Equal(ExitCode.Ok, exit);
        Assert.Equal(["LAST TIME", "TIMES", "FIRST TIME", "BY", "ENTRY", "CHANGE"], Cells(rows[0]));
        Assert.Equal([When(5), "2", When(1), "HOST\\USER", "BITS", "start type a -> b"], Cells(rows[1]));

        // A change made once has no "first time" of its own - an empty cell, not the same moment twice.
        Assert.Equal([When(4), "HOST\\USER", "Spooler", "start type a -> b"], Cells(rows[2]));
        Assert.Equal(3, rows.Length);
        Assert.Contains("--full lists each one", said, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_repeated_reads_exactly_as_it_always_has()
    {
        var (data, said, _) = Asked([], Changed("BITS", 5), Changed("Spooler", 4));

        Assert.Equal(["WHEN", "BY", "ENTRY", "CHANGE"], Cells(Rows(data)[0]));
        Assert.DoesNotContain("--full", said, StringComparison.Ordinal);
    }

    [Fact]
    public void A_change_nobody_knows_the_time_of_never_hides_in_a_line_that_says_when()
    {
        var (data, _, _) = Asked([], Changed("BITS", 5), Changed("BITS", null));
        var rows = Rows(data);

        Assert.Equal(["WHEN", "BY", "ENTRY", "CHANGE"], Cells(rows[0]));
        Assert.Equal([When(5), Texts.Of("cli.history.notRecorded")], rows.Skip(1).Select(row => Cells(row)[0]));
    }

    [Fact]
    public void Full_and_json_list_each_change()
    {
        ServiceChange[] changes = [Changed("BITS", 5), Changed("BITS", 1)];

        var (full, said, _) = Asked(["--full"], changes);

        Assert.Equal(3, Rows(full).Length);
        Assert.Equal(["WHEN", "BY", "ENTRY", "CHANGE"], Cells(Rows(full)[0]));
        Assert.DoesNotContain("--full", said, StringComparison.Ordinal);

        var (json, saidBesideJson, _) = Asked(["--json"], changes);

        Assert.Equal(2, JsonDocument.Parse(json!).RootElement.GetProperty("changes").GetArrayLength());
        Assert.DoesNotContain("--full", saidBesideJson, StringComparison.Ordinal);
    }

    [Fact]
    public void Since_leaves_what_is_older_out_of_the_table_and_of_the_document_and_says_from_when()
    {
        ServiceChange[] changes = [Changed("BITS", 5), Changed("BITS", 1), Changed("Spooler", -48), Changed("NoTime", null)];

        // The clock stands at noon and ten hours, so 6h is four hours past noon.
        var (table, said, _) = Asked(["--since", "6h"], changes);

        Assert.Contains("BITS", table, StringComparison.Ordinal);
        Assert.DoesNotContain("Spooler", table, StringComparison.Ordinal);
        Assert.DoesNotContain("TIMES", table, StringComparison.Ordinal);

        // A change the log holds no time for may belong here, so it is shown rather than quietly dropped - and
        // then "only since" would not be true of the table.
        Assert.Contains("NoTime", table, StringComparison.Ordinal);
        Assert.Contains(Texts.Of("cli.history.sinceAndUntimed", When(4)), said, StringComparison.Ordinal);
        Assert.DoesNotContain("Only changes since", said, StringComparison.Ordinal);
        Assert.Contains($"Only changes since {When(4)} are shown.", Asked(["--since", "6h"], changes[..3]).Said, StringComparison.Ordinal);

        var (json, _, _) = Asked(["--since=6h", "--json"], changes);
        var root = JsonDocument.Parse(json!).RootElement;

        Assert.Equal(["BITS", "NoTime"], root.GetProperty("changes").EnumerateArray().Select(change => change.GetProperty("serviceName").GetString()));
        Assert.Equal(["log", "changes"], root.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public void An_entry_nobody_touched_since_then_is_an_answer_and_not_a_name_nothing_answers_to()
    {
        // The manager below knows no entry at all, so a history asked of only the last six hours would call
        // this a typo - and the log itself says there is such an entry.
        var (data, said, exit) = Asked(["Spooler", "--since", "6h"], Changed("Spooler", -48));

        Assert.Equal(ExitCode.Ok, exit);
        Assert.Equal(string.Empty, data);
        Assert.Contains("It holds no start type change to Spooler since then.", said, StringComparison.Ordinal);

        Assert.Contains("It holds no start type change or installation since then.", Asked(["--since", "6h"]).Said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("soon")]
    [InlineData("0d")]
    [InlineData("2027-01-01")]
    [InlineData("01/12/2026")]
    public void A_time_nobody_can_look_back_to_ends_on_a_sentence_with_two_that_work(string typed)
    {
        var (data, said, exit) = Asked(["--since", typed], Changed("BITS", 5));

        Assert.Equal(ExitCode.Usage, exit);
        Assert.Null(data);
        Assert.Contains(typed + " is not a time to look back to.", said, StringComparison.Ordinal);
        Assert.Contains("24h", said, StringComparison.Ordinal);
        Assert.Contains("2026-12-01", said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("history", "--since=")]
    [InlineData("history", "--since")]
    [InlineData("history", "--since", "1d", "--since", "2d")]
    [InlineData("list", "--since", "1d")]
    [InlineData("snapshot", "diff", "a", "b", "--since", "1d")]
    public void Since_with_nothing_after_it_given_twice_or_on_another_command_is_refused(params string[] typed)
    {
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(typed)));
    }

    private static (string? Data, string Said, int Exit) Asked(string[] words, params ServiceChange[] changes)
    {
        var was = Console.Error;
        using var error = new StringWriter();

        Console.SetError(error);

        try
        {
            var log = new LogCoverage { Name = "System", ReachesBack = Noon.AddDays(-9), Overwritten = false, Full = false, Mode = LogMode.Circular };
            var (data, exit) = HistoryCommand.Run(
                CommandLine.Read(["history", .. words]), new Recorded(new ChangeHistory(log, changes)), new Still(), () => [], elevated: true);

            return (data, error.ToString(), exit);
        }
        finally
        {
            Console.SetError(was);
        }
    }

    private static string[] Rows(string? table) => table!.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static string[] Cells(string row) => row.Split("  ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string When(int hours) => HistoryText.When(Noon.AddHours(hours));

    private static ServiceChange Changed(string name, int? hours) => new()
    {
        At = hours is { } past ? Noon.AddHours(past) : null,
        Kind = ChangeKind.StartTypeChanged,
        ServiceName = name,
        By = new Actor("S-1-5-21-1-2-3-1001", "HOST\\USER"),
        Words = new WindowsWords("a", "b", null, null)
    };

    private sealed class Recorded(ChangeHistory history) : IChangeHistoryReader
    {
        public ChangeHistory Read() => history;
    }

    /// <summary>A clock standing ten hours past noon.</summary>
    private sealed class Still : IClock
    {
        public DateTimeOffset Now => Noon.AddHours(10);

        public TimeSpan Elapsed => TimeSpan.Zero;

        public void Wait(TimeSpan duration) => throw new NotSupportedException("The history waits for nothing.");
    }
}
