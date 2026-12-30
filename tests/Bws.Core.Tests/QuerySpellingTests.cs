using Bws.Core.Querying;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>The one field somebody meant, when what they typed is no field.</summary>
public sealed class QuerySpellingTests
{
    [Theory]
    [InlineData("startup", "start")]
    [InlineData("starttype", "start")]
    [InlineData("strat", "start")]
    [InlineData("stats", "status")]
    [InlineData("sid", "sidtype")]
    [InlineData("acount", "account")]
    [InlineData("privilges", "privilege")]
    // Near none of them, or near two.
    [InlineData("xyzzy", null)]
    [InlineData("x", null)]
    [InlineData("depend", null)]
    [InlineData("require", null)]
    public void The_field_that_was_meant_is_named_and_a_guess_between_two_is_not(string typed, string? meant) =>
        Assert.Equal(meant, Problem(typed + ":1").Nearest);

    [Fact]
    [Trait("search", "weekly")]
    public void One_slip_in_the_name_of_a_field_never_leads_to_another_field()
    {
        var names = QueryFields.Names.Where(name => name.Length > 4).ToArray();

        Gen.Select(Gen.Int[0, names.Length - 1], Gen.Int[0, 40], Gen.Int[0, 2]).Searched(
            drawn =>
            {
                var name = names[drawn.Item1];
                var typed = Slipped(name, drawn.Item2 % (name.Length - 1), drawn.Item3);

                // What is left of start without its r is also how status begins, and then status is the better guess.
                return QueryFields.Find(typed) is not null
                    || QueryFields.Names.Any(other => other != name && other.StartsWith(typed, StringComparison.Ordinal))
                    || Problem(typed + ":1").Nearest is var nearest && (nearest is null || nearest == name);
            },
            new(2_000));

        static string Slipped(string name, int place, int slip) => slip switch
        {
            0 => name.Remove(place, 1),
            1 => name.Insert(place, name[place..(place + 1)]),
            _ => name[..place] + name[place + 1] + name[place] + name[(place + 2)..],
        };
    }

    private static QueryProblem Problem(string text) => Assert.Single(QueryParser.Parse(text).Problems);
}
