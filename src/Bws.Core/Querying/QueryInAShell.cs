using System.Text;

namespace Bws.Core.Querying;

/// <summary>
/// A query rewritten so that a command line carries it whole - the same query, with every quote mark written as an
/// escape instead. For the <c>bws check</c> line the window offers, which ends in a scheduled task or a monitoring
/// tool far more often than in a PowerShell prompt.
/// </summary>
/// <remarks>
/// <b>Why at all.</b> A text with a double quote in it has no spelling that both cmd and PowerShell read, and
/// Windows PowerShell 5.1 drops such marks on the way to a program. The query language does not need them:
/// <c>display:"Print Spooler"</c> and <c>display:Print\ Spooler</c> ask the same thing, and the second one travels
/// in ordinary double quotes everywhere.
///
/// <b>Only where the meaning is certain to stay.</b> A quoted word with nothing special in it is left alone,
/// because there the quotes are the meaning - <c>name:"any"</c> looks for a service called any, and <c>name:any</c>
/// for every entry that has a name. So is a member holding a slash or a backslash: a pattern has escapes of its
/// own, and a path has backslashes that would start to mean something. And so is a space a backslash cannot carry,
/// such as one that does not break a line. Such a query goes out as it was written,
/// and the quoting around it is <see cref="Planning.EquivalentCommand.Typed"/>'s, which works in PowerShell.
///
/// A property over random queries holds the promise (QueryInAShellPropertyTests): the rewritten one reads exactly
/// when the written one does, and picks the same entries.
/// </remarks>
internal static class QueryInAShell
{
    internal static string Of(string query)
    {
        var written = query.Contains('"', StringComparison.Ordinal) ? WithoutQuotes(query) ?? query : query;

        // A backslash at the very end would swallow the quote mark the command line puts after it, everywhere but
        // in PowerShell 7. Doubled, it means the same single backslash to the query language and to a shell that
        // halves it - so it is doubled whenever the text ends in an odd number of them.
        var ending = written.Length - written.AsSpan().TrimEnd('\\').Length;

        return ending % 2 == 1 ? written + '\\' : written;
    }

    /// <summary>The query with its quotes gone, or null when that could change what it asks.</summary>
    private static string? WithoutQuotes(string query)
    {
        if (!QueryScanner.TryScan(query, out _, out var spans, out _))
        {
            return null;
        }

        var members = spans.Select(span => MemberWithoutQuotes(query[span])).ToList();

        return members.Contains(null) ? null : string.Join(' ', members);
    }

    private static string? MemberWithoutQuotes(string member)
    {
        if (!member.Contains('"', StringComparison.Ordinal))
        {
            return member;
        }

        if (member.AsSpan().IndexOfAny('/', '\\') >= 0)
        {
            return null;
        }

        // With no backslash in the member every quote mark is a real one, so the pieces between them alternate:
        // outside, inside, outside.
        var pieces = member.Split('"');
        var rewritten = new StringBuilder(member.Length + 4);

        for (var at = 0; at < pieces.Length; at++)
        {
            if (at % 2 == 0)
            {
                rewritten.Append(pieces[at]);
            }
            else if (!Escapable(pieces[at]))
            {
                return null;
            }
            else
            {
                AppendEscaped(rewritten, pieces[at]);
            }
        }

        return rewritten.ToString();
    }

    /// <summary>Whether escapes can carry a quoted piece: something in it needs one, and nothing in it needs more.</summary>
    private static bool Escapable(string quoted) =>
        quoted.Any(QueryScanner.IsSpecial)
        && !quoted.Any(character => char.IsWhiteSpace(character) && !QueryScanner.IsSpecial(character));

    private static void AppendEscaped(StringBuilder rewritten, string quoted)
    {
        foreach (var character in quoted)
        {
            if (QueryScanner.IsSpecial(character))
            {
                rewritten.Append('\\');
            }

            rewritten.Append(character);
        }
    }
}
