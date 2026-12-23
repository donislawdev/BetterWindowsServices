namespace Bws.Core.Tools;

/// <summary>Whether Memory integrity is on in the Windows that is running now.</summary>
public enum MemoryIntegrityState
{
    Off,
    On,

    /// <summary>Windows checks and writes down what it finds, and blocks nothing.</summary>
    AuditOnly
}

/// <summary>One driver file inside a driver package Windows keeps, and which package it belongs to.</summary>
/// <param name="File">The file, in Windows' store of driver packages.</param>
/// <param name="Package">
/// The name Windows gave the package when it was added - <c>oem12.inf</c>. What <c>pnputil</c> takes, so it is
/// how somebody finds or removes it.
/// </param>
public sealed record PackagedDriver(string File, string Package);

/// <summary>The driver packages other makers added to this Windows.</summary>
/// <param name="Drivers">Every driver file in them.</param>
/// <param name="Unread">How many packages could not be looked into, so the answer can say so.</param>
public sealed record DriverPackages(IReadOnlyList<PackagedDriver> Drivers, int Unread);

/// <summary>
/// Windows wrote down that a file does not meet Memory integrity.
/// </summary>
/// <param name="At">When it was written.</param>
/// <param name="File">The file as Windows spelled it, usually <c>\Device\HarddiskVolume3\Windows\...</c>.</param>
public sealed record RecordedRefusal(DateTimeOffset? At, string File);

/// <summary>What Windows wrote about code it checked - the Code Integrity event log.</summary>
/// <param name="Enabled">Whether Windows writes to it at all. Off means silence says nothing.</param>
/// <param name="ReachesBack">When the oldest event in it was written, or null when there is none.</param>
/// <param name="Refusals">The newest refusal of each file, newest first.</param>
public sealed record CodeIntegrityLog(
    bool Enabled, DateTimeOffset? ReachesBack, IReadOnlyList<RecordedRefusal> Refusals);

/// <summary>
/// The four questions the check asks of Windows. One implementation talks to it, and a test hands in a
/// machine of its own.
///
/// <b>Nothing here throws because Windows said no</b> - every question answers with what it learned or with
/// the refusal, because one of the four failing takes nothing away from the other three.
/// </summary>
public interface IMemoryIntegrityFacts
{
    Reading<MemoryIntegrityState> State();

    /// <summary>What the header of one file says. Asked from several threads at once.</summary>
    DriverHeader Header(string file);

    Reading<DriverPackages> Packages();

    Reading<CodeIntegrityLog> Log();

    /// <summary>
    /// The file a refusal is about, on the disk Windows runs from - or null when the log named it in a way
    /// that does not lead there. <b>A place to look, not a promise</b>: the log writes the volume by number.
    /// </summary>
    string? OnThisDisk(string recorded);
}
