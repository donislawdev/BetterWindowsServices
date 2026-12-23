using System.Globalization;
using System.Numerics;
using Bws.Core.History;
using Bws.Core.Planning;
using Bws.Core.Querying;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// Two arguments a person types and the core reads, each beside an answer worked out another way.
///
/// <b>What <c>bws check --expect</c> takes for a rule.</b> A check answers for a machine in a script nobody watches, so
/// the expensive mistake is a rule that reads as something else and passes: a value with its field left out
/// would look for the word anywhere, and a service whose description holds it would be fine.
///
/// <b>What <c>bws recovery</c> takes for a time and an action.</b> A time is written as a number and a unit, and the
/// wrong answer here is quiet: a delay that wrapped round is a service restarted at once where somebody asked
/// for a day. So it is read beside arithmetic that has no limit.
/// </summary>
public sealed class TypedWordsPropertyTests
{
    /// <summary>A rule put together from members known to be right, wordless or mistaken, and the answer worked out from them.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_rule_is_taken_only_when_every_member_of_it_names_a_field()
    {
        Member.List[0, 5].Searched(
            members =>
            {
                var read = CheckExpectation.Read(string.Join(' ', members.Select(member => member.Typed)));
                var words = members.Where(member => member.Kind == Kind.Word).Select(member => member.Typed.Replace("\"", string.Empty, StringComparison.Ordinal)).ToList();

                ExpectationFault? owed = members.Exists(member => member.Kind == Kind.Mistake) ? ExpectationFault.Mistaken
                    : members.Count == 0 ? ExpectationFault.Empty
                    : words.Count > 0 ? ExpectationFault.WordsWithoutAField
                    : null;

                return read.Fault == owed
                    && Whole(read)
                    && (owed != ExpectationFault.WordsWithoutAField || read.WordsWithoutAField.SequenceEqual(words));
            },
            new(20_000) { Print = members => string.Join(' ', members.Select(member => member.Typed)) });
    }

    /// <summary>
    /// Few draws, because each is dear: a random text holds a wildcard every few characters and building one
    /// takes milliseconds (measured 2026-12-23, 200 of these a second against 325,000 of the rules above).
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_text_is_a_rule_or_named_as_none()
    {
        Gen.String.Searched(text => Whole(CheckExpectation.Read(text)), new(500));
    }

    /// <summary>A rule or a fault, never both and never neither - and a mistake always says which.</summary>
    private static bool Whole(CheckExpectation read) =>
        read.Fault is null == read.Query is not null
        && read.Fault == ExpectationFault.Mistaken == read.Problems.Count > 0
        && (read.Query is null || read.Query.WordsWithoutAField.Count == 0);

    private enum Kind
    {
        Field,
        Word,
        Mistake
    }

    private sealed record AMember(string Typed, Kind Kind);

    private static readonly Gen<AMember> Member = Gen.OneOf(
        new AMember("status:running", Kind.Field), new AMember("!start:disabled", Kind.Field),
        new AMember("status:running,stopped", Kind.Field), new AMember("name:\"two words\"", Kind.Field),
        new AMember("running", Kind.Word), new AMember("-spooler", Kind.Word), new AMember("\"two words\"", Kind.Word),
        new AMember("status:runing", Kind.Mistake), new AMember("-status:running", Kind.Mistake), new AMember("statsu:running", Kind.Mistake), new AMember("status:", Kind.Mistake));

    [Fact]
    [Trait("search", "weekly")]
    public void A_time_as_typed_is_the_one_meant_or_refused()
    {
        Gen.Select(Number, Unit).Searched(
            drawn =>
            {
                var (number, unit) = drawn;

                return RecoveryCommandWords.ReadDelay(number + unit) == Meant(number, unit, uint.MaxValue)
                    && RecoveryCommandWords.ReadPeriod(number + unit) == (IsMilliseconds(unit) ? null : Meant(number, unit, (uint.MaxValue - 1L) * 1_000));
            },
            new(20_000) { Print = drawn => drawn.Item1 + drawn.Item2 });
    }

    /// <summary>An action is one of four names, a colon and a delay - and what was read is written back as words that read the same.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void An_action_as_typed_is_read_with_its_delay_or_refused_and_goes_round()
    {
        Gen.Select(Name, Number, Unit).Searched(
            drawn =>
            {
                var (name, number, unit) = drawn;
                var read = RecoveryCommandWords.ReadItem($"{name.Typed}:{number}{unit}");
                var delay = Meant(number, unit, uint.MaxValue);

                return name.Means is { } action && delay is { } after
                    ? read is { } item && item == new RecoveryItem(action, after) && RecoveryCommandWords.ReadItem(RecoveryCommandWords.ItemWord(item)!) == item
                    : read is null;
            },
            new(20_000) { Print = drawn => $"{drawn.Item1.Typed}:{drawn.Item2}{drawn.Item3}" });
    }

    private static TimeSpan? Meant(string number, string unit, long most)
    {
        if (number + unit == "0")
        {
            return TimeSpan.Zero;
        }

        var size = Sizes.GetValueOrDefault(unit);

        return size > 0 && number.Length > 0 && number.All(char.IsAsciiDigit)
            && BigInteger.Parse(number, CultureInfo.InvariantCulture) * size is var milliseconds && milliseconds <= most
                ? TimeSpan.FromMilliseconds((long)milliseconds)
                : null;
    }

    private static readonly Dictionary<string, long> Sizes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ms"] = 1, ["s"] = 1_000, ["m"] = 60_000, ["h"] = 3_600_000, ["d"] = 86_400_000
    };

    private static bool IsMilliseconds(string unit) => unit.Equals("ms", StringComparison.OrdinalIgnoreCase);

    /// <summary>The edges of what the manager holds and of what a number can, beside ordinary ones and ones nobody can mean.</summary>
    private static readonly Gen<string> Number = Gen.Frequency(
        (3, Gen.OneOf("0", "1", "5", "60", "007", "49710", "49711", "71582788", "71582789", "4294967", "4294968", "4294967294", "4294967295", "4294967296")),
        (1, Gen.OneOf("18446744073709551615", "18446744073709551616", "99999999999999999999999")),
        (1, Gen.OneOf("", "-1", "+1", "1.5", "1,000", " 1", "1 ", "0x10", "1e3")),
        (3, Gen.UInt.Select(value => value.ToString(CultureInfo.InvariantCulture))));

    private static readonly Gen<string> Unit = Gen.Frequency(
        (8, Gen.OneOf("ms", "s", "m", "h", "d", "MS", "S", "D")), (1, Gen.OneOf("", "x", "sec", "ss", "mss")));

    private static readonly Gen<(string Typed, RecoveryAction? Means)> Name = Gen.OneOf<(string Typed, RecoveryAction? Means)>(
        ("restart", RecoveryAction.RestartService), ("RESTART", RecoveryAction.RestartService), ("program", RecoveryAction.RunProgram),
        ("reboot", RecoveryAction.RestartComputer), ("nothing", RecoveryAction.Nothing), ("none", null), ("restarts", null), ("", null));
}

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
