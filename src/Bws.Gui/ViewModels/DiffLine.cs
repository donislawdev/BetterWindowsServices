namespace Bws.Gui.ViewModels;

/// <summary>
/// One row of the comparison table: an entry, one thing about it, and what that thing was on the
/// earlier side and is on the later one.
/// </summary>
/// <param name="ServiceName">The identity the two sides were matched by - `ADR-14`.</param>
/// <param name="What">
/// The field, in the words the list's column heading uses for it - or, for an entry that came or
/// went, a sentence saying so.
/// </param>
public sealed record DiffLine(string ServiceName, string DisplayName, string What, string Before, string After)
{
    /// <summary>
    /// What kind of row this is - the question the filter over the table asks (W2-b). Kept beside the
    /// words rather than read back out of them, because the words are a translation and this is not.
    /// </summary>
    internal DiffLineKind Kind { get; init; }

    /// <summary>
    /// The snapshot's own name for the field a row is about, or null for a row about a whole entry -
    /// what the filter groups the changed rows by.
    /// </summary>
    internal string? Field { get; init; }

    /// <summary>
    /// A changed program file no newer version explains - another signature, a file that is gone, other
    /// contents under the same version. Ahead of the ones an update explains, because these are few and a
    /// monthly update leaves some 250 of the others (measured 2026-12-22 over 801 entries).
    /// </summary>
    internal bool Unexplained { get; init; }

    /// <summary>
    /// Who made the change and when, as far as the System log of this machine says, or empty - for a start
    /// type and for an entry that was added, which is all that log records.
    /// </summary>
    public string By { get; init; } = string.Empty;

    /// <summary>
    /// The part of the comparison this row belongs to, in words - what lets somebody pass over two hundred
    /// updated files to the one setting that changed, the owner's decision of 2026-12-22.
    /// </summary>
    public string Part => Kind switch
    {
        DiffLineKind.Added or DiffLineKind.Removed => Texts.Of("gui.diff.part.entry"),
        DiffLineKind.Setting => Texts.Of("gui.diff.part.setting"),
        DiffLineKind.ProgramFile => Texts.Of("gui.diff.part.programFile"),
        DiffLineKind.RunningState => Texts.Of("gui.diff.part.runningState"),
        _ => Texts.Of("gui.diff.part.notCompared")
    };

    /// <summary>
    /// Where the row stands while nobody has sorted the table: the parts in the order somebody wants to
    /// read them, whatever the words for them are in this language. Public because the grid sorts by it.
    /// </summary>
    public int Order => (2 * (int)Kind) + (Unexplained ? 0 : 1);
}

/// <summary>The kinds of row the comparison table holds, in the order the table opens in (<see cref="DiffLine.Order"/>).</summary>
internal enum DiffLineKind
{
    Added,
    Removed,
    Setting,
    ProgramFile,
    RunningState,

    /// <summary>An entry only one side could see, so there was nothing to compare it with.</summary>
    Uncertain,

    /// <summary>A field one side holds no value for.</summary>
    NotCompared
}

/// <summary>How much of each entry the table shows - the first group under "Show".</summary>
internal enum DiffDetail
{
    /// <summary>
    /// Without what another row of the same entry already says (<see cref="Bws.Core.Snapshots.ChangedEntry.InBrief"/>),
    /// so an updated program is one row rather than its version, its hash and its folder.
    /// </summary>
    Brief,

    /// <summary>Every field that differs, hashes and all.</summary>
    EveryField
}
