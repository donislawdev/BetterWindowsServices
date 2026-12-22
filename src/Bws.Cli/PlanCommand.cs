using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// Every verb that changes a service: work out the plan, then either show it (<c>--dry-run</c>) or carry it
/// out and say what came of every step.
///
/// <b>One path for all of them</b>, because what the preview shows has to be exactly what the run does. The
/// verbs differ in the action they ask for and in nothing else.
/// </summary>
internal static class PlanCommand
{
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);

        var plan = new PlanBuilder(
                machine.Entries, machine.Catalog, new WindowsEndingFactsReader(), new WindowsRecoveryReader(), new WindowsAccountReader())
            .Build(Asked(options));

        // The admissions follow the refusal too: a plan refused because a process cannot be ended is very
        // often a session without the rights to end it.
        if (!plan.IsRunnable)
        {
            machine.Stop();

            foreach (var problem in plan.Problems)
            {
                Console.Error.WriteLine(PlanText.Describe(problem));
            }

            machine.Report();

            return (null, ExitCode.Usage);
        }

        if (options.DryRun)
        {
            machine.Stop();

            return Said(machine, options.Json ? PlanJson.Render(plan) : PlanText.Render(plan), ExitCode.Ok);
        }

        // Asked here and nowhere earlier: which account needs a password is known once the plan is built, and
        // the question comes after the preview. Nothing has changed if it ends here.
        using var password = AccountPasswords.For(plan, options.Account, out var unasked);

        if (unasked is { } ended)
        {
            return (null, ended);
        }

        var run = Execution.Carry(plan, options.Timeout, password);
        machine.Stop();

        return Said(machine, options.Json ? PlanJson.Render(run) : PlanText.Render(run), Ending(run));
    }

    /// <summary>
    /// What was typed, as an ask. The start type and the recovery change are never missing where the verb
    /// needs one: a missing or unreadable one was refused before the manager was opened.
    /// </summary>
    internal static ServiceAction Asked(CommandLine options) => new(
        options.Action,
        options.ServiceName,
        options.Dependents,
        WriteCommands.NeedsAStartType(options.Kind) ? WriteCommands.Named(options.Setting.Word) : null,
        options.Force,
        options.Setting.AlsoStop,
        options.Kind == CommandKind.SetRecovery ? RecoveryAsks.Change(options.Recovery) : null,
        AccountAsks.Change(options));

    /// <summary>
    /// A plan that did not finish is neither a broken tool nor a mistyped command, so it has a code of its
    /// own. Monitoring needs to tell "the stop was refused" from "bws itself fell over".
    /// </summary>
    private static int Ending(PlanRun run) =>
        run.Cancelled ? ExitCode.Interrupted
        : run.Completed ? ExitCode.Ok
        : ExitCode.Incomplete;

    private static (string? Data, int Exit) Said(MachineRun machine, string data, int exit)
    {
        machine.Report();

        return (data, exit);
    }
}
