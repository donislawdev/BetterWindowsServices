using System.Collections.ObjectModel;
using System.Globalization;
using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Screens;

/// <summary>One setting in the details: its word, its value, and what can be done with it.</summary>
/// <param name="Label">Its word.</param>
/// <param name="Value">What it is set to, in the words of the list.</param>
/// <param name="Action">The action that changes it. Null for one that is only shown, or only copied.</param>
/// <param name="Copies">What the button copies, or nothing.</param>
public sealed record PaneFact(string Label, string Value, OfferedAction? Action = null, string Copies = "")
{
    /// <summary>The word of the button beside it. Without one there is no button.</summary>
    public string Act => Action is not null ? Texts.Of("gui.pane.change") : Copies.Length > 0 ? Texts.Of("gui.plan.copy") : string.Empty;

    /// <summary>What a reader of the screen calls the button, because "Change" three times in a row says nothing.</summary>
    public string Spoken => Act.Length == 0 ? string.Empty : Act + ": " + Label;
}

/// <summary>A service that is tied to the one in the details. Pressing it goes there.</summary>
/// <param name="ServiceName">The name Windows knows it by.</param>
/// <param name="DisplayName">The name it is shown by.</param>
/// <param name="Runs">Whether it runs.</param>
public sealed record TiedService(string ServiceName, string DisplayName, bool Runs)
{
    /// <summary>The word beside one that does not run. The others have none, because the heading counts them.</summary>
    public string Beside => Runs ? string.Empty : Texts.Of("gui.pane.tie.stopped");

    /// <summary>What a reader of the screen says, who does not see the mark.</summary>
    public string Spoken => DisplayName + ", " + (Runs ? Texts.Of("gui.pane.tie.runs") : Beside);

    internal static IReadOnlyList<TiedService> InOrder(IReadOnlyList<EntryRow> rows) =>
    [
        .. rows
            .Select(row => new TiedService(row.ServiceName, row.DisplayName, row.Entry.Status == EntryStatus.Running))
            .OrderByDescending(one => one.Runs)
            .ThenBy(one => one.DisplayName, StringComparer.CurrentCultureIgnoreCase)
    ];
}

/// <summary>The services tied to one, in one direction: a few by name, and the rest one press away, whether three or 165.</summary>
/// <param name="Title">Which direction.</param>
/// <param name="Count">How many, and how many of them run.</param>
/// <param name="Under">What that means for a stop, or nothing.</param>
/// <param name="First">The ones shown by name, those that run first.</param>
/// <param name="All">The word of the button that shows all of them in the list, or nothing where all stand here.</param>
/// <param name="Query">The search that finds all of them.</param>
public sealed record PaneTie(string Title, string Count, string Under, IReadOnlyList<TiedService> First, string All, string Query)
{
    /// <summary>Which list holds all of them.</summary>
    internal EntryScope Scope { get; private init; }

    /// <summary>Some are copies made for one person, which the list keeps folded until somebody asks for them.</summary>
    internal bool HasCopies { get; private init; }

    internal static PaneTie None { get; } = new(string.Empty, string.Empty, string.Empty, [], string.Empty, string.Empty);

    /// <summary>Up to this many are all named. Of more, one less is, because a line for "one more" could be that one.</summary>
    private const int Few = 5;

    /// <summary>All of them by name: a service needs a handful, and the search for them would ask Windows about every service.</summary>
    internal static PaneTie NeedsOf(EntryRow row, Ties ties)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(ties);

        var needs = TiedService.InOrder(ties.Needs(row));

