using Bws.Core.Querying;

namespace Bws.Core.Tests;

/// <summary>
/// Reading query text: what is accepted, what is refused, and what is merely unfinished.
///
/// The line between the last two is the one worth guarding. Validation runs on every
/// keystroke, so half-typed text passes through here constantly, and treating it as an
/// error would leave the search box red most of the time somebody is typing.
/// </summary>
public sealed class QueryParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_query_selects_everything(string? text)
    {
        var parsed = QueryParser.Parse(text);

        Assert.True(parsed.IsValid);
        Assert.True(parsed.Query!.IsEmpty);
    }

    [Fact]
    public void An_unknown_field_is_refused_and_the_real_ones_are_offered()
    {
        var problem = OneProblem("stat:running");

        Assert.Equal(QueryProblemKind.UnknownField, problem.Kind);
        Assert.Equal("stat", problem.Text);

        // The list is the point. "Unknown field" alone sends somebody guessing, and the
        // fix is one glance away if the alternatives come with the complaint.
        Assert.Equal(QueryFields.Names, problem.Alternatives);

        // And the one that was meant, when a single letter or two is missing. Nothing for a word that is near none of them.
        Assert.Equal("start", problem.Nearest);
        Assert.Null(OneProblem("xyzzy:1").Nearest);
    }

    /// <summary>
    /// In many search boxes a minus in front leaves things out. Here it was folded away with the ones inside a
    /// name, so -status:running found everything that IS running and ended with a code of success.
    /// </summary>
    [Theory]
    [InlineData("-status:running", "-status", "status")]
    [InlineData("--status:running", "--status", "status")]
    [InlineData("!-status:running", "-status", "status")]
    [InlineData("-depends-on:rpcss", "-depends-on", "depends-on")]
    [InlineData("spooler -status:running", "-status", "status")]
    [InlineData("-status:", "-status", "status")]
    public void A_minus_in_front_of_a_field_is_refused_and_the_field_is_named(string text, string written, string field)
    {
        var problem = OneProblem(text);

        Assert.Equal(QueryProblemKind.LeadingMinus, problem.Kind);
        Assert.Equal(written, problem.Text);
        Assert.Equal(field, problem.Field);

        // On the keystroke it is made, because the list under the box would be the opposite of what was meant.
        Assert.Equal(QueryProblemKind.LeadingMinus, Assert.Single(QueryParser.Parse(text, QueryInput.BeingTyped).Problems).Kind);
    }

    [Theory]
    [InlineData("-spooler")]
    [InlineData("depends-on:rpcss")]
    [InlineData("name:-x")]
    [InlineData("\"-status:running\"")]
    public void A_minus_anywhere_else_is_what_it_always_was(string text)
    {
        Assert.True(QueryParser.Parse(text).IsValid);
    }

    [Fact]
    public void A_minus_in_front_of_a_name_nobody_knows_is_an_unknown_name()
    {
        Assert.Equal(QueryProblemKind.UnknownField, OneProblem("-stat:running").Kind);
    }

    [Fact]
    public void A_misspelled_value_is_refused_with_the_nearest_real_one()
    {
        var problem = OneProblem("status:runing");

        Assert.Equal(QueryProblemKind.UnknownValue, problem.Kind);
        Assert.Equal("status", problem.Field);
        Assert.Equal("running", problem.Nearest);
        Assert.Contains("stopped", problem.Alternatives);
    }

    [Fact]
    public void A_value_nothing_resembles_is_refused_without_a_guess()
    {
        // A suggestion that is not actually close is worse than none: it sends somebody
        // off to try a value they never meant.
        var problem = OneProblem("status:zzzzzzzzzz");

        Assert.Equal(QueryProblemKind.UnknownValue, problem.Kind);
        Assert.Null(problem.Nearest);
    }

    [Theory]
    [InlineData("pid:abc")]
    [InlineData("pid:>x")]
    [InlineData("pid:1-")]
    [InlineData("pid:-5")]
    [InlineData("pid:2147483648")]
    public void A_number_that_is_not_one_is_refused(string text)
    {
        Assert.Equal(QueryProblemKind.BadNumber, OneProblem(text).Kind);
    }

    [Fact]
    public void A_range_that_ends_before_it_starts_is_refused_rather_than_matching_nothing()
    {
        // The transposition is easy to make and impossible to spot in the answer: the range
        // is satisfiable by no number at all, so the reply is an empty list, which reads as
        // "there are none" instead of "you wrote the ends the wrong way round".
        Assert.Equal(QueryProblemKind.BadNumber, OneProblem("pid:200-100").Kind);

        Assert.True(QueryParser.Parse("pid:100-200").IsValid);
        Assert.True(QueryParser.Parse("pid:100-100").IsValid);
    }

    [Fact]
    public void An_equals_sign_with_nothing_after_it_is_unfinished_rather_than_a_search_for_emptiness()
    {
        // Same reasoning as a colon with nothing after it, and the same boundary since
        // 2026-08-03: unfinished while somebody is typing, a mistake once they have stopped.
        var parsed = QueryParser.Parse("name:=", input: QueryInput.BeingTyped);

        Assert.True(parsed.IsValid);
        Assert.True(parsed.Query!.IsEmpty);
        Assert.True(parsed.Query.Match(Entries.Any).Matched);
    }

    [Fact]
    public void A_broken_expression_is_refused_and_says_what_the_engine_disliked()
    {
        var problem = OneProblem("name:/[unclosed/");

        Assert.Equal(QueryProblemKind.BadPattern, problem.Kind);
        Assert.Equal("[unclosed", problem.Text);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("name:\"\"")]
    [InlineData("status:\"\"")]
    [InlineData("name:spooler \"\"")]
    public void An_empty_pair_of_quotes_is_finished_and_says_nothing(string text)
    {
        // MEASURED on the real tool before this was a problem: `bws list --query '\"\"'` and
        // `--query 'name:\"\"'` each came back with all 810 entries and a code of success, so a
        // script with a typo in its query got the whole machine and a green light. Backlog item
        // 66, the same fault as the lone exclamation mark fixed the day before.
        //
        // The line this sits on is narrow and the test below holds the other side of it: nothing
        // after a colon is somebody still typing and stays tolerated. Quotes that were opened and
        // closed are not - the member is finished, and it asks for a value nothing has.
        var problem = OneProblem(text);

        Assert.Equal(QueryProblemKind.EmptyTerm, problem.Kind);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("name:\"\"")]
    public void An_empty_pair_of_quotes_is_finished_even_in_the_middle_of_typing(string text)
    {
        // The one shape that stays a mistake in a search box, and it is the reason the scanner
        // records WHERE an empty pair of quotes sat rather than the parser guessing from
        // punctuation. `status:` is a member somebody has not got to the end of. `name:""` is a
        // member they closed - the quotes are typed, the value is nothing, and no further
        // keystroke turns that into something.
        //
        // Without this, the window would drop it in silence and the box would show a filter that
        // filters nothing, which is exactly what the command line did until 2026-08-03.
        var problem = Assert.Single(QueryParser.Parse(text, input: QueryInput.BeingTyped).Problems);

        Assert.Equal(QueryProblemKind.EmptyTerm, problem.Kind);
    }

    [Fact]
    public void Quotes_around_something_are_still_ordinary_text()
    {
        // The other side of the line, and it is here so that a repair which simply refused every
        // pair of quotes would go red. Quoting is how a display name with a space in it is
        // searched for, which is an ordinary thing to want.
        var parsed = QueryParser.Parse("display:\"Print Spooler\"");

        Assert.True(parsed.IsValid);
        Assert.False(parsed.Query!.IsEmpty);
    }

    [Theory]
    [InlineData("name:")]
    [InlineData("")]
    public void A_wildcard_too_big_for_the_engine_is_refused_rather_than_thrown_over(string prefix)
    {
        // MEASURED 2026-08-03 before this was a problem at all: `bws list --query "name:*a*a..."`
        // ended the process with an unhandled NotSupportedException, a stack trace, and exit code
        // 0xE0434352 - a number outside the table of exit codes entirely. The linear engine
        // refuses a pattern whose automaton would pass ten thousand nodes, and about a thousand
        // repetitions of "*a" is enough to get there.
        //
        // Both shapes, because both reach the same place and only one of them looks like a
        // pattern: a member with a field name, and a bare word, which is what a search box holds.
        //
        // The property test next door cannot find this. It generates text up to forty characters
        // and the threshold is around two thousand, so the property is true of everything it will
        // ever produce.
        var problem = OneProblem(prefix + string.Concat(Enumerable.Repeat("*a", 1200)));

        Assert.Equal(QueryProblemKind.PatternTooComplex, problem.Kind);
    }

    [Fact]
    public void A_wildcard_the_engine_will_build_is_still_a_wildcard()
    {
        // The other side of the line above, and it is here so that a fix which simply refused
        // every wildcard would go red. Measured at the same time: four hundred repetitions build
        // without complaint, so the refusal is about size rather than about wildcards.
        var parsed = QueryParser.Parse("name:" + string.Concat(Enumerable.Repeat("*a", 400)));

        Assert.True(parsed.IsValid);
        Assert.False(parsed.Query!.IsEmpty);
    }

    [Fact]
    public void A_quote_that_never_closes_is_refused()
    {
        var problem = OneProblem("""name:"never closed""");

        Assert.Equal(QueryProblemKind.UnclosedQuote, problem.Kind);

        // Pointing at where it opened is what makes this fixable in a long query.
        Assert.StartsWith("\"never closed", problem.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_query_with_a_problem_produces_nothing_to_filter_with()
    {
        // Never a filter that silently does less than asked. The caller has to deal with
        // the problem, and cannot accidentally run a half-understood query.
        var parsed = QueryParser.Parse("status:runing name:spooler");

        Assert.False(parsed.IsValid);
        Assert.Null(parsed.Query);
    }

    [Theory]
    [InlineData("status:")]
    [InlineData("status: name:spooler")]
    [InlineData("sta")]
    public void A_member_still_being_typed_is_not_an_error(string text)
    {
        // Typing "status:running" passes through "sta", "status" and "status:" on the way.
        // None of those is a mistake, so none of them may light up red.
        //
        // SAID EXPLICITLY SINCE 2026-08-03, and the parameter is the whole of this test now.
        // The tolerance belongs to a search box and used to apply everywhere, which meant
        // `bws list --query "status:"` answered with every entry on the machine and a code of
        // success. A terminal has no keystrokes, so there is no "still being typed" in it.
        Assert.True(QueryParser.Parse(text, input: QueryInput.BeingTyped).IsValid);
    }

    [Theory]
    [InlineData("status:")]
    [InlineData("status: name:spooler")]
    [InlineData("name:=")]
    [InlineData("=")]
    public void The_same_text_is_a_mistake_once_nobody_is_typing_it_any_more(string text)
    {
        // The other side of the line above, and the reason the line exists. Owner's decision,
        // 2026-08-03: the command line refuses text that constrains nothing.
        //
        // This is the third repair of one fault and the one that closes it. `!!!` was named,
        // then the empty pair of quotes was named, and each time the next spelling turned up
        // within the hour. This stops asking which spellings are suspicious and asks whether
        // anything was understood at all.
        var problem = Assert.Single(QueryParser.Parse(text).Problems);

        Assert.Equal(QueryProblemKind.EmptyTerm, problem.Kind);
    }

    /// <summary>
    /// The value half of the same tolerance: the start of a value this field accepts, in the member
    /// somebody is typing at the end of the box, is not a mistake yet.
    ///
    /// <b>UX-GUI-011 of the audit of 2026-09-23.</b> Typing <c>status:running</c> one key at a time
    /// passed through <c>status:r</c> and <c>status:ru</c>, and each of them put "status has no value
    /// r" on the screen while the list under the box was offering <c>running</c> as the next word. A
    /// warning that is wrong on almost every keystroke is the one people learn to skip.
    ///
    /// <b>The start of a shorthand counts, since 2026-12-08.</b> "It accepts:" stopped offering
    /// <c>yes</c> beside <c>trusted</c>, and the tolerance asked that list - so <c>signed:y</c> on the way
    /// to <c>signed:yes</c>, a word that still works, said "no value y" until the last key.
    /// </summary>
    [Theory]
    [InlineData("status:r")]
    [InlineData("status:RU")]
    [InlineData("!status:runn")]
    [InlineData("signed:y")]
    [InlineData("signed:YE")]
    public void The_start_of_a_value_in_the_member_being_typed_is_not_an_error(string text)
    {
        var parsed = QueryParser.Parse(text, input: QueryInput.BeingTyped);

        Assert.True(parsed.IsValid, string.Join(" ", parsed.Problems.Select(problem => problem.Kind + " " + problem.Text)));

        // Passed over, the way status: is - not matched as though it were the whole value.
        Assert.True(parsed.Query!.IsEmpty);
    }

    [Fact]
    public void The_members_before_the_one_being_typed_still_answer()
    {
        var parsed = QueryParser.Parse("name:spooler start:dis", input: QueryInput.BeingTyped);

        Assert.True(parsed.IsValid);
        Assert.True(parsed.Query!.Carries("name", "spooler", negated: false));
        Assert.False(parsed.Query.Carries("start", "disabled", negated: false));
    }

    /// <summary>
    /// And where the tolerance ends, which is what keeps it from hiding a real mistake: a member
    /// nobody is typing any more, a value that is not the start of anything, a second value after a
    /// comma, a value somebody has moved on from with a comma, a value closed by a quote, and the
    /// command line, which has no keystrokes at all.
    ///
    /// <b>The closed quote came from a review of PR 10, 2026-09-23.</b> The scanner takes the quotes
    /// away, so <c>status:"r"</c> reached the tolerance as <c>status:r</c> and was passed over - a
    /// value somebody finished by closing the quotes around it, dropped as though it were half typed.
    /// </summary>
    [Theory]
    [InlineData("status:r start:manual", QueryInput.BeingTyped)]
    [InlineData("status:runnin ", QueryInput.BeingTyped)]
    [InlineData("status:rx", QueryInput.BeingTyped)]
    [InlineData("status:running,st", QueryInput.BeingTyped)]
    [InlineData("status:st,", QueryInput.BeingTyped)]
    [InlineData("status:\"r\"", QueryInput.BeingTyped)]
    [InlineData("!status:\"runn\"", QueryInput.BeingTyped)]
    [InlineData("status:r", QueryInput.Finished)]
    [InlineData("signed:y", QueryInput.Finished)]
    public void The_start_of_a_value_is_still_a_mistake_everywhere_else(string text, QueryInput input)
    {
        var problem = Assert.Single(QueryParser.Parse(text, input: input).Problems);

        Assert.Equal(QueryProblemKind.UnknownValue, problem.Kind);
    }

    [Fact]
    public void A_field_with_nothing_after_the_colon_is_ignored_rather_than_matching_nothing()
    {
        // While it is being typed. Taken literally it asks for entries whose status is the empty
        // string, which is an empty list dressed as an answer - so the member is passed over and
        // the rest of the text still answers.
        var parsed = QueryParser.Parse("status:", input: QueryInput.BeingTyped);

        Assert.True(parsed.IsValid);
        Assert.True(parsed.Query!.IsEmpty);
        Assert.True(parsed.Query.Match(Entries.Any).Matched);
    }

    /// <summary>
    /// A word made of nothing but exclamation marks is a mistake, not a filter that lets
    /// everything through.
    ///
    /// <b>The boundary between this and the test above is the whole point, and it is a real
    /// distinction rather than a line drawn somewhere.</b> <c>status:</c> is what a search box
    /// holds between the colon and the value, so calling it an error would flash red after every
    /// keystroke. <c>!</c> is not on the way to anything - it is finished, and it says nothing.
    ///
    /// Until 2026-08-03 both were dropped in silence and <c>bws list --query "!!!"</c> answered
    /// with all 810 entries and a code of success. A script with a typo in its query got the
    /// whole machine and a green light.
    ///
    /// <b>Written by example rather than left to the property test next door, and the mutation
    /// registry is why.</b> That property covers this and only reaches it when the generator
    /// happens to produce a string of nothing but exclamation marks, so removing the behaviour
    /// came back MISSED - the property was green on a build that had the defect back. A guard
    /// that catches sometimes is not a guard.
    /// </summary>
    [Theory]
    [InlineData("!")]
    [InlineData("!!")]
    [InlineData("!!!")]
    public void A_word_of_nothing_but_exclamation_marks_is_a_mistake(string text)
    {
        var parsed = QueryParser.Parse(text);

        Assert.False(parsed.IsValid);
        Assert.Contains(parsed.Problems, problem => problem.Kind == QueryProblemKind.EmptyTerm);
    }

    [Fact]
    public void Field_names_ignore_case()
    {
        Assert.True(Valid("Status:Running").Match(Entries.Any).Matched);
    }

    /// <summary>
    /// Every problem says where it stands, as the member it came from written exactly as it is in
    /// the text - spaces around it left out, quotes and a leading ! kept in. The window marks the
    /// place under the box with this, so a range that is off by one marks the wrong letters.
    /// </summary>
    [Theory]
    [InlineData("stat:running", "stat:running")]
    [InlineData("name:sql   stat:running", "stat:running")]
    [InlineData("  !status:runing  ", "!status:runing")]
    [InlineData("display:\"Print Spooler\" pid:abc", "pid:abc")]
    [InlineData("name:/[a/", "name:/[a/")]
    [InlineData("name:sql status:\"running", "\"running")]
    [InlineData("status:running,stx", "status:running,stx")]
    public void A_problem_says_which_member_of_the_text_it_is_about(string text, string marked)
    {
        var problem = QueryParser.Parse(text).Problems[0];

        Assert.NotNull(problem.At);
        Assert.Equal(marked, text[problem.At!.Value]);
    }

    /// <summary>Two mistakes are two places, each its own member and in the order they were written.</summary>
    [Fact]
    public void Two_problems_stand_in_two_places()
    {
        const string text = "stat:running name:sql pid:abc";

        var places = QueryParser.Parse(text).Problems.Select(problem => text[problem.At!.Value]).ToList();

        Assert.Equal(["stat:running", "pid:abc"], places);
    }

    /// <summary>
    /// The member somebody is still typing is passed over in the window, and so has no place to be
    /// marked - while the same text, finished, is a mistake with one.
    /// </summary>
    [Fact]
    public void A_member_still_being_typed_has_no_problem_and_so_no_place()
    {
        Assert.Empty(QueryParser.Parse("status:r", QueryInput.BeingTyped).Problems);
        Assert.Equal("status:", "status:"[QueryParser.Parse("status:", QueryInput.Finished).Problems[0].At!.Value]);
    }

    internal static Query Valid(string text)
    {
        var parsed = QueryParser.Parse(text);

        Assert.True(parsed.IsValid, $"Expected '{text}' to parse. Problems: {parsed.Problems.Count}.");

        return parsed.Query!;
    }

    private static QueryProblem OneProblem(string text)
    {
        var parsed = QueryParser.Parse(text);

        Assert.False(parsed.IsValid, $"Expected '{text}' to be refused.");

        return Assert.Single(parsed.Problems);
    }
}
