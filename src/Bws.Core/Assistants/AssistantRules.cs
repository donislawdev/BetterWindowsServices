using Bws.Core.Planning;

namespace Bws.Core.Assistants;

/// <summary>Why a plan is a risky one to be offered by an assistant.</summary>
public enum AssistantRisk
{
    /// <summary>It ends a process, with everything in it that was not saved.</summary>
    EndsAProcess,

    /// <summary>It gives a service another account, and with it other rights.</summary>
    ChangesTheAccount,

    /// <summary>It has Windows run a program when the service fails, with the rights of the service.</summary>
    RunsAProgram,

    /// <summary>It has Windows restart the computer when the service fails.</summary>
    RestartsTheComputer,

    /// <summary>It touches a service Windows does not work without.</summary>
    WindowsNeedsIt,

    /// <summary>It stops, pauses or holds back something that protects this computer or its backups.</summary>
    WeakensProtection,

    /// <summary>It turns on a way into this computer from other ones.</summary>
    OpensToOthers,

    /// <summary>A kind of change these rules were not taught.</summary>
    Unknown
}

/// <summary>One reason, with the services it is about.</summary>
public sealed record AssistantRiskFound(AssistantRisk Risk, IReadOnlyList<string> ServiceNames);

/// <summary>
/// Which plans an assistant may put in front of a person only where the person allowed risky ones.
///
/// <para>
/// <b>Decided by the finished plan and not by the command.</b> Stopping the print spooler and stopping the antivirus
/// are the same verb, and a plan also knows which services go down with the one that was named.
/// </para>
/// <para>
/// <b>The person still decides every time.</b> What these rules decide is what may be put in front of them at all. A
/// text planted in a description or on a page can talk an assistant into asking, and the first thing such a text asks
/// for is turning protection off.
/// </para>
/// <para>
/// <b>Lists of names, and they do not pretend to be complete</b> - the same argument as <see cref="CriticalEntries"/>.
/// Protection from another company has names nobody can list here, which is one more reason why a person looks at every
/// plan.
/// </para>
/// </summary>
public static class AssistantRules
{
    /// <summary>
    /// What protects a Windows computer, by service: Defender and its parts, the security centre, the firewall, the
    /// engine under it and the rules for encrypted connections, web protection, the event log every trace of a change
    /// ends in, updates, application control, disk encryption, and what backups stand on.
    /// </summary>
    private static readonly HashSet<string> Protection = new(StringComparer.OrdinalIgnoreCase)
    {
        "WinDefend", "WdNisSvc", "MDCoreSvc", "Sense", "SecurityHealthService", "wscsvc",
        "mpssvc", "BFE", "PolicyAgent",
        "webthreatdefsvc", "webthreatdefusersvc",
        "EventLog",
        "wuauserv", "UsoSvc", "WaaSMedicSvc", "TrustedInstaller",
        "AppIDSvc", "BDESVC",
        "VSS", "swprv", "SDRSVC", "wbengine"
    };

    /// <summary>What lets somebody on another computer in: the remote registry, remote management, remote desktop, SSH, routing, SNMP.</summary>
    private static readonly HashSet<string> WaysIn = new(StringComparer.OrdinalIgnoreCase)
    {
        "RemoteRegistry", "WinRM", "TermService", "sshd", "RemoteAccess", "SNMP"
    };

    /// <summary>How far an assistant must be allowed to go to propose this plan.</summary>
    public static AssistantReach Needs(BulkPlan plan) =>
        Risks(plan).Count > 0 ? AssistantReach.Risky : AssistantReach.Change;

    /// <summary>Every reason the plan is a risky one, each with its services. Empty for a plain one.</summary>
    public static IReadOnlyList<AssistantRiskFound> Risks(BulkPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return
        [
            .. plan.Steps
                .SelectMany(step => OfStep(step).Select(risk => (Risk: risk, step.ServiceName)))
                .Concat(OfAsk(plan.Action).SelectMany(risk => plan.Action.ServiceNames.Select(name => (Risk: risk, ServiceName: name))))
                .GroupBy(one => one.Risk, one => one.ServiceName)
                .OrderBy(group => group.Key)
                .Select(group => new AssistantRiskFound(group.Key, [.. group.Distinct(StringComparer.OrdinalIgnoreCase)]))
        ];
    }

    private static IEnumerable<AssistantRisk> OfAsk(BulkAction action) => action.Kind switch
    {
        ActionKind.ForceStop or ActionKind.ForceRestart => [AssistantRisk.EndsAProcess],
        ActionKind.SetAccount => [AssistantRisk.ChangesTheAccount],
        ActionKind.SetRecovery when action.Recovery is { } change => OfRecovery(change),
        ActionKind.Stop or ActionKind.Start or ActionKind.Restart or ActionKind.Pause or ActionKind.Resume
            or ActionKind.SetStartType => [],
        _ => [AssistantRisk.Unknown]
    };

    private static IEnumerable<AssistantRisk> OfRecovery(RecoveryChange change)
    {
        if (Runs(change))
        {
            yield return AssistantRisk.RunsAProgram;
        }

        if (change.Writes(RecoveryParts.Actions) && Holds(change, RecoveryAction.RestartComputer))
        {
            yield return AssistantRisk.RestartsTheComputer;
        }
    }

    private static bool Runs(RecoveryChange change) =>
        (change.Writes(RecoveryParts.Command) && !string.IsNullOrEmpty(change.To.List.Command))
        || (change.Writes(RecoveryParts.Actions) && Holds(change, RecoveryAction.RunProgram));

    private static bool Holds(RecoveryChange change, RecoveryAction action) =>
        change.To.List.Items.Any(item => item.Action == action);

    /// <summary>
    /// Whether a service is on the list, or is the copy of one that Windows makes for each person who signs in. A copy
    /// is called by the name of the service with an underscore and a number after it.
    /// </summary>
    private static bool Protects(string name) =>
        Protection.Contains(name) || (name.LastIndexOf('_') is var cut and > 0 && Protection.Contains(name[..cut]));

    private static IEnumerable<AssistantRisk> OfStep(PlanStep step)
    {
        // What is written and not only what was asked for: Windows takes the actions and the time after which failures
        // are forgotten together, so an ask about the time alone writes the actions that are there once more.
        foreach (var risk in step.Recovering is { } write ? OfRecovery(write.Change) : [])
        {
            yield return risk;
        }

        var starts = step.Operation is StepOperation.Start or StepOperation.Resume
            || (step.Operation == StepOperation.SetStartType && step.To is StartSetting.Automatic or StartSetting.AutomaticDelayed);

        if (!starts && CriticalEntries.Holds(step.ServiceName))
        {
            yield return AssistantRisk.WindowsNeedsIt;
        }

        if (!starts && Protects(step.ServiceName))
        {
            yield return AssistantRisk.WeakensProtection;
        }

        if (WaysIn.Contains(step.ServiceName)
            && (starts || (step.Operation == StepOperation.SetStartType && step.To != StartSetting.Disabled)))
        {
            yield return AssistantRisk.OpensToOthers;
        }
    }
}
