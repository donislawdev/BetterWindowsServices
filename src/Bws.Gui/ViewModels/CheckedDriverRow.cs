using Bws.Core.Tools;

namespace Bws.Gui.ViewModels;

/// <summary>
/// One line of the driver check: a file and everything the check has to say about it.
///
/// <b>Public because the table binds to it</b> - WPF's binding cannot see an internal property from outside this
/// assembly. <b>Worked out once</b>, when the answer arrives: it is a statement about the files as they were then.
/// </summary>
public sealed class CheckedDriverRow
{
    internal CheckedDriverRow(CheckedDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);

        Finding = driver.Finding;
        Result = MemoryIntegrityWords.Of(driver.Finding);
        Driver = MemoryIntegrityWords.Name(driver);
        Entry = MemoryIntegrityWords.Entry(driver);
        Why = MemoryIntegrityWords.Why(driver);
        Publisher = Cell(driver.Finding, () => CellFaces.PublisherLabel(driver.Inspection.Signature));
        Version = Cell(driver.Finding, () => CellFaces.Say(driver.Inspection.Version, version => version));
        File = driver.File ?? string.Empty;
        Package = driver.Package ?? string.Empty;
        ServiceNames = [.. driver.Entries.Select(entry => entry.ServiceName)];
        Said = RowSearch.Said(Result, Driver, Entry, Why, Publisher, Version, File);
    }

    /// <summary>The result itself, which the table sorts by: worst first, the order the core gives them.</summary>
    public DriverFinding Finding { get; }

    /// <summary>The result in words.</summary>
    public string Result { get; }

    /// <summary>
    /// Which mark stands beside the result. <b>None for a file without a problem and for one that is not there</b>:
    /// marking five hundred ordinary rows is how a mark stops meaning anything.
    /// </summary>
    public string DriverShape => Finding switch
    {
        DriverFinding.WouldBeBlocked => CellShapes.Blocked,
        DriverFinding.RecordedByWindows => CellShapes.Recorded,
        DriverFinding.NotChecked => CellShapes.Unknown,
        _ => CellShapes.Ordinary
    };

    /// <summary>What a person calls the driver.</summary>
    public string Driver { get; }

    /// <summary>The entries that run it, or where it waits when none does.</summary>
    public string Entry { get; }

    /// <summary>Why the result is what it is.</summary>
    public string Why { get; }

    /// <summary>Who signed it, a name the signature does not vouch for never bare.</summary>
    public string Publisher { get; }

    /// <summary>The file's version.</summary>
    public string Version { get; }

    /// <summary>The file.</summary>
    public string File { get; }

    /// <summary>The driver package it stands in - for the exported file, where it is a column of its own.</summary>
    internal string Package { get; }

    /// <summary>The entries that run it by the name that never changes - what leads to them on the list.</summary>
    internal IReadOnlyList<string> ServiceNames { get; }

    /// <summary>Every cell as the search reads it.</summary>
    internal string Said { get; }

    /// <summary>A file that is not there has no publisher and no version, rather than two cells saying so again.</summary>
    private static string Cell(DriverFinding finding, Func<string> value) => finding == DriverFinding.NoFile ? string.Empty : value();
}
