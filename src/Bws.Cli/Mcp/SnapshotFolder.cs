using Bws.Core.Assistants;
using Bws.Core.Snapshots;

namespace Bws.Cli.Mcp;

/// <summary>
/// The one folder the snapshots of an assistant live in: what is there, and how a new one gets there.
///
/// <b>A file is only ever chosen from the list of what is there.</b> The name an assistant sends is compared and never
/// made into a path, so no spelling of one - <c>..</c>, a drive, another computer, a device, a stream behind a file -
/// reaches anything outside.
/// </summary>
internal static class SnapshotFolder
{
    /// <summary>
    /// The shortest time between two new files. An assistant that goes round in a circle would otherwise fill the disk,
    /// about a megabyte at a time, and bury the snapshots of the person.
    /// </summary>
    private static readonly TimeSpan Apart = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Two calls may be ready to save at the same moment, and both would find the folder quiet. Two programs still
    /// may, and that costs one file more.
    /// </summary>
    private static readonly Lock Saving = new();

    /// <summary>The files of the folder that may be snapshots, newest first.</summary>
    internal static List<FileInfo> Files(AssistantWorld world)
    {
        if (world.Snapshots.Length == 0)
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.noFolder"));
        }

        if (!Directory.Exists(world.Snapshots))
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

    /// <summary>
    /// The snapshot of that name, as the list gives it or as it is on the disk. The list leaves the name of the
    /// computer out, so two files can look the same in it, and then nothing here says which one was meant.
    /// </summary>
    internal static Snapshot Read(AssistantWorld world, string name)
    {
        var called = Files(world).Where(file =>
            string.Equals(file.Name, name, StringComparison.OrdinalIgnoreCase)
            || string.Equals(world.Veil.FileName(file.Name), name, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();

        if (called.Count != 1)
        {
            throw new ToolRefusedException(Texts.Of(
                called.Count == 0 ? "cli.mcp.snapshot.unknown" : "cli.mcp.snapshot.ambiguous", McpText.Short(name, 120)));
        }

        return SnapshotOnDisk.TryLoad(called[0].FullName, out var snapshot, out var refusal)
            ? snapshot
            : throw new ToolRefusedException(SnapshotFiles.Said(refusal));
    }

    /// <summary>
    /// Refuses when any file in the folder is younger than <see cref="Apart"/>. Read from the folder and not
    /// remembered, so it holds for two assistants at once. A file from the future says nothing: the clock was moved.
    /// </summary>
    internal static void NotTooSoon(AssistantWorld world)
    {
        var now = world.Clock.Now.UtcDateTime;

        if (Files(world).Any(file => file.LastWriteTimeUtc <= now && now - file.LastWriteTimeUtc < Apart))
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.tooSoon"));
        }
    }

    /// <summary>
    /// Saves a new file and says what it is called. The two things that may have changed while the services were read,
    /// which takes seconds, are asked again right before: whether another one was saved, and whether the person still
    /// allows it.
    /// </summary>
    internal static string Save(AssistantWorld world, AssistantCall call, Snapshot snapshot)
    {
        var name = SnapshotFiles.Target(string.Empty, snapshot.Metadata);

        lock (Saving)
        {
            NotTooSoon(world);

            if (call.AllowedNow() < AssistantReach.Change)
            {
                throw new ToolRefusedException(Texts.Of("cli.mcp.reach.wentDown"));
            }

            try
            {
                Directory.CreateDirectory(world.Snapshots);
            }
            catch (Exception theirs) when (theirs is IOException or UnauthorizedAccessException)
            {
                throw new ToolRefusedException(Texts.Of("cli.mcp.snapshot.folderNotMade", theirs.Message));
            }

            return SnapshotFiles.TryWrite(Path.Combine(world.Snapshots, name), snapshot, force: false, out var refusal)
                ? name
                : throw new ToolRefusedException(refusal!);
        }
    }
}
