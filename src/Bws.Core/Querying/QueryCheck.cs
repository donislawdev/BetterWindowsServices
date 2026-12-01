namespace Bws.Core.Querying;

/// <summary>Why one entry failed a check (<see cref="QueryCheck"/>).</summary>
public enum CheckFinding
{
    /// <summary>The entry belongs to the check, everything the expectation asks about was read, and it is not so.</summary>
    NotAsExpected,

    /// <summary>
    /// The entry belongs to the check, and the expectation could not be settled on it: a field it asks about
    /// could not be read, a pattern ran out of time, or the signature does not vouch for a publisher.
    /// </summary>
    Unconfirmed,

    /// <summary>
    /// Whether the entry belongs to the check could not be settled, for one of the same three reasons, and it
    /// is not certainly as expected either - so it may be a failure nobody can see.
    /// </summary>
    Undecided
}

/// <summary>One entry that failed a check, and why.</summary>
public sealed record CheckFailure(ScmEntry Entry, CheckFinding Finding);

/// <summary>What a check found.</summary>
/// <param name="Checked">How many entries were checked, passed or not.</param>
/// <param name="Failures">Every entry that did not pass, in the order the entries arrived.</param>
public sealed record CheckResult(int Checked, IReadOnlyList<CheckFailure> Failures)
{
    /// <summary>How many of the checked entries are certainly as expected.</summary>
    public int Passed => Checked - Failures.Count;

    /// <summary>
    /// Whether the answer is yes: at least one entry was checked, and every one of them is as expected.
    /// </summary>
    /// <remarks>
    /// <b>A check of nothing is a no</b>, the opposite of a listing, where an empty result is an answer. A
    /// check is asked "is everything fine", and a check that found nothing to look at would say yes to a
    /// service that was uninstalled and to a name with a typo in it - the two things a monitor most needs
    /// to hear about.
    /// </remarks>
    public bool AsExpected => Checked > 0 && Failures.Count == 0;
}

/// <summary>
/// Whether every entry a selection picks out is as an expectation describes - <c>bws check</c>, since
/// 2026-12-01 (backlog 556 part c). Both are queries in the one language, so a check can ask about a start
/// type, an account or a signature as easily as about whether an entry is running.
/// </summary>
/// <remarks>
/// <b>Fails closed, and that is the whole design.</b> A green answer has to mean "looked, and it is fine",
/// never "could not tell" - rule 8 of the project, applied to a yes. So an entry the expectation could not
/// be settled on fails, and so does one whose place in the selection could not be settled unless it is
/// certainly fine either way: if it belongs, it passes, and if it does not, nothing was asked of it.
///
/// <b>Each query walks with a budget of its own</b> (<see cref="Query.Pass"/>), and the expectation walks
/// only over the entries the selection let through - so a costly pattern in one cannot spend the time of
/// the other.
/// </remarks>
public static class QueryCheck
{
    /// <summary>A selection that took the entry with nothing left unsettled.</summary>
    private static readonly QueryMatch Certainly = new(Matched: true, Unreadable: false, TooCostly: false, Unvouched: false);

    /// <summary>Checks the entries.</summary>
    /// <param name="entries">The entries to choose from.</param>
    /// <param name="selection">Which of them the check is about. Null for every one of them.</param>
    /// <param name="expected">What every chosen entry should be like.</param>
    public static CheckResult Run(IReadOnlyList<ScmEntry> entries, Query? selection, Query expected)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(expected);

        var choosing = selection?.Pass();
        var judging = expected.Pass();
        var count = 0;
        var failures = new List<CheckFailure>();

        foreach (var entry in entries)
        {
            var chosen = choosing?.Match(entry) ?? Certainly;

            // Certainly not in the selection - nothing is asked of it. Anything uncertain goes on, because
            // it may belong, and leaving it out would let a failure go unseen. Asked of the member that
            // turned it away rather than of the whole decision: a reservation from another member does not
            // bring back an entry one member already ruled out, and judging it would count a pass nobody
            // asked for.
            if (chosen.RuledOut)
            {
                continue;
            }

            count++;

            if (Finding(chosen, judging.Match(entry)) is { } finding)
            {
                failures.Add(new CheckFailure(entry, finding));
            }
        }

        return new CheckResult(count, failures);
    }

    /// <summary>Null when the entry passes.</summary>
    private static CheckFinding? Finding(QueryMatch chosen, QueryMatch judged)
    {
        if (judged.Matched && !Unsettled(judged))
        {
            return null;
        }

        if (Unsettled(chosen))
        {
            return CheckFinding.Undecided;
        }

        return Unsettled(judged) ? CheckFinding.Unconfirmed : CheckFinding.NotAsExpected;
    }

    /// <summary>
    /// Whether a decision rests on something missing. All three count the same here, because a check has one
    /// question to answer - is it certainly fine - and each of the three means "not certainly".
    /// </summary>
    private static bool Unsettled(QueryMatch match) => match.Unreadable || match.TooCostly || match.Unvouched;
}
