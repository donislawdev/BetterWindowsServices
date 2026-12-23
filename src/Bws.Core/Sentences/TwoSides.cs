namespace Bws.Core.Sentences;

/// <summary>
/// The two sides of a changed field in words when the words tell them apart, and neither when they do not - the
/// interface then shows the two values as they are.
///
/// Words leave things out, so two values a comparison found different can read the same, and a difference must never be
/// shown as two equal sides.
/// </summary>
internal static class TwoSides
{
    /// <param name="before">The earlier value as the snapshot holds it.</param>
    /// <param name="after">The later one.</param>
    /// <param name="line">One value in words, or null for a value that is not one of its kind.</param>
    internal static (string? Before, string? After) InWords(string? before, string? after, Func<string?, string?> line)
    {
        var (worded, otherWorded) = (line(before), line(after));

        return worded == otherWorded ? (null, null) : (worded, otherWorded);
    }
}
