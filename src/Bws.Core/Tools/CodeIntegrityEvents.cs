using Bws.Core.History;

namespace Bws.Core.Tools;

/// <summary>
/// The events Windows writes when a file does not meet Memory integrity, turned into what the check
/// needs - from the text alone, so every shape can be tested without the log.
///
/// <b>TWO NUMBERS, EACH FROM A MICROSOFT PAGE.</b> 3087: "Generally, memory integrity compatibility events
/// have EventID=3087" (learn.microsoft.com, "Memory integrity and VBS enablement"). 3111: "The file under
/// validation didn't meet the hypervisor-protected code integrity (HVCI) policy" ("Understanding App
/// Control event IDs"). The fields come from the provider's manifest, read on 2026-12-23
/// (<c>Get-WinEvent -ListProvider Microsoft-Windows-CodeIntegrity</c>): both name the file in
/// <c>FileNameBuffer</c>.
///
/// <b>NO REAL ONE WAS EVER SEEN HERE</b> - neither the owner's machine nor the throwaway one holds any, and
/// the second cannot run Memory integrity at all. What is measured is the spelling of the path, on event
/// 3033 from the same provider with the same field.
/// </summary>
internal static class CodeIntegrityEvents
{
    internal const string Channel = "Microsoft-Windows-CodeIntegrity/Operational";

    private const string Provider = "Microsoft-Windows-CodeIntegrity";
    private const string Volume = @"\Device\HarddiskVolume";

    /// <summary>By provider as well as number, because numbers belong to providers.</summary>
    internal const string Query =
        "*[System[Provider[@Name='" + Provider + "'] and (EventID=3087 or EventID=3111)]]";

    /// <summary>The refusal an event records, or null for any other event and for one that names no file.</summary>
    internal static RecordedRefusal? Refusal(string xml)
    {
        var rendered = RenderedEvent.Of(xml);

        return rendered.Id is 3087 or 3111
               && string.Equals(rendered.Provider, Provider, StringComparison.Ordinal)
               && rendered.Data("FileNameBuffer") is { } file
            ? new RecordedRefusal(rendered.At, file)
            : null;
    }

    /// <summary>
    /// The newest refusal of each file, out of refusals that arrive newest first. A driver refused at every
    /// start is one driver, and the day that matters is the last one.
    /// </summary>
    internal static IReadOnlyList<RecordedRefusal> Newest(IEnumerable<RecordedRefusal?> refusals) =>
        [.. refusals.OfType<RecordedRefusal>().DistinctBy(refusal => refusal.File, StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// Where a recorded path is on the disk Windows runs from, or null when it does not say.
    ///
    /// The log names a volume by its number (<c>\Device\HarddiskVolume4\Windows\...</c>), and the number is not
    /// kept: Windows' device objects "don't persist when the system restarts" (learn.microsoft.com, "Supporting
    /// Mount Manager requests in a Storage Class Driver"), and the record may be months old. So a path inside the
    /// Windows folder is looked for on Windows' own disk whatever its number, because this log is written by the
    /// Windows that is running. Any other path only when the number is the one that disk has now - a driver on
    /// another disk must not be taken for the file standing at the same path on this one.
    /// </summary>
    /// <param name="windowsVolume">What the disk of the Windows folder is called now, or null when nobody said.</param>
    internal static string? OnThisDisk(string recorded, string windowsDirectory, string? windowsVolume)
    {
        if (!recorded.StartsWith(Volume, StringComparison.OrdinalIgnoreCase)
            || Path.GetPathRoot(windowsDirectory) is not { Length: > 0 } disk)
        {
            return null;
        }

        var rest = recorded.IndexOf('\\', Volume.Length);

        if (rest < 0 || rest == recorded.Length - 1)
        {
            return null;
        }

        var here = disk + recorded[(rest + 1)..];

        return string.Equals(recorded[..rest], windowsVolume, StringComparison.OrdinalIgnoreCase)
               || here.StartsWith(windowsDirectory.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase)
            ? here
            : null;
    }
}
