namespace Bws.Core.Tools;

/// <summary>
/// What the check has to say about one driver file. In the order somebody needs them, worst first, which is
/// the order the report lists them in.
/// </summary>
public enum DriverFinding
{
    /// <summary>The file breaks a requirement, so Windows would not load it with Memory integrity on.</summary>
    WouldBeBlocked,

    /// <summary>
    /// Nothing shows in the file, and Windows wrote down that it is not compatible. A driver can break a
    /// requirement only while it runs - and the file may have been updated since.
    /// </summary>
    RecordedByWindows,

    /// <summary>Nothing can be said, and the row says why. <b>Never folded into "no problem"</b> - rule 8.</summary>
    NotChecked,

    /// <summary>The entry names a file that is not there, so there is nothing to load.</summary>
    NoFile,

    /// <summary>The three requirements a file can show are met, and Windows wrote nothing against it.</summary>
    NoProblemFound
}

/// <summary>
/// One driver file and everything known about it. <b>By file rather than by entry</b>, because the file is
/// what Windows checks: several entries can run one, and most driver packages belong to none.
/// </summary>
public sealed record CheckedDriver
{
    /// <summary>The file, or null when nobody could say which one the entry runs.</summary>
    public required string? File { get; init; }

    /// <summary>The entries that run it, none for a file known only from a package or from the log.</summary>
    public required IReadOnlyList<ScmEntry> Entries { get; init; }

    /// <summary>The driver package it stands in, <c>oem12.inf</c>, or null.</summary>
    public required string? Package { get; init; }

    public required DriverHeader Header { get; init; }

    /// <summary>Who signed it and which version it is - what somebody needs to look for a newer one.</summary>
    public required FileInspection Inspection { get; init; }

    /// <summary>What Windows wrote against it, or null.</summary>
    public RecordedRefusal? Refusal { get; init; }

    /// <summary>
    /// The one word for all of the above. A fault in the file wins, because it stands in the file that is
    /// there now. A file that is gone comes before what was once written about it: there is nothing left to
    /// refuse.
    /// </summary>
    public DriverFinding Finding =>
        Header.Faults.Count > 0 ? DriverFinding.WouldBeBlocked
        : Header.Missing ? DriverFinding.NoFile
        : Refusal is not null ? DriverFinding.RecordedByWindows
        : Header.Unchecked is not null ? DriverFinding.NotChecked
        : DriverFinding.NoProblemFound;
}

/// <summary>
/// The whole answer: whether Memory integrity is on, every driver file, and what could not be asked.
/// </summary>
/// <param name="State">Whether it is on now, or why nobody could say.</param>
/// <param name="Log">What Windows wrote, or why it could not be read.</param>
/// <param name="UnreadPackages">
/// How many driver packages could not be looked into - or a refusal, when none could even be listed.
/// </param>
/// <param name="Drivers">Every file, worst first and by name within that.</param>
public sealed record MemoryIntegrityReport(
    Reading<MemoryIntegrityState> State,
    Reading<CodeIntegrityLog> Log,
    Reading<int> UnreadPackages,
    IReadOnlyList<CheckedDriver> Drivers)
{
    public int Count(DriverFinding finding) => Drivers.Count(driver => driver.Finding == finding);

    /// <summary>
    /// How many files were looked into. <b>By what was read and not by the finding</b>: Windows can have recorded a
    /// problem with a file that could not be opened now, and that one is not a checked one.
    /// </summary>
    public int Checked => Drivers.Count(driver => driver.Header is { Unchecked: null, Missing: false });

    /// <summary>
    /// Nothing was found and nothing was left unasked - the only answer a script may read as "go ahead".
    ///
    /// <b>A missing file does not spoil it</b>, because Windows has nothing to load there, and an ordinary
    /// machine has a couple. <b>Neither does a log that is switched off</b>: that is how the machine is set up,
    /// said in a sentence, and it would otherwise answer no for ever. A log that refused to be read does, so does
    /// Windows not saying whether Memory integrity is on, and so does an answer with no file judged in it, which
    /// has nothing to say yes about.
    /// </summary>
    public bool AllClear =>
        Checked > 0
        && Drivers.All(driver => driver.Finding is DriverFinding.NoProblemFound or DriverFinding.NoFile)
        && State.IsPresent
        && Log.IsPresent
        && UnreadPackages is { IsPresent: true, Value: 0 };
}
