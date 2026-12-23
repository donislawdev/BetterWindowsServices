namespace Bws.Core.Snapshots;

/// <summary>
/// One entry that says something different on the two sides, and what a person needs to be told about
/// it - the report on the command line and the table in the window read the same members, so the two
/// never sort one change two ways.
/// </summary>
public sealed partial record ChangedEntry
{
    /// <summary>
    /// The version the file states about itself, when both sides read it and it is the same - otherwise
    /// null: another version, no version, or a side that could not read one.
    ///
    /// <b>What makes a changed hash worth a line of its own.</b> A newer version explains another file. The
    /// same version over another file explains nothing, and may only be said when both sides really hold it.
    /// </summary>
    public string? VersionOnBothSides { get; init; }

    /// <summary>
    /// The part of a report this entry belongs to: settings when any of its settings differ, the program
    /// file when only that does, and otherwise what was running. An entry stands in one place, the first
    /// that fits. Asked of an entry with a difference - one that was only not fully compared has none.
    /// </summary>
    public DifferenceKind Kind => Differences.Count == 0 ? DifferenceKind.RunningState : Differences.Min(difference => difference.Kind);

    /// <summary>The entry's running state on the two sides, or null when it did not differ.</summary>
    public FieldDifference? State => Differences.FirstOrDefault(difference => difference.Kind == DifferenceKind.RunningState);

    /// <summary>
    /// The differences without those another one of them already says, in the same order.
    ///
    /// Three are left out, each only beside the one that says it: the hash beside a changed version, a changed
    /// command or a file that came or went, the file's path beside the changed command it is worked out from,
    /// and a driver's new folder in the driver store beside the new version or the new hash that came with it.
    /// <b>Whoever shows this says where the whole list is</b> - a difference folded away without a word would
    /// be silence.
    ///
    /// <b>No two of them may answer for each other</b>, or both would go and nothing would stay. A driver put
    /// into the store again differs in its folder and in its hash, so there the hash stays and the folder goes.
    /// </summary>
    public IReadOnlyList<FieldDifference> InBrief => [.. Differences.Where(difference => !SaidByAnother(difference))];

    /// <summary>
    /// The two versions, when a newer or older file is ALL there is to say about this entry besides its
    /// running state - what lets a report give one line to a hundred entries that took the same step. Null
    /// when something more happened: a signature that changed, a file that is gone, a setting.
    /// </summary>
    public VersionStep? OnlyVersion =>
        Only is { Field: Version } only ? VersionStep.Of(only.Before, only.After) : null;

    /// <summary>
    /// Whether another file under the entry is all there is to say about it besides its running state - the
    /// version did not change, or nobody knows one, and <see cref="VersionOnBothSides"/> says which.
    /// </summary>
    public bool OnlyFile => Only is { Field: Hash };

    /// <summary>The one thing to say about an entry besides its running state, or null when there are more, or none.</summary>
    private FieldDifference? Only =>
        Incomparable.Count == 0
        && InBrief.Where(difference => difference.Kind != DifferenceKind.RunningState).ToList() is [var only]
            ? only
            : null;

    private const string Version = "fileVersion";

    private const string Hash = "binaryHash";

    private const string File = "binaryFile";

    private const string Command = "binaryPath";

    private const string OnDisk = "binaryOnDisk";

    private bool SaidByAnother(FieldDifference difference) => difference.Field switch
    {
        Hash => Differs(Version) || Differs(OnDisk) || Differences.Any(other => other.Field == Command && !DifferenceKinds.Restaged(other)),
        File => Differs(Command),
        Command => DifferenceKinds.Restaged(difference) && (Differs(Version) || Differs(Hash)),
        _ => false
    };

    private bool Differs(string field) => Differences.Any(difference => difference.Field == field);
}

/// <summary>From one version of a program to another. Null is a file that states none.</summary>
public sealed record VersionStep(string? Before, string? After)
{
    /// <summary>
    /// The step without what some makers write in brackets after the number - Windows puts the name of its
    /// build there, the same one on both sides of every update. <b>Only when the numbers alone tell the two
    /// apart</b>, because a step from a version to itself says nothing.
    /// </summary>
    internal static VersionStep Of(string? before, string? after)
    {
        var (from, to) = (Number(before), Number(after));

        return from == to ? new VersionStep(before, after) : new VersionStep(from, to);
    }

    private static string? Number(string? version) =>
        version?.IndexOf(" (", StringComparison.Ordinal) is > 0 and var at ? version[..at] : version;
}
