using System.Text.Json;
using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>bws check</c> - backlog 556 part (c), the owner's decision D1 of 2026-12-01: how the verb is read, what
/// it refuses before the manager is opened, and both shapes of its answer.
/// </summary>
public sealed class CheckCommandTests
{
    [Fact]
    public void A_name_or_a_query_is_read_with_the_expectation_beside_it()
    {
        var named = CommandLine.Read(["check", "Spooler", "--expect", "status:running"]);
        var queried = CommandLine.Read(["CHECK", "--query", "start:auto", "--expect=status:running !start:delayed"]);

        Assert.True(named.NothingWrong);
        Assert.Equal(CommandKind.Check, named.Kind);
        Assert.Equal("Spooler", named.ServiceName);
        Assert.Equal("status:running", named.Expect);
        Assert.False(named.IsWrite);

        Assert.True(queried.NothingWrong);
        Assert.Equal(string.Empty, queried.ServiceName);
        Assert.Equal("start:auto", queried.Query);
        Assert.Equal("status:running !start:delayed", queried.Expect);
    }

    [Theory]
    [InlineData("--expect")]
    [InlineData("--expect=")]
    [InlineData("--expect=   ")]
    public void An_expectation_with_nothing_in_it_is_a_value_missing(string written)
    {
        // An empty expectation would expect nothing and pass everything - a green light on a typo.
        var read = CommandLine.Read(["check", "Spooler", written]);

        Assert.Equal(["--expect"], read.Incomplete);
        Assert.Null(read.Expect);
    }

    [Fact]
    public void An_expectation_given_twice_or_on_another_verb_is_refused()
    {
        Assert.Equal(["--expect"], CommandLine.Read(["check", "Spooler", "--expect", "a:b", "--expect=c:d"]).Repeated);
        Assert.Equal(["--expect"], CommandLine.Read(["list", "--expect", "status:running"]).Misplaced);
    }

    [Fact]
    public void A_note_reads_exactly_as_it_did_before_it_moved_beside_the_expectation()
    {
        // --note moved out of CommandLine.Read on 2026-12-01. An empty note is a note, which is not none.
        Assert.Equal(string.Empty, CommandLine.Read(["snapshot", "create", "--note="]).Note);
        Assert.Equal(string.Empty, CommandLine.Read(["snapshot", "create", "--note", ""]).Note);
        Assert.Equal("-before the upgrade", CommandLine.Read(["snapshot", "create", "--note", "-before the upgrade"]).Note);
        Assert.Null(CommandLine.Read(["snapshot", "create"]).Note);
        Assert.Equal(["--note"], CommandLine.Read(["snapshot", "create", "--note"]).Incomplete);
        Assert.Equal(["--note"], CommandLine.Read(["snapshot", "create", "--note", "--json"]).Incomplete);
    }

