using Bws.Core.Snapshots;

namespace Bws.Core.Sentences;

/// <summary>
/// One trigger in words, put together once for the window and the command line: the kind and the action, the subtype, and
/// the data (backlog 625, 2026-10-27). The words are each interface's own (<see cref="Sentence"/>), and how a trigger is
/// laid out over several lines is too.
///
/// <b>Every piece from outside goes through <see cref="Printable"/> here</b>: a kind, a subtype or a value out of a
/// snapshot file is whatever the file says. The command line escapes everything it prints as well, and doing it twice
/// changes nothing, because what <see cref="Printable"/> writes in place of a character is itself printable.
/// </summary>
/// <param name="said">How the interface says a sentence, out of its own language file.</param>
public sealed class TriggerPhrases(Func<Sentence, string> said)
{
    /// <summary>
    /// The word for a kind. <b>The last one is not named after its member</b>: "custom system state change" is the name
    /// of a Win32 constant, and "System state" is what it means to somebody reading a list.
    /// </summary>
    public string Of(TriggerKind kind) => kind switch
    {
        TriggerKind.DeviceArrival => Say("cell.trigger.deviceArrival"),
        TriggerKind.IpAddress => Say("cell.trigger.ipAddress"),
        TriggerKind.DomainJoin => Say("cell.trigger.domainJoin"),
        TriggerKind.FirewallPort => Say("cell.trigger.firewallPort"),
        TriggerKind.GroupPolicy => Say("cell.trigger.groupPolicy"),
        TriggerKind.NetworkEndpoint => Say("cell.trigger.networkEndpoint"),
        TriggerKind.Custom => Say("cell.trigger.custom"),
        TriggerKind.Aggregate => Say("cell.trigger.aggregate"),
        TriggerKind.CustomSystemStateChange => Say("cell.trigger.systemState"),
        _ => Say("cell.unknown")
    };

    /// <summary>
    /// One trigger on one line, for a comparison - the data items on that line as <see cref="TriggerParts.OneLine"/>
    /// joins them.
    /// </summary>
    public string Line(TriggerDocument trigger)
    {
        var items = Items(trigger).ToList();

        return items.Count == 0 ? Head(trigger) : Say("trigger.withData", Head(trigger), TriggerParts.OneLine(items));
    }

    /// <summary>
    /// The kind and the action, and the subtype after them. No subtype at all for a trigger out of a file older than
    /// schema seven.
    /// </summary>
    public string Head(TriggerDocument trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return trigger.Subtype is null
            ? KindAndAction(trigger)
            : Say("trigger.withSubtype", KindAndAction(trigger), Subtype(trigger));
    }

    /// <summary>
    /// The kind and the action. <b>The action keeps the name of its value</b> while the kind gets a word: it has three,
    /// Unknown, Start and Stop, so the name and the word for a person are the same (measured 2026-09-01).
    /// </summary>
    public string KindAndAction(TriggerDocument trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return Say("trigger.head", Kind(trigger.Kind), Printable.Of(trigger.Action ?? string.Empty));
    }

    /// <summary>The subtype in words for the ten the documentation names, and as the GUID otherwise.</summary>
    public string Subtype(TriggerDocument trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return TriggerParts.Subtype(trigger) is { } name ? Named(name) : Printable.Of(trigger.Subtype ?? string.Empty);
    }

    /// <summary>
    /// Each data item as one piece of text, the type's word around its values. <b>One item, one text</b>, because the
    /// items are what the documentation counts: a device trigger fires on ANY of its hardware IDs, each an item, while a
    /// firewall trigger's one item holds four values that must ALL match.
    /// </summary>
    public IEnumerable<string> Items(TriggerDocument trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return (trigger.Data ?? []).Select(Item);
    }

    private string Item(TriggerDataDocument item)
    {
        var values = Printable.Of(TriggerParts.Values(item));

        return TriggerParts.TypeOf(item) switch
        {
            TriggerDataType.Level => Say("trigger.level", values),
            TriggerDataType.KeywordAny => Say("trigger.keywordAny", values),
            TriggerDataType.KeywordAll => Say("trigger.keywordAll", values),
            TriggerDataType.Unknown => Say("trigger.unknownType", values),
            _ => values
        };
    }

    /// <summary>
    /// A kind as a document names it, in words - and a name this build does not know left as it is, since a file written
    /// by a later build may hold one, and "unknown" would claim less than the file says.
    /// </summary>
    private string Kind(string? kind) =>
        kind is null ? Say("cell.unknown")
        : Enum.GetNames<TriggerKind>().Contains(kind, StringComparer.Ordinal) ? Of(Enum.Parse<TriggerKind>(kind))
        : Printable.Of(kind);

    private string Named(TriggerSubtypeName name) => name switch
    {
        TriggerSubtypeName.RpcInterface => Say("trigger.subtype.rpcInterface"),
        TriggerSubtypeName.NamedPipe => Say("trigger.subtype.namedPipe"),
        TriggerSubtypeName.JoinedDomain => Say("trigger.subtype.joinedDomain"),
        TriggerSubtypeName.LeftDomain => Say("trigger.subtype.leftDomain"),
        TriggerSubtypeName.PortOpened => Say("trigger.subtype.portOpened"),
        TriggerSubtypeName.PortClosed => Say("trigger.subtype.portClosed"),
        TriggerSubtypeName.MachinePolicy => Say("trigger.subtype.machinePolicy"),
        TriggerSubtypeName.UserPolicy => Say("trigger.subtype.userPolicy"),
        TriggerSubtypeName.FirstAddressArrived => Say("trigger.subtype.firstAddressArrived"),
        TriggerSubtypeName.LastAddressRemoved => Say("trigger.subtype.lastAddressRemoved"),
        _ => name.ToString()
    };

    private string Say(string name, params object[] facts) => said(new Sentence(name, facts));
}
