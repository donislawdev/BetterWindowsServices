using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.History;
using Bws.Core.Notes;
using Bws.Core.Planning;
using Bws.Core.Tools;

namespace Bws.Cli.Mcp;

/// <summary>
/// Everything the tools for an assistant reach outside this process, in one place, so that a test can put another
/// computer behind them.
/// </summary>
internal sealed record AssistantWorld
{
    /// <summary>Reads the service manager. Every call reads it anew: an answer about how things were a minute ago is a wrong one.</summary>
    internal required Func<MachineRun> Machine { get; init; }

    /// <summary>Works out what a change would do, over one reading.</summary>
    internal required Func<MachineRun, BulkPlanBuilder> Plans { get; init; }

    internal required IChangeHistoryReader History { get; init; }

    internal required IMemoryIntegrityFacts MemoryIntegrity { get; init; }

    internal required IClock Clock { get; init; }

    /// <summary>How far the person lets assistants go, asked anew each time.</summary>
    internal required Func<AssistantAccessReading> Access { get; init; }

    internal required bool Elevated { get; init; }

    /// <summary>
    /// The one folder whose snapshots an assistant may read and where it may put new ones. In Documents, where a person
    /// finds it. No tool takes a path, so nothing planted in a text can have another file read or written. Empty when
    /// there is no such folder on this computer.
    /// </summary>
    internal required string Snapshots { get; init; }

    internal required AssistantVeil Veil { get; init; }

    /// <summary>Puts a plan in front of the person.</summary>
    internal required IAssistantWindow Window { get; init; }

    /// <summary>This computer.</summary>
    internal static AssistantWorld Real() => new()
    {
        // Never over the network, whatever the entry says: a path to another computer would send this account's
        // credentials there, and here the one asking is not the person.
        Machine = () => MachineRun.Over(new WindowsScmCatalog(NetworkPaths.Skip), NotesFile.Read(AdministratorsFolder.Home)),
        Plans = machine => new BulkPlanBuilder(
            machine.Entries, machine.Catalog, new WindowsEndingFactsReader(), new WindowsRecoveryReader(), new WindowsAccountReader()),
        History = new WindowsChangeHistoryReader(),
        MemoryIntegrity = new WindowsMemoryIntegrityFacts(),
        Clock = new SystemClock(),
        Access = () => AssistantAccess.Read(PreferencesDocument.InTheProfile()),
        Elevated = Session.IsElevated(),
        Snapshots = InDocuments(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify)),
        Veil = new AssistantVeil(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.MachineName),
        Window = new AssistantWindow(AssistantProposal.Waiting)
    };

    /// <summary>
    /// The folder, unless Documents are kept on another computer, as a company can set it up. Then there is none: this
    /// program goes to another computer only when a person asks for it, and here the one asking is not the person.
    /// </summary>
    internal static string InDocuments(string documents) =>
        documents.Length == 0 || OnAnotherComputer(documents) ? string.Empty : Path.Combine(documents, "Better Windows Services");

    /// <summary>Whether a folder is on a share, by its address or behind a drive letter. Windows answers both without going there.</summary>
    private static bool OnAnotherComputer(string folder) =>
        NetworkPath.LeavesThisMachine(folder)
        || (folder is [_, ':', ..] && new DriveInfo(folder[..2]).DriveType == DriveType.Network);
}
