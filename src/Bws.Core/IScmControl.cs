using Bws.Core.Planning;

namespace Bws.Core;

/// <summary>
/// Where an entry is, and whether it is still on its way somewhere.
///
/// The last two members are the entry's own account of itself and they are the reason
/// waiting is not a fixed sleep. Win32 documents the promise a service makes: before
/// <see cref="WaitHint"/> elapses it will either raise <see cref="CheckPoint"/> or change
/// state, and if it does neither, whoever asked may take it as gone wrong. So the entry
/// sets its own deadline, and a service that legitimately needs half a minute is not
/// reported as stuck by a tool that decided ten seconds was enough.
/// </summary>
/// <param name="ProcessId">
/// The process behind the entry, or zero when there is none - raw, exactly as the manager
/// reported it, the same way <paramref name="CheckPoint"/> is. It comes out of the same
/// structure as everything else here and costs nothing to carry.
///
/// <b>Here so that a step which gave up can name what it gave up on.</b> "Still stopping" and
/// "still stopping, process 4812" are the same fact with and without somewhere to go next.
/// Zero becomes an absence one layer up, where the four read states live.
/// </param>
/// <param name="ExitCode">
/// The Windows error number the service gave when it last stopped or failed to start, zero when it
/// gave none - <c>dwWin32ExitCode</c>, raw, from the same structure as everything else here.
///
/// <b>Here since 2026-09-30 so that a start which fell over can say why</b> (stability report W-7).
/// Before that a service that died while starting sat in Stopped with no wait hint, and the step
/// watched it for the whole limit and reported that it ran out of time - a sentence about waiting,
/// over a service that had already told the manager exactly what went wrong.
/// </param>
/// <param name="ServiceExitCode">
/// The service's own number, meaningful only when <paramref name="ExitCode"/> is 1066 - Windows'
/// "the service has returned a service-specific error code". Not a Windows error number, so it is
/// never mixed with one.
/// </param>
public readonly record struct ServiceProgress(
    EntryStatus Status, uint CheckPoint, TimeSpan WaitHint, uint ProcessId, uint ExitCode = 0, uint ServiceExitCode = 0);

/// <summary>
/// What the manager said. Facts only - the wording belongs to the layer above, same as
/// with a plan warning.
/// </summary>
/// <param name="Worked">Whether the manager did what was asked of it.</param>
/// <param name="ErrorCode">
/// The manager's own number for the refusal, or zero. Kept alongside the message because
/// the number is what a script keys on, and because the error decoder the specification
/// promises reads numbers rather than prose.
/// </param>
/// <param name="Error">The system's own words for that number, in the system language.</param>
/// <param name="Progress">Filled in by a read, never by a request.</param>
public sealed record ControlAnswer(bool Worked, int ErrorCode, string? Error, ServiceProgress? Progress)
{
    public static ControlAnswer Done() => new(true, 0, null, null);

    public static ControlAnswer At(ServiceProgress progress) => new(true, 0, null, progress);

    public static ControlAnswer Refused(int errorCode, string error) => new(false, errorCode, error, null);
}

/// <summary>
/// The half of the service control manager that changes things.
///
/// Separate from <see cref="IScmCatalog"/> rather than added to it, for two reasons that
/// are not tidiness. Reading and writing need different rights on a service, so a machine
/// where one works and the other does not is ordinary rather than odd. And the read-only
/// mode the specification promises in section F is then a matter of not holding one of
/// these at all, which is a far stronger promise than a flag inside a class that can also
/// write.
///
/// Deliberately primitive. Asking is one call, arriving is another, and the waiting in
/// between - which is where the interesting mistakes live - is worked out above this seam
/// where a test can drive it without a machine to break.
/// </summary>
public interface IScmControl
{
    /// <summary>
    /// Ask the manager to take an entry somewhere.
    ///
    /// Returns when the manager has taken the request, not when the entry has arrived.
    /// Taking it is not instant either: Win32 documents that the manager handles control
    /// codes one at a time and that this blocks for half a minute if another service is
    /// busy with one, failing with ERROR_SERVICE_REQUEST_TIMEOUT if it stays busy. So this
    /// call can sit for a while on its own, before any waiting the caller does.
    /// </summary>
    ControlAnswer Request(string serviceName, StepOperation operation);

