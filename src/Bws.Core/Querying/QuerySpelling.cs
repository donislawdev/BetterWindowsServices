namespace Bws.Core.Querying;

/// <summary>
/// How close two spellings are, and which accepted one somebody probably meant.
///
/// <b>Moved out of <c>QueryParser</c> on 2026-08-03 because the size ratchet said so.</b>
/// Reporting a wildcard the engine will not build - a crash before that day - pushed that file
/// fifteen lines past a ceiling that may only ever go down, and the ceiling exists precisely so
/// that adding to the longest file starts with looking for a seam.
///
/// This is the seam, and it is a real one rather than a convenient line count. Everything left
/// behind reads query text: it decides where a member ends, which field it names and what its
/// values mean. Nothing here reads anything. It answers one question about two strings, and it
/// would answer it the same way for a field name, a value or a word from another language
/// entirely.
///
/// <b>There is a second implementation of this in <c>Bws.Cli/Suggestions.cs</c>, and they are
/// deliberately not merged.</b> That one measures a mistyped command against the five verbs, and
/// its threshold is tuned for words of four to seven letters. This one measures a value against
/// whatever an enumeration accepts. Sharing them would mean one of the two thresholds moving to
/// suit the other, and putting a public spelling utility in the core's contract for the sake of
/// one caller in another assembly. Written down so the next session knows it was decided rather
/// than missed.
/// </summary>
internal static class QuerySpelling
{
    /// <summary>
    /// One spelling, one form. Case is folded because Windows treats service names that way,
    /// and the separators go because a two-word value has three plausible spellings and
    /// making a person guess which one we chose is a poor use of their time.
    ///
    /// <b>Here since 2026-09-15, and in <see cref="QueryFields"/> before that.</b> The size ratchet
    /// asked when the reserved words became a list there, and this is the seam the paragraph above
    /// already names: a question about strings that reads nothing. Every field name, alias, value
    /// and typed word goes through this before it is compared with anything.
    /// </summary>
    internal static string Normalise(string text)
    {
        Span<char> folded = text.Length <= 64 ? stackalloc char[text.Length] : new char[text.Length];
        var length = 0;

        foreach (var character in text)
        {
            if (character is '-' or '_')
            {
                continue;
            }

            folded[length++] = char.ToLowerInvariant(character);
        }

        return new string(folded[..length]);
    }

    /// <summary>
    /// The closest accepted spelling, when one is close enough to be worth offering. Too
    /// generous a threshold turns a helpful hint into a confusing one, so a suggestion has
    /// to be nearer than half the word.
    /// </summary>
    internal static string? Nearest(string wanted, IReadOnlyList<string> alternatives) =>
        Within(Math.Max(2, wanted.Length / 2), wanted, alternatives);

    /// <summary>
    /// The one name somebody meant, and nothing when it could be two of them: a hint that names the wrong field sends
    /// somebody further away than no hint.
    ///
    /// First a name that goes on from what was typed, or that what was typed goes on from - <c>startup</c> is
    /// <c>start</c>, although <c>status</c> is as few letters away. Two of them are two that could be meant, and the
    /// letters do not choose between them: <c>require</c> is <c>requires</c> as much as <c>requiredby</c>. Where there is
    /// none, the nearest one, from nearer than a value is taken: a third of the word, and at least one letter. The names
    /// of fields are many and short, and at half a word almost anything of three letters is close to one of them.
    /// </summary>
    /// <param name="wanted">What was typed, normalised.</param>
    /// <param name="known">Every accepted spelling, and the name it stands for.</param>
    internal static string? OnlyOneMeant(string wanted, IReadOnlyList<(string Spelling, string Name)> known)
    {
        const int Telling = 3;
        var near = known.Select(one => (Spelling: Normalise(one.Spelling), one.Name)).ToList();

        var goingOn = near.Where(one => Math.Min(wanted.Length, one.Spelling.Length) >= Telling
            && (one.Spelling.StartsWith(wanted, StringComparison.Ordinal) || wanted.StartsWith(one.Spelling, StringComparison.Ordinal))).ToList();

        return Only(goingOn.Count > 0
            ? goingOn
            : near.GroupBy(one => Distance(wanted, one.Spelling))
                .Where(group => group.Key <= Math.Max(1, wanted.Length / 3))
                .OrderBy(group => group.Key).Take(1).SelectMany(group => group));

        static string? Only(IEnumerable<(string Spelling, string Name)> some) =>
            some.Select(one => one.Name).Distinct(StringComparer.Ordinal).Take(2).ToList() is [var name] ? name : null;
    }

    private static string? Within(int allowed, string wanted, IReadOnlyList<string> alternatives)
    {
        var best = default(string);
        var bestDistance = int.MaxValue;

        foreach (var candidate in alternatives)
        {
            var distance = Distance(wanted, Normalise(candidate));

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return bestDistance <= allowed ? best : null;
    }

    /// <summary>
    /// How many single character edits turn one string into the other. Two letters in each other's place are one edit,
    /// because that is one slip of the hand.
    ///
    /// Three rows rather than the whole table, because only the last two are ever read - which
    /// matters here for a reason that is not tidiness: the left side is text somebody typed and
    /// has no length limit, so a full table would be as large as that text times the longest
    /// accepted spelling.
    /// </summary>
    private static int Distance(string left, string right)
    {
        var before = new int[right.Length + 1];
        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];

        for (var column = 0; column <= right.Length; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= left.Length; row++)
        {
            current[0] = row;

            for (var column = 1; column <= right.Length; column++)
            {
                var substitution = previous[column - 1] + (left[row - 1] == right[column - 1] ? 0 : 1);
                var swap = row > 1 && column > 1 && left[row - 1] == right[column - 2] && left[row - 2] == right[column - 1]
                    ? before[column - 2] + 1
                    : int.MaxValue;
                current[column] = Math.Min(Math.Min(current[column - 1] + 1, previous[column] + 1), Math.Min(substitution, swap));
            }

            (before, previous, current) = (previous, current, before);
        }

        return previous[right.Length];
    }
}
