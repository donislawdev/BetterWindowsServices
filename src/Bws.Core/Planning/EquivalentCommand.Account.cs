namespace Bws.Core.Planning;

/// <summary>
/// The account line - <c>bws account NAME ACCOUNT</c> and its switches - since 2026-11-30, backlog 555 part (c). A file of
/// its own because the class stood near the length ceiling, and the line is one subject: the account, then what rides on it.
/// </summary>
public static partial class EquivalentCommand
{
    /// <summary>
    /// Taking the right to log on as a service back from an account - the switch a way back carries when its run granted
    /// that right. The owner's decision of 2026-11-25, and the name was proposed with it.
    /// </summary>
    private const string RemoveLogonRight = "--remove-logon-right";

    /// <summary>
    /// The account line: the account after the name, quoted the way a name is, then the restart and the right. Never a
    /// password - the line asks for one when it runs, and that is the whole reason it can be printed at all.
    /// <c>--dependents</c> only beside <c>--restart</c>, the one place the command line takes it on this verb.
    /// </summary>
    private static string Account(string serviceName, AccountChange change, bool dependents, string[] waiting)
    {
        var switches = new List<string>();

        if (change.Restart)
        {
            switches.Add(Restart);

            if (dependents)
            {
                switches.Add(Dependents);
            }
        }

        if (change.RemoveLogonRightFrom is { } removing)
        {
            switches.Add(RemoveLogonRight);
            switches.Add(Typed(removing));
        }

        switches.AddRange(waiting);

        return Line(Verb(ActionKind.SetAccount), serviceName, [Typed(change.Account)], switches);
    }

    /// <summary>
    /// The line of an ask whose values are written by a renderer of their own - recovery since 2026-11-24, an account
    /// since 2026-11-30 - or nothing for every other kind. Unreachable without its values through For(BulkPlan), which
    /// filters on Renders, so a missing one throws here rather than naming nothing.
    /// </summary>
    private static string? Written(ServiceAction action, TimeSpan? ceiling) => action.Kind switch
    {
        ActionKind.SetRecovery => Recovery(action.ServiceName, action.Recovery
            ?? throw new ArgumentOutOfRangeException(nameof(action), action.Kind, NoWordsForThatRecovery)),
        ActionKind.SetAccount => Account(action.ServiceName, action.Account
            ?? throw new ArgumentOutOfRangeException(nameof(action), action.Kind, NoAccount), action.IncludeDependents, Waiting(action, ceiling)),
        _ => null
    };

    private const string NoAccount =
        "There is no command line for an account change without an account, or for one step of it on its own. What "
        + "somebody types is the ask - bws account NAME ACCOUNT - and the steps are what this tool makes of it.";
}