        // Not read is said in the words the list has for it, because "Nothing" would be a guess.
        return new(
            Texts.Of("gui.pane.needs"),
            Ties.Unknown(row.Entry) ? Columns.Of("dependsOn")!.Reads(row.Entry) : Counted(needs),
            string.Empty,
            needs,
            string.Empty,
            string.Empty);
    }

    internal static PaneTie NeededBy(EntryRow row, Ties ties)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(ties);

        var rows = ties.NeededBy(row);
        var direct = TiedService.InOrder(rows);
        var few = direct.Count <= Few;
        var (along, unread) = ties.WouldStop(row);
        var stops = row.Entry.Status == EntryStatus.Stopped ? string.Empty
            : Stops(along, rows.Count(other => Ties.IsUp(other) && !other.Entry.IsDriver), ties.InTheWay(row) is null);
        var more = unread switch
        {
            0 => string.Empty,
            1 => Texts.Of("gui.pane.neededBy.unread.one"),
            _ => Texts.Of("gui.pane.neededBy.unread.many", unread)
        };

        return new(
            Texts.Of("gui.pane.neededBy"),
            Counted(direct),
            string.Join(' ', new[] { stops, more }.Where(said => said.Length > 0)),
            few ? direct : [.. direct.Take(Few - 1)],
            few ? string.Empty : Texts.Of("gui.pane.showAll", direct.Count),
            QueryMembers.Needing(row.ServiceName))
        {
            Scope = ScopeOf(rows),
            HasCopies = rows.Any(other => other.Entry.PerUserRole == PerUserRole.Instance)
        };
    }

    private static EntryScope ScopeOf(IReadOnlyList<EntryRow> rows) =>
        rows.All(row => row.Entry.IsDriver) ? EntryScope.Drivers
        : rows.Any(row => row.Entry.IsDriver) ? EntryScope.Everything
        : EntryScope.Services;

    public bool Equals(PaneTie? other) =>
        other is not null
        && (Title, Count, Under, All, Query) == (other.Title, other.Count, other.Under, other.All, other.Query)
        && (Scope, HasCopies) == (other.Scope, other.HasCopies)
        && First.SequenceEqual(other.First);

    public override int GetHashCode() => HashCode.Combine(Title, Count, Query);

    private static string Counted(IReadOnlyList<TiedService> tied)
    {
        var running = tied.Count(one => one.Runs);
        var count = tied.Count.ToString(CultureInfo.CurrentCulture);

        return tied.Count == 0 ? Texts.Of("gui.pane.tie.none")
            : tied.Count == 1 ? count
            : running == tied.Count ? Texts.Of("gui.pane.tie.allRun", count)
            : running == 0 ? Texts.Of("gui.pane.tie.noneRun", count)
            : Texts.Of("gui.pane.tie.someRun", count, running);
    }

    /// <summary>
    /// The heading counts what names this service itself. What stops with it can be more, because what needs those needs it
    /// too, and then the sentence says so.
    /// </summary>
    private static string Stops(int along, int direct, bool may) => (along, may) switch
    {
        (0, _) => string.Empty,
        (1, true) => Texts.Of("gui.pane.stops.one"),
        (1, false) => Texts.Of("gui.pane.needIt.one"),
        (_, true) => along > direct ? Texts.Of("gui.pane.stops.through", along) : Texts.Of("gui.pane.stops.many", along),
        (_, false) => along > direct ? Texts.Of("gui.pane.needIt.through", along) : Texts.Of("gui.pane.needIt.many", along)
    };
}

/// <summary>One direction as the details show it. The services in it are changed one by one, so the others keep their buttons.</summary>
public sealed class TieShown : Observable
{
    private PaneTie _said = PaneTie.None;

    public PaneTie Said
    {
        get => _said;
        internal set
        {
            ArgumentNullException.ThrowIfNull(value);

            First.Become(value.First);
            Set(ref _said, value);
        }
    }

    public Kept<TiedService> First { get; } = [];
}

/// <summary>
/// A list that says only what changed in it. Given a new list as a whole, the screen makes every button in it again, and the
/// keyboard falls off the one it stood on.
/// </summary>
/// <typeparam name="T">What it holds.</typeparam>
public sealed class Kept<T> : ObservableCollection<T>
{
    /// <param name="now">What it holds from now on.</param>
    /// <param name="same">What counts as the same, where being equal does not say it.</param>
    internal void Become(IReadOnlyList<T> now, Func<T, T, bool>? same = null)
    {
        ArgumentNullException.ThrowIfNull(now);

        same ??= EqualityComparer<T>.Default.Equals;

        while (Count > now.Count)
        {
            RemoveAt(Count - 1);
        }

        for (var at = 0; at < now.Count; at++)
        {
            if (at == Count)
            {
                Add(now[at]);
            }
            else if (!same(this[at], now[at]))
            {
                this[at] = now[at];
            }
        }
    }
}
