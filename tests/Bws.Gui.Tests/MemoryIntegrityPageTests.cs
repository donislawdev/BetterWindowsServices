using System.IO;
using Bws.Core;
using Bws.Core.Tests.Fakes;
using Bws.Core.Tools;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// What the driver check says on its page and in its file, without a window - 2026-12-23. How the core judges a file is
/// MemoryIntegrityCheckTests, the page on a built window MemoryIntegrityWindowTests.
/// </summary>
public sealed class MemoryIntegrityPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bws-gui-drivers", Guid.NewGuid().ToString("N"));

    public MemoryIntegrityPageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void The_worst_stands_first_and_every_line_says_who_runs_the_file_and_what_is_wrong_with_it()
    {
        var rows = Everything().Filter.Rows;

        Assert.Equal(["old display name", "waiting.sys", "quiet display name", "good display name"], rows.Select(row => row.Driver));
        Assert.Equal(["old", Texts.Of("gui.memoryIntegrity.entry.package", "oem12.inf"), "quiet", "good"], rows.Select(row => row.Entry));

        Assert.Equal([CellShapes.Blocked, CellShapes.Blocked, CellShapes.Recorded, CellShapes.Ordinary], rows.Select(row => row.DriverShape));
        Assert.Equal(Texts.Of("gui.memoryIntegrity.fault.sectionsNotAligned"), rows[0].Why);
        Assert.Contains("2026-07-", rows[2].Why, StringComparison.Ordinal);
        Assert.Empty(rows[3].Why);

        // Signed by whom and which version - what somebody needs to look for a newer one.
        Assert.Equal(("Some Maker", "1.2.3.4"), (rows[0].Publisher, rows[0].Version));
    }

    /// <summary>One entry on an ordinary machine is called by the address of its name - the list shows its own name then.</summary>
    [Fact]
    public void A_name_Windows_never_turned_into_words_is_the_one_the_list_shows()
    {
        var entry = DriverChecks.Driver("good") with { DisplayName = @"@%SystemRoot%\System32\drivers\good.sys,-10110," };
        var facts = new FakeMemoryIntegrityFacts().Has(DriverChecks.Folder + "good.sys", FakeMemoryIntegrityFacts.Good);

        Assert.Equal("good", Assert.Single(DriverChecks.Sheet(facts, entry).Filter.Rows).Driver);
    }

    [Fact]
    public void A_healthy_machine_gets_the_good_mark_and_is_still_told_what_the_check_cannot_see()
    {
        var facts = new FakeMemoryIntegrityFacts { Now = Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.On) }
            .Has(DriverChecks.Folder + "good.sys", FakeMemoryIntegrityFacts.Good);

        var answer = DriverChecks.Sheet(facts, DriverChecks.Driver("good")).Answer!;

        Assert.Equal(PlanOutcome.Arrived, answer.Outcome);
        Assert.Equal(Texts.Of("gui.memoryIntegrity.verdict.none", 1), answer.Verdict);
        Assert.Equal(Texts.Of("gui.memoryIntegrity.state.on"), answer.State);
        Assert.Equal([Texts.Of("gui.memoryIntegrity.limits")], answer.Notes);
    }

    [Fact]
    public void Something_found_says_what_to_do_about_it_first()
    {
        var answer = Everything().Answer!;

        Assert.Equal(PlanOutcome.FellShort, answer.Outcome);
        Assert.Equal(Texts.Of("gui.memoryIntegrity.verdict.both", 4, 2, 1), answer.Verdict);
        Assert.Equal([Texts.Of("gui.memoryIntegrity.advice"), Texts.Of("gui.memoryIntegrity.limits")], answer.Notes);
    }

    /// <summary>What was left out is said, and takes the good mark away - rule 8 of the project notes.</summary>
    [Fact]
    public void A_file_and_a_log_that_could_not_be_read_are_said_and_there_is_no_good_mark()
    {
        var facts = new FakeMemoryIntegrityFacts { Written = Reading<CodeIntegrityLog>.Denied(5, "Access is denied."), UnreadPackages = 2 }
            .Has(DriverChecks.Folder + "good.sys", FakeMemoryIntegrityFacts.Good)
            .Has(DriverChecks.Folder + "locked.sys", DriverHeader.NotChecked(UncheckedReason.CouldNotRead, 32, "It is in use."));

        var sheet = DriverChecks.Sheet(facts, DriverChecks.Driver("good"), DriverChecks.Driver("locked"));

        Assert.Equal(PlanOutcome.FellShort, sheet.Answer!.Outcome);
        Assert.Equal(
            [
                Texts.Of("gui.memoryIntegrity.logUnread", "Access is denied.", 5),
                Texts.Of("gui.memoryIntegrity.somePackagesUnread.many", 2),
                Texts.Of("gui.memoryIntegrity.limits")
            ],
            sheet.Answer.Notes);

        var locked = sheet.Filter.Rows[0];

        Assert.Equal(Texts.Of("gui.memoryIntegrity.why.couldNotRead", "It is in use.", 32), locked.Why);
        Assert.Equal(CellShapes.Unknown, locked.DriverShape);
    }

    /// <summary>A file Windows recorded can be one nobody could open now, and the line says both - in the export too.</summary>
    [Fact]
    public void A_recorded_file_that_could_not_be_read_says_both_and_an_unread_version_is_not_an_empty_one()
    {
        var refused = Reading<string>.Denied(5, "Access is denied.");
        var driver = new CheckedDriver
        {
            File = DriverChecks.Folder + "locked.sys",
            Entries = [DriverChecks.Driver("locked")],
            Package = null,
            Header = DriverHeader.NotChecked(UncheckedReason.CouldNotRead, 32, "It is in use."),
            Inspection = new FileInspection(Reading<BinarySignature>.Denied(5, "Access is denied."), refused, refused),
            Refusal = new RecordedRefusal(At: null, "as Windows wrote it")
        };

        var row = new CheckedDriverRow(driver);

        Assert.Equal(
            Texts.Of("gui.memoryIntegrity.recorded") + " " + Texts.Of("gui.memoryIntegrity.why.couldNotRead", "It is in use.", 32),
            row.Why);
        Assert.Equal(Texts.Of("gui.cell.noAccess"), row.Version);
        Assert.Empty(new CheckedDriverRow(driver with { Inspection = driver.Inspection with { Version = Reading<string>.Absent() } }).Version);
    }

    [Fact]
    public void The_choices_name_only_what_is_there_and_the_tick_and_the_search_outlive_a_new_answer()
    {
        var sheet = Everything();
        var choices = sheet.Filter.Groups.Single();

        Assert.DoesNotContain(choices, choice => Names(choice, "gui.memoryIntegrity.finding.noFile"));

        choices.Single(choice => Names(choice, "gui.memoryIntegrity.finding.blocked")).IsChosen = true;
        sheet.Filter.SearchText = "OLD maker";

        Assert.Equal(["old"], sheet.Filter.Rows.Select(row => row.Entry));
        Assert.Equal(Texts.Of("gui.memoryIntegrity.showing", 1, 4), sheet.Filter.Showing);

        var fewer = new FakeMemoryIntegrityFacts()
            .Has(DriverChecks.Folder + "old.sys", FakeMemoryIntegrityFacts.Bad)
            .Has(DriverChecks.Folder + "good.sys", FakeMemoryIntegrityFacts.Good);

        DriverChecks.Check(sheet, fewer, DriverChecks.Driver("old"), DriverChecks.Driver("good"));

        Assert.Equal("OLD maker", sheet.Filter.SearchText);
        Assert.Equal(["old"], sheet.Filter.Rows.Select(row => row.Entry));
        Assert.Equal(Texts.Of("gui.memoryIntegrity.showing", 1, 2), sheet.Filter.Showing);
    }

    [Fact]
    public void Only_a_line_with_an_entry_behind_it_leads_to_the_list()
    {
        var sheet = Everything();
        var rows = sheet.Filter.Rows;

        Assert.Equal((false, Texts.Of("gui.memoryIntegrity.showInList.pick")), (sheet.CanShow, sheet.ShowHint));

        sheet.Pick([rows[1]]);
        Assert.Equal((false, Texts.Of("gui.memoryIntegrity.showInList.none")), (sheet.CanShow, sheet.ShowHint));

        sheet.Pick([rows[0], rows[1], rows[3]]);
        Assert.Equal((true, Texts.Of("gui.memoryIntegrity.showInList.hint")), (sheet.CanShow, sheet.ShowHint));
        Assert.Equal(["old", "good"], sheet.PickedNames);
    }

    [Fact]
    public async Task The_file_has_the_sentences_then_the_lines_on_screen_with_the_package_beside_them()
    {
        var model = DriverChecks.Model(DriverChecks.Machine(), DriverChecks.Facts());
        var checking = model.Tabs.Tools.MemoryIntegrity;
        var path = Path.Combine(_folder, "drivers.csv");

        // Nothing to write before there is an answer.
        Assert.Null(await checking.ExportAsync(path, []));
        Assert.False(File.Exists(path));

        await checking.Open();
        checking.Shown!.Filter.SearchText = "system32 waiting";

        Assert.Null(await checking.ExportAsync(path, checking.Shown.Filter.Rows));

        var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);

        Assert.Contains(checking.Shown.Answer!.Verdict, text, StringComparison.Ordinal);
        Assert.Contains("system32 waiting", text, StringComparison.Ordinal);
        Assert.Contains("oem12.inf", text.TrimEnd().Split("\r\n")[^1], StringComparison.Ordinal);
        Assert.DoesNotContain("good.sys", text, StringComparison.Ordinal);
        Assert.Equal(Texts.Of("gui.memoryIntegrity.export.done.one", 1, "drivers.csv"), model.Says.Done);

        // A folder is not a file to write - said, and nothing claimed.
        Assert.NotNull(await checking.ExportAsync(_folder, checking.Shown.Filter.Rows));
        Assert.Equal(string.Empty, model.Says.Done);
    }

    private static bool Names(RowChoice choice, string key) => choice.Label.StartsWith(Texts.Of(key), StringComparison.Ordinal);

    private static MemoryIntegritySheet Everything() => DriverChecks.Sheet(
        DriverChecks.Facts(), DriverChecks.Driver("good"), DriverChecks.Driver("quiet"), DriverChecks.Driver("old"));
}
