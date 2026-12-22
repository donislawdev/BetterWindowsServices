using Bws.Core.Querying;

namespace Bws.Core.Tests;

/// <summary>
/// The part of a check the command line and the window share: what may be asked, which entries it is about, and
/// which costly families are read over how many of them.
/// </summary>
public sealed class CheckReadingTests
{
    private static readonly IReadOnlyList<ScmEntry> Three =
    [
        Entries.Named("Spooler", "Print Spooler"),
        Entries.Named("SpoolerHelper", "Helper"),
        Entries.Named("Other", "Other")
    ];

    [Theory]
    [InlineData("status:running", null)]
    [InlineData(null, ExpectationFault.Empty)]
    [InlineData("   ", ExpectationFault.Empty)]
    [InlineData("running", ExpectationFault.WordsWithoutAField)]
    [InlineData("status:running running", ExpectationFault.WordsWithoutAField)]
    [InlineData("status:runing", ExpectationFault.Mistaken)]

    // Half written, and an expectation is finished when it is asked about - so this is a mistake, not nothing.
    [InlineData("status:", ExpectationFault.Mistaken)]
    public void An_expectation_is_read_or_says_why_not(string? text, ExpectationFault? fault)
    {
        var read = CheckExpectation.Read(text);

        Assert.Equal(fault, read.Fault);
        Assert.Equal(fault is null, read.Query is not null);
        Assert.Equal(fault == ExpectationFault.Mistaken, read.Problems.Count > 0);
    }

    [Fact]
    public void A_name_is_the_whole_internal_name_without_case()
    {
        var result = CheckReading.Run(Three, CheckSubject.Named("SPOOLER"), QueryParserTests.Valid("status:running"), Untouched);

        // One, not two: never a part of the name. The canary is the query, which does find both.
        Assert.Equal(1, result.Checked);
        Assert.Equal(2, CheckReading.Run(Three, CheckSubject.Picked(QueryParserTests.Valid("name:spooler")), QueryParserTests.Valid("status:running"), Untouched).Checked);
    }

    /// <summary>
    /// What is read over the whole machine and what only over the entries the check may judge. Memory is always the
    /// first - it counts who shares a process - and signatures are the first only when they choose the entries.
    /// </summary>
    [Theory]
    [InlineData("name:Other", "status:running", new[] { ExtraRead.None, ExtraRead.None })]
    [InlineData("name:Other", "signed:yes", new[] { ExtraRead.None, ExtraRead.Signatures })]
    [InlineData("signed:yes", "status:running", new[] { ExtraRead.Signatures, ExtraRead.None })]
    [InlineData("name:Other", "memory:>1kb", new[] { ExtraRead.Memory, ExtraRead.None })]
    [InlineData("name:Other", "memory:>1kb signed:yes", new[] { ExtraRead.Memory, ExtraRead.Signatures })]
    public void A_costly_family_is_read_over_as_few_entries_as_it_can_be(string selection, string expected, ExtraRead[] overAllThenFew)
    {
        var asked = new List<(int Entries, ExtraRead Families)>();

        _ = CheckReading.Run(
            Three,
            CheckSubject.Picked(QueryParserTests.Valid(selection)),
            QueryParserTests.Valid(expected),
            (entries, families) =>
            {
                asked.Add((entries.Count, families));

                return entries;
            });

        // Over a query that chooses by an unread field nothing is ruled out, so there the few are all three.
        var few = overAllThenFew[0].HasFlag(ExtraRead.Signatures) ? 3 : 1;

        Assert.Equal([(3, overAllThenFew[0]), (few, overAllThenFew[1])], asked);
    }

    [Fact]
    public void A_query_names_the_fields_it_asks_about_and_those_it_asks_for()
    {
        var query = QueryParserTests.Valid("Status:running !type:driver spooler status:stopped start:auto");

        Assert.Equal(["status", "type", "start"], query.Fields);
        Assert.True(query.AsksFor("status"));

        // Turned away is not asked for, and neither is a word that names no field.
        Assert.False(query.AsksFor("type"));
        Assert.False(query.AsksFor("name"));
        Assert.False(query.AsksFor("nonsense"));
    }

    private static IReadOnlyList<ScmEntry> Untouched(IReadOnlyList<ScmEntry> entries, ExtraRead families) => entries;
}