    /// <summary>
    /// Write an entry's startup setting - what the manager does with it at boot, and whether late.
    ///
    /// <b>The first thing on this interface that changes CONFIGURATION rather than asking the
    /// manager to move something</b>, and the difference is the whole reason it is a second method
    /// rather than a third value passed to the first. A request is taken now and arrives later, so
    /// the caller waits and watches. This is done when it returns: there is nothing to watch for, no
    /// wait hint, and nothing to poll.
    ///
    /// <b>Two writes since 2026-09-24, the start type and the late start flag, and it answers for
    /// both.</b> It works only if both did. Where the second is refused after the first landed, the
    /// answer says which half is on the machine - the writer orders the two so that such a half can
    /// only ever differ from the setting in a flag that does nothing on that entry at that moment.
    /// </summary>
    ControlAnswer Configure(string serviceName, StartSetting wanted);

    /// <summary>
    /// Write the parts of an entry's recovery a change names, and leave every other part as it is.
    ///
    /// <b>Done when it returns, like <see cref="Configure"/>, and up to two writes like it</b>: the list, its
    /// period, the program and the message are one call, the flag another, so the answer says which half is on
    /// the machine when the second is refused after the first landed. Backlog 555 part (a2), 2026-11-24.
    ///
    /// <b>The two rights Windows asks of a list beyond the right to change configuration are asked only when
    /// the list needs them</b>: to start the service, when an item restarts it, and the privilege to shut the
    /// system down, turned on for the write and off again, when an item restarts the computer - Microsoft's page
    /// on <c>SERVICE_FAILURE_ACTIONSW</c>, and measured on the throwaway machine that day.
    /// </summary>
    ControlAnswer ConfigureRecovery(string serviceName, RecoveryChange change);

    /// <summary>
    /// The whole recovery of one entry now, flag included - asked by a run just before it writes recovery, so a
    /// list somebody changed after the preview is refused rather than written over. A reading rather than an
    /// exception on failure, for the reason <see cref="ReadStatuses"/> gives.
    /// </summary>
    Reading<RecoverySettings> ReadRecovery(string serviceName);

    /// <summary>
    /// End a process, without asking anything whether it minds.
    ///
    /// <b>THE ONLY METHOD ON THIS INTERFACE THAT DOES NOT TOUCH THE SERVICE CONTROL MANAGER, and it
    /// lives here anyway on purpose.</b> The read-only mode section F promises is the absence of
    /// this interface - one thing not to hold. Putting the one call that can end a process behind a
    /// second interface would make that promise a pair of things to remember, and a promise you
    /// have to remember twice is one somebody eventually keeps once.
    ///
    /// <b>It takes a process rather than a service, which is the narrowest surface that can do the
    /// job.</b> Deciding WHICH process belongs to an entry is a reading, and readings are worked
    /// out above this seam where a test can drive them - the same line every other method here
    /// draws. Checking that the number still means what the plan said is the caller's job for the
    /// same reason.
    ///
    /// <b>Returning does not mean the process is gone.</b> Win32 documents the call as
    /// asynchronous: it starts the ending and comes back, and a process with pending driver work
    /// cannot exit until that work is finished or cancelled. So this answers whether the request
    /// was accepted, and where the entry ended up is a separate question asked afterwards - the
    /// same shape as <see cref="Request"/>.
    ///
    /// <b>Access denied means two different things and only a reading tells them apart.</b> A
    /// process that has already gone refuses to be opened for this - Win32 documents error 5 for a
    /// terminate on a process that has ended - and so does a live process whose own access control
    /// list says no. Asking the entry where it is afterwards answers which happened.
    ///
    /// <b>WHAT IT DOES NOT MEAN IS "PROTECTED", AND THAT IS EXACTLY WHAT THIS PARAGRAPH SAID
    /// UNTIL SOMEBODY MEASURED IT.</b> Windows publishes the rights it withholds from a protected
    /// process and PROCESS_TERMINATE is not among them, so protection on its own never refuses
    /// this. Counted on two machines on 2026-09-08: seven protected service processes here and
    /// three refusals, four there and two - and one program answering opposite ways on the two
    /// machines at the same protection level. A protection level is a reason to show a person
    /// beside a refusal, never the refusal itself.
    /// </summary>
    /// <param name="processId">The process to end.</param>
    /// <param name="createdAt">
    /// When that process started, as read while the plan was built, or nothing when nobody read it.
    ///
    /// <b>THIS IS WHAT CLOSES THE WINDOW THE PARAGRAPH ABOVE USED TO SAY COULD NOT BE CLOSED, AND
    /// IT CLOSES IT BY SHARING A HANDLE RATHER THAN BY CHECKING FASTER.</b> The caller reads the
    /// process number again immediately before asking for this, and a gap remains between that
    /// reading and this call - Windows hands numbers out again, so the number can belong to
    /// something else by the time it arrives. Given the creation time, this implementation opens
    /// ONE handle, checks the identity through it, and ends the process through the same one.
    /// Nothing can slip in between, because a process number is not reused while a handle to it is
    /// open.
    ///
    /// <b>Nothing when nobody read it, and that is a state rather than an oversight.</b> A plan
    /// built without anything to ask carries no creation time, and this then behaves exactly as it
    /// did before the pair existed: the number is all there is, and the number is what it uses.
    /// What it does not do is claim to have checked.
    ///
    /// <b>An identity that cannot be confirmed is a refusal, not a shrug.</b> If the time is given
    /// and cannot be read back, the process is not ended. That is the only safe answer for the one
    /// operation in this product that cannot be undone - and it costs nothing measurable: over 186
    /// processes on two machines on 2026-09-08, the right this needs was refused zero times and
    /// the call answered every time.
    /// </param>
    ControlAnswer Terminate(int processId, long? createdAt);

