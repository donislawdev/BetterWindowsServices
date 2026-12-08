using Bws.Core.Querying;

namespace Bws.Core.Tests;

/// <summary>
/// A shorthand - <c>auto</c> for <c>automatic</c>, <c>yes</c> for <c>trusted</c> - is accepted when
/// typed, left out of every list that offers values to a person, and read as the word it stands for
/// by every control that asks whether a query carries a value.
///
/// <b>The owner's question of 2026-12-08:</b> the start type heading offered "auto" and "automatic"
/// one under the other, "and they are the same thing". They are, and the language keeps both because
/// <c>start:auto</c> is in scripts, in the README and in the help - so the fix is in what is OFFERED
/// and in how a tick reads the box, never in what is accepted.
/// </summary>
public sealed class QueryShorthandTests
{
    /// <summary>
    /// Every value marked as a shorthand has a twin left unmarked with the same symbols, and no two
    /// unmarked values of one field mean the same.
    ///
    /// <b>Why the marks are checked rather than trusted:</b> the mark is written by hand, because only
    /// a person can say which of two equal words is the one to keep. A shorthand with no twin would
    /// vanish from every list with nothing on offer in its place, and an unmarked pair would put two
    /// words for one meaning back in front of a person - the complaint this exists to close.
    /// </summary>
    [Fact]
    public void Every_shorthand_has_one_twin_and_no_two_offered_values_mean_the_same()
    {
        var problems = MarkProblems(QueryFields.All);

        Assert.True(
            problems.Count == 0,
            "The shorthand marks in QueryValueNames disagree with what the values mean:"
            + Environment.NewLine + string.Join(Environment.NewLine, problems));

        // The canary, so a green run above means the check can see something: a table with an
        // unmarked pair and a shorthand without a twin. The pair is reported from both of its sides
        // and the lonely shorthand once, so three.
        var broken = new QueryField
        {
            Name = "canary",
            Kind = QueryFieldKind.Enumeration,
            OutcomeOf = _ => ReadOutcome.Present,
            Values =
            [
                new QueryValueName("automatic", "automatic"),
                new QueryValueName("auto", "automatic"),
                new QueryValueName("lonely", "nobody") { Shorthand = true }
            ]
        };

        Assert.Equal(3, MarkProblems([broken]).Count);
    }

    [Fact]
    public void A_list_of_values_offers_the_word_the_cells_say_and_not_its_shorthand()
    {
        var start = QueryFields.ValuesOf("start");

        Assert.Contains("automatic", start, StringComparer.Ordinal);
        Assert.DoesNotContain("auto", start, StringComparer.Ordinal);

        var signed = QueryFields.ValuesOf("signed");

        Assert.Contains("trusted", signed, StringComparer.Ordinal);
        Assert.DoesNotContain("yes", signed, StringComparer.Ordinal);

        // "no" is a group of five, not a second word for one of them, so it stays on offer.
        Assert.Contains("no", signed, StringComparer.Ordinal);
    }

    [Fact]
    public void A_shorthand_typed_is_still_read_exactly_as_the_word_it_stands_for()
    {
        Assert.True(QueryParser.Parse("start:auto").IsValid);
        Assert.True(QueryParser.Parse("signed:yes").IsValid);
        Assert.True(QueryParser.Parse("start:AUTO,manual").IsValid);
    }

    /// <summary>
    /// A tick or a chip lights over a query that means its value, whichever of the two words was typed.
    ///
    /// <b>Equal meaning and never overlap</b>, both halves asked: <c>signed:no</c> covers notSigned and
    /// four more, and a chip labelled "not signed" lit by it would say the query asks for one thing
    /// when it asks for five.
    /// </summary>
    [Theory]
    [InlineData("start:auto", "start:automatic", true)]
    [InlineData("start:automatic", "start:auto", true)]
    [InlineData("START:Auto", "start:automatic", true)]
    [InlineData("signed:yes", "signed:trusted", true)]
    [InlineData("!start:auto", "!start:automatic", true)]
    [InlineData("!start:auto", "start:automatic", false)]
    [InlineData("start:manual,auto", "start:automatic", true)]
    [InlineData("signed:no", "signed:notSigned", false)]
    [InlineData("type:driver", "type:kernelDriver", false)]
    [InlineData("start:delayed", "start:automatic", false)]
    public void A_query_carries_a_value_when_it_means_it(string text, string asked, bool carries)
    {
        // The asked member written the way a chip writes it, taken apart here so each row reads as two
        // members side by side.
        var negated = asked.StartsWith('!');
        var (field, value) = (asked.TrimStart('!').Split(':')[0], asked.Split(':')[1]);

        Assert.Equal(carries, QueryParserTests.Valid(text).Carries(field, value, negated));
    }

    /// <summary>
    /// Unticking a value takes out whatever lit the tick - the shorthand as well, alone, inside a list,
    /// and beside its twin.
    /// </summary>
    [Theory]
    [InlineData("start:auto status:running", "status:running")]
    [InlineData("status:running start:auto", "status:running")]
    [InlineData("start:manual,auto", "start:manual")]
    [InlineData("start:auto,automatic", "")]
    [InlineData("start:auto,manual,automatic", "start:manual")]
    public void Unticking_a_value_takes_its_shorthand_out_too(string text, string left)
    {
        Assert.Equal(left, QueryMembers.Without(text, "start", "automatic", negated: false));
    }

    /// <summary>
    /// "It accepts:" lists the offered words, and the nearest word to a typo is searched among all of
    /// them, so a typo of the shorthand still gets an answer that works.
    /// </summary>
    [Fact]
    public void A_wrong_value_is_answered_with_the_offered_words_and_the_nearest_of_any()
    {
        var problem = Assert.Single(QueryParser.Parse("start:automatik").Problems);

        Assert.Equal(QueryProblemKind.UnknownValue, problem.Kind);
        Assert.Equal(QueryFields.ValuesOf("start"), problem.Alternatives);
        Assert.Equal("automatic", problem.Nearest);
    }

    /// <summary>One line per value whose mark disagrees with what it means.</summary>
    private static List<string> MarkProblems(IEnumerable<QueryField> fields)
    {
        var problems = new List<string>();

        foreach (var field in fields)
        {
            var offered = field.Values.Where(value => !value.Shorthand).ToList();

            foreach (var value in field.Values)
            {
                var twins = offered.Count(other => other != value && Same(other, value));

                if (value.Shorthand && twins != 1)
                {
                    problems.Add($"  {field.Name}:{value.Text} is marked as a shorthand and has {twins} unmarked values meaning the same");
                }

                if (!value.Shorthand && twins > 0)
                {
                    problems.Add($"  {field.Name}:{value.Text} means the same as another value on offer, so one of them is a shorthand");
                }
            }
        }

        return problems;
    }

    private static bool Same(QueryValueName one, QueryValueName other) =>
        one.Symbols.Order(StringComparer.Ordinal).SequenceEqual(other.Symbols.Order(StringComparer.Ordinal));
}
