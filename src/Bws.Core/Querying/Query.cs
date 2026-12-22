namespace Bws.Core.Querying;

/// <summary>What a query decided about one entry.</summary>
/// <param name="Matched">Whether the entry belongs in the result.</param>
/// <param name="Unreadable">
/// Whether the answer rests on a field that could not be read. The entry still gets a
/// yes or a no, because a filter has to decide, but the caller now knows the decision was
/// made with something missing.
/// </param>
/// <param name="TooCostly">
/// Whether an expression ran out of time on this entry. Separate from
/// <paramref name="Unreadable"/> because the way out of it is different: one calls for
/// more permissions, the other for a cheaper expression.
/// </param>
/// <param name="Unvouched">
/// Whether the answer rests on a publisher the signature does not vouch for. Separate from
/// both above, and for the same reason they are separate from each other: the field was
/// read, so the way out is to look at the signature, not to ask for more rights. Since
/// 2026-10-06, security report S-6.
/// </param>
public readonly record struct QueryMatch(bool Matched, bool Unreadable, bool TooCostly, bool Unvouched)
{
    /// <summary>
    /// Whether one member turns the entry away on what was read, with nothing missing behind that answer - so
    /// the entry is out whatever the members with a reservation would have said.
    /// </summary>
    /// <remarks>
    /// The three reservations above belong to the whole decision, so on their own they cannot tell
    /// <c>status:running account:LocalSystem</c> on a stopped entry with an unreadable account - certainly out,
    /// the status says so - from the same query on a running one, which may or may not belong. A check has to
    /// tell those two apart (<see cref="QueryCheck"/>): it judges an entry that may belong, and must not judge
    /// one that does not. Since 2026-12-01.
    /// </remarks>
    public bool RuledOut { get; init; }
}

/// <summary>
/// The entries a query selected, and how much of that answer is trustworthy.
/// </summary>
/// <param name="Entries">What matched, in the order they arrived.</param>
/// <param name="Unreadable">
/// How many entries were judged against a field that could not be read. Above zero, the
/// result is partial and has to say so. This is the rule the whole language leans on:
/// without it, a query on a machine without the right permissions returns a short list
/// that looks like a complete answer.
/// </param>
/// <param name="TooCostly">
/// How many entries an expression ran out of time on. Above zero, those entries were
/// never really judged, and a quiet absence of results would be the worst way to report it.
/// </param>
/// <param name="Unvouched">
/// How many entries were judged on a publisher their signature does not vouch for. Above
/// zero, the result may hold a file that only claims a signer, or miss one - which in an
/// audit is the Microsoft file somebody changed after it was signed.
/// </param>
public sealed record QueryResult(IReadOnlyList<ScmEntry> Entries, int Unreadable, int TooCostly, int Unvouched);

/// <summary>
/// A query that has been read and compiled, ready to be run against entries.
///
/// Compiled once and then only asked questions. Patterns and wildcards are turned into
/// matchers at parse time, not per entry, because in the interface this runs over the
/// whole listing on every keystroke.
///
/// Evaluation never reaches out to the system. It works on what has already been read,
/// and a member about something that has not been read yet counts as unreadable rather
/// than triggering a fetch.
/// </summary>
public sealed class Query
{
    private readonly IReadOnlyList<QueryTerm> _terms;

    internal Query(IReadOnlyList<QueryTerm> terms) => _terms = terms;

    /// <summary>True for a query with nothing in it, which selects everything.</summary>
    public bool IsEmpty => _terms.Count == 0;

    /// <summary>
    /// What has to be read before this query can be answered, beyond what a listing reads.
    ///
    /// Asked before the listing is filtered, so that somebody writing <c>signed:no</c> gets
    /// an answer rather than an empty list. Without this the only honest reply to a query
    /// about an unread field is nothing at all - which reads exactly like "there are none",
    /// and is the failure this whole language is arranged to avoid.
    ///
    /// Per family rather than a single flag, because the families are nothing alike: one is
    /// measured in seconds and the other in fractions of a millisecond, so answering a
    /// question about memory by verifying every signature on the machine would be paying
    /// four thousand times over for something nobody asked about.
    /// </summary>
    public ExtraRead Needs =>
        _terms.Aggregate(ExtraRead.None, (needs, term) => needs | (term.Field?.Needs ?? ExtraRead.None));

