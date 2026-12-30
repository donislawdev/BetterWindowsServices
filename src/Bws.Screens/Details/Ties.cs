using Bws.Core;

namespace Bws.Screens;

/// <summary>
/// Which service needs which, worked out of the list itself. Windows is asked nothing, so it can be known for whatever is
/// picked, at once. What a plan does still comes from Windows.
///
/// A service can need a whole load order group. Windows then writes the name of the group with a plus before it, and every
/// service of that group is one it needs.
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
        _neededBy = (from row in everything from needed in Needs(row) select KeyValuePair.Create(needed, row))
            .ToLookup(
                tie => tie.Key,
                tie => tie.Value);
    }

    internal static Ties None { get; } = new([]);

    /// <summary>What this one names as needed. A name nobody has is left out, because there is nothing to show of it.</summary>
    internal IReadOnlyList<EntryRow> Needs(EntryRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return [.. (row.Entry.DependsOn.ValueOr(null) ?? []).SelectMany(Named).Where(needed => needed != row).Distinct()];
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
            foreach (var other in _neededBy[row].Where(other => Runs(other) && found.Add(other)))
            {
                next.Enqueue(other);
            }
        }

        return [.. found.Except(rows)];
    }

    /// <summary>
    /// What keeps this one from being stopped: itself, or a service that needs it. Null where nothing does. Only a service
    /// that runs is asked, because on its way up or down one takes no request at all, and a moment later it does.
    /// </summary>
    internal EntryRow? InTheWay(EntryRow row) =>
        Refuses(row) ? row : Along([row]).FirstOrDefault(Refuses);

    private static bool Runs(EntryRow row) => !row.Entry.IsDriver && row.Entry.Status != EntryStatus.Stopped;

    private static bool Refuses(EntryRow row) =>
        row.Entry is { Status: EntryStatus.Running, AcceptsStop: { IsPresent: true, Value: false } };

    private IEnumerable<EntryRow> Named(string needed) =>
        needed.StartsWith(GroupMark) ? _groups[needed[1..]]
        : _byName.TryGetValue(needed, out var row) ? [row]
        : [];
}
