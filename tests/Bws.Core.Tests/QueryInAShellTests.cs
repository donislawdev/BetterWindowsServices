using Bws.Core.Planning;
using Bws.Core.Querying;
using Bws.Core.Tests.Fakes;

namespace Bws.Core.Tests;

/// <summary>
/// The line of a check as the window offers it. The promise is that the line asks what the window asked, wherever
/// somebody pastes it - and the part that could break it is a query with quotes in it, rewritten on the way.
/// </summary>
public sealed class QueryInAShellTests
{
    [Theory]
    [InlineData("start:auto", "start:auto")]

    // The quotes go, because the space inside them can carry a backslash instead.
    [InlineData("display:\"Print Spooler\"", "display:Print\\ Spooler")]
    [InlineData("start:auto !tag:\"night shift\"", "start:auto !tag:night\\ shift")]
    [InlineData("name:\"a,b\",c", "name:a\\,b,c")]

    // Here the quotes ARE the meaning: a service called any, and every entry that has a name.
    [InlineData("name:\"any\"", "name:\"any\"")]

    // A pattern and a path have backslashes and slashes of their own, so these go out as they were written.
    [InlineData("name:/\"a b\"/", "name:/\"a b\"/")]
    [InlineData("path:\"C:\\Program Files\"", "path:\"C:\\Program Files\"")]

    // A space no backslash can carry.
    [InlineData("display:\"a b\u00A0c\"", "display:\"a b\u00A0c\"")]

    // A backslash at the end is doubled, or it would swallow the mark the shell puts after it.
    [InlineData("path:C:\\Windows\\", "path:C:\\Windows\\\\")]
    [InlineData("path:C:\\Windows\\\\", "path:C:\\Windows\\\\")]
    public void A_query_is_written_for_a_command_line(string written, string expected) =>
        Assert.Equal(expected, QueryInAShell.Of(written));

    /// <summary>
    /// The line carries both queries in quotes, and says when only PowerShell 7 hands it over whole: a quote mark that
    /// had to stay is taken away by the others, and what is left asks something else without a word.
    /// </summary>
    [Theory]
    [InlineData("display:\"Print Spooler\" !type:driver", "status:running", "\"display:Print\\ Spooler !type:driver\" --expect \"status:running\"")]
    [InlineData("name:\"any\"", "status:running", "'name:\"any\"' --expect \"status:running\"")]
    [InlineData("name:any", "tag:\"none\"", "\"name:any\" --expect 'tag:\"none\"'")]
    public void The_line_of_a_check_says_which_shell_it_needs(string query, string expected, string line) =>

        // In single quotes here only because a quote mark had to stay inside.
        Assert.Equal(new CheckLine("bws check --query " + line, PowerShell7Only: line.Contains('\'', StringComparison.Ordinal)), EquivalentCommand.Check(query, expected));

    [Theory]
    [InlineData("  start:auto  ", "start:auto")]
    [InlineData("   ", "")]

    // A space with a backslash in front of it belongs to the word, and the gap after it does not.
    [InlineData("display:Print\\ ", "display:Print\\ ")]
    [InlineData(" display:Print\\   ", "display:Print\\ ")]

    // Here the backslashes are a pair, so the space is a gap again.
    [InlineData("path:C:\\Windows\\\\ ", "path:C:\\Windows\\\\")]
    [InlineData("path:C:\\Windows\\", "path:C:\\Windows\\")]
    public void Only_the_gaps_around_a_query_go(string written, string expected) =>
        Assert.Equal(expected, QueryMembers.Trimmed(written));

    [Fact]
    [Trait("search", "weekly")]
    public void A_rewritten_query_reads_and_picks_as_the_written_one()
    {
        IReadOnlyList<ScmEntry> entries = Specimens.All;
        var rewrites = 0;

        Queries.Shaped.Searched(
            text =>
            {
                var asked = QueryParser.Parse(text);

                if (!asked.IsValid)
                {
                    return true;
                }

                var sent = QueryInAShell.Of(text);
                var arrived = QueryParser.Parse(sent);

                if (text.Contains('"', StringComparison.Ordinal) && !sent.Contains('"', StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref rewrites);
                }

                return arrived.IsValid
                    && entries.All(entry => asked.Query!.Match(entry) == arrived.Query!.Match(entry));
            },
            new(20_000) { Print = text => $"<{text}> went out as <{QueryInAShell.Of(text)}> and asks something else" });

        // The canary: a property that never met a quoted query would hold whatever the rewriting did.
        Assert.True(rewrites > 0, "no query drawn here had quotes that could go, so nothing was tested");
    }

    [Fact]
    public void A_list_of_names_picks_exactly_those_entries()
    {
        // Every name here means something to the language when it is written bare - and one is the word that asks
        // for every entry with a name.
        string[] awkward = ["any", "a b", "a,b", "a*", "say \"hi\"", "C:\\x", "a\u00A0b", "=x", "!x", "/x/", "Spooler"];

        var entries = awkward.Append("SpoolerHelper").Append("Other").Select(name => Entries.Named(name, "Shown as " + name)).ToList();
        var picked = QueryParserTests.Valid(QueryMembers.Exactly(awkward)).Filter(entries);

        Assert.Equal(awkward, picked.Entries.Select(entry => entry.ServiceName));
        Assert.Equal("name:=Spooler,=\"a b\"", QueryMembers.Exactly(["Spooler", "a b"]));
    }
}
