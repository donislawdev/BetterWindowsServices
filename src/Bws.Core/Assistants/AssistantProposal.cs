using System.Buffers.Text;
using System.Text.Json;
using Bws.Core.Planning;

namespace Bws.Core.Assistants;

/// <summary>
/// A change an assistant asks for, on its way from <c>bws mcp</c> to the window, where a person decides about it.
///
/// <para>
/// <b>It carries what was asked and never a plan.</b> The window works the plan out again from its own reading, so what
/// the person sees is what Windows says at that moment, and a changed argument can only make the window show another
/// question.
/// </para>
/// <para>
/// <b>Read as hostile.</b> Any program of this person can start the window with any argument. The length is limited,
/// every name has to be a known one spelled exactly, every part has to belong to the action, and one thing that does
/// not hold refuses the whole. None of that makes it trusted: it opens a question and does nothing.
/// </para>
/// </summary>
/// <param name="Action">What is asked.</param>
/// <param name="Id">Names the one event by which the window says that the plan is on the screen.</param>
public sealed partial record AssistantProposal(BulkAction Action, string Id)
{
    /// <summary>The argument of the window that carries one.</summary>
    public const string Argument = "--proposed";

    /// <summary>The longest one written and read. A command line of Windows holds 32767 characters and other things need room in it.</summary>
    public const int LongestArgument = 8192;

    /// <summary>The most services one proposal names. A person cannot look through more in one sheet and mean it.</summary>
    public const int MostServices = 50;

    /// <summary>
    /// The mutex the window holds for as long as a proposed plan is open in it, so that one proposal waits at a time
    /// and nobody is buried under them. Of this session of Windows only.
    /// </summary>
    public const string Waiting = @"Local\BetterWindowsServices.Proposal";

    /// <summary>The longest name of a service or an account in one. Windows takes no longer name for a service.</summary>
    public const int LongestName = 256;

    private const int Version = 1;
    private const int IdLength = 32;
    private const long Never = -1;

    /// <summary>The event the window sets once the plan is on the screen.</summary>
    public string OnScreen => Waiting + "." + Id;

    public static AssistantProposal Of(BulkAction action) => new(action, Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Whether an action takes one service at a time: ending a process is confirmed by typing its name, and a password
    /// belongs to one account.
    /// </summary>
    public static bool TakesOne(ActionKind kind) =>
        kind is ActionKind.ForceStop or ActionKind.ForceRestart or ActionKind.SetAccount;

    /// <summary>
    /// Whether every part of an ask belongs to its action, the action has the parts it cannot do without, and a person
    /// sees all of every text in it: they approve what is on the screen, so nothing may stand there that is not shown.
    /// </summary>
    public static bool Fits(BulkAction action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return action.ServiceNames.Count is > 0 and <= MostServices
            && (action.ServiceNames.Count == 1 || !TakesOne(action.Kind))
            && action.ServiceNames.All(IsName)
            && FitsRecovery(action.Recovery?.To.List)
            && FitsAccount(action.Account)
            && (action.Kind == ActionKind.SetStartType) == (action.To is not null)
            && (action.Kind == ActionKind.SetRecovery) == (action.Recovery is not null)
            && (action.Kind == ActionKind.SetAccount) == (action.Account is not null)
            && (!action.AlsoStop || action.To == StartSetting.Disabled)
            && (!action.IncludeDependents || TakesDependents(action));
    }

    private static bool FitsRecovery(RecoveryList? list) =>
        list is null || (Printable.ShowsAllOf(list.Command ?? string.Empty) && Printable.ShowsAllOf(list.RebootMessage ?? string.Empty));

    private static bool FitsAccount(AccountChange? account) =>
        account is null || (IsName(account.Account) && (account.RemoveLogonRightFrom is null || IsName(account.RemoveLogonRightFrom)));

    private static bool TakesDependents(BulkAction action) => action.Kind
        is ActionKind.Stop or ActionKind.Restart or ActionKind.ForceStop or ActionKind.ForceRestart
        || action.Account is { Restart: true };

    /// <summary>The argument, or null when it would be too long.</summary>
    public string? Encode()
    {
        var wire = new Wire
        {
            V = Version,
            Id = Id,
            Do = Action.Kind.ToString(),
            Names = [.. Action.ServiceNames],
            Deps = Action.IncludeDependents,
            To = Action.To?.ToString(),
            Stop = Action.AlsoStop,
            Recovery = Action.Recovery is { } recovery ? Written(recovery) : null,
            Account = Action.Account is { } account
                ? new WireAccount { Name = account.Account, Restart = account.Restart, Remove = account.RemoveLogonRightFrom }
                : null
        };

        return Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(wire)) is { Length: <= LongestArgument } text ? text : null;
    }

    /// <summary>The proposal among the arguments of the window, and whether there was one that could not be read.</summary>
    public static (AssistantProposal? Proposed, bool Refused) Read(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        for (var at = 0; at < arguments.Count; at++)
        {
            if (string.Equals(arguments[at], Argument, StringComparison.Ordinal))
            {
                var read = at + 1 < arguments.Count ? Parse(arguments[at + 1]) : null;

                return (read, read is null);
            }
        }

        return (null, false);
    }

    /// <summary>One argument, or null when anything about it does not hold.</summary>
    public static AssistantProposal? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length is 0 or > LongestArgument || !Base64Url.IsValid(text))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Wire>(Base64Url.DecodeFromChars(text), Strict) is { } wire ? Checked(wire) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
