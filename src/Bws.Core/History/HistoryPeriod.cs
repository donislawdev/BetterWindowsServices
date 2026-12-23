using System.Globalization;
using Bws.Core.Planning;

namespace Bws.Core.History;

/// <summary>
/// How far back somebody asks the change history to go - <c>24h</c>, <c>7d</c> or <c>2026-12-01</c>, the
/// words frozen in docs/02 on 2026-12-22.
///
/// <b>A length of time is read by the reader the recovery verb already has</b>
/// (<see cref="RecoveryCommandWords.ReadPeriod"/>), so <c>1d</c> is the same day in both places. A date is
/// only the one form that sorts and that reads the same in every country, and it starts at midnight here,
/// because the history is printed in this machine's time.
/// </summary>
public static class HistoryPeriod
{
    /// <summary>The one form of a date. Nothing else is taken - 01/12 is two different days in two countries.</summary>
    private const string Day = "yyyy-MM-dd";

    /// <summary>
    /// The moment the words stand for, counted back from <paramref name="now"/>, or null when they are not a
    /// time that has passed - not one of the forms, no length at all, longer than Windows can hold, or a day
    /// still to come.
    /// </summary>
    public static DateTimeOffset? Since(string typed, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(typed);

        var from = DateTime.TryParseExact(typed, Day, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? Midnight(day)
            : Back(typed, now);

        return from is { } moment && moment < now && moment >= Earliest ? moment : null;
    }

    /// <summary>The first moment a file time can hold, so the first an event of the log can carry.</summary>
    private static DateTimeOffset Earliest { get; } = DateTimeOffset.FromFileTime(0);

    /// <summary>
    /// Midnight of that day on this machine, or null for a year no event can carry - asked first, because the
    /// first day of the calendar has no moment in a time zone ahead of Greenwich and making one throws.
    /// </summary>
    private static DateTimeOffset? Midnight(DateTime day) =>
        day.Year < Earliest.Year ? null : new DateTimeOffset(DateTime.SpecifyKind(day, DateTimeKind.Local));

    private static DateTimeOffset? Back(string typed, DateTimeOffset now) =>
        RecoveryCommandWords.ReadPeriod(typed) is { } length && length > TimeSpan.Zero ? now - length : null;
}
