using System.Globalization;
using Bws.Core;

namespace Bws.Screens;

/// <summary>
/// What stands around a list: which one it is, how much of it is on screen, and how old what it says is.
///
/// <b>The title carries the noun and the count none</b>, so a number never needs a plural - "Services" with "250 in all,
/// 88 running" beside it.
/// </summary>
/// <param name="Title">Which list this is.</param>
/// <param name="Count">How many rows there are, and how many of them run. While a search narrows the list, how many of how many.</param>
/// <param name="Read">When everything but the states was read. Nothing before the first reading.</param>
/// <param name="ReadHint">What is live and what is not, with the seconds.</param>
public sealed record ListHead(string Title, string Count, string Read, string ReadHint)
{
    /// <summary>Before anything was read, a list says which one it is and claims no numbers.</summary>
    internal static ListHead Unread(EntryScope scope) => new(TitleOf(scope), string.Empty, string.Empty, string.Empty);

    /// <param name="scope">Which list.</param>
    /// <param name="shown">The rows the search left. It can find a copy the list folds away without a search.</param>
    /// <param name="lines">Every row the list has without a search.</param>
    /// <param name="takenAt">When the whole list last arrived.</param>
    internal static ListHead Of(EntryScope scope, IReadOnlyCollection<EntryRow> shown, IReadOnlyList<EntryRow> lines, DateTimeOffset takenAt)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(lines);

        var here = takenAt.ToLocalTime();
        var all = lines.Union(shown).Count();

        return new ListHead(
            TitleOf(scope),
            shown.Count == all && all == lines.Count
                ? Texts.Of("gui.count.all", lines.Count, lines.Count(row => row.Entry.Status == EntryStatus.Running))
                : Texts.Of("gui.count.some", shown.Count, all),
            Texts.Of("gui.count.read", here.ToString("t", CultureInfo.CurrentCulture)),
            Texts.Of("gui.count.read.hint", here.ToString("T", CultureInfo.CurrentCulture)));
    }

    private static string TitleOf(EntryScope scope) => ScreenPages.Of(scope).Word;
}
