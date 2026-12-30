namespace Bws.Screens;

/// <summary>
/// Everything a page says around its list. One value, so nothing around the list can speak of another answer than the rest.
/// </summary>
/// <param name="Head">Which list it is, how much of it is shown and how old it is.</param>
/// <param name="Empty">What stands in the place of the rows. Null while there are rows.</param>
/// <param name="Mistake">What is wrong with the search. Null while it reads.</param>
public sealed record ListPage(ListHead Head, EmptyList? Empty, SearchMistake? Mistake)
{
    /// <summary>Before the first answer.</summary>
    internal static ListPage Unread(EntryScope scope) => new(ListHead.Unread(scope), EmptyList.Loading(), Mistake: null);

    /// <summary>How many services there are, whatever is asked for. Null before the first answer.</summary>
    public int? Services { get; private init; }

    /// <summary>How many drivers there are.</summary>
    public int? Drivers { get; private init; }

    /// <param name="lines">The lines of the list of services and drivers together, with nothing asked for.</param>
    internal ListPage Among(IReadOnlyList<EntryRow> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var drivers = lines.Count(row => row.Entry.IsDriver);

        return lines.Count == 0 ? this : this with { Services = lines.Count - drivers, Drivers = drivers };
    }
}
