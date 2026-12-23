using Bws.Core.Tools;

namespace Bws.Core.Tests.Fakes;

/// <summary>
/// A machine of its own for the Memory integrity check: which files it has, which packages, and what Windows
/// wrote. <b>A file nobody described is not there</b>, so a test that names the wrong path learns it.
/// </summary>
internal sealed class FakeMemoryIntegrityFacts : IMemoryIntegrityFacts
{
    private const string Volume = @"\Device\HarddiskVolume";

    private readonly Dictionary<string, DriverHeader> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PackagedDriver> _packaged = [];

    /// <summary>A checked file with nothing wrong - the header of a good driver, read the way every one is.</summary>
    internal static DriverHeader Good { get; } = DriverImage.Good.Header();

    /// <summary>A checked file with one thing wrong.</summary>
    internal static DriverHeader Bad { get; } = (DriverImage.Good with { Alignment = 0x20 }).Header();

    internal Reading<MemoryIntegrityState> Now { get; init; } = Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.Off);

    internal Reading<CodeIntegrityLog> Written { get; init; } = Records();

    /// <summary>How many packages could not be looked into.</summary>
    internal int UnreadPackages { get; init; }

    /// <summary>Set to have the packages refused altogether.</summary>
    internal Reading<DriverPackages>? RefusedPackages { get; init; }

    internal static Reading<CodeIntegrityLog> Records(params RecordedRefusal[] refusals) =>
        Reading<CodeIntegrityLog>.Present(new CodeIntegrityLog(Enabled: true, ReachesBack: null, refusals));

    internal FakeMemoryIntegrityFacts Has(string file, DriverHeader header)
    {
        _files[file] = header;

        return this;
    }

    internal FakeMemoryIntegrityFacts Packaged(string file, string package, DriverHeader header)
    {
        _packaged.Add(new PackagedDriver(file, package));

        return Has(file, header);
    }

    public Reading<MemoryIntegrityState> State() => Now;

    public DriverHeader Header(string file) => _files.GetValueOrDefault(file, DriverHeader.Gone);

    public Reading<DriverPackages> Packages() =>
        RefusedPackages ?? Reading<DriverPackages>.Present(new DriverPackages(_packaged, UnreadPackages));

    public Reading<CodeIntegrityLog> Log() => Written;

    /// <summary>A machine with one disk. The real way from a recorded path to the disk is CodeIntegrityEventsTests.</summary>
    public string? OnThisDisk(string recorded) => recorded.StartsWith(Volume, StringComparison.OrdinalIgnoreCase)
        ? "C:" + recorded[recorded.IndexOf('\\', Volume.Length)..]
        : null;
}
