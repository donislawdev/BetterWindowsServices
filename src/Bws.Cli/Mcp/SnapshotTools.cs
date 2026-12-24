using System.Text.Json.Nodes;
using Bws.Core.Assistants;
using Bws.Core.Snapshots;

namespace Bws.Cli.Mcp;

/// <summary>
/// The tools about snapshots, all of them in one folder of the person's own.
///
/// <b>A file is only ever chosen from the list of what is there.</b> The name an assistant sends is compared and never
/// made into a path, so no spelling of one - <c>..</c>, a drive, another computer, a device, a stream behind a file -
/// reaches anything outside.
/// </summary>
internal static class SnapshotTools
{
    /// <summary>
    /// How many are opened to say when they were taken. A snapshot is about a megabyte, and the ones beyond these are
    /// named without being opened.
    /// </summary>
    private const int MostOpened = 20;

    /// <summary>
    /// The shortest time between two new files. An assistant that goes round in a circle would otherwise fill the disk,
    /// about a megabyte at a time, and bury the snapshots of the person.
    /// </summary>
    private static readonly TimeSpan Apart = TimeSpan.FromMinutes(1);

    internal static IReadOnlyList<AssistantTool> All(AssistantWorld world) =>
    [
        new("list_snapshots", AssistantReach.Read, [], call => Listed(world, call)),
        new(
            "compare_snapshot",
            AssistantReach.Read,
            [
                new AssistantField("earlier", FieldKind.Text, Required: true),
                new AssistantField("later", FieldKind.Text),
                AssistantAnswer.Offset,
                AssistantAnswer.Limit
            ],
            call => Compared(world, call)),
        new("take_snapshot", AssistantReach.Change, [new AssistantField("note", FieldKind.Text)], call => Taken(world, call))
    ];

    private static JsonObject Listed(AssistantWorld world, AssistantCall call)
    {
        var files = Files(world);
        var listed = new JsonArray();

        foreach (var file in files.Take(MostOpened))
        {
            call.Cancelled.ThrowIfCancellationRequested();

            // What is not a snapshot is somebody's other file, and its name is nobody's business here.
            if (SnapshotOnDisk.TryLoad(file.FullName, out var snapshot, out _))
            {
                listed.Add(About(world, file.Name, snapshot));
            }
        }

        return new JsonObject
        {
            ["folder"] = world.Snapshots,
            ["snapshots"] = listed,
            ["notes"] = AssistantAnswer.Sentences(files.Count > MostOpened
                ? [Texts.Of("cli.mcp.snapshot.olderNotListed", MostOpened)]
                : listed.Count == 0 ? [Texts.Of("cli.mcp.snapshot.none")] : [])
        };
    }

    private static JsonObject About(AssistantWorld world, string name, Snapshot snapshot) => new()
    {
        ["file"] = world.Veil.FileName(name),
        ["takenAt"] = snapshot.Metadata.TakenAt,
        ["note"] = snapshot.Metadata.Note,
        ["administrator"] = snapshot.Metadata.Elevated,
        ["thisComputer"] = string.Equals(snapshot.Metadata.Machine, Environment.MachineName, StringComparison.OrdinalIgnoreCase),
        ["services"] = snapshot.Entries.Count
    };

    private static JsonObject Compared(AssistantWorld world, AssistantCall call)
    {
        var earlier = Loaded(world, call.Arguments.Text("earlier")!);
        call.Cancelled.ThrowIfCancellationRequested();

        SnapshotDiff? difference;
        string? failure;
        bool compared;

        if (call.Arguments.Text("later") is { } later)
        {
            compared = SnapshotDiff.TryBetween(earlier, Loaded(world, later), out difference, out failure);
        }
        else
        {
            var machine = world.Machine();
            call.Cancelled.ThrowIfCancellationRequested();
            compared = SnapshotDiff.TryAgainstMachine(
                earlier, Snapshot.Of(machine.FillForSnapshot(), note: null, world.Clock), machine.Catalog, out difference, out failure);
        }

        if (!compared)
        {
            throw new ToolRefusedException(Texts.Of("cli.diff.cannotCompare", failure ?? string.Empty));
        }

        var answer = JsonNode.Parse(DiffJson.Render(difference!))!.AsObject();
        var changed = answer["changed"]!.AsArray().ToList();
        answer.Remove("changed");

        // Lists that only say what the comparison could not judge can hold hundreds of names, so they are counted.
        foreach (var name in new[] { "notFullyCompared", "neitherRead", "refusedByBoth", "uncertain", "unlisted" })
        {
            answer[name] = answer[name]!.AsArray().Count;
        }

        AssistantAnswer.Page(answer, "changed", changed, call, one => one!.DeepClone());
        answer["notes"] = AssistantAnswer.Sentences(DiffCaveatText.Lines(difference!));

        return answer;
    }

    private static JsonObject Taken(AssistantWorld world, AssistantCall call)
    {
        if (world.Snapshots.Length == 0)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.noFolder"));
        }

        NotTooSoon(world);

        var snapshot = Snapshot.Of(world.Machine().FillForSnapshot(), call.Arguments.Text("note"), world.Clock);
        call.Cancelled.ThrowIfCancellationRequested();

        // Asked again, because the reading takes seconds and another call may have saved one in the meantime.
        NotTooSoon(world);

        var name = SnapshotFiles.Target(string.Empty, snapshot.Metadata);

        try
        {
            Directory.CreateDirectory(world.Snapshots);
        }
        catch (Exception theirs) when (theirs is IOException or UnauthorizedAccessException)
        {
            throw new ToolRefusedException(theirs.Message);
        }

        if (!SnapshotFiles.TryWrite(Path.Combine(world.Snapshots, name), snapshot, force: false, out var refusal))
        {
            throw new ToolRefusedException(refusal!);
        }

        var answer = About(world, name, snapshot);
        answer["folder"] = world.Snapshots;

        return answer;
    }

    /// <summary>
    /// Refuses when the newest file in the folder is younger than <see cref="Apart"/>. Read from the folder and not
    /// remembered, so it holds for two assistants at once. A file from the future says nothing: the clock was moved.
    /// </summary>
    private static void NotTooSoon(AssistantWorld world)
    {
        var now = world.Clock.Now.UtcDateTime;

        if (Files(world) is [var newest, ..] && newest.LastWriteTimeUtc <= now && now - newest.LastWriteTimeUtc < Apart)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.tooSoon"));
        }
    }

    private static Snapshot Loaded(AssistantWorld world, string name)
    {
        var file = Files(world).FirstOrDefault(one =>
                string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(world.Veil.FileName(one.Name), name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.unknown", McpText.Short(name, 120)));

        return SnapshotOnDisk.TryLoad(file.FullName, out var snapshot, out var refusal)
            ? snapshot
            : throw new ToolRefusedException(SnapshotFiles.Said(refusal));
    }

    /// <summary>The files of the folder that may be snapshots, newest first.</summary>
    private static List<FileInfo> Files(AssistantWorld world)
    {
        if (world.Snapshots.Length == 0 || !Directory.Exists(world.Snapshots))
        {
            return [];
        }

        try
        {
            return
            [
                .. new DirectoryInfo(world.Snapshots).EnumerateFiles("*.json", SearchOption.TopDirectoryOnly)
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
            ];
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.folderUnread", refused.Message));
        }
    }
}
