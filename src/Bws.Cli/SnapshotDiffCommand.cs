using System.Diagnostics;
using Bws.Core;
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
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun? machine)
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

        machine?.Stop();
        clock.Stop();

        var data = options.Json ? DiffJson.Render(difference) : DiffText.Render(difference);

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
