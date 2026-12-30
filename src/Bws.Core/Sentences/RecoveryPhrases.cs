using System.Globalization;
using Bws.Core.Snapshots;

namespace Bws.Core.Sentences;

/// <summary>
/// What Windows does when a service fails, put together once for the window and the command line. The words are each
/// interface's own (<see cref="Sentence"/>), handed in as <paramref name="said"/>.
///
/// <b>Made from <see cref="RecoveryDocument"/>, the form the JSON and the snapshot hold</b>, so a recovery reads the
/// same in a live entry and in a comparison of two snapshots (backlog 555, 2026-11-23).
/// </summary>
/// <param name="said">How the interface says a sentence, out of its own language file.</param>
public sealed class RecoveryPhrases(Func<Sentence, string> said)
{
    /// <summary>
    /// The list: "on failure 1: ...", and the last item as "on failure 3 and later", because the manager repeats it past
    /// the end of the list (<c>SERVICE_FAILURE_ACTIONSW</c>). One item is every failure. No items is one sentence saying
    /// so.
    /// </summary>
    /// <param name="recovery">The recovery to say.</param>
    /// <param name="between">What stands between two items: a new line in a terminal, a comma in a cell.</param>
    public string Actions(RecoveryDocument recovery, string between)
    {
        ArgumentNullException.ThrowIfNull(recovery);

        var actions = recovery.Actions;

        return actions.Count switch
        {
            0 => Say("recovery.none"),
            1 => Say("recovery.every", Action(actions[0])),
            _ => string.Join(between, actions.Select((action, index) => index == actions.Count - 1
                ? Say("recovery.failureAndLater", index + 1, Action(action))
                : Say("recovery.failure", index + 1, Action(action))))
        };
    }

    /// <summary>
    /// When the count starts from 1 again. Null for a list with no items, where the period decides nothing and a driver
    /// would otherwise say "at once" about a recovery it does not have.
    /// </summary>
    public string? Reset(RecoveryDocument recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);

        return recovery.Actions.Count == 0
            ? null
            : recovery.ResetPeriodSeconds switch
            {
                RecoveryDocument.NeverReset => Say("recovery.reset.atBoot"),

                // Measured on the throwaway machine on 2026-10-07: zero makes every failure the first.
                0 => Say("recovery.reset.atOnce"),
                var seconds => Say("recovery.reset.after", Period(TimeSpan.FromSeconds(seconds)))
            };
    }

    /// <summary>
    /// The program, word for word, and said to be unused when no item runs a program - measured 2026-11-23 on a clean
    /// Windows, MSiSCSI names one beside a list of restarts. Null when none is named.
    ///
    /// <b>"Not used" comes first and the command after it</b>, because that is what decides anything for the person
    /// reading. With the command first, the cell read as a program this service runs.
    ///
    /// <b>No quotes around the command</b>, unlike the message: a command line carries quotes of its own, and one more
    /// pair around <c>"C:\Tools\a.exe" /p</c> would read as two quoted halves.
    /// </summary>
    public string? Command(RecoveryDocument recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);

        return recovery.Command is not { } command ? null
            : Uses(recovery, RecoveryAction.RunProgram) ? command
            : Say("recovery.command.unused", command);
    }

    /// <summary>
    /// The message before a restart of the computer, the same way as the program - and IN QUOTES, used or not. Null when
    /// none is named.
    ///
    /// <b>The quotes are what keep it from reading as this tool's own words.</b> It is prose somebody else wrote: on a
    /// clean Windows Server 2025, MSiSCSI holds "See Note 3 below", which shown bare is an instruction that seems to come
    /// from this tool and points at nothing (2026-11-24, the owner).
    /// </summary>
    public string? RebootMessage(RecoveryDocument recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);

        return recovery.RebootMessage is not { } message ? null
            : Uses(recovery, RecoveryAction.RestartComputer) ? Say("recovery.message.used", message)
            : Say("recovery.message.unused", message);
    }

    /// <summary>
    /// Both sides of a changed recovery in words, or neither (<see cref="TwoSides"/>). The words leave out what decides
    /// nothing, such as the period of an empty list.
    /// </summary>
    /// <param name="before">The earlier value as the snapshot holds it.</param>
    /// <param name="after">The later one.</param>
    /// <param name="between">What stands between two items of the list.</param>
    public (string? Before, string? After) Sides(string? before, string? after, string between) =>
        TwoSides.InWords(before, after, json => Line(json, between));

    /// <summary>
    /// A reset period in the largest unit that divides it evenly - 30 s, 15 min, 1 h, 24 h, 390 min - the owner's
    /// decision of 2026-10-07. Periods on the owner's machine run from 30 s to 86 400 000 s, so seconds alone would read
    /// "86400 s" for the commonest one.
    /// </summary>
    public string Period(TimeSpan period) => (long)period.TotalSeconds switch
    {
        var seconds when seconds % 3600 == 0 => Say("plan.recovery.hours", seconds / 3600),
        var seconds when seconds % 60 == 0 => Say("plan.recovery.minutes", seconds / 60),
        var seconds => Say("plan.recovery.seconds", seconds)
    };

    /// <summary>
    /// A delay, always in seconds with one decimal place - the owner's decision said "after N s", and 100 ms reads as
    /// "0.1 s" rather than switching units inside one list.
    /// </summary>
    public string Seconds(TimeSpan delay) =>
        Say("plan.recovery.seconds", delay.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture));

    /// <summary>
    /// One side of a changed recovery on one line: the list, then the period, the program and the message when there are
    /// any. Null for a value that is not a recovery - a file can hold anything.
    /// </summary>
    private string? Line(string? json, string between)
    {
        if (RecoveryDocument.Read(json) is not { } recovery)
        {
            return null;
        }

        string?[] parts =
        [
            Actions(recovery, between),
            Reset(recovery),
            recovery.Command is not { } command ? null
                : Uses(recovery, RecoveryAction.RunProgram) ? Say("recovery.line.command", command)
                : Say("recovery.line.command.unused", command),
            recovery.RebootMessage is not { } message ? null
                : Uses(recovery, RecoveryAction.RestartComputer) ? Say("recovery.line.message", message)
                : Say("recovery.line.message.unused", message),
            recovery.Actions.Count > 0 && recovery.OnNonCrashFailures ? Say("recovery.line.nonCrash") : null
        ];

        return string.Join(", ", parts.OfType<string>());
    }

    /// <summary>One of the actions, with how long Windows waits before it.</summary>
    public string Action(RecoveryActionDocument action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var after = Seconds(TimeSpan.FromMilliseconds(action.DelayMilliseconds));

        return action.Action switch
        {
            nameof(RecoveryAction.Nothing) => Say("recovery.action.nothing"),
            nameof(RecoveryAction.RestartService) => Say("recovery.action.restartService", after),
            nameof(RecoveryAction.RunProgram) => Say("recovery.action.runProgram", after),
            nameof(RecoveryAction.RestartComputer) => Say("recovery.action.restartComputer", after),

            // Unnamed, and anything a later build may write - named as unknown, never as the likeliest.
            _ => Say("recovery.action.unnamed", after)
        };
    }

    /// <summary>Whether some item of the list does this - the question behind "not used".</summary>
    private static bool Uses(RecoveryDocument recovery, RecoveryAction action) =>
        recovery.Actions.Any(item => item.Action == action.ToString());

    private string Say(string name, params object[] facts) => said(new Sentence(name, facts));
}
