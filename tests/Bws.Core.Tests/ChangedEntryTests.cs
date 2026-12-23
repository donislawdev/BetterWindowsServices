using Bws.Core.Snapshots;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// What a difference is about, and what may be left out of a report because another line says it -
/// owner's decision of 2026-12-22. The report and the window both ask here, so this is where a setting
/// taken for a file, or a difference hidden by another, would go wrong for both.
/// </summary>
public sealed class ChangedEntryTests
{
    private const string Store = @"\SystemRoot\System32\DriverStore\FileRepository\";
    private const string Older = Store + @"iaiouart.inf_amd64_0a0a37c758a0b24b\iaiouart.sys";
    private const string Newer = Store + @"iaiouart.inf_amd64_2b41ab7601e0c1d2\iaiouart.sys";

    [Theory]
    [InlineData("binaryHash", DifferenceKind.ProgramFile)]
    [InlineData("fileVersion", DifferenceKind.ProgramFile)]
    [InlineData("signature", DifferenceKind.ProgramFile)]
    [InlineData("binaryOnDisk", DifferenceKind.ProgramFile)]
    [InlineData("binaryFile", DifferenceKind.ProgramFile)]
    [InlineData("binaryPath", DifferenceKind.Setting)]
    [InlineData("startType", DifferenceKind.Setting)]
    [InlineData("account", DifferenceKind.Setting)]
    [InlineData("requiredBy", DifferenceKind.Setting)]
    [InlineData("a field of a later build", DifferenceKind.Setting)]
    public void A_field_read_from_the_file_is_about_the_file_and_every_other_is_a_setting(string field, DifferenceKind kind)
    {
        // The last row is the direction to fail in: a field nobody has sorted yet stands with the settings,
        // where it is read, and not among the hundreds of replaced files, where it is not.
        Assert.Equal(kind, Moved(field, "one", "another").Kind);
    }

    [Fact]
    public void Running_state_is_neither()
    {
        Assert.Equal(DifferenceKind.RunningState, Ran().Kind);
    }