    /// <summary>Where the entry is now. The answer says whether it could be read at all.</summary>
    ControlAnswer Read(string serviceName);

    /// <summary>
    /// What every entry is doing and which process holds it, from one enumeration - asked by the step
    /// that ends a process, immediately before it does.
    ///
    /// <b>The same question <see cref="IScmCatalog.ReadStatuses"/> answers, on this side of the seam since
    /// 2026-09-30</b> (stability report W-6, package B2). The runner holds nothing else, and the check it
    /// feeds - who lives in the process NOW against who the plan said would die - is worked out above
    /// this line where a test can drive it. <b>A reading rather than an exception on failure</b>, because
    /// here a failure is not a broken listing: it is a step that refuses and ends nothing.
    /// </summary>
    Reading<IReadOnlyList<ScmStatus>> ReadStatuses();

    /// <summary>
    /// The entries that depend on this one, whatever they are doing, asked of the manager - the same
    /// question and the same answer as <see cref="IScmCatalog.ReadDependents"/>, for the same step.
    /// </summary>
    Reading<IReadOnlyList<string>> ReadDependents(string serviceName);

    /// <summary>
    /// The start type the manager holds for one entry now - asked by a run just before its first step, of
    /// every entry the plan will start back, since 2026-10-26 (logic report R03).
    ///
    /// <b>A reading rather than an exception on failure</b>, for the reason <see cref="ReadStatuses"/> gives,
    /// and here a refusal decides nothing at all: an unreadable start type is missing information, and the
    /// run goes on exactly as the builder would have.
    /// </summary>
    Reading<StartType> ReadStartType(string serviceName);

    /// <summary>
    /// Try an account's password with one network logon, and say what Windows answered - since 2026-11-30, backlog 555
    /// part (c). <b>On this side of the seam although it writes nothing</b>: a wrong password counts towards the
    /// account's lockout, so the read-only mode of section F must not be able to send one. What counts as a password
    /// that works is decided above this line, where a test can drive it.
    /// </summary>
    ControlAnswer CheckPassword(ServiceAccount account, AccountPassword password);

    /// <summary>
    /// Whether a SID holds the right to log on as a service directly, read just before the step that grants it or
    /// takes it back. A reading rather than an exception, for the reason <see cref="ReadStatuses"/> gives.
    /// </summary>
    Reading<bool> ReadLogonRight(string sid);

    /// <summary>Grant a SID the right to log on as a service. Windows answers success for a right already held (measured).</summary>
    ControlAnswer GrantLogonRight(string sid);

    /// <summary>
    /// Take the right to log on as a service back from a SID - that one right, by name. The form taking every right at
    /// once answered 1313 and took none on the throwaway machine (2026-11-25), so it is never used.
    /// </summary>
    ControlAnswer RemoveLogonRight(string sid);

    /// <summary>
    /// The services set to run as a SID now - the plan's own question (<see cref="IAccountReader.SetToRunAs"/>) asked
    /// once more by the step that takes the right back, of the machine as it is then.
    /// </summary>
    Reading<IReadOnlyList<string>> ReadSetToRunAs(string sid);

    /// <summary>
    /// The account and the interactive flag of one entry now - the plan's own reading
    /// (<see cref="IAccountReader.ReadLogon"/>) asked once more by the step that writes the account, so an account
    /// somebody changed after the preview is refused rather than written over, the way <see cref="ReadRecovery"/> is.
    /// </summary>
    Reading<EntryLogon> ReadLogon(string serviceName);

    /// <summary>
    /// Write the account an entry runs as, with the password its kind is written with, and take away the flag letting it
    /// interact with the desktop when the step says to. Done when it returns, like <see cref="Configure"/>.
    /// </summary>
    /// <param name="password">The password of an ordinary account, and nothing for every other kind.</param>
    ControlAnswer ConfigureAccount(string serviceName, AccountStep step, AccountPassword? password);
}
