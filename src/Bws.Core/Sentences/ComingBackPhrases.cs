using System.Globalization;
using Bws.Core.Planning;

namespace Bws.Core.Sentences;

/// <summary>
/// Who Windows starts again after a process ends, when, and on which of its failures - put together once for the window
/// and the command line. The words are each interface's own (<see cref="Sentence"/>).
/// </summary>
/// <param name="said">How the interface says a sentence, out of its own language file.</param>
public sealed class ComingBackPhrases(Func<Sentence, string> said)
{
    /// <summary>The units a recovery is said in, so a plan and an entry's details say "1 h" and "120 s" the same way.</summary>
    private readonly RecoveryPhrases _recovery = new(said);

    /// <summary>
    /// An entry's name with the delays its recovery list restarts it after, and since 2026-10-07 the failures it does so
    /// on when not every one - or the bare name when there are none to say.
    /// </summary>
    public string Later(string serviceName, IReadOnlyList<RecoveryRestart> restarts) =>
        restarts.FirstOrDefault(one => string.Equals(one.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase))
            is { After.Count: > 0 } restart
            ? When(serviceName, restart)
            : serviceName;

    /// <summary>
    /// When the count starts again, one clause per reset period among the entries restarted on some failures only - or
    /// null when every entry is restarted on every failure, and there is nothing to add to the sentence.
    /// </summary>
    public string? Counted(IReadOnlyList<RecoveryRestart> restarts)
    {
        string[] clauses =
        [
            .. restarts
                .Where(one => one.Only is not null)
                .GroupBy(one => one.Only!.ResetPeriod)
                .Select(same => Clause([.. same.Select(one => one.ServiceName)], same.Key))
        ];

        return clauses.Length == 0 ? null : string.Join(", ", clauses);
    }

    private string When(string serviceName, RecoveryRestart restart) => restart.Only switch
    {
        null => Say("plan.recovery.later", serviceName, Delays(restart.After)),
        { AndLater: true } only => Say("plan.recovery.laterOrLater", serviceName, Delays(restart.After), Failures(only)),
        { } only => Say("plan.recovery.laterOnly", serviceName, Delays(restart.After), Failures(only))
    };

    /// <summary>
    /// "1", "1 or 2", "1, 2 or 3" - and for a list whose last item repeats, "2" or "1, 3", which the sentence ends with
    /// "or later".
    /// </summary>
    private string Failures(SomeFailures only)
    {
        string[] numbers = [.. only.Numbers.Select(number => number.ToString(CultureInfo.InvariantCulture))];

        return only.AndLater ? string.Join(", ", numbers) : Either(numbers);
    }

    /// <summary>
    /// "60 s", or "1 s, 2 s, 4 s, 8 s or 16 s" - every delay, because which item runs depends on a count of failures
    /// nothing hands out (<see cref="RecoveryRestart"/>).
    /// </summary>
    private string Delays(IReadOnlyList<TimeSpan> after) => Either([.. after.Select(_recovery.Seconds)]);

    private string Either(string[] any) =>
        any.Length == 1 ? any[0] : Say("plan.recovery.either", string.Join(", ", any[..^1]), any[^1]);

    private string Clause(IReadOnlyList<string> names, TimeSpan resetPeriod) =>
        (names.Count == 1, resetPeriod == Timeout.InfiniteTimeSpan) switch
        {
            (true, true) => Say("plan.recovery.countAtBoot.one", names[0]),
            (false, true) => Say("plan.recovery.countAtBoot.many", Both(names)),
            (true, false) => Say("plan.recovery.count.one", names[0], _recovery.Period(resetPeriod)),
            (false, false) => Say("plan.recovery.count.many", Both(names), _recovery.Period(resetPeriod))
        };

    private string Both(IReadOnlyList<string> names) =>
        Say("plan.recovery.and", string.Join(", ", names.Take(names.Count - 1)), names[^1]);

    private string Say(string name, params object[] facts) => said(new Sentence(name, facts));
}
