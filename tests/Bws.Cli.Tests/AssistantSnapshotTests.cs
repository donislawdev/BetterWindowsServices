using Bws.Core;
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
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(_computer.Folder)!, "secret.json"), "{}");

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

    [Fact]
    public void A_file_that_is_not_a_snapshot_is_not_named_and_not_compared()
    {
        Directory.CreateDirectory(_computer.Folder);
        File.WriteAllText(Path.Combine(_computer.Folder, "salaries.json"), """{"Ada":100}""");
        File.WriteAllBytes(Path.Combine(_computer.Folder, "damaged.json"), [0xFF, 0xFE, 0x00, 0x7B]);
        File.WriteAllText(Path.Combine(_computer.Folder, "empty.json"), string.Empty);

        Assert.Empty(_computer.Ask("list_snapshots")["snapshots"]!.AsArray());

        foreach (var name in new[] { "salaries.json", "damaged.json", "empty.json" })
        {
            Assert.DoesNotContain("100", _computer.Refused("compare_snapshot", $$"""{"earlier":"{{name}}"}"""), StringComparison.Ordinal);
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
