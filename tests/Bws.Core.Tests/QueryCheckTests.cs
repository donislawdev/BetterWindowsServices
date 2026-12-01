using Bws.Core.Querying;

namespace Bws.Core.Tests;

/// <summary>
/// What a check decides about each entry - <c>bws check</c>, backlog 556 part (c). The rule under every row:
/// a pass means "looked, and it is fine", never "could not tell".
/// </summary>
public sealed class QueryCheckTests
{
    /// <summary>
    /// Every pairing of a selection and an expectation that is certainly yes, certainly no or unsettled, on an
    /// entry whose account could not be read - so a member about the account is the unsettled one.
    /// </summary>
    [Theory]
    [InlineData("name:Spooler", "status:running", "passed")]
    [InlineData("name:Spooler", "status:stopped", nameof(CheckFinding.NotAsExpected))]
    [InlineData("name:Spooler", "account:LocalSystem", nameof(CheckFinding.Unconfirmed))]

    // An exclusion that cannot be judged lets the entry through a filter, and must not let it pass a check.
    [InlineData("name:Spooler", "!account:LocalSystem", nameof(CheckFinding.Unconfirmed))]

    // Whether it belongs is unsettled, and it is fine either way - so it is checked and passes.
    [InlineData("account:LocalSystem", "status:running", "passed")]
    [InlineData("account:LocalSystem", "status:stopped", nameof(CheckFinding.Undecided))]
    [InlineData("account:LocalSystem", "account:LocalSystem", nameof(CheckFinding.Undecided))]
    [InlineData("name:Nothing", "status:stopped", "not checked")]

    // One member turns it away for certain, so the reservation of another does not bring it back. Judged, it
    // would pass, and a query that picked nothing would answer yes.
    [InlineData("status:stopped account:LocalSystem", "status:running", "not checked")]
    [InlineData("!status:running account:LocalSystem", "status:running", "not checked")]
    public void Each_pairing_ends_where_failing_closed_puts_it(string selection, string expectation, string ending)
    {
        var result = QueryCheck.Run([Refused], QueryParserTests.Valid(selection), QueryParserTests.Valid(expectation));

        Assert.Equal(ending, Ending(result));
    }

    [Fact]
    public void A_check_of_nothing_is_a_no()
    {
        // The opposite of a listing, where an empty result is an answer. A monitor asking whether a service
        // that was uninstalled is running must not hear yes.
        var nothing = QueryCheck.Run([], selection: null, QueryParserTests.Valid("status:running"));
        var unmatched = QueryCheck.Run([Entries.Any], QueryParserTests.Valid("name:Nothing"), QueryParserTests.Valid("status:running"));

        Assert.False(nothing.AsExpected);
        Assert.False(unmatched.AsExpected);
        Assert.Equal(0, unmatched.Checked);

        // The canary: the same check with something in it is a yes, so the two above are about emptiness.
        Assert.True(QueryCheck.Run([Entries.Any], selection: null, QueryParserTests.Valid("status:running")).AsExpected);
    }

    [Fact]
    public void Without_a_selection_every_entry_is_checked_and_failures_keep_their_order()
    {
        var entries = new[]
        {
            Entries.Named("Alpha", "Alpha") with { Status = EntryStatus.Stopped },
            Entries.Named("Beta", "Beta"),
            Entries.Named("Gamma", "Gamma") with { Status = EntryStatus.Paused }
        };

        var result = QueryCheck.Run(entries, selection: null, QueryParserTests.Valid("status:running"));

        Assert.Equal(3, result.Checked);
        Assert.Equal(1, result.Passed);
        Assert.Equal(["Alpha", "Gamma"], result.Failures.Select(failure => failure.Entry.ServiceName));
        Assert.All(result.Failures, failure => Assert.Equal(CheckFinding.NotAsExpected, failure.Finding));
    }

    [Fact]
    public void An_expectation_is_asked_only_of_what_the_selection_let_through()
    {
        var entries = new[]
        {
            Entries.Named("Alpha", "Alpha") with { Status = EntryStatus.Stopped },
            Entries.Named("Beta", "Beta")
        };

        var result = QueryCheck.Run(entries, QueryParserTests.Valid("name:Beta"), QueryParserTests.Valid("status:running"));

        Assert.True(result.AsExpected);
        Assert.Equal(1, result.Checked);
    }

    /// <summary>An entry whose account was refused - the field the unsettled members ask about.</summary>
    private static ScmEntry Refused => Entries.Any with
    {
        Account = Reading<string>.Denied(Entries.AccessDenied, "access denied")
    };

    private static string Ending(CheckResult result) => result switch
    {
        { Checked: 0 } => "not checked",
        { Failures.Count: 0 } => "passed",
        _ => result.Failures.Single().Finding.ToString()
    };
}
