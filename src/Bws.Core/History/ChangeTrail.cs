using System.ComponentModel;
using System.Xml;
using Bws.Core.Snapshots;

namespace Bws.Core.History;

/// <summary>
/// What the System log recorded about the changes a comparison with this machine found, and who made
/// them - the two halves of the audit put side by side, owner's decision of 2026-12-22.
///
/// <b>What the log recorded is not always what the comparison found</b>, so whoever shows a change from here
/// shows the change itself and not only the name on it. Somebody sets a start type to automatic, and a tool
/// then writes "disabled" straight into the registry: the comparison finds "disabled" and the last line in
/// the log is still the first person's. The two cannot be matched here, because the log writes start types
/// in the language of the machine - a person reading both can.
///
/// <b>Two kinds of change and no more, because the log records no more</b>: a start type that differs,
/// and an entry that was not there before. An account, a command or a recovery list changes without
/// leaving a line in it, so nothing is said about those rather than something close.
///
/// <b>Only against this machine, and only for a snapshot of this machine.</b> The log is this machine's, so
/// beside a snapshot of another one it would name somebody who touched a different computer.
/// </summary>
public sealed record ChangeTrail
{
    private static readonly Dictionary<string, ServiceChange> Empty = new(StringComparer.OrdinalIgnoreCase);

    private const string StartType = "startType";

    /// <summary>For a comparison the log has nothing to say about - two files, another machine, or nothing it records.</summary>
    public static ChangeTrail None { get; } = new();

    private Dictionary<string, ServiceChange> StartTypes { get; init; } = Empty;

    private Dictionary<string, ServiceChange> Installations { get; init; } = Empty;

    /// <summary>
    /// Entries whose start type differs and the log holds no line about it although it reaches back far
    /// enough, in the comparison's order. A change made in the registry rather than through the service
    /// manager is one way to get here, so it is worth naming.
    /// </summary>
    public IReadOnlyList<string> NotRecorded { get; private init; } = [];

    /// <summary>
    /// Added entries no installation in the log could be tied to although it reaches back far enough. <b>Not
    /// the same sentence as <see cref="NotRecorded"/></b>: the log writes the display name of the day, so an
    /// installation may be there under a name the entry no longer has.
    /// </summary>
    public IReadOnlyList<string> NotTied { get; private init; } = [];

    /// <summary>
    /// Entries of both kinds with no author because the log begins after the snapshot was taken, or is
    /// empty - so the change may simply be older than what is left of it.
    /// </summary>
    public IReadOnlyList<string> BeforeTheLog { get; private init; } = [];

    /// <summary>When the log begins. Null for an empty one, and when it was never read.</summary>
    public DateTimeOffset? LogBegins { get; private init; }

    /// <summary>Why the log could not be read, in the words of whatever refused it, or null when it was.</summary>
    public string? Failure { get; private init; }

    /// <summary>
    /// Whether an entry here was tied to an installation. Whoever shows it says how that was done, because the
    /// log holds no service name to do it by - see <see cref="Brought"/>.
    /// </summary>
    public bool TiesInstallations => Installations.Count > 0;

    /// <summary>The last change of this entry's start type the log recorded since the snapshot, or null when it holds none.</summary>
    public ServiceChange? StartTypeOf(string serviceName) => StartTypes.GetValueOrDefault(serviceName);

    /// <summary>
    /// The change the log holds for one field of an entry - the start type, or null for every other field.
    /// </summary>
    public ServiceChange? Of(string serviceName, string field) => field == StartType ? StartTypeOf(serviceName) : null;

    /// <summary>The installation that brought this entry since the snapshot, or null when the log holds none.</summary>
    public ServiceChange? InstallationOf(string serviceName) => Installations.GetValueOrDefault(serviceName);

    /// <summary>
    /// Reads the log when the comparison found something it could name an author for, and answers
    /// <see cref="None"/> without opening it when it did not.
    ///
    /// <b>A log that refuses is an answer, not an exception</b>: the comparison is whole without it, so
    /// the refusal goes into <see cref="Failure"/> and whoever shows the comparison says it.
    /// </summary>
    public static ChangeTrail Read(SnapshotDiff diff, Snapshot earlier, Snapshot now, IChangeHistoryReader reader)
    {
        ArgumentNullException.ThrowIfNull(diff);
        ArgumentNullException.ThrowIfNull(earlier);
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(reader);

        if (diff.Caveats.MachineDiffers || (diff.Added.Count == 0 && !diff.Changed.Any(MovedItsStartType)))
        {
            return None;
        }

        try
        {
            return Of(diff, earlier, now, reader.Read());
        }
        catch (Exception refused) when (refused is Win32Exception or InvalidDataException or XmlException or UnauthorizedAccessException)
        {
            return new ChangeTrail { Failure = refused.Message };
        }
    }

    private static ChangeTrail Of(SnapshotDiff diff, Snapshot earlier, Snapshot now, ChangeHistory history)
    {
        // Only what happened between the two sides, and only with a time on it: a change without one cannot
        // be said to have come after the snapshot, and this names a person.
        var since = history.Changes.Where(change => change.At >= earlier.Metadata.TakenAt && change.At <= now.Metadata.TakenAt).ToList();
        var entries = now.Entries.ToDictionary(entry => entry.ServiceName, StringComparer.OrdinalIgnoreCase);

        var moved = Found(
            diff.Changed.Where(MovedItsStartType).Select(entry => entry.ServiceName),
            name => since.FirstOrDefault(change => change.Kind == ChangeKind.StartTypeChanged
                && string.Equals(change.ServiceName, name, StringComparison.OrdinalIgnoreCase)));

        var installed = Found(
            diff.Added.Select(entry => entry.ServiceName),
            name => since.FirstOrDefault(change => Brought(change, entries.GetValueOrDefault(name))));

        var covered = history.Log.ReachesBack is { } oldest && oldest <= earlier.Metadata.TakenAt;

        return new ChangeTrail
        {
            StartTypes = moved.With,
            Installations = installed.With,
            NotRecorded = covered ? moved.Without : [],
            NotTied = covered ? installed.Without : [],
            BeforeTheLog = covered ? [] : [.. moved.Without, .. installed.Without],
            LogBegins = history.Log.ReachesBack
        };
    }

    private static bool MovedItsStartType(ChangedEntry entry) =>
        entry.Differences.Any(difference => difference.Field == StartType);

    /// <summary>
    /// Whether this installation is the one that brought the entry, as far as it can be told. <b>The log
    /// writes the display name and the command, never the service name</b>, so both have to be the entry's
    /// own - a display name alone may belong to two entries. Two entries with both the same, one of them gone
    /// since, can still be taken for each other, which is why <see cref="TiesInstallations"/> is said.
    /// </summary>
    private static bool Brought(ServiceChange change, EntryDocument? entry) =>
        entry is not null
        && change.Kind == ChangeKind.Installed
        && change.BinaryPath is not null
        && string.Equals(change.DisplayName, entry.DisplayName, StringComparison.Ordinal)
        && string.Equals(change.BinaryPath, entry.BinaryPath, StringComparison.OrdinalIgnoreCase);

    private static (Dictionary<string, ServiceChange> With, List<string> Without) Found(
        IEnumerable<string> names, Func<string, ServiceChange?> looked)
    {
        var with = new Dictionary<string, ServiceChange>(StringComparer.OrdinalIgnoreCase);
        var without = new List<string>();

        foreach (var name in names)
        {
            if (looked(name) is { } change)
            {
                with[name] = change;
            }
            else
            {
                without.Add(name);
            }
        }

        return (with, without);
    }
}
