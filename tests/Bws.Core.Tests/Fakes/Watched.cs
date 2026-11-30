using System.Globalization;
using Bws.Core.Planning;

namespace Bws.Core.Tests;

/// <summary>One write the runner sent, and the step being run when it did.</summary>
internal readonly record struct Write(int Position, StepOperation Operation, string What);

/// <summary>
/// The double, with every write recorded against the step being run. Reads pass through unrecorded:
/// rule 5 is about what changes the machine, and the runner reads on purpose before and after acting.
/// </summary>
internal sealed class Watched(IScmControl inner) : IScmControl
{
    internal int Position { get; set; }

    internal HashSet<int> Attempted { get; } = [];

    internal List<Write> Writes { get; } = [];

    public ControlAnswer Request(string serviceName, StepOperation operation)
    {
        Writes.Add(new Write(Position, operation, serviceName));
        return inner.Request(serviceName, operation);
    }

    public ControlAnswer Configure(string serviceName, StartSetting wanted)
    {
        Writes.Add(new Write(Position, StepOperation.SetStartType, serviceName));
        return inner.Configure(serviceName, wanted);
    }

    public ControlAnswer ConfigureRecovery(string serviceName, RecoveryChange change)
    {
        Writes.Add(new Write(Position, StepOperation.SetRecovery, serviceName));
        return inner.ConfigureRecovery(serviceName, change);
    }

    public Reading<RecoverySettings> ReadRecovery(string serviceName) => inner.ReadRecovery(serviceName);

    public ControlAnswer Terminate(int processId, long? createdAt)
    {
        Writes.Add(new Write(Position, StepOperation.Terminate, processId.ToString(CultureInfo.InvariantCulture)));
        return inner.Terminate(processId, createdAt);
    }

    public ControlAnswer Read(string serviceName) => inner.Read(serviceName);

    public Reading<IReadOnlyList<ScmStatus>> ReadStatuses() => inner.ReadStatuses();

    public Reading<IReadOnlyList<string>> ReadDependents(string serviceName) => inner.ReadDependents(serviceName);

    public Reading<StartType> ReadStartType(string serviceName) => inner.ReadStartType(serviceName);

    /// <summary>A write for rule 5's purposes: a wrong password counts towards the account's lockout.</summary>
    public ControlAnswer CheckPassword(ServiceAccount account, AccountPassword password)
    {
        Writes.Add(new Write(Position, StepOperation.CheckPassword, account.Name));
        return inner.CheckPassword(account, password);
    }

    public Reading<bool> ReadLogonRight(string sid) => inner.ReadLogonRight(sid);

    public ControlAnswer GrantLogonRight(string sid)
    {
        Writes.Add(new Write(Position, StepOperation.GrantLogonRight, sid));
        return inner.GrantLogonRight(sid);
    }

    public ControlAnswer RemoveLogonRight(string sid)
    {
        Writes.Add(new Write(Position, StepOperation.RemoveLogonRight, sid));
        return inner.RemoveLogonRight(sid);
    }

    public Reading<IReadOnlyList<string>> ReadSetToRunAs(string sid) => inner.ReadSetToRunAs(sid);

    public Reading<EntryLogon> ReadLogon(string serviceName) => inner.ReadLogon(serviceName);

    public ControlAnswer ConfigureAccount(string serviceName, AccountStep step, AccountPassword? password)
    {
        Writes.Add(new Write(Position, StepOperation.SetAccount, serviceName));
        return inner.ConfigureAccount(serviceName, step, password);
    }
}
