using Bws.Core;
using Bws.Core.Tests.Fakes;
using Bws.Core.Tools;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// A machine with a driver of every kind the check can tell apart, for the tests of the driver check in the window.
/// </summary>
internal static class DriverChecks
{
    internal const string Folder = @"C:\Windows\System32\drivers\";

    /// <summary>One that would be blocked, one Windows wrote down, a good one, and a file no entry runs.</summary>
    internal static FakeMemoryIntegrityFacts Facts() => new FakeMemoryIntegrityFacts
    {
        Written = FakeMemoryIntegrityFacts.Records(new RecordedRefusal(
            new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero), @"\Device\HarddiskVolume3\Windows\System32\drivers\quiet.sys"))
    }
        .Has(Folder + "old.sys", FakeMemoryIntegrityFacts.Bad)
        .Has(Folder + "quiet.sys", FakeMemoryIntegrityFacts.Good)
        .Has(Folder + "good.sys", FakeMemoryIntegrityFacts.Good)
        .Packaged(Folder + "waiting.sys", "oem12.inf", FakeMemoryIntegrityFacts.Bad);

    internal static LiveMachine Machine() => new(Rows.Entry("Spooler"), Driver("good"), Driver("quiet"), Driver("old"));

    internal static ScmEntry Driver(string name) =>
        Rows.Driver(name) with { BinaryFile = Reading<string>.Present(Folder + name + ".sys") };

    internal static MainViewModel Model(LiveMachine machine, IMemoryIntegrityFacts facts) =>
        new(machine, new SteppedClock(), new Inspector(), drivers: facts);

    /// <summary>The page with an answer about these entries, without a window or a model.</summary>
    internal static MemoryIntegritySheet Sheet(FakeMemoryIntegrityFacts facts, params ScmEntry[] entries)
    {
        var sheet = new MemoryIntegritySheet();

        Check(sheet, facts, entries);

        return sheet;
    }

    /// <summary>Another answer on the same page.</summary>
    internal static void Check(MemoryIntegritySheet sheet, FakeMemoryIntegrityFacts facts, params ScmEntry[] entries) => sheet.Take(
        MemoryIntegrityCheck.Run(entries, facts, new Inspector()), new DateTimeOffset(2026, 12, 23, 9, 30, 0, TimeSpan.Zero));

    /// <summary>Every file signed and readable.</summary>
    private sealed class Inspector : IBinaryInspector
    {
        public FileInspection Inspect(string file) => new(
            Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Some Maker")),
            Reading<string>.Present("1.2.3.4"),
            Reading<string>.NotRead());
    }
}
