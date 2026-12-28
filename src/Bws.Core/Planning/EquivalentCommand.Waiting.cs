using System.Globalization;

namespace Bws.Core.Planning;

/// <summary>How long the command is to wait, on the lines whose verb waits for anything. A file of its own beside the other subjects.</summary>
public static partial class EquivalentCommand
{
    /// <summary>
    /// How long one step may go without progress. The seconds typed on a plan in the window belong to the ask as much
    /// as its name does, so the line copied from there waits as long as the button would (owner's decision, 2026-12-28).
    /// </summary>
    private const string Timeout = "--timeout";

    /// <summary>
    /// The switch and its number, or nothing: when nobody named a limit, when it is the one the command line has anyway,
    /// and on an ask that moves no service. An account change waits only for its restart, and a startup type change
    /// only for the stop that may ride on it - without the stop the command line refuses the switch.
    /// </summary>
    private static string[] Waiting(ServiceAction action, TimeSpan? ceiling) =>
        ceiling is { } named && named != StepCeiling.Default && Waits(action)
            ? [Timeout, ((long)named.TotalSeconds).ToString(CultureInfo.InvariantCulture)]
            : [];

    private static bool Waits(ServiceAction action) => action.Kind switch
    {
        ActionKind.Stop or ActionKind.Start or ActionKind.Restart or ActionKind.Pause or ActionKind.Resume
            or ActionKind.ForceStop or ActionKind.ForceRestart => true,
        ActionKind.SetAccount => action.Account is { Restart: true },
        ActionKind.SetStartType => action.AlsoStop,
        _ => false
    };
}
