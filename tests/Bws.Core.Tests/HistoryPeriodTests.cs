using System.Globalization;
using System.Numerics;
using Bws.Core.History;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// The words <c>bws history --since</c> takes. A person types them, so anything at all can arrive, and
/// whatever is not a time that has passed has to come back as null rather than as an exception or as some
/// other moment.
/// </summary>
public sealed class HistoryPeriodTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 23, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("24h", 86_400)]
    [InlineData("7d", 604_800)]
    [InlineData("90m", 5_400)]
    [InlineData("1s", 1)]
    [InlineData("7D", 604_800)]
    public void A_length_counts_back_from_now(string typed, int seconds)
    {
        Assert.Equal(Now.AddSeconds(-seconds), HistoryPeriod.Since(typed, Now));
    }

    [Fact]
    public void A_date_begins_at_midnight_on_this_machines_clock()
    {
        var since = HistoryPeriod.Since("2026-12-01", Now);

        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified), since?.LocalDateTime);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("0")]
    [InlineData("0d")]
    [InlineData("never")]
    [InlineData("-7d")]
    [InlineData("+7d")]
    [InlineData("7")]
    [InlineData("7 d")]
    [InlineData("1.5h")]
    [InlineData("7w")]
    [InlineData("500ms")]
    [InlineData("99999999999999999999d")]
    [InlineData("2026-12-24")]
    [InlineData("9999-12-31")]
    [InlineData("0001-01-01")]
    [InlineData("1600-12-31")]
    [InlineData("2026-02-29")]
    [InlineData("2026-13-01")]
    [InlineData("01/12/2026")]
    [InlineData("2026-12-1")]
    [InlineData("2026-12-01T10:00")]
    [InlineData("yesterday")]
    public void Anything_else_is_answered_with_nothing(string typed)
    {
        Assert.Null(HistoryPeriod.Since(typed, Now));
    }

    [Fact]
    public void The_clock_of_the_person_does_not_change_what_a_date_means()
    {
        // A culture with a calendar of its own writes this year as 2569, and reads "2026" as 1483.
        var was = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH");

            Assert.Equal(2026, HistoryPeriod.Since("2026-12-01", Now)?.ToLocalTime().Year);
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
    }

    /// <summary>
    /// Whatever is typed, the answer is what arithmetic done here says it is - worked out from the pieces
    /// the words were made of, never by reading the words back.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void The_moment_is_the_one_the_words_were_made_from()
    {
        Gen.OneOf(Lengths, Days).Searched(
            asked => HistoryPeriod.Since(asked.Typed, Now)?.UtcDateTime == asked.Owed?.UtcDateTime,
            new(20_000) { Print = asked => $"{asked.Typed} should be {asked.Owed}" });
    }

    [Fact]
    [Trait("search", "weekly")]
    public void No_words_at_all_end_in_an_exception_or_in_a_moment_still_to_come()
    {
        Gen.Select(Gen.OneOf(Lengths, Days).Select(asked => asked.Typed), Gen.Int[0, 40], Gen.Char).Searched(
            damaged =>
            {
                var (typed, at, letter) = damaged;
                var text = typed.Insert(Math.Min(at, typed.Length), letter.ToString());

                return HistoryPeriod.Since(text, Now) is not { } since || since < Now;
            },
            new(20_000) { Print = damaged => $"{damaged.Item1} with {(int)damaged.Item3} at {damaged.Item2}" });
    }

    private sealed record Asked(string Typed, DateTimeOffset? Owed);

    private static readonly Gen<Asked> Lengths =
        Gen.Select(Gen.OneOf(Gen.ULong[0, 400], Gen.ULong[0, 6_000_000_000], Gen.ULong), Gen.OneOf("s", "m", "h", "d", "H", "w", "ms", "")).Select(typed =>
        {
            var (count, unit) = typed;

            var size = unit.ToUpperInvariant() switch { "S" => 1, "M" => 60, "H" => 3_600, "D" => 86_400, _ => 0 };
            var seconds = new BigInteger(count) * size;

            // The longest period Windows itself can hold, about 136 years - the reader is the recovery verb's.
            var owed = seconds > 0 && seconds < uint.MaxValue ? Now.AddSeconds(-(long)seconds) : (DateTimeOffset?)null;

            return new Asked(count.ToString(CultureInfo.InvariantCulture) + unit, owed);
        });

    private static readonly Gen<Asked> Days =
        Gen.Select(Gen.OneOf(Gen.Int[1, 9_999], Gen.Int[2_000, 2_030]), Gen.Int[0, 14], Gen.Int[0, 33])

            // The first year an event can carry begins inside 1601 or just before it, depending on the zone.
            .Where(day => day.Item1 != 1_601)
            .Select(day =>
            {
                var (year, month, number) = day;
                var typed = string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}-{number:00}");

                if (year < 1_601 || month is < 1 or > 12 || number < 1 || number > DateTime.DaysInMonth(year, month))
                {
                    return new Asked(typed, null);
                }

                var midnight = new DateTimeOffset(new DateTime(year, month, number, 0, 0, 0, DateTimeKind.Local));

                return new Asked(typed, midnight < Now ? midnight : null);
            });
}
