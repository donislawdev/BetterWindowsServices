using System.IO;
using System.Windows;
using System.Windows.Controls;
using Bws.Core;
using Bws.Core.History;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The parts of a comparison in the window - settings, program files, what was running - the owner's
/// decision of 2026-12-22 (docs/PROJEKT-CZYTELNE-ZMIANY-20261222.md): an updated program on one line, the
/// changed settings ahead of it, and who changed them where Windows wrote it down.
/// </summary>
public sealed class DiffPartsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bws-gui-parts", Guid.NewGuid().ToString("N"));

    public DiffPartsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void An_updated_program_is_one_row_and_every_field_of_it_is_a_tick_away()
    {
        var filter = Everything().Filter;
        var updated = Assert.Single(filter.Rows, row => row.ServiceName == "Updated");

        Assert.Equal(Texts.Of("gui.diff.part.programFile"), updated.Part);
        Assert.Equal(("1.0.0.0", "2.0.0.0"), (updated.Before, updated.After));

        // What is left out is counted, never only missing - and the sentence names the choice that shows it.
        var hidden = filter.LeftOut;

        Assert.Equal(filter.Showing, hidden);
        Assert.Contains(Texts.Of("gui.diff.show.each"), hidden, StringComparison.Ordinal);

        filter.Groups[0][1].IsChosen = true;

        var every = filter.Rows.Where(row => row.ServiceName == "Updated").ToList();

        Assert.Contains(every, row => row.After == new string('b', 64));
        Assert.Equal(string.Empty, filter.Showing);
        Assert.Equal(hidden, Texts.Of("gui.diff.show.leftOut.many", filter.Rows.Count - Everything().Filter.Rows.Count, Texts.Of("gui.diff.show.each")));
    }

    [Fact]
    public void Other_contents_under_the_same_version_are_said_rather_than_two_hashes()
    {
        var row = Assert.Single(Everything().Filter.Rows, row => row.ServiceName == "Swapped");

        Assert.Equal(Texts.Of("gui.diff.row.contents"), row.What);
        Assert.Equal("1.0.0.0", row.Before);
        Assert.Equal(Texts.Of("gui.diff.row.sameVersion"), row.After);
    }

    [Fact]
    public void The_rows_open_with_what_somebody_decided_ahead_of_what_an_update_did()
    {
        // Swapped is a program file no newer version explains, so it stands ahead of the updated one.
        var rows = Everything().Lines.OrderBy(row => row.Order).ThenBy(row => row.ServiceName, StringComparer.Ordinal);

        Assert.Equal(["Came", "Moved", "Swapped", "Updated", "Stopped"], rows.Select(row => row.ServiceName));
    }

    [Fact]
    public void Going_from_one_arrangement_to_the_other_keeps_the_part_somebody_chose()
    {
        var filter = Everything().Filter;

        filter.Choices.Single(choice => choice.Name == Texts.Of("gui.diff.show.programFiles")).IsChosen = true;
        filter.Groups[0][1].IsChosen = true;

        Assert.True(filter.Groups[0][1].IsChosen);
        Assert.False(filter.Groups[0][0].IsChosen);
        Assert.Equal(Texts.Of("gui.diff.show.programFiles"), Assert.Single(filter.Choices, choice => choice.IsChosen).Name);
        Assert.All(filter.Rows, row => Assert.Equal(DiffLineKind.ProgramFile, row.Kind));

        // A field there is only in this arrangement is not there after going back, and then every row is.
        filter.Choices.Single(choice => choice.Name == DiffLines.Label("binaryHash")).IsChosen = true;
        filter.Groups[0][0].IsChosen = true;

        Assert.True(filter.Choices[0].IsChosen);
        Assert.Equal(filter.Total, filter.Rows.Count);
    }

    [Fact]
    public void A_comparison_with_nothing_to_leave_out_has_one_group_and_no_sentence()
    {
        var sheet = TwoFiles.Sheet(TwoFiles.Of(new Side(), Rows.Entry("Spooler")), TwoFiles.Of(new Side { Hour = 1 }, Rows.Stopped("Spooler")));

        Assert.Single(sheet.Filter.Groups);
        Assert.Equal(string.Empty, sheet.Filter.LeftOut);
    }

    [Fact]
    public void The_menu_is_made_again_only_once_it_has_closed()
    {
        // The arrangement changes the other choices in the middle of the click on it, and an item taken out
        // of an open menu never finishes its click - the menu would stay open over a changed table.
        var sheet = Everything();
        var window = WpfHost.Window(new MainViewModel(new LiveMachine(Rows.Entry("BITS")), new SteppedClock()));

        try
        {
            var menu = WpfHost.On(() =>
            {
                window.Comparison.DataContext = sheet;
                window.Comparison.Choices.ShowMenu.IsOpen = true;

                return window.Comparison.Choices.ShowMenu;
            });

            WpfHost.Settled();

            var before = WpfHost.On(() => menu.Items.Cast<object>().ToList());

            WpfHost.On(() => ((MenuItem)menu.Items[1]).IsChecked = true);

            Assert.Equal(before, WpfHost.On(() => menu.Items.Cast<object>().ToList()));

            WpfHost.On(() => menu.IsOpen = false);
            WpfHost.Settled();

            Assert.Equal(
                sheet.Filter.Groups.SelectMany(group => group),
                WpfHost.On(() => menu.Items.OfType<MenuItem>().Select(item => item.DataContext).ToList()));
        }
        finally
        {
            WpfHost.On(window.Close);
        }
    }

    [Fact]
    public async Task Somebody_the_log_names_is_said_beside_the_change_in_the_table_and_in_the_file()
    {
        var recorded = HistoryLog.ByPerson("Spooler", Later);
        var sheet = await Compared(new HistoryLog(Log(recorded)));
        var row = Assert.Single(sheet.Lines, row => row.ServiceName == "Spooler");

        // The log's last change is to "demand start" and the machine reads disabled, so something wrote that past
        // the service manager. The recorded change stands in the row, or it would name somebody for the other one.
        Assert.Equal(Texts.Of("gui.diff.by.changed", @"PC\someone", HistoryWords.When(Later), HistoryWords.What(recorded)), row.By);
        Assert.Contains("demand start", row.By, StringComparison.Ordinal);
        Assert.Empty(sheet.Caveats);

        // Looked for by the person, because "what did they change" is asked too.
        sheet.Filter.SearchText = "someone";
        Assert.Equal([row], sheet.Filter.Rows);

        Assert.Contains(row.By, DiffExporting.AsCsv(sheet, sheet.Filter.Rows, ","), StringComparison.Ordinal);

        // Last, because a table once drawn follows the rows, and only its own thread may move them then.
        Assert.Equal(Visibility.Visible, ByColumn(sheet));
    }

    [Fact]
    public async Task Somebody_who_installed_an_entry_is_named_with_how_that_is_known()
    {
        const string Command = @"C:\Agent\agent.exe";

        var agent = Rows.Entry("agent") with { DisplayName = "Contoso Agent", BinaryPath = Reading<string>.Present(Command) };
        var sheet = await Compared(new HistoryLog(Log(HistoryLog.Installed("Contoso Agent", Command, Later))), agent);

        Assert.Equal(
            Texts.Of("gui.diff.by.installed", @"PC\someone", HistoryWords.When(Later)),
            Assert.Single(sheet.Lines, row => row.ServiceName == "agent").By);
        Assert.Contains(Texts.Of("gui.diff.trail.tied"), sheet.Caveats);
    }

    [Fact]
    public async Task A_change_the_log_holds_nothing_about_has_no_column_and_a_sentence_that_says_so()
    {
        // A column of blanks reads as "nobody", and nothing at all reads as "nobody looked".
        var sheet = await Compared(new HistoryLog(Log()));

        Assert.False(sheet.NamesWho);
        Assert.Equal(Visibility.Collapsed, ByColumn(sheet));
        Assert.Equal([Texts.Of("gui.diff.trail.notRecorded", "Spooler")], sheet.Caveats);
        Assert.DoesNotContain(Texts.Of("gui.diff.column.by"), DiffExporting.AsCsv(sheet, sheet.Filter.Rows, ","), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_log_that_cannot_be_read_costs_the_names_and_not_the_comparison()
    {
        var sheet = await Compared(new HistoryLog(Log()) { FailWith = new System.ComponentModel.Win32Exception(5, "no rights") });

        Assert.Contains(sheet.Lines, row => row.ServiceName == "Spooler");
        Assert.Contains("no rights", Assert.Single(sheet.Caveats), StringComparison.Ordinal);
    }

    /// <summary>An hour into the test clock's day, after the snapshot and before the comparison.</summary>
    private static DateTimeOffset Later => new SteppedClock().Now.AddHours(1);

    /// <summary>A log that goes back a month, so what it does not hold did not happen in it.</summary>
    private static ChangeHistory Log(params ServiceChange[] changes) => new(
        ChangeHistory.Cover("System", new LogFacts(2_166_784UL, 20_971_520UL, Full: false, LogMode.Circular), Later.AddDays(-30), null),
        [.. changes]);

    /// <summary>A snapshot taken, a start type changed two hours later, and the machine compared with the file.</summary>
    private async Task<DiffSheet> Compared(HistoryLog history, params ScmEntry[] came)
    {
        var clock = new SteppedClock();
        var path = Path.Combine(_folder, "before.json");

        await new MainViewModel(new LiveMachine(Rows.Entry("Spooler")), clock, new Inspector(), history: history).Snapshotting.TakeAsync(path);

        clock.Advance(TimeSpan.FromHours(2));

        var changed = Rows.Entry("Spooler") with { StartType = Reading<StartType>.Present(StartType.Disabled) };
        var model = new MainViewModel(new LiveMachine([changed, .. came]), clock, new Inspector(), history: history);

        await model.Snapshotting.CompareAsync(path);

        return model.Snapshotting.Shown ?? throw new InvalidOperationException("nothing was compared: " + model.Says.Problem);
    }

    private static Visibility ByColumn(DiffSheet sheet)
    {
        _ = WpfHost.Resources;

        return WpfHost.On(() => new DiffTable { DataContext = sheet }.ByColumn.Visibility);
    }

    /// <summary>One entry of each part: one came, a setting, an updated program, other contents under one version, one stopped.</summary>
    private static DiffSheet Everything() => TwoFiles.Sheet(
        TwoFiles.Of(
            new Side(),
            Program("Updated", "1.0.0.0", 'a'),
            Rows.Entry("Moved"),
            Program("Swapped", "1.0.0.0", 'a'),
            Rows.Entry("Stopped")),
        TwoFiles.Of(
            new Side { Hour = 1 },
            Program("Updated", "2.0.0.0", 'b'),
            Rows.Entry("Moved") with { StartType = Reading<StartType>.Present(StartType.Disabled) },
            Program("Swapped", "1.0.0.0", 'b'),
            Rows.Stopped("Stopped"),
            Rows.Entry("Came")));

    /// <summary>A driver in the driver store, whose folder Windows names after the package - so an update moves the command too.</summary>
    private static string Command(string version) =>
        $@"C:\Windows\System32\DriverStore\FileRepository\agent.inf_amd64_{new string(version[0], 16)}\agent.sys";

    private static ScmEntry Program(string name, string version, char hash) => Rows.Entry(name) with
    {
        BinaryPath = Reading<string>.Present(Command(version)),
        BinaryFile = Reading<string>.Present(Command(version)),
        BinaryOnDisk = Reading<bool>.Present(true),
        FileVersion = Reading<string>.Present(version),
        BinaryHash = Reading<string>.Present(new string(hash, 64))
    };

    /// <summary>Files that are signed and readable - a comparison with this machine is not made without anything to read them.</summary>
    private sealed class Inspector : IBinaryInspector
    {
        public FileInspection Inspect(string file) => new(
            Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Someone")),
            Reading<string>.Present("1.0.0.0"),
            Reading<string>.Present(new string('a', 64)));
    }
}
