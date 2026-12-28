using System.ComponentModel;
using Windows.Win32.System.Services;

namespace Bws.Core;

/// <summary>
/// The manager's own vocabulary, turned into ours.
///
/// One place because two copies drift, and both halves of the manager - the one that reads
/// and the one that writes - need the same two answers. A listing that called a state
/// "Stopped" while a step result called the same state something else would be two truths
/// about one machine.
///
/// Kept internal: no system type crosses this seam, which is rule 4 of part 2 of
/// 06-STRUKTURA-I-KONWENCJE.
/// </summary>
internal static class ManagerTerms
{
    /// <summary>
    /// A refusal, in words. The system's own, in the system language, which is why it is
    /// not a translation key - there is nothing of ours to translate.
    ///
    /// Every code goes the same way now. Access denied used to be answered with an English
    /// sentence of our own, which was a user-facing literal in code - forbidden by rule 13 -
    /// and it bought nothing: it made one refusal out of dozens stable across machines while
    /// looking like the rest. The number travels instead, and it travels for all of them.
    ///
    /// Decoding these into something a person can act on - 1069 meaning an account without
    /// the log on as a service right, and the rest of that family - is promised by the
    /// specification and is a slice of its own. This is the honest interim: the number, and
    /// whatever Windows says about it.
    /// </summary>
    internal static string Describe(int code) => new Win32Exception(code).Message;

    /// <summary>
    /// The exception for something Windows did not do: what it was, then Windows' own answer and its number.
    ///
    /// <b>An exception given a sentence of ours keeps the number and drops the answer</b> - the class puts Windows'
    /// words in only when it is given none. Until 2026-12-28 that made a refused list read "Could not open the
    /// service control manager for enumeration." and nothing else, over ssh without administrator rights, where
    /// access denied is the whole story. Whoever throws one comes through here.
    /// </summary>
    internal static Win32Exception Refused(int code, string what) => new(code, $"{what} {Describe(code)} (error {code})");

    /// <summary>
    /// A trigger kind, in our words.
    ///
    /// Anything the interop metadata does not name comes back Unknown rather than being
    /// folded into a neighbour. Windows documents kinds this metadata has no name for, and
    /// an audit tool that reported two different conditions as the same one would be
    /// producing a false equality - the quiet kind of wrong this project spends its rules on.
    /// Measured on 2026-08-01 against the machine it was written on: how many entries land
    /// here is in 05-PRZYPADKI-BRZEGOWE.
    /// </summary>
    internal static TriggerKind Trigger(SERVICE_TRIGGER_TYPE type) => type switch
    {
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_DEVICE_INTERFACE_ARRIVAL => TriggerKind.DeviceArrival,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_IP_ADDRESS_AVAILABILITY => TriggerKind.IpAddress,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_DOMAIN_JOIN => TriggerKind.DomainJoin,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_FIREWALL_PORT_EVENT => TriggerKind.FirewallPort,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_GROUP_POLICY => TriggerKind.GroupPolicy,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_NETWORK_ENDPOINT => TriggerKind.NetworkEndpoint,
        SERVICE_TRIGGER_TYPE.SERVICE_TRIGGER_TYPE_CUSTOM => TriggerKind.Custom,

        // Value seven, which this interop metadata does not name. Identified from the
        // machine rather than from memory: sc qtriggerinfo calls every trigger that landed
        // here "CUSTOM SYSTEM STATE CHANGE EVENT", and mapping it took the count of kinds
        // we could not name from 89 to 1 on a machine with 810 entries.
        (SERVICE_TRIGGER_TYPE)7 => TriggerKind.CustomSystemStateChange,

        // Value thirty, the one that was left. sc.exe cannot name it either - it prints the
        // action and no type line at all - but winsvc.h of the Windows SDK 10.0.28000.0 does,
        // as SERVICE_TRIGGER_TYPE_AGGREGATE, on the line after SERVICE_TRIGGER_TYPE_CUSTOM.
        // Measured on 2026-10-28: CDPSvc's one trigger, and after it no kind on that machine
        // comes back Unknown.
        (SERVICE_TRIGGER_TYPE)30 => TriggerKind.Aggregate,

        _ => TriggerKind.Unknown
    };

    internal static TriggerAction TriggerAction(SERVICE_TRIGGER_ACTION action) => action switch
    {
        SERVICE_TRIGGER_ACTION.SERVICE_TRIGGER_ACTION_SERVICE_START => Core.TriggerAction.Start,
        SERVICE_TRIGGER_ACTION.SERVICE_TRIGGER_ACTION_SERVICE_STOP => Core.TriggerAction.Stop,
        _ => Core.TriggerAction.Unknown
    };

    /// <summary>
    /// What an entry is technically, from the bits the enumeration carries.
    ///
    /// <b>Moved here from WindowsScmCatalog on 2026-08-03 because the size ratchet said so, and
    /// it belonged here anyway</b> - this file exists to turn the manager's vocabulary into ours,
    /// and three of the four mappings were living beside the calls instead. One of them was a
    /// method whose whole body was a call to this file.
    ///
    /// The order matters. A per-user service carries extra bits on top of its Win32 kind, so the
    /// driver kinds are asked about first and the shared kind before the own-process one.
    /// </summary>
    internal static EntryType EntryType(ENUM_SERVICE_TYPE type)
    {
        if (type.HasFlag(ENUM_SERVICE_TYPE.SERVICE_KERNEL_DRIVER))
        {
            return Core.EntryType.KernelDriver;
        }

        if (type.HasFlag(ENUM_SERVICE_TYPE.SERVICE_FILE_SYSTEM_DRIVER))
        {
            return Core.EntryType.FileSystemDriver;
        }

        if (type.HasFlag(ENUM_SERVICE_TYPE.SERVICE_WIN32_SHARE_PROCESS))
        {
            return Core.EntryType.SharedProcess;
        }

        return type.HasFlag(ENUM_SERVICE_TYPE.SERVICE_WIN32_OWN_PROCESS)
            ? Core.EntryType.OwnProcess
            : Core.EntryType.Unknown;
    }

