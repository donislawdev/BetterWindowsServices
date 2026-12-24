using System.Text.Json;
using Bws.Core.Planning;

namespace Bws.Core.Assistants;

/// <summary>The written form of a proposal, and the check of every part of it on the way in.</summary>
public sealed partial record AssistantProposal
{
    private static AssistantProposal? Checked(Wire wire)
    {
        if (wire.V != Version
            || wire.Id is not { Length: IdLength } id
            || !id.All(char.IsAsciiHexDigitLower)
            || !Named(wire.Do, out ActionKind kind)
            || wire.Names is not { } names)
        {
            return null;
        }

        StartSetting? to = null;

        if (wire.To is not null)
        {
            if (!Named(wire.To, out StartSetting setting))
            {
                return null;
            }

            to = setting;
        }

        var recovery = wire.Recovery is { } written ? Read(written) : null;
        var account = wire.Account is { } asked ? Read(asked) : null;

        if ((recovery is null) != (wire.Recovery is null) || (account is null) != (wire.Account is null))
        {
            return null;
        }

        var action = new BulkAction(kind, names, wire.Deps, to, wire.Stop, recovery, account);

        return Fits(action) ? new AssistantProposal(action, id) : null;
    }

    private static WireRecovery Written(RecoveryChange change) => new()
    {
        Parts = [.. change.Named().Select(part => part.ToString())],
        Items = [.. change.To.List.Items.Select(item => new WireItem { Do = item.Action.ToString(), Ms = (long)item.Delay.TotalMilliseconds })],
        Reset = change.To.List.ResetPeriod == Timeout.InfiniteTimeSpan ? Never : (long)change.To.List.ResetPeriod.TotalSeconds,
        Command = change.To.List.Command,
        Message = change.To.List.RebootMessage,
        Errors = change.To.OnNonCrashFailures
    };

    private static RecoveryChange? Read(WireRecovery wire)
    {
        if (wire.Parts is not { Length: > 0 } written || wire.Items is not { } items || wire.Reset is < Never or >= uint.MaxValue)
        {
            return null;
        }

        var parts = RecoveryParts.None;

        foreach (var name in written)
        {
            if (!Named(name, out RecoveryParts part) || part == RecoveryParts.None)
            {
                return null;
            }

            parts |= part;
        }

        var list = new List<RecoveryItem>();

        foreach (var item in items)
        {
            if (item is null || !Named(item.Do, out RecoveryAction action) || item.Ms is < 0 or > uint.MaxValue)
            {
                return null;
            }

            list.Add(new RecoveryItem(action, TimeSpan.FromMilliseconds(item.Ms)));
        }

        return new RecoveryChange(parts, new RecoverySettings(
            new RecoveryList(list, wire.Reset == Never ? Timeout.InfiniteTimeSpan : TimeSpan.FromSeconds(wire.Reset))
            {
                Command = wire.Command,
                RebootMessage = wire.Message
            },
            wire.Errors));
    }

    private static AccountChange? Read(WireAccount wire) =>
        wire.Name is { } name ? new AccountChange(name, wire.Restart, wire.Remove) : null;

    private static bool IsName(string? name) => name is { Length: > 0 and <= LongestName } && Printable.ShowsAllOf(name);

    /// <summary>A member of an enumeration spelled exactly as it is written, and not as a number.</summary>
    private static bool Named<T>(string? text, out T value) where T : struct, Enum
    {
        value = default;

        return text is not null
            && Enum.TryParse(text, ignoreCase: false, out value)
            && Enum.IsDefined(value)
            && string.Equals(value.ToString(), text, StringComparison.Ordinal);
    }

    private static readonly JsonSerializerOptions Strict = new()
    {
        MaxDepth = 5,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    private sealed class Wire
    {
        public int V { get; init; }
        public string? Id { get; init; }
        public string? Do { get; init; }
        public string[]? Names { get; init; }
        public bool Deps { get; init; }
        public string? To { get; init; }
        public bool Stop { get; init; }
        public WireRecovery? Recovery { get; init; }
        public WireAccount? Account { get; init; }
    }

    private sealed class WireRecovery
    {
        public string[]? Parts { get; init; }
        public WireItem?[]? Items { get; init; }
        public long Reset { get; init; }
        public string? Command { get; init; }
        public string? Message { get; init; }
        public bool Errors { get; init; }
    }

    private sealed class WireItem
    {
        public string? Do { get; init; }
        public long Ms { get; init; }
    }

    private sealed class WireAccount
    {
        public string? Name { get; init; }
        public bool Restart { get; init; }
        public string? Remove { get; init; }
    }
}
