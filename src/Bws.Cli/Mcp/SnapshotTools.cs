using System.Text.Json.Nodes;
using Bws.Core.Assistants;
using Bws.Core.Snapshots;

namespace Bws.Cli.Mcp;

/// <summary>The tools about snapshots, all of them in one folder of the person's own (<see cref="SnapshotFolder"/>).</summary>
internal static class SnapshotTools
{
    /// <summary>
    /// How many are opened to say when they were taken. A snapshot is about a megabyte, and the ones beyond these are
    /// named without being opened.
    /// </summary>
    private const int MostOpened = 20;

    /// <summary>
    /// The longest a sentence about a comparison may be. Some name every service they are about, which can be all of
    /// them, and the answer says how many there are in a number of its own.
    /// </summary>
    private const int LongestSentence = 600;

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
        var files = SnapshotFolder.Files(world);
        var listed = new JsonArray();
        var unopened = 0;

        foreach (var file in files.Take(MostOpened))
        {
            call.Cancelled.ThrowIfCancellationRequested();

            if (SnapshotOnDisk.TryLoad(file.FullName, out var snapshot, out var refusal))
            {
                listed.Add(About(world, file.Name, snapshot));
            }
            else if (refusal.Fault == DiskFault.Unreadable)
            {
                // What opened and is not a snapshot is somebody's other file, and its name is nobody's business here.
                // What did not open may be a snapshot, so the list says that it may lack one.
                unopened++;
            }
        }

        return new JsonObject
        {
            ["folder"] = world.Snapshots,
            ["snapshots"] = listed,
            ["notes"] = AssistantAnswer.Sentences(ListNotes(files.Count, listed.Count, unopened))
        };
    }

    /// <summary>What a list of snapshots leaves out, or that there is none to list.</summary>
    private static IEnumerable<string> ListNotes(int files, int listed, int unopened)
    {
        if (files > MostOpened)
        {
            yield return Texts.Of("cli.mcp.snapshot.olderNotListed", MostOpened);
        }

        if (unopened > 0)
        {
            yield return Texts.Of(unopened == 1 ? "cli.mcp.snapshot.unopened.one" : "cli.mcp.snapshot.unopened.many", unopened);
        }

        if (files <= MostOpened && unopened == 0 && listed == 0)
        {
            yield return Texts.Of("cli.mcp.snapshot.none");
        }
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
        var earlier = SnapshotFolder.Read(world, call.Arguments.Text("earlier")!);
        call.Cancelled.ThrowIfCancellationRequested();

        SnapshotDiff? difference;
        string? failure;
        bool compared;

        if (call.Arguments.Text("later") is { } later)
        {
            compared = SnapshotDiff.TryBetween(earlier, SnapshotFolder.Read(world, later), out difference, out failure);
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

        // A computer set up again shares hardly a service with its old snapshot, so these two get their beginning.
        foreach (var name in new[] { "added", "removed" })
        {
            var all = answer[name]!.AsArray().ToList();
            answer.Remove(name);
            AssistantAnswer.Head(answer, name, all, one => one!.DeepClone());
        }

        AssistantAnswer.Page(answer, "changed", changed, call, one => one!.DeepClone());
        AssistantAnswer.Head(answer, "notes", DiffCaveatText.Lines(difference!), line => McpText.Short(line, LongestSentence));

        return answer;
    }

    private static JsonObject Taken(AssistantWorld world, AssistantCall call)
    {
        // Before the reading, so that a refusal does not take seconds.
        SnapshotFolder.NotTooSoon(world);

        var snapshot = Snapshot.Of(world.Machine().FillForSnapshot(), call.Arguments.Text("note"), world.Clock);
        call.Cancelled.ThrowIfCancellationRequested();

        var answer = About(world, SnapshotFolder.Save(world, call, snapshot), snapshot);
        answer["folder"] = world.Snapshots;

        return answer;
    }
}
