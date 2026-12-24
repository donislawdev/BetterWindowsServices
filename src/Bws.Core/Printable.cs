using System.Buffers;
using System.Globalization;
using System.Text;

namespace Bws.Core;

/// <summary>
/// A value from the machine or from a file, made safe to put in front of a terminal - and, since
/// 2026-10-14, in front of a person reading somebody else's snapshot in the window.
///
/// <b>In the core since that day</b>, moved from the command line when the window began comparing
/// snapshots (`docs/PROJEKT-DRUGA-POLOWA-AUDYTU-20261014.md`, W1). A window is not a terminal - no
/// character here can move a cursor in it - but the half of this set that reorders text works the
/// same in a cell as in a console: a file name in a crafted snapshot can show one extension and carry
/// another. One rule for both front ends rather than a second list in the window that would drift.
///
/// <b>Stability report C-4, owner's decision 2026-10-05.</b> Names, paths, descriptions and the
/// values inside a snapshot reached the terminal exactly as they were. A tab or a line break in
/// one of them breaks a row of the listing, and an escape sequence in somebody else's snapshot
/// file - the case worth worrying about, since <c>snapshot diff</c> reads files from other machines
/// - recolours or rewrites what the terminal shows next. Measured the same day on this machine: not
/// one such character in 15 325 strings of <c>bws list --json</c>, so this guards other machines and
/// other people's files, not the one it was built on.
///
/// <b>Each one becomes <c>&lt;U+XXXX&gt;</c></b>, which says which character it was, cannot be
/// mistaken for part of a Windows path the way <c>\n</c> could, and keeps a table row one row.
/// The set is the C0 controls, DEL and the C1 controls, plus the characters that reorder text
/// around them (left to right and right to left marks, embeddings, overrides and isolates) - the
/// ones a file name can use to show one extension and carry another.
///
/// <b>Text only.</b> A JSON document escapes all of these anyway, through AsciiJson. And it is
/// applied to VALUES, never to sentences: five templates of this tool break lines on purpose.
/// </summary>
public static class Printable
{
    private static readonly SearchValues<char> Unprintable = SearchValues.Create(Characters());

    /// <summary>The value with every character from the set above written out as its code point.</summary>
    public static string Of(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var first = value.AsSpan().IndexOfAny(Unprintable);

        if (first < 0)
        {
            return value;
        }

        var shown = new StringBuilder(value.Length + 16);
        shown.Append(value, 0, first);

        foreach (var character in value.AsSpan(first))
        {
            if (Unprintable.Contains(character))
            {
                shown.Append(CultureInfo.InvariantCulture, $"<U+{(int)character:X4}>");
            }
            else
            {
                shown.Append(character);
            }
        }

        return shown.ToString();
    }

    /// <summary>
    /// Whether a character shows on a screen as something. The space does, by the gap it leaves.
    ///
    /// <b>Wider than the set above, and for another question.</b> That one says what must not reach a terminal as itself.
    /// This one says what a person looking at a text can know is there: a zero width mark or a tag character breaks no
    /// row and still is not seen.
    /// </summary>
    public static bool Shows(Rune character) => Rune.GetUnicodeCategory(character) is not (
            UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse
            or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
        && !Ignored.Any(range => character.Value >= range.First && character.Value <= range.Last);

    /// <summary>
    /// The characters Unicode has a screen draw as nothing, although their category is that of a letter or an accent:
    /// joiners, fillers and variation selectors. From the list Default_Ignorable_Code_Point of Unicode 17.0, read
    /// 2026-12-24, less the ones the categories above already take. An emoji followed by a selector goes with them,
    /// which no name of a service or path of a program needs.
    /// </summary>
    private static readonly (int First, int Last)[] Ignored =
    [
        (0x034F, 0x034F), (0x115F, 0x1160), (0x17B4, 0x17B5), (0x180B, 0x180F), (0x3164, 0x3164),
        (0xFE00, 0xFE0F), (0xFFA0, 0xFFA0), (0xE0100, 0xE01EF)
    ];

    /// <summary>Whether a person sees all of a text. Half of a character is not seen either: it is shown as a mark for something lost.</summary>
    public static bool ShowsAllOf(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value.EnumerateRunes().All(rune => rune != Rune.ReplacementChar && Shows(rune));
    }

    private static char[] Characters() =>
    [
        .. Range(0x0000, 0x001F),
        .. Range(0x007F, 0x009F),
        .. Range(0x200E, 0x200F),
        .. Range(0x202A, 0x202E),
        .. Range(0x2066, 0x2069)
    ];

    private static IEnumerable<char> Range(int first, int last) =>
        Enumerable.Range(first, last - first + 1).Select(code => (char)code);
}
