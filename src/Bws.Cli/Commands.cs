using Bws.Core;
using Bws.Core.History;
using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// Which command answers, and whether the service manager is opened for it.
///
/// <b>Every command has the same shape</b>: it hands back the text for the data channel and the code to
/// end on, or no text when the run ends on something already said on the error channel. So a new verb is a
/// class of its own and one line here, and <c>Program</c> stays what it is - read the words, refuse what
/// makes no sense, run one command, print one answer.
/// </summary>
internal static class Commands
{
    /// <summary>Run what was asked.</summary>
    /// <param name="options">What was typed, already past every refusal.</param>
    /// <param name="query">The query, the empty one where none was typed.</param>
    /// <param name="expected">What a check expects, null on every other verb.</param>
    internal static (string? Data, int Exit) Run(CommandLine options, Query query, Query? expected)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(query);

        return options.Kind switch
        {
            // Reads the System log, and asks the manager one question at most, itself, only when a name
            // turns up nothing (HistoryCommand).
            CommandKind.History => HistoryCommand.Run(
                options,
                new WindowsChangeHistoryReader(),
                new SystemClock(),
                () => new WindowsScmCatalog(MachineRun.Followed(options)).ReadStatuses().Select(entry => entry.ServiceName),
                Session.IsElevated()),

            // Comparing two files never opens the service manager, and it matters that it does not. A
            // pipeline step comparing two snapshots on a build agent has no business needing rights over
            // that agent's own services, and the listing would be read to be thrown away - 136-144 ms here
            // and 215-234 ms on an eight-processor machine, measured 2026-09-28.
            CommandKind.SnapshotDiff when !options.Live => SnapshotDiffCommand.Run(options, machine: null),

            _ => Over(MachineRun.Open(options), options, query, expected)
        };
    }

    private static (string? Data, int Exit) Over(MachineRun machine, CommandLine options, Query query, Query? expected) =>
        options.Kind switch
        {
            CommandKind.Tag or CommandKind.Note =>
                NotesCommand.Run(options, machine.Entries, AdministratorsFolder.Home, Session.IsElevated()),
            CommandKind.SnapshotDiff => SnapshotDiffCommand.Run(options, machine, new WindowsChangeHistoryReader()),
            CommandKind.SnapshotCreate => SnapshotCreateCommand.Run(options, machine),
            CommandKind.Show => ShowCommand.Run(options, machine),
            CommandKind.Check => CheckCommand.Run(options, machine, query, expected!),
            CommandKind.MemoryIntegrity => MemoryIntegrityCommand.Run(options, machine),
            _ when options.IsWrite => PlanCommand.Run(options, machine),
            _ => ListCommand.Run(options, machine, query)
        };
}