    /// <summary>
    /// The words of this query that name no field, as they were written - each one searched across names and
    /// descriptions rather than asked of one field.
    /// </summary>
    /// <remarks>
    /// Exists for <c>bws check --expect</c>, since 2026-12-01, where such a word is a state written without its
    /// field far more often than a search: <c>running</c> meant as <c>status:running</c> would look for the text
    /// in every name and answer a different question from the one asked, without a sound.
    /// </remarks>
    public IReadOnlyList<string> WordsWithoutAField =>
        [.. _terms.Where(term => term.Field is null).SelectMany(term => term.Written)];

    /// <summary>
    /// The fields this query asks about, each once, in the order they were written - so an answer about an entry
    /// can say what those fields hold.
    /// </summary>
    public IReadOnlyList<string> Fields =>
        [.. _terms.Select(term => term.Field?.Name).OfType<string>().Distinct(StringComparer.Ordinal)];

    /// <summary>
    /// Whether this query asks for a value of a field, rather than only turning values of it away.
    ///
    /// <b>For joining something of one's own to a query somebody wrote.</b> Values of one field asked for are
    /// alternatives, so <c>type:driver</c> joined to <c>type:kernelDriver</c> widens the query instead of narrowing
    /// it. Values turned away narrow it whatever else is there.
    /// </summary>
    public bool AsksFor(string field) =>
        QueryFields.Find(field) is { } wanted && _terms.Any(term => !term.Negated && term.Field == wanted);

