using System.IO;
using System.Text;
using CsCheck;

namespace Bws.Gui.Tests;

/// <summary>
/// The language file somebody can put beside the program. It is read before there is a window to say anything
/// in, so a file this trips over is a program that does not open - and it is written by hand, in whatever
/// editor and whatever encoding that person has.
///
/// <b>Every sentence stays answered, by the file or by English.</b> A file that is no language file at all
/// leaves all of them English, because half a translation read out of a damaged file is worse than none.
/// </summary>
public sealed class LanguageFilePropertyTests
{
    private static readonly (string Key, string English)[] Sentences =
        [("gui.title", "Services"), ("gui.count", "{0} of {1} entries"), ("gui.close", "Close")];

    [Fact]
    [Trait("search", "weekly")]
    public void A_language_file_written_by_hand_answers_every_sentence_or_leaves_them_all_English()
    {
        Written.Searched(
            file =>
            {
                var said = Assembled(Encoding.UTF8.GetBytes(file.Text));

                return Sentences.All(one => said[one.Key] == (file.Owed?.GetValueOrDefault(one.Key) ?? one.English));
            },
            new(10_000) { Print = file => file.Text });
    }

    /// <summary>Damaged bytes rather than damaged text, because an encoding is broken a byte at a time.</summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_language_file_with_damaged_bytes_leaves_every_sentence_answered()
    {
        var original = Encoding.UTF8.GetBytes("{\"gui.title\":\"Us\u0142ugi\",\"gui.count\":\"{0} z {1} wpis\u00f3w\",\"gui.close\":\"Zamknij\"}");

        Gen.Select(Gen.Int[0, original.Length - 1], Gen.Byte, Gen.Bool).Searched(
            drawn =>
            {
                var (at, value, cut) = drawn;
                byte[] bytes = [.. original[..at], value, .. cut ? [] : original[(at + 1)..]];
                var said = Assembled(bytes);

                return Sentences.All(one => said[one.Key].Length > 0 || value == (byte)'"')
                    && Texts.Formatted(said["gui.count"], 3, 800) is not null;
            },
            new(10_000));
    }

    /// <summary>
    /// The two found on 2026-12-23, before which the window did not open at all: a translation saved in the
    /// machine's own code page rather than in UTF-8, which is what an old editor does with the first Polish
    /// letter, and an escape that is half of a character.
    /// </summary>
    [Fact]
    public void A_translation_that_is_not_text_this_build_reads_leaves_the_window_in_English()
    {
        byte[] codePage = [.. "{\"gui.close\":\"Zamknij\",\"gui.title\":\"Us"u8, 0xB3, .. "ugi\"}"u8];

        Assert.Equal("Close", Assembled(codePage)["gui.close"]);
        Assert.Equal("Close", Assembled([.. "{\"gui.close\":\"Zamknij\",\"gui.title\":\"\\ud800\"}"u8])["gui.close"]);
        Assert.Equal("Close", Assembled([.. "{\"gui.close\":\"Zamknij\",\"\\ud800\":\"x\"}"u8])["gui.close"]);

        // The control: the same file in UTF-8 is a translation.
        Assert.Equal("Zamknij", Assembled(Encoding.UTF8.GetBytes("{\"gui.close\":\"Zamknij\",\"gui.title\":\"Us\u0142ugi\"}"))["gui.close"]);
    }

    private static Dictionary<string, string> Assembled(byte[] beside) => Texts.Assemble(
        "xx",
        code => code == Texts.Fallback
            ? new MemoryStream(Encoding.UTF8.GetBytes(
                "{" + string.Join(",", Sentences.Select(one => $"\"{one.Key}\":\"{one.English}\"")) + "}"))
            : null,
        _ => new MemoryStream(beside));

    /// <summary>A file, and which sentences it answers - or nothing, where it is no language file.</summary>
    private sealed record HandWritten(string Text, Dictionary<string, string>? Owed);

    /// <summary>One value as it is typed: the sentence it is, no sentence at all, or half of a character.</summary>
    private static readonly Gen<(string Typed, string? Says, bool Text)> Value = Gen.OneOf<(string Typed, string? Says, bool Text)>(
        ("\"Zamknij\"", "Zamknij", true), ("\"\"", "", true), ("\"{0\"", "{0", true), ("\"\\u0142\"", "\u0142", true),
        ("5", null, true), ("null", null, true), ("[\"x\"]", null, true), ("{\"a\":\"b\"}", null, true), ("\"\\ud800\"", null, false));

    private static readonly Gen<HandWritten> Written =
        from pairs in Gen.Select(Gen.OneOf("gui.title", "gui.count", "gui.close", "gui.unknown", "about"), Value).List[0, 6]
        from around in Gen.Frequency((8, Gen.Const("{*}")), (1, Gen.OneOf("[*]", "{*", "{*}}", "")))
        select new HandWritten(
            around.Replace("*", string.Join(",", pairs.Select(pair => $"\"{pair.Item1}\":{pair.Item2.Typed}")), StringComparison.Ordinal),
            around != "{*}" || pairs.Exists(pair => !pair.Item2.Text) ? null : Last(pairs));

    /// <summary>The last of a key written twice is the one that stands, and a value that is no text describes the file.</summary>
    private static Dictionary<string, string> Last(List<(string Key, (string Typed, string? Says, bool Text) Value)> pairs)
    {
        var last = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (key, value) in pairs)
        {
            if (value.Says is { } said)
            {
                last[key] = said;
            }
        }

        return last;
    }
}
