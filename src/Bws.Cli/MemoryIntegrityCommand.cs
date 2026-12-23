using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// <c>bws tool memory-integrity</c> - which drivers Windows would block with Memory integrity on, since
/// 2026-12-23. The reading and the judging are the core's (<see cref="MemoryIntegrityCheck"/>), so the window
/// shows the same answer.
///
/// <b>The first tool here that only reads</b>, so it has no plan, no --dry-run and nothing to undo.
/// </summary>
internal static class MemoryIntegrityCommand
{
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);

        var report = machine.CheckDrivers(new WindowsMemoryIntegrityFacts());

        machine.Stop();

        foreach (var line in MemoryIntegrityText.Admissions(report))
        {
            Console.Error.WriteLine(line);
        }

        machine.Report();

        return (options.Json ? MemoryIntegrityJson.Render(report) : MemoryIntegrityText.Render(report), Ends(report, options.ExitCodeAsked));
    }

    /// <summary>
    /// The code to end on. <b>Zero unless somebody asked</b>: the table of codes answers "did the tool work",
    /// and a check that found something worked (owner's decision, 2026-12-23).
    /// </summary>
    internal static int Ends(MemoryIntegrityReport report, bool asked) =>
        asked && !report.AllClear ? ExitCode.Found : ExitCode.Ok;
}