    /// <summary>
    /// Whether this query carries one value of one field, written the way a person would write
    /// it, on the side asked about.
    /// </summary>
    /// <remarks>
    /// Exists so that a control standing for a member can tell whether that member is in the
    /// text. Without it the window would have to find members in the text itself, which means a
    /// second copy of the scanner living in the interface and drifting from this one without a
    /// sound.
    ///
    /// <b>The general form, and since 2026-09-23 the only one.</b> It arrived on 2026-08-11 for the
    /// clickable filters of <c>A5</c>, which wanted more than the one question the drivers switch
    /// asked, in a shape nobody could choose before there were chips to choose it for. The
    /// narrower <c>Excludes</c> stayed beside it for how it read, lost its last caller when the
    /// switch moved to <c>QueryMembers</c>, and went on 2026-09-23 when DeadCodeGuards found it
    /// named only by its tests and by a comment still describing that caller.
    ///
    /// The shape the chips want is this: a chip stands for one member and has to know whether
    /// that member is already in the text,
    /// on the same side. <c>status:stopped</c> and <c>!status:stopped</c> are different chips
    /// and a question that could not tell them apart would light the wrong one.
    ///
    /// Asks about the value as WRITTEN rather than about what it compiled to, and that is the
    /// point rather than a shortcut: <c>type:driver</c> becomes two symbols, neither of them
    /// the word that was clicked, so a chip labelled "drivers" would answer to an exclusion of
    /// one driver kind. Spelling is folded the way the language folds it everywhere else, so
    /// <c>!TYPE:Driver</c> answers yes to <c>("type", "driver", true)</c>.
    ///
    /// <b>A shorthand is folded to the word it stands for, since 2026-12-08</b> - <c>start:auto</c>
    /// answers yes to <c>("start", "automatic", false)</c>. Before, the "automatic" chip stayed dark
    /// over a list filtered to exactly that, and clicking it wrote <c>start:auto,automatic</c>.
    /// <see cref="QueryField.Meant"/> folds only words of equal meaning, so the point above holds.
    /// </remarks>
    public bool Carries(string field, string value, bool negated)
    {
        var wanted = QueryFields.Find(field);

        if (wanted is null)
        {
            return false;
        }

        var spelling = wanted.Meant(value);

        foreach (var term in _terms)
        {
            if (term.Negated != negated || term.Field != wanted)
            {
                continue;
            }

            foreach (var written in term.Written)
            {
                if (wanted.Meant(written) == spelling)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The whole listing judged in one walk, with one budget for costly patterns (<see cref="Pass"/>).
    /// </summary>
    public QueryResult Filter(IReadOnlyList<ScmEntry> entries)
    {
        if (IsEmpty)
        {
            return new QueryResult(entries, Unreadable: 0, TooCostly: 0, Unvouched: 0);
        }

        var selected = new List<ScmEntry>(entries.Count);
        var unreadable = 0;
        var tooCostly = 0;
        var unvouched = 0;
        var pass = Pass();

        foreach (var entry in entries)
        {
            var match = pass.Match(entry);

            if (match.Matched)
            {
                selected.Add(entry);
            }

            if (match.Unreadable)
            {
                unreadable++;
            }

            if (match.TooCostly)
            {
                tooCostly++;
            }

            if (match.Unvouched)
            {
                unvouched++;
            }
        }

        return new QueryResult(selected, unreadable, tooCostly, unvouched);
    }

    /// <summary>
    /// One walk over a listing, which every entry of it is judged in - so a costly pattern has one budget
    /// for the whole listing rather than one per entry (logic report R10, 2026-10-27). Begin one per walk:
    /// the window narrows its rows through one, and <see cref="Filter"/> does.
    /// </summary>
    public QueryPass Pass() => new(this, new QueryBudget());

    /// <summary>
    /// Judges one entry against every member, as a walk of its own - a costly pattern has the whole
    /// budget for this one entry. A listing goes through <see cref="Pass"/>.
    /// </summary>
    public QueryMatch Match(ScmEntry entry) => Match(entry, new QueryBudget());

    /// <summary>
    /// Judges one entry against every member.
    ///
    /// Deliberately without short circuits across members. The order a person typed their
    /// members in must not change the answer, and that includes whether the answer admits
    /// to being partial. Stopping at the first member that rejects would make the
    /// admission depend on typing order, which is exactly the kind of difference nobody
    /// would ever find.
    /// </summary>
    internal QueryMatch Match(ScmEntry entry, QueryBudget budget)
    {
        var matched = true;
        var unreadable = false;
        var tooCostly = false;
        var unvouched = false;
        var ruledOut = false;

        foreach (var term in _terms)
        {
            var verdict = term.Field is null
                ? AcrossFreeSearch(term.Values, entry, budget)
                : AnyValue(term.Field, term.Values, entry, budget);

            unreadable |= verdict.Unreadable;
            tooCostly |= verdict.TooCostly;
            unvouched |= verdict.Unvouched;

            // A yes is always read: every reservation comes with a no, and a yes among alternatives means one
            // of them was read and matched. So an exclusion that matched turns the entry away for certain,
            // and a member that did not match does only when nothing stands behind its no.
            ruledOut |= term.Negated
                ? verdict.Matched
                : !verdict.Matched && !verdict.Unreadable && !verdict.TooCostly && !verdict.Unvouched;

            // An exclusion wins over anything that let the entry through. Somebody writes
            // an exclusion when they genuinely do not want to see the thing.
            //
            // An exclusion about a field nobody could read does not exclude, which is the
            // honest reading: there is no way to tell whether it applies. The entry stays
            // and the result reports itself as partial. The same holds for a publisher the
            // signature does not vouch for - security report S-6 is exactly this line.
            matched &= term.Negated ? !verdict.Matched : verdict.Matched;
        }

        return new QueryMatch(matched, unreadable, tooCostly, unvouched) { RuledOut = ruledOut };
    }

    private static Verdict AnyValue(QueryField field, IReadOnlyList<IQueryValue> values, ScmEntry entry, QueryBudget budget)
    {
        var verdict = Verdict.NoMatch;

        foreach (var value in values)
        {
            verdict = verdict.Or(value.Test(field, entry, budget));
        }

        return verdict;
    }

    private static Verdict AcrossFreeSearch(IReadOnlyList<IQueryValue> values, ScmEntry entry, QueryBudget budget)
    {
        var verdict = Verdict.NoMatch;

        foreach (var field in QueryFields.FreeSearch)
        {
            verdict = verdict.Or(AnyValue(field, values, entry, budget));
        }

        return verdict;
    }
}

/// <summary>
/// One walk of a query over a listing - every entry judged with the same budget for costly patterns, so
/// the walk as a whole is bounded rather than each entry (logic report R10). Not shared between walks and
/// not between threads: it is one walk's state.
/// </summary>
public sealed class QueryPass
{
    private readonly Query _query;
    private readonly QueryBudget _budget;

    internal QueryPass(Query query, QueryBudget budget)
    {
        _query = query;
        _budget = budget;
    }

    /// <summary>The next entry of the walk.</summary>
    public QueryMatch Match(ScmEntry entry) => _query.Match(entry, _budget);
}