    [Theory]
    [InlineData("check Spooler --query start:auto --expect status:running")]
    [InlineData("check --expect status:running")]
    [InlineData("check Spooler")]
    [InlineData("check --query start:auto")]
    public void A_check_missing_what_to_check_or_what_to_expect_is_refused_before_the_manager(string line)
    {
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(line.Split(' '))));
    }

    [Fact]
    public void A_whole_check_is_not_refused()
    {
        // The canary for the row above: the refusals are about what is missing, not about the verb.
        Assert.Null(Refusals.Answer(CommandLine.Read(["check", "Spooler", "--expect", "status:running"])));
        Assert.Null(Refusals.Answer(CommandLine.Read(["check", "--query", "start:auto", "--expect", "status:running"])));
    }

    [Theory]
    [InlineData("running")]
    [InlineData("status:running running")]
    [InlineData("status:runing")]
    public void An_expectation_with_a_word_naming_no_field_or_a_mistake_in_it_ends_with_code_2(string expectation)
    {
        var expected = CheckCommand.Expected(CommandLine.Read(["check", "Spooler", "--expect", expectation]), out var refused);

        Assert.Null(expected);
        Assert.Equal(ExitCode.Usage, refused);
    }

    [Fact]
    public void A_good_expectation_is_read_and_every_other_verb_has_none()
    {
        var expected = CheckCommand.Expected(CommandLine.Read(["check", "Spooler", "--expect", "status:running"]), out var refused);
        var none = CheckCommand.Expected(CommandLine.Read(["list"]), out var notAsked);

        Assert.NotNull(expected);
        Assert.Null(refused);
        Assert.Null(none);
        Assert.Null(notAsked);
    }

    [Fact]
    public void The_words_say_the_verdict_first_and_then_each_entry_that_failed()
    {
        var options = CommandLine.Read(["check", "--query", "start:auto", "--expect", "status:running"]);
        var stopped = Entries.Plain("Spooler", "Print Spooler") with { Status = EntryStatus.Stopped };

        Assert.Equal("As expected: 3 checked, 3 passed.", CheckCommand.Text(new CheckResult(3, []), options));

        Assert.Equal(
            string.Join(
                Environment.NewLine,
                "Not as expected: 5 checked, 2 failed.",
                "  Spooler (Stopped) is not as --expect says.",
                "  Spooler (Stopped) is unconfirmed: part of what --expect asks about could not be read or verified, or took too long to work out. If this prompt is not elevated, an elevated one may be able to read it."),
            CheckCommand.Text(
                new CheckResult(5, [new(stopped, CheckFinding.NotAsExpected), new(stopped, CheckFinding.Unconfirmed)]),
                options));
    }

    [Fact]
    public void Nothing_checked_says_why_in_place_of_a_count()
    {
        var named = CommandLine.Read(["check", "Spoler", "--expect", "status:running"]);
        var queried = CommandLine.Read(["check", "--query", "name:x", "--expect", "status:running"]);

        Assert.Equal(
            "Not as expected: there is no entry called Spoler, so nothing was checked. bws list shows every entry.",
            CheckCommand.Text(new CheckResult(0, []), named));

        Assert.Equal(
            "Not as expected: nothing matched --query, so nothing was checked.",
            CheckCommand.Text(new CheckResult(0, []), queried));
    }

    [Fact]
    public void The_document_carries_the_verdict_first_and_every_count()
    {
        var stopped = Entries.Plain("Spooler", "Print Spooler") with { Status = EntryStatus.Stopped };
        var root = JsonDocument.Parse(CheckCommand.Json(new CheckResult(2, [new(stopped, CheckFinding.Undecided)]))).RootElement;

        Assert.Equal(["asExpected", "checked", "passed", "failed"], root.EnumerateObject().Select(key => key.Name));
        Assert.False(root.GetProperty("asExpected").GetBoolean());
        Assert.Equal(2, root.GetProperty("checked").GetInt32());
        Assert.Equal(1, root.GetProperty("passed").GetInt32());

        var failure = root.GetProperty("failed").EnumerateArray().Single();

        Assert.Equal(["serviceName", "status", "finding"], failure.EnumerateObject().Select(key => key.Name));
        Assert.Equal("Spooler", failure.GetProperty("serviceName").GetString());
        Assert.Equal("Undecided", failure.GetProperty("finding").GetString());
    }

    [Fact]
    public void A_name_is_found_the_way_the_manager_compares_names()
    {
        var options = CommandLine.Read(["check", "SPOOLER", "--expect", "status:running"]);
        var entries = new[] { Entries.Plain("Spooler", "Print Spooler"), Entries.Plain("SpoolerHelper", "Helper") };

        var result = CheckCommand.Judge(entries, options, QueryParser.Parse(null).Query!, CheckCommand.Expected(options, out _)!);

        // One, not two: the internal name, whole, case-insensitively - never a part of it.
        Assert.Equal(1, result.Checked);
        Assert.True(result.AsExpected);
    }
}
