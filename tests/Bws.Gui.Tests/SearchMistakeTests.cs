using Bws.Core.Querying;
using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>What is said about a search that does not read, and the press that mends it.</summary>
public sealed class SearchMistakeTests
{
    private static SearchMistake? In(string typed) => SearchMistake.In(QueryAsTyped.Finished(typed));

    [Theory]
    [InlineData("acount:svc-sql", "There is no field called acount. Did you mean account?", "account:svc-sql")]
    [InlineData("staus:running", "There is no field called staus. Did you mean status?", "status:running")]
    [InlineData("status:runing", "status has no value runing. Did you mean running?", "status:running")]
    // Only the wrong word changes, wherever it stands.
    [InlineData("sql  status:runing start:manual", "status has no value runing. Did you mean running?", "sql  status:running start:manual")]
    [InlineData("!status:runing", "status has no value runing. Did you mean running?", "!status:running")]
    // The wrong value stands inside the name of the field too.
    [InlineData("file:fil", null, null)]
    public void One_press_mends_what_was_nearly_right(string typed, string? says, string? whole)
    {
        var mistake = In(typed);

        Assert.NotNull(mistake);
        Assert.Equal(Texts.Of("gui.query.listIsPrevious"), mistake.Meanwhile);

        if (says is not null)
        {
            Assert.Equal((says, whole), (mistake.What, mistake.Mended));
            Assert.StartsWith("Change to ", mistake.Mend, StringComparison.Ordinal);
        }
        else if (mistake.Mend.Length > 0)
        {
            Assert.StartsWith(typed[..(typed.IndexOf(':', StringComparison.Ordinal) + 1)], mistake.Mended, StringComparison.Ordinal);
            Assert.Null(In(mistake.Mended));
        }
    }

    [Fact]
    public void A_minus_in_front_becomes_the_sign_that_leaves_things_out()
    {
        var mistake = In("-status:running");

        Assert.NotNull(mistake);
        Assert.Equal("!status:running", mistake.Mended);
        Assert.Contains("minus", mistake.What, StringComparison.Ordinal);
    }

    /// <summary>With no word to offer the sentence is the whole one, with everything that is accepted, and there is no button.</summary>
    [Theory]
    [InlineData("xyzzy:1", "xyzzy")]
    [InlineData("name:\"open", "\"open")]
    [InlineData("pid:many", "many")]
    public void What_is_no_near_miss_is_explained_and_nothing_is_offered(string typed, string wrong)
    {
        var mistake = In(typed);

        Assert.NotNull(mistake);
        Assert.Equal((string.Empty, string.Empty), (mistake.Mend, mistake.Mended));
        Assert.Contains(wrong, mistake.What, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sql")]
    [InlineData("status:running,stopped !start:disabled")]
    public void A_search_that_reads_has_no_mistake(string typed) => Assert.Null(In(typed));

    /// <summary>
    /// Whatever is typed: the press leaves one mistake fewer, and touches nothing but the word it named. A press that
    /// promised to mend a search and changed something else would be the program asking its own question.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_mended_search_has_one_mistake_fewer_and_the_rest_as_it_was()
    {
        var word = Gen.OneOf(
            Gen.OneOf("status", "staus", "acount", "-start", "!strat", "name", "pid", "xyzzy", "display"),
            Gen.String[Gen.Char["staurn-!\",*/() "], 0, 6]);
        var value = Gen.OneOf(
            Gen.OneOf("running", "runing", "stoped,running", "auto", "\"a b\"", "?", "any"),
            Gen.String[Gen.Char["runig-,\"*/ "], 0, 8]);
        var member = Gen.Select(word, Gen.OneOf([":", "", ": ", "::"]), value, (name, colon, what) => name + colon + what);

        member.Array[0, 4].Select(members => string.Join(' ', members)).Searched(
            typed =>
            {
                var before = QueryAsTyped.Finished(typed);
                if (SearchMistake.In(before) is not { Mend.Length: > 0 } mistake)
                {
                    return true;
                }

                var problems = before.Parsed.Problems;
                var after = QueryAsTyped.Finished(mistake.Mended).Parsed.Problems;
                Assert.True(after.Count < problems.Count, $"\"{typed}\" became \"{mistake.Mended}\"");

                var at = problems[0].At!.Value;
                Assert.StartsWith(typed[..at.Start.Value], mistake.Mended, StringComparison.Ordinal);
                Assert.EndsWith(typed[at.End.Value..], mistake.Mended, StringComparison.Ordinal);

                return true;
            },
            new(2_000));
    }
}
