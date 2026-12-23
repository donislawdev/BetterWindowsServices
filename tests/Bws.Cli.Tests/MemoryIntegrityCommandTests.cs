using System.Reflection.PortableExecutable;
using System.Text.Json;
using Bws.Core;
using Bws.Core.Tools;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>bws tool memory-integrity</c> as the person and the script see it.
///
/// <b>The sentences are asserted in their own words</b>, not through the keys the product uses - as in
/// HistoryOutputTests, and for the reason it gives.
/// </summary>
public sealed class MemoryIntegrityCommandTests
{
    private static readonly DateTimeOffset Recorded = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>One thing wrong in each of the three ways, so no sentence can stand for another.</summary>
    private static readonly DriverHeader AllWrong = new DriverImage
    {
        Alignment = 0x20,
        ImportsAt = 0x1010,
        Parts = [new(".text", 0x1000, 0x1000, DriverImage.Code | SectionCharacteristics.MemWrite)]
    }.Header();

    [Fact]
    public void A_clean_machine_is_two_lines_and_nothing_to_read_through()
    {
        var text = MemoryIntegrityText.Render(Report(Driver("one"), Driver("two")));

        Assert.Equal(
            "Memory integrity is on." + Environment.NewLine + "Driver files checked: 2. No problem found in any of them.",
            text);
    }

    [Fact]
    public void A_driver_Windows_would_block_is_named_with_its_file_who_signed_it_and_what_is_wrong()
    {
        var text = MemoryIntegrityText.Render(Report(Driver("old", AllWrong), Driver("good")));

        Assert.Contains("Driver files checked: 2. With Memory integrity on, Windows blocks 1 of them.", text, StringComparison.Ordinal);
        Assert.Contains("  old (The old driver)", text, StringComparison.Ordinal);
        Assert.Contains(@"    C:\drivers\old.sys", text, StringComparison.Ordinal);
        Assert.Contains("Some Maker, version 1.2.3.4", text, StringComparison.Ordinal);
        Assert.Contains("not aligned to memory pages", text, StringComparison.Ordinal);
        Assert.Contains("can be changed while it runs", text, StringComparison.Ordinal);
        Assert.Contains("table of Windows functions", text, StringComparison.Ordinal);
        Assert.Contains("What to do:", text, StringComparison.Ordinal);

        // The good one is a number and never a line.
        Assert.DoesNotContain("good.sys", text, StringComparison.Ordinal);
    }

    [Fact]
    public void What_Windows_recorded_is_said_apart_from_what_the_file_shows()
    {
        var recorded = Driver("quiet") with { Refusal = new RecordedRefusal(Recorded, @"\Device\HarddiskVolume3\drivers\quiet.sys") };
        var alone = MemoryIntegrityText.Render(Report(recorded));
        var both = MemoryIntegrityText.Render(Report(Driver("old", AllWrong), recorded));

        Assert.Contains("Windows has recorded a problem with 1 of them.", alone, StringComparison.Ordinal);
        Assert.Contains("Windows recorded it on 2026-12-01", alone, StringComparison.Ordinal);
        Assert.Contains("Windows blocks 1 of them, and it has recorded a problem with 1 more.", both, StringComparison.Ordinal);
        Assert.Contains("Windows recorded it, without a time.", MemoryIntegrityText.Render(
            Report(recorded with { Refusal = recorded.Refusal! with { At = null } })), StringComparison.Ordinal);
    }

