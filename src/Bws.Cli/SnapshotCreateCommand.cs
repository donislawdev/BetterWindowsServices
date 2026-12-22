using Bws.Core;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// <c>bws snapshot create [FILE]</c>: write down how the services are set up now, to compare against later.
///
/// <b>No plan, and that is worth saying rather than leaving as an absence.</b> Every write to the machine
/// goes behind a plan so that it can be previewed, reversed and turned into a command. Writing a file the
/// person named changes nothing about any service, and there is nothing to preview that the file itself
/// does not already say.
/// </summary>
internal static class SnapshotCreateCommand
{
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);

        // Asked before the expensive reading, as a courtesy: verifying signatures takes about a second, and
        // spending it to then say "there is already a file there" would be a second nobody got anything for.
        // Only when a name was given, because otherwise there is no name yet to ask about - and the write
        // below asks again about the file it will really write.
        if (options.Path.Length > 0 && !SnapshotFiles.MayWrite(options.Path, options.Force, out var taken))
        {
            return Refused(machine, taken);
        }

        var snapshot = Snapshot.Of(machine.FillForSnapshot(), options.Note, new SystemClock());
        var target = SnapshotFiles.Target(options.Path, snapshot.Metadata);

        // THE WRITE ITSELF ASKS WHETHER THE FILE MAY BE REPLACED, so a file that arrived in the meantime is
        // not lost, and neither is one with the name this tool made up: a name carrying a timestamp to the
        // second collides when two runs start together. A file that is not a snapshot is refused and left
        // where it is.
        if (!SnapshotFiles.TryWrite(target, snapshot, options.Force, out var refusal))
        {
            return Refused(machine, refusal);
        }

        machine.Stop();

        var data = SnapshotText.Render(snapshot, target, asJson: options.Json);

        machine.Report();

        return (data, ExitCode.Ok);
    }

    private static (string? Data, int Exit) Refused(MachineRun machine, string? why)
    {
        machine.Stop();
        Console.Error.WriteLine(why);

        return (null, ExitCode.Usage);
    }
}