    /// <summary>
    /// The bit that marks a per-user template, and the one that marks a session's instance.
    ///
    /// <b>Cast rather than named, and the metadata is the reason.</b> ENUM_SERVICE_TYPE names
    /// only the composites - SERVICE_USER_OWN_PROCESS is 0x50, which is this bit plus the
    /// own-process one, and SERVICE_USER_SHARE_PROCESS is 0x60. Neither bare bit has a name to
    /// use, so asking HasFlag with a composite would answer a different question: 0x60 does not
    /// have flag 0x50, and a template sharing a process would come back as not per-user at all.
    /// WindowsScmCatalog casts 0x80 for the same reason when it builds the enumeration mask.
    /// </summary>
    private const ENUM_SERVICE_TYPE PerUserTemplate = (ENUM_SERVICE_TYPE)0x40;
    private const ENUM_SERVICE_TYPE PerUserInstance = (ENUM_SERVICE_TYPE)0x80;

    /// <summary>
    /// Which side of the per-user family this entry is on, from the bits the enumeration
    /// already carries. Costs nothing beyond the test - no extra call, no handle.
    ///
    /// <b>The order is not a preference and swapping it is silently wrong.</b> An instance
    /// carries the template bit as well: measured on a real machine 2026-08-25, every one of
    /// the 23 instances reads 0xe0, which is 0x80 plus 0x40 plus the share-process 0x20. Asking
    /// about the template bit first would therefore call every instance a template, and the
    /// count of each would still look plausible - 46 entries, none missing, all mislabelled on
    /// one side. This is the same trap EntryType above avoids by asking about drivers first.
    /// </summary>
    internal static PerUserRole PerUserRole(ENUM_SERVICE_TYPE type)
    {
        if ((type & PerUserInstance) == PerUserInstance)
        {
            return Core.PerUserRole.Instance;
        }

        return (type & PerUserTemplate) == PerUserTemplate
            ? Core.PerUserRole.Template
            : Core.PerUserRole.None;
    }

    /// <summary>
    /// Whether the manager counts this entry among its drivers although <see cref="EntryType"/>
    /// has no kind for it - a file system recognizer, 0x8, which the SDK's SERVICE_DRIVER mask
    /// lists beside the kernel and file system kinds.
    ///
    /// <b>A separate answer rather than a fifth driver kind, by the owner's decision of
    /// 2026-10-05</b> (stability report R-7). A new value of <see cref="Core.EntryType"/> would
    /// reach the JSON, the query language and the snapshot for an entry no measured machine has:
    /// the owner's carries Fs_Rec in the registry with type 0x8, and the manager answers 1060 for
    /// it. What the bit has to change is what the reading does - the default file under
    /// System32\drivers, and no question about a delayed start - and that needs no new name.
    ///
    /// The adapter bit, 0x4, is not here on purpose: SERVICE_DRIVER leaves it out.
    /// </summary>
    internal static bool IsRecognizerDriver(ENUM_SERVICE_TYPE type) =>
        type.HasFlag(ENUM_SERVICE_TYPE.SERVICE_RECOGNIZER_DRIVER);

    /// <summary>
    /// How hard the system takes a failure to start during boot.
    ///
    /// Anything the metadata does not name comes back Unknown rather than being folded into
    /// the nearest neighbour, the same rule the trigger kinds follow. Guessing here would be
    /// a claim about how a machine boots.
    /// </summary>
    internal static ErrorControl ErrorControl(SERVICE_ERROR type) => type switch
    {
        SERVICE_ERROR.SERVICE_ERROR_IGNORE => Core.ErrorControl.Ignore,
        SERVICE_ERROR.SERVICE_ERROR_NORMAL => Core.ErrorControl.Normal,
        SERVICE_ERROR.SERVICE_ERROR_SEVERE => Core.ErrorControl.Severe,
        SERVICE_ERROR.SERVICE_ERROR_CRITICAL => Core.ErrorControl.Critical,
        _ => Core.ErrorControl.Unknown
    };

    internal static StartType StartType(SERVICE_START_TYPE type) => type switch
    {
        SERVICE_START_TYPE.SERVICE_BOOT_START => Core.StartType.Boot,
        SERVICE_START_TYPE.SERVICE_SYSTEM_START => Core.StartType.System,
        SERVICE_START_TYPE.SERVICE_AUTO_START => Core.StartType.Automatic,
        SERVICE_START_TYPE.SERVICE_DEMAND_START => Core.StartType.Manual,
        SERVICE_START_TYPE.SERVICE_DISABLED => Core.StartType.Disabled,
        _ => Core.StartType.Unknown
    };

    internal static EntryStatus Status(SERVICE_STATUS_CURRENT_STATE state) => state switch
    {
        SERVICE_STATUS_CURRENT_STATE.SERVICE_STOPPED => EntryStatus.Stopped,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_START_PENDING => EntryStatus.StartPending,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_STOP_PENDING => EntryStatus.StopPending,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_RUNNING => EntryStatus.Running,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_CONTINUE_PENDING => EntryStatus.ContinuePending,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_PAUSE_PENDING => EntryStatus.PausePending,
        SERVICE_STATUS_CURRENT_STATE.SERVICE_PAUSED => EntryStatus.Paused,
        _ => EntryStatus.Unknown
    };
}