    [Fact]
    public void A_driver_no_service_runs_is_named_by_its_file_and_its_package()
    {
        var packaged = Driver("unplugged", AllWrong) with { Entries = [], Package = "oem7.inf" };

        Assert.Contains(
            "  unplugged.sys (driver package oem7.inf, no service runs it)",
            MemoryIntegrityText.Render(Report(packaged)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_nothing_could_be_said_about_says_why_for_every_reason_there_is()
    {
        var sentences = Enum.GetValues<UncheckedReason>()
            .Select(reason => MemoryIntegrityText.Render(Report(Driver("odd", DriverHeader.NotChecked(reason, 5, "Access is denied.")))))
            .ToList();

        Assert.All(sentences, text => Assert.StartsWith(
            "Memory integrity is on." + Environment.NewLine + "No driver file could be checked.", text, StringComparison.Ordinal));
        Assert.All(sentences, text => Assert.DoesNotContain("cli.", text, StringComparison.Ordinal));

        // Five reasons in five different sentences, or two of them would send a person the same way.
        Assert.Equal(sentences.Count, sentences.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("Access is denied. (error 5)", sentences[(int)UncheckedReason.CouldNotRead], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MemoryIntegrityState.Off, "Memory integrity is off.")]
    [InlineData(MemoryIntegrityState.On, "Memory integrity is on.")]
    [InlineData(MemoryIntegrityState.AuditOnly, "Memory integrity only records")]
    public void The_first_line_says_whether_it_is_on(MemoryIntegrityState state, string said)
    {
        var report = Report() with { State = Reading<MemoryIntegrityState>.Present(state) };

        Assert.StartsWith(said, MemoryIntegrityText.Render(report), StringComparison.Ordinal);
    }

    [Fact]
    public void A_question_Windows_refused_is_said_and_never_taken_for_an_answer()
    {
        var report = Report(Driver("good")) with
        {
            State = Reading<MemoryIntegrityState>.Denied(5, "Access is denied."),
            Log = Reading<CodeIntegrityLog>.Denied(5, "Access is denied."),
            UnreadPackages = Reading<int>.Denied(3, "The path is gone.")
        };

        var admissions = MemoryIntegrityText.Admissions(report);

        Assert.StartsWith("Windows did not say whether Memory integrity is on: Access is denied. (error 5)", MemoryIntegrityText.Render(report), StringComparison.Ordinal);
        Assert.Contains(admissions, line => line.EndsWith("Access is denied. (error 5)", StringComparison.Ordinal));
        Assert.Contains(admissions, line => line.EndsWith("The path is gone. (error 3)", StringComparison.Ordinal));
        Assert.Equal(ExitCode.Found, MemoryIntegrityCommand.Ends(report, asked: true));

        var document = Written(report);

        Assert.Equal(JsonValueKind.Null, document.GetProperty("memoryIntegrity").ValueKind);
        Assert.Equal(5, document.GetProperty("memoryIntegrityError").GetProperty("errorCode").GetInt32());
        Assert.Equal(5, document.GetProperty("log").GetProperty("error").GetProperty("errorCode").GetInt32());
        Assert.Equal(JsonValueKind.Null, document.GetProperty("packages").GetProperty("unread").ValueKind);
    }

    [Fact]
    public void The_limits_of_the_answer_are_said_every_time()
    {
        // The one sentence that keeps a clean answer from being read as a promise.
        Assert.Contains("no problem found is not a promise", MemoryIntegrityText.Admissions(Report())[0], StringComparison.Ordinal);
    }

    [Fact]
    public void The_exit_code_is_zero_unless_asked_and_then_seven_for_anything_but_all_clear()
    {
        var clean = Report(Driver("good"));
        var bad = Report(Driver("old", AllWrong));
        var unread = Report(Driver("odd", DriverHeader.NotChecked(UncheckedReason.NotAProgram)));

        Assert.Equal(7, ExitCode.Found);
        Assert.Equal([ExitCode.Ok, ExitCode.Ok, ExitCode.Ok], new[] { clean, bad, unread }.Select(report => MemoryIntegrityCommand.Ends(report, asked: false)));
        Assert.Equal([ExitCode.Ok, ExitCode.Found, ExitCode.Found], new[] { clean, bad, unread }.Select(report => MemoryIntegrityCommand.Ends(report, asked: true)));
    }

    [Fact]
    public void The_document_carries_every_file_the_good_ones_too()
    {
        var document = Written(Report(
            Driver("old", AllWrong) with { Refusal = new RecordedRefusal(Recorded, "as Windows wrote it") },
            Driver("good")));

        Assert.Equal("On", document.GetProperty("memoryIntegrity").GetString());
        Assert.False(document.GetProperty("allClear").GetBoolean());
        Assert.Equal((2, 1), (document.GetProperty("checked").GetInt32(), document.GetProperty("wouldBeBlocked").GetInt32()));

        var drivers = document.GetProperty("drivers").EnumerateArray().ToList();

        Assert.Equal(["old", "good"], drivers.Select(driver => driver.GetProperty("serviceNames")[0].GetString()));
        Assert.Equal(3, drivers[0].GetProperty("faults").GetArrayLength());
        Assert.Equal("as Windows wrote it", drivers[0].GetProperty("recorded").GetProperty("file").GetString());
        Assert.Equal("Some Maker", drivers[1].GetProperty("signature").GetProperty("publisher").GetString());
        Assert.Equal("1.2.3.4", drivers[1].GetProperty("fileVersion").GetString());
    }

    [Fact]
    public void Every_value_from_a_list_of_words_is_spelled_the_way_the_program_spells_it()
    {
        // The rule MachineDocumentValueGuards holds for the older documents, on every member of all four lists.
        var headers = Enum.GetValues<UncheckedReason>().Select(reason => DriverHeader.NotChecked(reason))
            .Concat([AllWrong, DriverHeader.Gone, DriverImage.Good.Header()]);
        var drivers = headers.Select((header, index) => Driver("driver" + index, header))
            .Append(Driver("recorded") with { Refusal = new RecordedRefusal(Recorded, "somewhere") })
            .ToArray();

        var written = Written(Report(drivers)).GetProperty("drivers").EnumerateArray().ToList();

        Assert.Equal(Enum.GetNames<DriverFinding>().Order(), Words(written, "finding"));
        Assert.Equal(Enum.GetNames<UncheckedReason>().Order(), Words(written, "notCheckedReason"));
        Assert.Equal(
            Enum.GetNames<DriverFault>(),
            written.Single(driver => driver.GetProperty("faults").GetArrayLength() > 0)
                .GetProperty("faults").EnumerateArray().Select(fault => fault.GetString()));

        foreach (var state in Enum.GetValues<MemoryIntegrityState>())
        {
            var report = Report() with { State = Reading<MemoryIntegrityState>.Present(state) };

            Assert.Equal(state.ToString(), Written(report).GetProperty("memoryIntegrity").GetString());
        }
    }

    [Fact]
    public void It_reads_the_whole_machine_so_a_name_after_it_is_one_word_too_many()
    {
        var options = CommandLine.Read(["tool", "memory-integrity", "Spooler"]);

        Assert.Equal(CommandKind.MemoryIntegrity, options.Kind);
        Assert.Equal(["Spooler"], options.Extra);
        Assert.False(options.IsWrite);
        Assert.True(CommandLine.Read(["tool", "memory-integrity", "--exit-code", "--json", "--timing"]).NothingWrong);
        Assert.Equal(["--dry-run"], CommandLine.Read(["tool", "memory-integrity", "--dry-run"]).Misplaced);
    }

    private static IEnumerable<string?> Words(IEnumerable<JsonElement> drivers, string field) =>
        drivers.Select(driver => driver.GetProperty(field)).Where(value => value.ValueKind == JsonValueKind.String)
            .Select(value => value.GetString()).Distinct().Order();

    /// <summary>A name Windows never turned into words is left out, the way the listing leaves it out.</summary>
    [Fact]
    public void An_entry_called_by_the_address_of_its_name_is_called_by_its_own()
    {
        var old = Driver("old", AllWrong) with { Entries = [Entries.Plain("old", @"@%SystemRoot%\System32\drivers\old.sys,-10110,")] };

        Assert.DoesNotContain("@%SystemRoot%", MemoryIntegrityText.Render(Report(old)), StringComparison.Ordinal);
    }

    private static JsonElement Written(MemoryIntegrityReport report) =>
        JsonDocument.Parse(MemoryIntegrityJson.Render(report)).RootElement;

    private static MemoryIntegrityReport Report(params CheckedDriver[] drivers) => new(
        Reading<MemoryIntegrityState>.Present(MemoryIntegrityState.On),
        Reading<CodeIntegrityLog>.Present(new CodeIntegrityLog(Enabled: true, Recorded, [])),
        Reading<int>.Present(0),
        drivers);

    private static CheckedDriver Driver(string name, DriverHeader? header = null) => new()
    {
        File = $@"C:\drivers\{name}.sys",
        Entries = [Entries.Plain(name, $"The {name} driver")],
        Package = null,
        Header = header ?? DriverImage.Good.Header(),
        Inspection = new FileInspection(
            Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Some Maker")),
            Reading<string>.Present("1.2.3.4"),
            Reading<string>.Absent())
    };
}
