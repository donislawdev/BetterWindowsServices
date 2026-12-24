using Bws.Cli.Mcp;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.Snapshots;

namespace Bws.Cli.Tests;

/// <summary>The snapshots an assistant may take, list and compare: one folder, and nothing outside it.</summary>
public sealed class AssistantSnapshotTests : IDisposable
{
    private readonly PretendComputer _computer = new() { Called = Environment.MachineName };

    public void Dispose() => _computer.Dispose();

    [Fact]
    public void Without_a_folder_there_is_nothing_to_list_and_no_error()
    {
        var answer = _computer.Ask("list_snapshots");

        Assert.Empty(answer["snapshots"]!.AsArray());
        Assert.Contains("no snapshots", answer["notes"]!.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_snapshot_taken_is_listed_and_compared()
    {
        var taken = _computer.Ask("take_snapshot", """{"note":"before the update"}""");
        var file = (string)taken["file"]!;

        Assert.DoesNotContain(Environment.MachineName, file, StringComparison.OrdinalIgnoreCase);

        var listed = Assert.Single(_computer.Ask("list_snapshots")["snapshots"]!.AsArray())!;
        Assert.Equal(file, (string?)listed["file"]);
        Assert.Equal("before the update", (string?)listed["note"]);
        Assert.Equal(4, (int?)listed["services"]);
        Assert.True((bool)listed["thisComputer"]!);

        // The file on the disk has the name of the computer in it, and either name finds it.
        var onDisk = Path.GetFileName(Assert.Single(Directory.GetFiles(_computer.Folder)));
        Assert.Equal(0, (int?)Compared(onDisk)["total"]);

        _computer.Services[2] = _computer.Services[2] with { StartType = Reading<StartType>.Present(StartType.Disabled) };
        var changed = Compared(file);
        Assert.Equal(1, (int?)changed["total"]);
        Assert.Contains("WinDefend", changed["changed"]![0]!.ToJsonString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("..\\secret.json")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("\\\\server\\share\\x.json")]
    [InlineData("x.json:stream")]
    [InlineData("CON")]
    [InlineData("")]
    public void A_name_that_is_not_in_the_folder_reaches_nothing(string name)
    {
        _computer.Ask("take_snapshot");
        File.WriteAllText(Path.Combine(_computer.Place, "secret.json"), "{}");

        Assert.Contains(
            "Only file names are taken, never a path",
            _computer.Refused("compare_snapshot", new System.Text.Json.Nodes.JsonObject { ["earlier"] = name }.ToJsonString()),
            StringComparison.Ordinal);
    }

    /// <summary>An assistant that goes round in a circle does not fill the disk, and one that asks a minute later is served.</summary>
    [Theory]
    [InlineData(-61, true)]
    [InlineData(-59, false)]
    [InlineData(0, false)]
    [InlineData(3600, true)]
    public void One_snapshot_a_minute_is_the_most_it_saves(int secondsFromNow, bool saves)
    {
        Directory.CreateDirectory(_computer.Folder);
        var before = Path.Combine(_computer.Folder, "before.json");
        File.WriteAllText(before, "{}");
        File.SetLastWriteTimeUtc(before, PretendComputer.Clock.Now.UtcDateTime.AddSeconds(secondsFromNow));

        var answer = _computer.Call("take_snapshot", "{}");

        Assert.Equal(saves, !answer.Refused);
        Assert.Equal(saves ? 2 : 1, Directory.GetFiles(_computer.Folder).Length);
        Assert.Equal(!saves, answer.Text.Contains("less than a minute ago", StringComparison.Ordinal));
    }

    /// <summary>One file with a date from the future does not hide the one saved a moment ago behind it.</summary>
    [Fact]
    public void Every_file_counts_and_not_only_the_newest()
    {
        Directory.CreateDirectory(_computer.Folder);

        foreach (var (name, seconds) in new[] { ("tomorrow.json", 3600), ("now.json", -10) })
        {
            var path = Path.Combine(_computer.Folder, name);
            File.WriteAllText(path, "{}");
            File.SetLastWriteTimeUtc(path, PretendComputer.Clock.Now.UtcDateTime.AddSeconds(seconds));
        }

        Assert.Contains("less than a minute ago", _computer.Refused("take_snapshot"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Two calls that finished reading together. The question whether the person still allows it is asked between the
    /// look at the folder and the write, so a second one in there meanwhile would be one that looked too early.
    /// </summary>
    [Fact]
    public async Task Two_calls_do_not_save_side_by_side()
    {
        var inside = 0;
        using var together = new ManualResetEventSlim();
        var call = new AssistantCall(new AssistantArguments([], []), AssistantReach.Change, Allowed, TestContext.Current.CancellationToken);
        var snapshot = Snapshot.Of(_computer.Services, note: null, PretendComputer.Clock);

        var saved = await Task.WhenAll(Task.Run(Saves), Task.Run(Saves));

        Assert.False(together.IsSet);
        Assert.Single(saved, one => one);
        Assert.Single(Directory.GetFiles(_computer.Folder));

        AssistantReach Allowed()
        {
            if (Interlocked.Increment(ref inside) > 1)
            {
                together.Set();
            }

            // Leaves the other one time to come in. It does so only when nothing holds it back.
            together.Wait(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
            Interlocked.Decrement(ref inside);

            return AssistantReach.Change;
        }

        bool Saves()
        {
            try
            {
                SnapshotFolder.Save(_computer.World, call, snapshot);

                return true;
            }
            catch (ToolRefusedException)
            {
                return false;
            }
        }
    }

    /// <summary>A file somebody else holds may be a snapshot. A list that kept quiet would say there is none.</summary>
    [Fact]
    public void A_file_that_does_not_open_is_counted_and_not_named()
    {
        _computer.Ask("take_snapshot");
        var file = Assert.Single(Directory.GetFiles(_computer.Folder));
        using var held = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);

        var answer = _computer.Ask("list_snapshots");
        var notes = answer["notes"]!.ToJsonString();

        Assert.Empty(answer["snapshots"]!.AsArray());
        Assert.Contains("1 file in the folder could not be opened", notes, StringComparison.Ordinal);
        Assert.DoesNotContain("no snapshots", notes, StringComparison.Ordinal);
        Assert.DoesNotContain("bws-snapshot", answer.ToJsonString(), StringComparison.Ordinal);
    }

    /// <summary>The list leaves the name of the computer out, so two files can be shown under one name.</summary>
    [Fact]
    public void Two_files_shown_under_one_name_are_not_guessed_between()
    {
        var shown = (string)_computer.Ask("take_snapshot")["file"]!;
        var file = Assert.Single(Directory.GetFiles(_computer.Folder));
        File.Copy(file, Path.Combine(_computer.Folder, shown));

        Assert.Contains(
            "both shown to you as",
            _computer.Refused("compare_snapshot", new System.Text.Json.Nodes.JsonObject { ["earlier"] = shown }.ToJsonString()),
            StringComparison.Ordinal);
        Assert.Equal(0, (int?)Compared(Path.GetFileName(file))["total"]);
    }

    /// <summary>A computer set up again has other services than its old snapshot, and Windows may refuse the same field on all of them.</summary>
    [Fact]
    public void A_comparison_with_hardly_anything_in_common_still_fits_into_an_answer()
    {
        const int many = 900;
        _computer.Services.Clear();
        _computer.Services.AddRange(Refusing("Before", many));
        var file = (string)_computer.Ask("take_snapshot")["file"]!;

        Assert.All(Compared(file)["notes"]!.AsArray(), note => Assert.InRange(((string)note!).Length, 1, 700));

        _computer.Services.Clear();
        _computer.Services.AddRange(Refusing("After", many));
        var answer = Compared(file);

        foreach (var side in new[] { "added", "removed" })
        {
            var shown = answer[side]!.AsArray().Count;
            Assert.InRange(shown, 1, many - 1);
            Assert.Equal(many, shown + (int?)answer[side + "NotShown"]);
        }
    }

    private static IEnumerable<ScmEntry> Refusing(string name, int many) =>
        Enumerable.Range(0, many).Select(number => Entries.Plain($"{name}{number:D4}", $"{name} service number {number}") with
        {
            Account = Reading<string>.Denied(5, "Access is denied.")
        });

    [Theory]
    [InlineData("list_snapshots", "{}")]
    [InlineData("take_snapshot", "{}")]
    [InlineData("compare_snapshot", """{"earlier":"a.json"}""")]
    public void Without_documents_on_this_computer_there_is_a_reason_and_no_file(string tool, string ask)
    {
        using var computer = new PretendComputer { Folder = string.Empty };

        Assert.Contains("no Documents folder", computer.Refused(tool, ask), StringComparison.Ordinal);
        Assert.Null(computer.Ask("get_status")["snapshotFolder"]);
    }

    /// <summary>A file stands where the folder should be. The answer says what did not happen, and not only what Windows said.</summary>
    [Fact]
    public void A_folder_that_cannot_be_made_is_said_with_what_it_means()
    {
        Directory.CreateDirectory(_computer.Place);
        File.WriteAllText(_computer.Folder, "in the way");

        Assert.Contains("could not be made, so nothing was saved", _computer.Refused("take_snapshot"), StringComparison.Ordinal);
    }

    /// <summary>A company can keep the documents of everybody on a server. Nothing goes there because an assistant asked.</summary>
    [Theory]
    [InlineData(@"D:\People\Ada\Documents", @"D:\People\Ada\Documents\Better Windows Services")]
    [InlineData(@"\\server\home\Ada\Documents", "")]
    [InlineData(@"\\?\UNC\server\home\Ada\Documents", "")]
    [InlineData("", "")]
    public void The_folder_is_on_this_computer_or_there_is_none(string documents, string folder) =>
        Assert.Equal(folder, AssistantWorld.InDocuments(documents));

    [Fact]
    public void A_file_that_is_not_a_snapshot_is_not_named_and_not_compared()
    {
        Directory.CreateDirectory(_computer.Folder);
        File.WriteAllText(Path.Combine(_computer.Folder, "salaries.json"), """{"Lovelace":100}""");
        File.WriteAllBytes(Path.Combine(_computer.Folder, "damaged.json"), [0xFF, 0xFE, 0x00, 0x7B]);
        File.WriteAllText(Path.Combine(_computer.Folder, "empty.json"), string.Empty);

        Assert.Empty(_computer.Ask("list_snapshots")["snapshots"]!.AsArray());

        foreach (var name in new[] { "salaries.json", "damaged.json", "empty.json" })
        {
            Assert.DoesNotContain("Lovelace", _computer.Refused("compare_snapshot", $$"""{"earlier":"{{name}}"}"""), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Only_the_newest_ones_are_opened_and_the_rest_are_said_to_be_there()
    {
        Directory.CreateDirectory(_computer.Folder);
        var snapshot = Snapshot.Of(_computer.Services, note: null, PretendComputer.Clock);

        foreach (var number in Enumerable.Range(0, 23))
        {
            Assert.True(SnapshotFiles.TryWrite(Path.Combine(_computer.Folder, $"s{number}.json"), snapshot, force: false, out _));
        }

        var answer = _computer.Ask("list_snapshots");

        Assert.Equal(20, answer["snapshots"]!.AsArray().Count);
        Assert.Contains("Older ones", answer["notes"]!.ToJsonString(), StringComparison.Ordinal);
    }

    private System.Text.Json.Nodes.JsonObject Compared(string file) =>
        _computer.Ask("compare_snapshot", new System.Text.Json.Nodes.JsonObject { ["earlier"] = file }.ToJsonString());
}
