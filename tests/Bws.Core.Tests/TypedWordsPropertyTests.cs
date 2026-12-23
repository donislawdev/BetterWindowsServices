using System.Globalization;
using System.Numerics;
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
        new AMember("status:runing", Kind.Mistake), new AMember("statsu:running", Kind.Mistake), new AMember("status:", Kind.Mistake));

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