    /// <summary>
    /// The same driver package put into the store again is not a changed setting - and nothing that only
    /// looks like it is let through, because the other way round somebody's new command would be filed
    /// under Windows Update.
    /// </summary>
    [Theory]
    [InlineData(Older, Newer, true)]
    [InlineData(@"\SystemRoot\system32\driverstore\filerepository\IAIOUART.inf_amd64_0a0a37c758a0b24b\iaiouart.sys", Newer, true)]
    [InlineData(Older, Store + @"other.inf_amd64_2b41ab7601e0c1d2\iaiouart.sys", false)]
    [InlineData(Older, Store + @"iaiouart.inf_amd64_2b41ab7601e0c1d2\evil.sys", false)]
    [InlineData(Older, Store + @"iaiouart.inf_amd64_2b41ab7601e0c1d2\iaiouart.sys -extra", false)]
    [InlineData(Older, Store + @"iaiouart.inf_amd64_2b41ab7601e0c1zz\iaiouart.sys", false)]
    [InlineData(Older, @"D:\DriverStore\FileRepository\iaiouart.inf_amd64_2b41ab7601e0c1d2\iaiouart.sys", false)]
    [InlineData(Older, @"C:\Windows\System32\drivers\iaiouart.sys", false)]
    [InlineData(Older, null, false)]
    [InlineData(Older, Store, false)]
    [InlineData(Older, Store + @"_2b41ab7601e0c1d2\iaiouart.sys", false)]
    [InlineData(@"C:\tools\host.exe " + Older, @"C:\tools\host.exe " + Newer, false)]
    [InlineData(@"""C:\my tools\host.exe"" " + Older, @"""C:\my tools\host.exe"" " + Newer, false)]
    [InlineData(@"C:\Chrome\156.0.8078.48\elevation_service.exe", @"C:\Chrome\159.0.8154.113\elevation_service.exe", false)]
    public void Only_the_same_driver_put_into_the_store_again_is_not_a_setting(string before, string? after, bool restaged)
    {
        var expected = restaged ? DifferenceKind.ProgramFile : DifferenceKind.Setting;

        Assert.Equal(expected, Moved("binaryPath", before, after).Kind);
        Assert.Equal(expected, Moved("binaryPath", after, before).Kind);
    }

    [Fact]
    public void An_entry_stands_with_the_first_kind_any_of_its_differences_has()
    {
        Assert.Equal(DifferenceKind.Setting, Of(Moved("fileVersion", "1", "2"), Ran(), Moved("startType", "Manual", "Disabled")).Kind);
        Assert.Equal(DifferenceKind.ProgramFile, Of(Moved("fileVersion", "1", "2"), Ran()).Kind);
        Assert.Equal(DifferenceKind.RunningState, Of(Ran()).Kind);
    }

    [Fact]
    public void A_new_version_says_the_new_hash_and_the_new_folder_too()
    {
        var entry = Of(Moved("binaryHash", "a", "b"), Moved("binaryPath", Older, Newer), Moved("fileVersion", "1.0", "2.0"));

        Assert.Equal(["fileVersion"], entry.InBrief.Select(difference => difference.Field));
        Assert.Equal(new VersionStep("1.0", "2.0"), entry.OnlyVersion);
        Assert.False(entry.OnlyFile);
    }

    /// <summary>
    /// The case the first version of this got wrong, seen on the owner's machine 2026-12-22: the hash was
    /// left to the new folder and the folder to the hash, so the entry stood in the report with no line
    /// under it at all.
    /// </summary>
    [Fact]
    public void A_driver_put_into_the_store_again_with_no_version_still_has_something_said_about_it()
    {
        var entry = Of(Moved("binaryHash", "a", "b"), Moved("binaryPath", Older, Newer));

        Assert.Equal(["binaryHash"], entry.InBrief.Select(difference => difference.Field));
        Assert.True(entry.OnlyFile);
    }

    [Fact]
    public void A_signature_that_changed_is_never_folded_into_a_version_step()
    {
        var entry = Of(Moved("fileVersion", "1.0", "2.0"), Moved("signature", "{}", null));

        Assert.Null(entry.OnlyVersion);
        Assert.Equal(["fileVersion", "signature"], entry.InBrief.Select(difference => difference.Field));
    }

    [Fact]
    public void An_entry_with_a_field_nobody_could_compare_keeps_a_place_of_its_own()
    {
        var entry = Of(Moved("fileVersion", "1.0", "2.0")) with { Incomparable = ["securityDescriptor"] };

        Assert.Null(entry.OnlyVersion);
        Assert.False((Of(Moved("binaryHash", "a", "b")) with { Incomparable = ["securityDescriptor"] }).OnlyFile);
    }

    [Theory]
    [InlineData("10.0.1 (WinBuild.160101.0800)", "10.0.2 (WinBuild.160101.0800)", "10.0.1 > 10.0.2")]
    [InlineData("1.0 (a)", "1.0 (b)", "1.0 (a) > 1.0 (b)")]
    [InlineData("1.0", "1.0 (b)", "1.0 > 1.0 (b)")]
    [InlineData(null, "2.0 (b)", "none > 2.0")]
    [InlineData("(a)", "2.0", "(a) > 2.0")]
    [InlineData(" (a)", "2.0", " (a) > 2.0")]
    public void A_step_leaves_out_what_stands_in_brackets_only_when_the_numbers_tell_it(string? before, string? after, string step)
    {
        var said = Of(Moved("fileVersion", before, after)).OnlyVersion;

        Assert.NotNull(said);
        Assert.Equal(step, $"{said.Before ?? "none"} > {said.After ?? "none"}");
    }

    [Fact]
    public void The_version_both_sides_hold_is_known_only_when_both_were_read_and_compared()
    {
        var one = Entries.Any with { FileVersion = Reading<string>.Present("9.0.0.0"), BinaryHash = Reading<string>.Present("a") };
        var other = one with { BinaryHash = Reading<string>.Present("b") };

        Assert.Equal("9.0.0.0", Changed(one, other).VersionOnBothSides);
        Assert.Null(Changed(one, other with { FileVersion = Reading<string>.Present("9.1") }).VersionOnBothSides);
        Assert.Null(Changed(one, other with { FileVersion = Reading<string>.Denied(5, "no") }).VersionOnBothSides);
        Assert.Null(Changed(one with { FileVersion = Reading<string>.Absent() }, other with { FileVersion = Reading<string>.Absent() }).VersionOnBothSides);
    }

    [Fact]
    public void Snapshots_whose_versions_were_read_two_ways_never_claim_the_version_stayed()
    {
        // The versions are left out of such a comparison altogether, so "the same version" would be a
        // sentence about two values nobody compared.
        var one = Entries.Any with { FileVersion = Reading<string>.Present("9.0.0.0"), BinaryHash = Reading<string>.Present("a") };
        var early = Machines.Taken([one]);
        var late = Machines.Taken([one with { BinaryHash = Reading<string>.Present("b") }]);

        Assert.True(SnapshotDiff.TryBetween(
            early with { Metadata = early.Metadata with { SchemaVersion = 5 } }, late, out var diff, out var failure), failure);

        Assert.True(diff.Caveats.FileVersionSourceDiffers);
        Assert.Null(Assert.Single(diff.Changed).VersionOnBothSides);
    }

    [Theory]
    [InlineData("""{"status":"Trusted","resultCode":0,"publisher":"Contoso"}""", SignatureStatus.Trusted, "Contoso")]
    [InlineData("""{"status":"NotSigned","resultCode":5,"publisher":null}""", SignatureStatus.NotSigned, null)]
    public void A_signature_comes_back_from_the_text_a_comparison_holds(string json, SignatureStatus status, string? publisher)
    {
        var read = SignatureDocument.Read(json);

        Assert.Equal(status, read?.Status);
        Assert.Equal(publisher, read?.Publisher);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("nonsense")]
    [InlineData("{}")]
    [InlineData("""{"status":"3","resultCode":0}""")]
    [InlineData("""{"status":3,"resultCode":0}""")]
    [InlineData("""{"status":"trusted","resultCode":0}""")]
    [InlineData("""{"status":"Unknown","resultCode":7}""")]
    [InlineData("""{"status":"A verdict of a later build","resultCode":0}""")]
    public void A_text_that_is_no_signature_is_answered_with_nothing_so_it_can_be_shown_as_it_is(string? json)
    {
        Assert.Null(SignatureDocument.Read(json));
    }

    /// <summary>
    /// Whatever set of fields differs, a report in brief says something about the entry, invents nothing,
    /// and what it leaves out has the line that says it still standing.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_report_in_brief_never_leaves_an_entry_with_nothing_said()
    {
        Differing.Searched(
            differences =>
            {
                var entry = Of([.. differences]);
                var said = entry.InBrief.Select(difference => difference.Field).ToHashSet(StringComparer.Ordinal);
                var left = differences.Select(difference => difference.Field).Where(field => !said.Contains(field)).ToList();

                return said.Count > 0
                    && entry.InBrief.All(differences.Contains)
                    && left.TrueForAll(field => field is "binaryHash" or "binaryFile" or "binaryPath")
                    && (left.Count == 0 || said.Overlaps(["fileVersion", "binaryPath", "binaryHash", "binaryOnDisk"]))
                    && entry.Differences.Any(difference => difference.Kind == entry.Kind)
                    && !entry.Differences.Any(difference => difference.Kind < entry.Kind);
            },
            new(5_000)
            {
                Print = differences => string.Join(", ", differences.Select(one => $"{one.Field}: {one.Before} -> {one.After}"))
            });
    }

    /// <summary>Any set of fields, each once, the command drawn from the shapes that decide its kind.</summary>
    private static readonly Gen<List<FieldDifference>> Differing =
        Gen.Select(Gen.Int[1, 255], Gen.Int[0, 3]).Select(dice =>
        {
            var (fields, command) = dice;

            (string Before, string? After)[] commands = [(Older, Newer), (Older, @"C:\other.sys"), ("one", null), (Newer, Older)];

            FieldDifference[] all =
            [
                Moved("binaryHash", "a", "b"),
                Moved("binaryPath", commands[command].Before, commands[command].After),
                Moved("binaryFile", "one", "another"),
                Moved("fileVersion", "1.0", null),
                Moved("binaryOnDisk", "true", "false"),
                Moved("signature", "{}", null),
                Moved("startType", "Manual", "Disabled"),
                Ran()
            ];

            return all.Where((_, index) => (fields & (1 << index)) != 0).ToList();
        });

    private static ChangedEntry Changed(ScmEntry before, ScmEntry after)
    {
        Assert.True(SnapshotDiff.TryBetween(Machines.Taken([before]), Machines.Taken([after]), out var diff, out var failure), failure);

        return Assert.Single(diff.Changed);
    }

    private static ChangedEntry Of(params FieldDifference[] differences) => new("Spooler", "Print Spooler", differences, []);

    private static FieldDifference Moved(string field, string? before, string? after) =>
        new(field, DifferenceGroup.Configuration, before, after);

    private static FieldDifference Ran() => new("status", DifferenceGroup.RunningState, "Running", "Stopped");
}
