using Bws.Core;

namespace Bws.Screens;

/// <summary>
/// Which service needs which, worked out of the list itself. Windows is asked nothing, so it can be known for whatever is
/// picked, at once. What a plan does still comes from Windows.
///
/// A service can need a whole load order group. Windows then writes the name of the group with a plus before it, and one
/// running service of that group is enough. So the services of the group are shown as what it needs, and none of them counts
/// it among those that need them: Windows does not either (sc enumdepend, 2026-12-30, NetBIOS and RemoteAccess).
/// </summary>
internal sealed class Ties
{
    private const char GroupMark = '+';

    private readonly Dictionary<string, EntryRow> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILookup<string, EntryRow> _groups;
    private readonly ILookup<EntryRow, EntryRow> _neededBy;

    internal Ties(IReadOnlyList<EntryRow> everything)
    {
        ArgumentNullException.ThrowIfNull(everything);

        foreach (var row in everything)
        {
            _byName[row.ServiceName] = row;
        }

        _groups = everything
            .Where(row => row.Entry.LoadOrderGroup is { IsPresent: true, Value.Length: > 0 })
            .ToLookup(row => row.Entry.LoadOrderGroup.Value!, StringComparer.OrdinalIgnoreCase);
        // By the row itself and not by a name, so there is no spelling to compare.
        _neededBy = (from row in everything from needed in ByName(row) select KeyValuePair.Create(needed, row))
            .ToLookup(
                tie => tie.Key,
                tie => tie.Value);
        Unread = everything.Count(row => Unknown(row.Entry));
    }

    internal static Ties None { get; } = new([]);

    /// <summary>How many do not say what they need, so that they may be missing among those that need another one.</summary>
    internal int Unread { get; }

    /// <summary>What it needs could not be read, which is not the same as needing nothing.</summary>
    internal static bool Unknown(ScmEntry entry) => entry.DependsOn.Outcome is ReadOutcome.Denied or ReadOutcome.NotRead;

    /// <summary>It runs, or is on its way up or down. The same for every count of what would stop.</summary>
    internal static bool IsUp(EntryRow row) => row.Entry.Status != EntryStatus.Stopped;

    /// <summary>What this one names as needed. A name nobody has is left out, because there is nothing to show of it.</summary>
    internal IReadOnlyList<EntryRow> Needs(EntryRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var groups = (row.Entry.DependsOn.ValueOr(null) ?? []).Where(needed => needed.StartsWith(GroupMark)).SelectMany(needed => _groups[needed[1..]]);

        return [.. ByName(row).Concat(groups).Where(needed => needed != row).Distinct()];
    }

    /// <summary>What names this one as needed.</summary>
    internal IReadOnlyList<EntryRow> NeededBy(EntryRow row) => [.. _neededBy[row]];

    /// <summary>
    /// The services that run now and need one of these, also through another one: what has to stop before these can. The ones
    /// asked about are not among them.
    /// </summary>
    internal IReadOnlyList<EntryRow> Along(IReadOnlyCollection<EntryRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var found = new HashSet<EntryRow>(rows);
        var next = new Queue<EntryRow>(rows);

        while (next.TryDequeue(out var row))
        {
            foreach (var other in _neededBy[row].Where(other => IsUp(other) && found.Add(other)))
            {
                next.Enqueue(other);
            }
        }

        // A driver is passed on the way, because a service can stand behind it, and is not one of the services.
        return [.. found.Except(rows).Where(row => !row.Entry.IsDriver)];
    }

    /// <summary>
    /// How many services would stop with this one. Windows is believed where it has been asked, which it is for the service
    /// the details show. Until it answers, and where it does not, it is worked out here.
    /// </summary>
    /// <returns>How many, and how many more there may be that nobody could look at.</returns>
    internal (int Count, int Unread) WouldStop(EntryRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Entry.RequiredBy is not { IsPresent: true, Value: { } named })
        {
            // On its way: a sentence about what is missing would be gone a moment later.
            return (Along([row]).Count, row.Entry.RequiredBy.Outcome == ReadOutcome.NotRead ? 0 : Unread);
        }

        var known = named.Select(_byName.GetValueOrDefault).OfType<EntryRow>().ToList();

        return (known.Count(other => IsUp(other) && !other.Entry.IsDriver), named.Count - known.Count);
    }

    /// <summary>
    /// What keeps this one from being stopped: itself, or a service that needs it. Null where nothing does. Only a service
    /// that runs is asked, because on its way up or down one takes no request at all, and a moment later it does.
    /// </summary>
    internal EntryRow? InTheWay(EntryRow row) =>
        Refuses(row) ? row : Along([row]).FirstOrDefault(Refuses);

    private static bool Refuses(EntryRow row) =>
        row.Entry is { Status: EntryStatus.Running, AcceptsStop: { IsPresent: true, Value: false } };

    private IEnumerable<EntryRow> ByName(EntryRow row) =>
        (row.Entry.DependsOn.ValueOr(null) ?? []).Select(_byName.GetValueOrDefault).OfType<EntryRow>().Where(needed => needed != row).Distinct();
}
