using Bws.Core.Tests.Fakes;
using Bws.Core.Sentences;
using Bws.Core.Tools;

namespace Bws.Core.Tests;

/// <summary>
/// What the Memory integrity check says about a machine, on machines made up here - which files it looks at,
/// what it calls each, and when a script may read the whole as "go ahead".
/// </summary>
public sealed class MemoryIntegrityCheckTests
{
    private const string Folder = @"C:\WINDOWS\System32\drivers\";

    private static readonly DateTimeOffset Yesterday = new(2026, 12, 22, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Every_file_is_named_by_what_is_wrong_with_it_and_the_worst_stands_first()
    {
        var facts = new FakeMemoryIntegrityFacts { Written = FakeMemoryIntegrityFacts.Records(Record("windows-said-no.sys")) }
            .Has(Folder + "good.sys", FakeMemoryIntegrityFacts.Good)
            .Has(Folder + "bad.sys", FakeMemoryIntegrityFacts.Bad)
            .Has(Folder + "locked.sys", DriverHeader.NotChecked(UncheckedReason.CouldNotRead, 5, "Access is denied."))
            .Has(Folder + "windows-said-no.sys", FakeMemoryIntegrityFacts.Good);

        var report = Check(facts, Driver("good"), Driver("gone"), Driver("locked"), Driver("windows-said-no"), Driver("bad"));

        Assert.Equal(
            [
                ("bad", DriverFinding.WouldBeBlocked),
                ("windows-said-no", DriverFinding.RecordedByWindows),
                ("locked", DriverFinding.NotChecked),
                ("gone", DriverFinding.NoFile),
                ("good", DriverFinding.NoProblemFound)
            ],
            report.Drivers.Select(driver => (driver.Entries[0].ServiceName, driver.Finding)));

        Assert.Equal(3, report.Checked);
        Assert.False(report.AllClear);
    }

    [Fact]
    public void Two_entries_running_one_file_are_one_row()
    {
        // Compared without case, the way Windows compares paths.
        var facts = new FakeMemoryIntegrityFacts().Has(Folder + "shared.sys", FakeMemoryIntegrityFacts.Bad);
        var shouted = Driver("second") with { BinaryFile = Reading<string>.Present((Folder + "shared.sys").ToUpperInvariant()) };

        var row = Assert.Single(Check(facts, Driver("shared"), shouted).Drivers);

        Assert.Equal(["shared", "second"], row.Entries.Select(entry => entry.ServiceName));
    }

    [Fact]
    public void A_service_is_not_a_driver_and_is_left_out()
    {
        var service = Entries.Any;

        Assert.False(service.IsDriver);
        Assert.Empty(Check(new FakeMemoryIntegrityFacts(), service).Drivers);
    }

    [Fact]
    public void A_package_no_entry_names_is_checked_and_its_copies_for_other_processors_are_not()
    {
        var facts = new FakeMemoryIntegrityFacts()
            .Packaged(@"C:\store\old\x64\old.sys", "oem7.inf", FakeMemoryIntegrityFacts.Bad)
            .Packaged(@"C:\store\old\x86\old.sys", "oem7.inf", DriverHeader.NotChecked(UncheckedReason.OtherProcessor));

        var row = Assert.Single(Check(facts).Drivers);

        Assert.Equal(@"C:\store\old\x64\old.sys", row.File);
        Assert.Equal("oem7.inf", row.Package);
        Assert.Empty(row.Entries);
        Assert.Equal(DriverFinding.WouldBeBlocked, row.Finding);
    }

    [Fact]
    public void A_driver_for_another_processor_that_an_entry_names_stays_and_says_so()
    {
        var facts = new FakeMemoryIntegrityFacts()
            .Has(Folder + "old.sys", DriverHeader.NotChecked(UncheckedReason.OtherProcessor));

        Assert.Equal(DriverFinding.NotChecked, Assert.Single(Check(facts, Driver("old")).Drivers).Finding);
    }

    [Fact]
    public void A_file_only_the_log_names_keeps_the_spelling_of_Windows_when_it_is_not_on_this_disk()
    {
        var facts = new FakeMemoryIntegrityFacts { Written = FakeMemoryIntegrityFacts.Records(Record("elsewhere.sys")) };

        var row = Assert.Single(Check(facts).Drivers);

        // Not "the file is gone" - the log writes a volume by number, so it may stand on another one.
        Assert.Equal(DriverFinding.RecordedByWindows, row.Finding);
        Assert.Equal(@"\Device\HarddiskVolume3\WINDOWS\System32\drivers\elsewhere.sys", row.File);
    }

    /// <summary>Windows recorded it and nobody could open it now: a finding, and not one of the checked files.</summary>
    [Fact]
    public void A_recorded_file_that_could_not_be_read_is_not_counted_as_checked()
    {
        var facts = new FakeMemoryIntegrityFacts { Written = FakeMemoryIntegrityFacts.Records(Record("locked.sys")) }
            .Has(Folder + "locked.sys", DriverHeader.NotChecked(UncheckedReason.CouldNotRead, 32, "It is in use."));

        var report = Check(facts, Driver("locked"));

        Assert.Equal((0, 1), (report.Checked, report.Count(DriverFinding.RecordedByWindows)));
        Assert.Equal("memoryIntegrity.verdict.recorded", MemoryIntegritySentences.Verdict(report).Name);
        Assert.Equal("memoryIntegrity.verdict.nothing", MemoryIntegritySentences.Verdict(Check(new FakeMemoryIntegrityFacts())).Name);
    }

    [Fact]
    public void A_file_that_is_gone_is_gone_whatever_was_once_written_about_it()
    {
        var facts = new FakeMemoryIntegrityFacts { Written = FakeMemoryIntegrityFacts.Records(Record("removed.sys")) };

        Assert.Equal(DriverFinding.NoFile, Assert.Single(Check(facts, Driver("removed")).Drivers).Finding);
    }

    [Fact]
    public void The_newest_record_about_a_file_is_the_one_it_carries()
    {
        var facts = new FakeMemoryIntegrityFacts
        {
            Written = FakeMemoryIntegrityFacts.Records(
                Record("twice.sys"),
                new RecordedRefusal(Yesterday.AddDays(-9), @"\Device\HarddiskVolume8\WINDOWS\System32\drivers\twice.sys"))
        }.Has(Folder + "twice.sys", FakeMemoryIntegrityFacts.Good);

        Assert.Equal(Yesterday, Assert.Single(Check(facts, Driver("twice")).Drivers).Refusal?.At);
    }

    [Fact]
    public void An_entry_whose_file_nobody_can_name_is_a_row_with_the_reason()
    {
        var refused = Driver("refused") with { BinaryFile = Reading<string>.Denied(5, "Access is denied.") };
        var silent = Driver("silent") with { BinaryFile = Reading<string>.Absent() };

        var rows = Check(new FakeMemoryIntegrityFacts(), refused, silent).Drivers;

        Assert.Equal(
            [(UncheckedReason.CouldNotRead, 5), (UncheckedReason.NoFileNamed, 0)],
            rows.Select(row => (row.Header.Unchecked!.Value, row.Header.ErrorCode)));
        Assert.All(rows, row => Assert.Null(row.File));
    }

    /// <summary>
    /// The one answer a script acts on. <b>Every way it must turn to no is here</b>, each beside the machine that
    /// differs from the clear one by that alone.
    /// </summary>
    [Fact]
    public void All_clear_is_said_only_when_nothing_was_found_and_nothing_left_unasked()
    {
        var refusedLog = Reading<CodeIntegrityLog>.Denied(5, "Access is denied.");
        var switchedOff = Reading<CodeIntegrityLog>.Present(new CodeIntegrityLog(Enabled: false, ReachesBack: null, []));

        Assert.True(Clear(new FakeMemoryIntegrityFacts()));
        Assert.True(Clear(new FakeMemoryIntegrityFacts { Written = switchedOff }));
        Assert.True(Clear(new FakeMemoryIntegrityFacts(), Driver("gone")));

        Assert.False(Clear(new FakeMemoryIntegrityFacts { Now = Reading<MemoryIntegrityState>.Denied(5, "Access is denied.") }));
        Assert.False(Clear(new FakeMemoryIntegrityFacts { Written = refusedLog }));
        Assert.False(Clear(new FakeMemoryIntegrityFacts { UnreadPackages = 1 }));
        Assert.False(Clear(new FakeMemoryIntegrityFacts { RefusedPackages = Reading<DriverPackages>.Denied(5, "Access is denied.") }));
        Assert.False(Clear(new FakeMemoryIntegrityFacts { Written = FakeMemoryIntegrityFacts.Records(Record("good.sys")) }));
        Assert.False(Clear(new FakeMemoryIntegrityFacts().Has(Folder + "bad.sys", FakeMemoryIntegrityFacts.Bad), Driver("bad")));
        Assert.False(Clear(new FakeMemoryIntegrityFacts(), Driver("silent") with { BinaryFile = Reading<string>.Absent() }));
    }

    [Theory]
    [InlineData(0x0u, MemoryIntegrityState.Off)]
    [InlineData(0x1u, MemoryIntegrityState.Off)]
    [InlineData(0x401u, MemoryIntegrityState.On)]
    [InlineData(0xC01u, MemoryIntegrityState.AuditOnly)]
    [InlineData(0x801u, MemoryIntegrityState.AuditOnly)]
    public void Only_recording_is_never_called_on(uint options, MemoryIntegrityState expected) =>
        Assert.Equal(expected, WindowsMemoryIntegrityFacts.StateOf(options));

    /// <summary>Nothing judged is not a clean answer, whether there was no driver at all or only one without a file.</summary>
    [Fact]
    public void An_answer_with_no_file_judged_is_never_the_clean_one()
    {
        Assert.False(Check(new FakeMemoryIntegrityFacts()).AllClear);
        Assert.False(Check(new FakeMemoryIntegrityFacts(), Driver("gone")).AllClear);
        Assert.True(Clear(new FakeMemoryIntegrityFacts()));
    }

    /// <summary>A machine with one good driver and whatever else a line adds.</summary>
    private static bool Clear(FakeMemoryIntegrityFacts facts, params ScmEntry[] more) =>
        Check(facts.Has(Folder + "good.sys", FakeMemoryIntegrityFacts.Good), [Driver("good"), .. more]).AllClear;

    private static MemoryIntegrityReport Check(FakeMemoryIntegrityFacts facts, params ScmEntry[] entries) =>
        MemoryIntegrityCheck.Run(entries, facts, new FakeBinaryInspector());

    private static RecordedRefusal Record(string name) =>
        new(Yesterday, @"\Device\HarddiskVolume3\WINDOWS\System32\drivers\" + name);

    private static ScmEntry Driver(string name) => Entries.Named(name, name) with
    {
        EntryType = EntryType.KernelDriver,
        BinaryFile = Reading<string>.Present(Folder + name + ".sys")
    };
}
