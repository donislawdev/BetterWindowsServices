using System.Diagnostics;
using Bws.Core;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// <c>bws snapshot diff</c>: what changed between two snapshots, or between a snapshot and this machine now.
/// </summary>
internal static class SnapshotDiffCommand
{
    /// <summary>Compare, and say what moved.</summary>
    /// <param name="options">What was typed. Two sides and not three was settled before anything was read.</param>
    /// <param name="machine">This machine, for <c>--live</c>. Null when both sides are files.</param>
    /// <param name="history">Where this machine keeps who changed what, asked only when a change it records was found.</param>
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun? machine, IChangeHistoryReader? history = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        var clock = Stopwatch.StartNew();

        if (!SnapshotFiles.Load(options.Path, out var before, out var earlierFailed))
        {
            return (null, earlierFailed);
        }

        Snapshot? after;

        if (machine is not null)
        {
            // Read exactly as a snapshot is, because the file on the other side has every family a snapshot
            // keeps. A reading that skipped them would mark every entry as "one side never read this", which
            // is eight hundred admissions and no answer.
            after = Snapshot.Of(machine.FillForSnapshot(), note: null, new SystemClock());
        }
        else if (!SnapshotFiles.Load(options.Against, out after, out var laterFailed))
        {
            return (null, laterFailed);
        }

        if (!SnapshotFiles.Compare(before!, after!, machine?.Catalog, out var difference, out var refused))
        {
            return (null, refused);
        }

        // Not beside --json: that document has no field for it, and its shape is frozen.
        var trail = machine is null || history is null || options.Json
            ? ChangeTrail.None
            : ChangeTrail.Read(difference, before!, after!, history);

        machine?.Stop();
        clock.Stop();

        var data = options.Json ? DiffJson.Render(difference) : DiffText.Render(difference, trail, options.Full);

        if (machine is not null && OwesTheRights(difference, after!.Metadata.Elevated))
        {
            Console.Error.WriteLine(Texts.Of("cli.warning.notElevated"));
        }

        if (options.Timing)
        {
            Timing(machine, clock.ElapsedMilliseconds);
        }

        // Only when asked. Every other code in the table answers "did the tool work", and this is the one
        // place where a code can also answer "what did it find" - a different question, and a script has to
        // opt into being told that way. What it finds is DRIFT: configuration, never running state alone.
        return (data, options.ExitCodeOnDifference && difference.Drifted ? ExitCode.Differences : ExitCode.Ok);
    }

    /// <summary>
    /// Whether a comparison with this machine still has to say that this session is not shown everything.
    ///
    /// <b>Every field nobody could read is named in the comparison itself.</b> What no document can carry is
    /// the entries the manager never handed over, so "No differences." from a session without administrator
    /// rights needs the sentence every other command says. Not when the two sides differ in rights: the
    /// comparison says that one itself, and says what it costs.
    /// </summary>
    internal static bool OwesTheRights(SnapshotDiff difference, bool elevated)
    {
        ArgumentNullException.ThrowIfNull(difference);

        return !elevated && !difference.Caveats.ElevationDiffers;
    }

    /// <summary>
    /// The reading on lines of its own, like everywhere else it runs. Folded into the comparison figure it
    /// would put seconds of file reading under a word about comparing two documents in memory.
    /// </summary>
    private static void Timing(MachineRun? machine, long comparing)
    {
        if (machine is not null)
        {
            var spent = machine.Spent;
            var count = machine.Entries.Count;

            Console.Error.WriteLine(count == 1
                ? Texts.Of("cli.info.timingRead.one", count, spent.Read)
                : Texts.Of("cli.info.timingRead.many", count, spent.Read));
            Console.Error.WriteLine(Texts.Of("cli.info.timingInspected", spent.Inspected));
            Console.Error.WriteLine(Texts.Of("cli.info.timingAsked", spent.Asked));
        }

        Console.Error.WriteLine(Texts.Of("cli.info.timingCompared", machine?.Spent.Total ?? comparing));
    }
}
