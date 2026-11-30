namespace Bws.Core.Planning;

/*
 * WHAT A PLAN HAS TO SAY BEFORE IT RUNS, WHICH IS A DIFFERENT SUBJECT FROM WHAT A PLAN IS.
 *
 * Out of OperationPlan.cs on 2026-09-09 because the size ratchet said so, and the seam it
 * pointed at is a real one rather than a convenient cut. Everything left there answers "what
 * was asked for and what will happen". Everything here answers "what does somebody need to
 * know before letting it" - and that second question is the one that grows, because every
 * measurement of a real machine turns up another thing worth saying.
 *
 * The ratchet asked twice in one change, which is itself the argument: adding one warning kind
 * for a start type took the file past a ceiling set when it held nine of them.
 */

/// <summary>Kinds of thing worth saying before somebody presses the button.</summary>
public enum PlanWarningKind
{
    /// <summary>Stopping this takes others down with it, because it was asked to.</summary>
    Cascade,

    /// <summary>
    /// Others are running that need this one, and they were not included. The manager
    /// refuses a stop in that situation, so this plan will not get past its first step.
    /// </summary>
    DependentsInTheWay,

    /// <summary>The entry shares its process with others, so the process does not go away.</summary>
    SharedProcess,

    /// <summary>Automatic, so stopping it lasts until the next boot and no longer.</summary>
    ReturnsAfterReboot,

    /// <summary>
    /// The cascade could not be read in full. The plan below may therefore be shorter than
    /// what actually happens, which is the one thing a preview must never hide.
    /// </summary>
    CascadeUnreadable,

    /// <summary>Already in the state being asked for, so the step would do nothing.</summary>
    AlreadyThere,

    /// <summary>
    /// An entry in this plan does not accept a stop, so the manager will refuse the control
    /// instead of taking it.
    ///
    /// <b>The first warning here that predicts a specific refusal rather than describing a
    /// consequence</b>, and it is the reason the field behind it is read at all. Without it the
    /// plan looked identical whether a stop was going to work or was never going to be accepted,
    /// and the difference only showed up afterwards, as an error number.
    ///
    /// <b>A warning rather than a problem, deliberately.</b> Refusing to build the plan would
    /// decide for somebody who may have asked for a cascade in which this entry is one of
    /// several, and the manager - not us - is the authority on what it will accept by the time
    /// the step actually runs. The line this holds is the same one <c>CannotComeBack</c> draws:
    /// we say what we already read, and we do not predict the manager.
    ///
    /// <see cref="PlanWarning.Related"/> names every entry in the plan this is true of, in the
    /// order their steps happen, because the one in the way is often the cascade rather than the
    /// entry somebody named.
    /// </summary>
    DoesNotAcceptStop,

    /// <summary>
    /// Ending this process ends every other entry living in it, whether or not they stopped first.
    ///
    /// <b>Not the same sentence as <see cref="SharedProcess"/>, which it replaces on a forcing
    /// plan.</b> That one says the process does not go away and the neighbours keep running, which
    /// is true of an ordinary stop and the exact opposite of what happens here. Two warnings whose
    /// wording contradicts each other about the same machine would be worse than either.
    ///
    /// <b>The neighbours are also STEPS on such a plan</b>, asked to stop politely first, so this
    /// warning is about what happens to the ones that do not - which is the same thing either way.
    /// </summary>
    TerminationTakesWithIt,

    /// <summary>
    /// The entry is one the machine does not work without, and this plan takes it down now.
    ///
    /// <b>A warning rather than a refusal, on the owner's decision of 2026-09-06.</b> An
    /// administrator has the right to manage their own machine, which is the line `R2` of the
    /// specification already draws - we do not make it harder than the system's own tools do, and
    /// we do not pretend the problem is absent either.
    ///
    /// <b>RAISED ON THE ORDINARY PLAN AS WELL AS THE FORCING ONE SINCE 2026-09-09, AND UNTIL THAT
    /// DAY IT WAS RAISED ONLY BY <see cref="ForcedStop"/>.</b> So the sentence existed, the list of
    /// names existed, and `bws stop PlugPlay` said nothing about either - the guard was wired into
    /// the path somebody reaches last rather than the one they reach first. Found by an audit
    /// reading the plan of four entries off this list on 2026-09-09, not by a test: nothing was
    /// asserting the absence, because nothing knew it was an absence.
    ///
    /// <b>Where the wording had to change, and it is the glossary rather than taste.</b> The
    /// sentence read "Ending it stops the machine", and `docs/03` binds "ending" to terminating a
    /// process - the one operation nobody can refuse on the machine's behalf. An ordinary stop is
    /// not that, so a sentence reusing the word would have taught the reader that stop and
    /// terminate are one thing on the day they most need to be different.
    ///
    /// <b>What the wording has to carry is the glossary's distinction `P1`</b>: this is "you should
    /// not", which is a different sentence from "you cannot" and from "confirm that you mean it".
    /// <b>The window adds the third of those on its own</b> - see <c>Planned.AsksHeavily</c>, owner's
    /// decision of 2026-09-09 - and that is the window deciding how heavy a confirmation to ask
    /// for, not this warning changing what it says.
    /// </summary>
    CriticalService,

    /// <summary>
    /// The entry is one the machine does not work without, and this plan stops it starting.
    ///
    /// <b>ITS OWN KIND RATHER THAN A SECOND USE OF <see cref="CriticalService"/>, because the
    /// consequence lands at a different time and a sentence has to say which.</b> Stopping a
    /// critical entry takes the machine down while somebody is watching. Disabling one changes
    /// nothing today and takes the machine down at the next boot, possibly weeks later and
    /// probably in front of somebody else. One sentence covering both would have to drop the
    /// timing, which is the half that decides what an administrator does next.
    ///
    /// <b>Added 2026-09-09 on the owner's decision</b>, alongside wiring the kind above into the
    /// ordinary plan. The audit that found the first absence did not look for this one - the
    /// question "what else reaches these seven names" did.
    ///
    /// <b>The kind is a public contract and this is an addition to it</b>, not a change: a script
    /// keying on `criticalService` keeps working and simply never sees this value on a plan it was
    /// already reading. `docs/02` carries the shape.
    /// </summary>
    CriticalStartType,

    /// <summary>
    /// The entry is running and the plan sets it to Disabled - which stops nothing now.
    ///
    /// <b>Glossary pitfall P7 from the side <see cref="ReturnsAfterReboot"/> does not cover, and the
    /// half spec C4 calls critical.</b> Somebody who says "I disabled the spooler" may have stopped
    /// it or may have set it to disabled, and the two have opposite effects: this one leaves the
    /// process running until somebody stops it or the machine restarts. Before 2026-09-24 the plan
    /// said nothing, and the window would have finished with "the entry is where you asked"
    /// (UX-GUI-006).
    ///
    /// <b>It carries an offer rather than just a sentence</b> - the window puts "Also stop it" under
    /// it and the command line has --stop - and a plan that already stops the entry does not raise
    /// it. Only where the state was READ and is not stopped: an unreadable state is not "running".
    /// Added 2026-09-24, an addition to the public kinds rather than a change to any.
    /// </summary>
    KeepsRunning,

    /// <summary>
    /// The entry is stopped and the plan sets it to start at boot - which starts nothing now.
    ///
    /// <b>The mirror of <see cref="KeepsRunning"/>, and it is only a sentence.</b> The audit asked
    /// for the words and spec C4 asks for an offer only on the stopping side, so starting the entry
    /// as well is not proposed - that would be this tool adding an ask nobody specified. Only where
    /// the state was read as stopped. Added 2026-09-24.
    /// </summary>
    StartsAtNextBoot,

    /// <summary>
    /// The plan starts an entry read as Disabled and stopped - and the manager refuses to start a
    /// disabled entry.
    ///
    /// <b>A warning rather than a refusal, on the owner's decision of 2026-09-30</b> (stability report
    /// W-8), and the line is the one <see cref="DoesNotAcceptStop"/> holds: we say what we already
    /// read and the manager stays the authority on what it accepts. Refusing is kept for taking down
    /// something that could not be put back, which a start is not. Measured before the change on
    /// 2026-09-29: <c>bws start</c> on a disabled entry of this machine gave a plan of one step, no
    /// warning and exit code 0.
    /// </summary>
    DisabledCannotStart,

    /// <summary>
    /// The plan starts an entry read as Paused or pausing - and a start does not resume a paused
    /// service, so the manager refuses it.
    ///
    /// <b>The same line as <see cref="DisabledCannotStart"/>, added the same day</b> (stability report
    /// W-7), and checked against it before either was written: both say what was read and predict
    /// nothing the reading does not already say. Resuming is a write of its own that this tool does not
    /// have, so the sentence names the system's way to do it.
    /// </summary>
    PausedCannotStart,

    /// <summary>
    /// Ending this process makes the manager start these entries again - their recovery lists say
    /// "restart the service" somewhere. <see cref="PlanWarning.Related"/> names them, the entry first.
    ///
    /// <b>The warning a forced stop needed and never had, until 2026-09-30</b> (stability report W-3, the
    /// owner's decision of 2026-09-29). Measured on the throwaway machine before the change: with a restart
    /// at 3000 ms, <c>bws kill --force</c> reported the step succeeded, the run complete and exit code 0 -
    /// and three seconds later the service was running again. A warning rather than a refusal, because the
    /// administrator may want exactly that, and on the owner's machine 204 of 312 services carry this.
    /// </summary>
    RecoveryRestarts,

    /// <summary>
    /// Ending this process makes the manager run the program in one of these entries' recovery lists.
    /// Measured 2026-09-30: the program ran after an ending. The same decision as the one above.
    /// </summary>
    RecoveryRunsProgram,

    /// <summary>
    /// One of these entries has a recovery item of a type this tool has no name for - Microsoft documents
    /// four and <c>Schedule</c> carries a fifth. Said rather than guessed at, and never left out: the
    /// owner's decision of 2026-09-30.
    /// </summary>
    RecoveryUnnamed,

    /// <summary>
    /// A restart of an entry read as Stopped, planned as a start - there is nothing to stop, so all it
    /// does is start it.
    ///
    /// <b>The owner's decision of 2026-09-30</b> (stability report W-5), the answer <c>Restart-Service</c>
    /// gives as well. Said because the plan no longer shows the stop somebody expects of a restart, and a
    /// plan shorter than expected with no word about it reads as a plan that forgot something. Measured
    /// before the change: <c>bws restart AxInstSV --dry-run</c> on a stopped entry of this machine showed a
    /// stop and a start "put back" and said nothing about the entry not running.
    /// </summary>
    RestartOnlyStarts,

    /// <summary>
    /// The recovery list this plan writes restarts the COMPUTER on some failure.
    ///
    /// <b>Allowed and said, on the owner's decision of 2026-11-24</b> (backlog 555 part a2): without it the
    /// way back from a change on the seven entries of the owner's machine that already carry one could not be
    /// written. To write it this tool turns on the privilege to shut the system down for the one call and
    /// turns it off again - Windows refuses the write without it, with the same number as a refusal of access
    /// (measured on the throwaway machine that day).
    /// </summary>
    RestartsComputerOnFailure,

    /// <summary>
    /// After this plan a failure of the entry runs a program, and Windows runs it on the entry's own account
    /// - <see cref="PlanWarning.Related"/> names that account when it was read, and is empty when it was not.
    ///
    /// <b>Said because the account is usually LocalSystem</b>, and a program run after a failure is a known
    /// way to keep a foothold on a machine: Windows records no event when recovery changes (measured on the
    /// throwaway machine 2026-11-24), so a snapshot compared later is the only witness.
    /// </summary>
    ProgramRunsAs,

    /// <summary>
    /// The plan changes the recovery of an entry the machine does not work without. Those carry "restart the
    /// computer" on the owner's machine, and taking it away leaves a machine that has lost one of them running
    /// on without it.
    /// </summary>
    CriticalRecovery,

    /// <summary>
    /// After this plan the entry names a program to run on failure and no item of its list runs one - so the
    /// program is kept and never runs. Said when the plan sets the program or changes the list, never about a
    /// program the plan did not touch on a list it did not change (owner's decision P3, 2026-11-25). The
    /// details panel already says "Not used" about such a program, and a plan writing it says so before it is
    /// written. A clean Windows has one: MSiSCSI (measured 2026-11-23).
    /// </summary>
    ProgramUnused,

    /// <summary>
    /// The same for the message broadcast before the computer restarts: after this plan the entry holds one
    /// and no item of its list restarts the computer, so it is never sent. Owner's decision P6 of 2026-11-25 -
    /// the same family as <see cref="ProgramUnused"/>, said the same way and at the same moments.
    /// </summary>
    RebootMessageUnused,

    /// <summary>
    /// The list this plan writes has two items or more and a reset period of zero - Windows counts every
    /// failure as the first then, so only the first item ever runs (measured on the throwaway machine on
    /// 2026-10-07). Backlog 650, owner's decision P3 of 2026-11-25: the window's form makes such a list two
    /// clicks away, and until then the plan wrote it without a word.
    /// </summary>
    EveryFailureFirst,

    /// <summary>
    /// The plan pauses an entry that running entries depend on, and they stay running - the manager pauses
    /// the one entry it is asked about. Measured on the throwaway machine 2026-11-25: a dependant kept running
    /// and could even be started while the entry it needs was paused. What a dependant does while its
    /// dependency is paused is up to the dependant, so the sentence names them and claims nothing more.
    /// Owner's decision of that day: a warning, no cascade.
    /// </summary>
    DependentsKeepRunning,

    /// <summary>
    /// The plan pauses an entry, and what depends on it could not be read - so the plan cannot name what
    /// keeps running. Nothing is missing from the plan itself, since a pause does nothing to a dependant, but
    /// without this a plan that names no dependants reads as one with none (rule 8).
    /// </summary>
    DependentsUnreadable,

    /// <summary>
    /// The entry is running and the plan does not restart it, so it goes on running as the account it has until it
    /// next starts - measured on the throwaway machine 2026-11-25: the same process, the old account. The sentence
    /// offers the restart, the owner's decision of that day.
    /// </summary>
    RunsAsOldUntilRestart,

    /// <summary>A restart was asked for, and the entry is not running - it starts as the new account next time, and nothing is restarted.</summary>
    NothingToRestart,

    /// <summary>
    /// The write takes away the flag letting the entry interact with the desktop, which Windows will not keep beside
    /// any account but LocalSystem (87, measured). The way back does not put the flag back.
    /// </summary>
    InteractiveDropped,

    /// <summary>
    /// The entry shares its process with running entries, which run as the account it has now - and Windows will not
    /// start it in that process as another account (1079, measured on a pair of services sharing one process). Related
    /// names them.
    /// </summary>
    NeighboursKeepOldAccount,

    /// <summary>
    /// The new account is denied the right to log on as a service directly, and the denial wins over the right (1069,
    /// measured). The plan grants the right and leaves the denial, which is somebody else's security decision.
    /// </summary>
    LogonRightDenied,

    /// <summary>The new account already holds the right to log on as a service directly, so the step granting it will find nothing to do.</summary>
    LogonRightHeld,

    /// <summary>
    /// Whether the new account holds the right to log on as a service could not be read - every such reading is refused
    /// without administrator rights (5, measured 2026-11-25). The run reads it again, and grants it if it is missing.
    /// </summary>
    LogonRightUnreadable,

    /// <summary>
    /// The new account belongs to a domain, whose policy can replace who holds the right to log on as a service on this
    /// computer the next time the policy is applied - and then the service stops starting. NOT MEASURED: the
    /// throwaway machine is in no domain.
    /// </summary>
    DomainPolicyMayReplace,

    /// <summary>The entry runs as an account with a password now, so the line that puts it back will ask for that password.</summary>
    WayBackAsksPassword,

    /// <summary>The entry already runs as this account, so the plan changes only the password it starts with.</summary>
    PasswordOnly,

    /// <summary>
    /// The plan was asked to take the right to log on as a service back from an account that services on this computer
    /// are set to run as, so it leaves the right where it is. Related names them.
    /// </summary>
    LogonRightKept,

    /// <summary>
    /// The plan was asked to take the right back, and which services are set to run as that account could not be read
    /// in full. The run asks again just before, and leaves the right where it is if it still cannot tell.
    /// </summary>
    LogonRightUseUnreadable,

    /// <summary>
    /// The plan changes the account of an entry the machine cannot run without - one whose recovery restarts the
    /// computer (<see cref="CriticalEntries"/>). An account it cannot start as is then a machine that restarts, and the
    /// sentence says so the way <see cref="CriticalRecovery"/> does for its list.
    /// </summary>
    CriticalAccount,

    /// <summary>
    /// The plan takes the right to log on as a service away from an account the entry does not run as now, so the way
    /// back cannot give it back: putting the entry back grants the right only to the account it goes back to, and this
    /// tool has no line that grants a right on its own.
    /// </summary>
    LogonRightNoWayBack
}

/// <summary>
/// Something worth knowing before the plan runs.
///
/// Carries a kind and the facts, never a sentence. The layer above decides the words,
/// because the same warning reads differently in a window and in a terminal, and neither
/// wording belongs in the part that works out what will happen.
/// </summary>
public sealed record PlanWarning(PlanWarningKind Kind, string ServiceName, IReadOnlyList<string> Related)
{
    internal PlanWarning(PlanWarningKind kind, string serviceName)
        : this(kind, serviceName, [])
    {
    }

    /// <summary>
    /// When each entry in <see cref="Related"/> comes back, for <see cref="PlanWarningKind.RecoveryRestarts"/>
    /// and empty for every other kind - the way <see cref="PlanProblem.ProcessId"/> is zero for every
    /// refusal but one. Built from the same reading as the names, in the same order.
    ///
    /// <b>Here rather than on the step that ends the process, since 2026-09-30 (backlog 501)</b>, because
    /// the sentence before the run is made from the warning alone, and the line after it
    /// (<see cref="PlanRun.ComingBack"/>) can read the warning off the plan it ran. A copy on the step
    /// would be a second answer that nothing in the run itself uses.
    ///
    /// <b>Not in the machine readable output</b> - the owner's decision of that day. The delays reach a
    /// script only inside the sentence.
    /// </summary>
    public IReadOnlyList<RecoveryRestart> Restarts { get; init; } = [];
}

/// <summary>
/// An entry the manager starts again by itself once its process is ended, and the delays its recovery
/// list names for that - every different one, in the order of the list.
///
/// <b>Every delay rather than one, and that is the documented behaviour rather than caution.</b> The
/// manager counts failures since the machine started and runs item N for failure N, repeating the last,
/// and forgets the count after the reset period (<c>SERVICE_FAILURE_ACTIONSW</c> on learn.microsoft.com,
/// read 2026-09-30). The page names no call that hands the count out, so which of these delays applies is
/// not known from outside, and the sentence says "60 s or 120 s later".
/// </summary>
/// <param name="ServiceName">The entry, by the name the manager knows it by.</param>
/// <param name="After">Never empty - an entry no failure restarts is not one of these.</param>
public sealed record RecoveryRestart(string ServiceName, IReadOnlyList<TimeSpan> After)
{
    /// <summary>
    /// Which failures restart the entry, when not every one does - nothing when its list restarts it on
    /// every failure, and then the sentence is the one it always was (backlog 541, 2026-10-07).
    ///
    /// <b>Nothing rather than a list of every number</b>, because "every" has no last number - and a
    /// restart built without it, as every guard over the sentences builds one, reads as it did before.
    /// </summary>
    public SomeFailures? Only { get; init; }
}

/// <summary>
/// The failures, counted from 1, on which an entry's recovery list restarts it - and when the count starts
/// again. Part of <see cref="RecoveryRestart"/> for a list that restarts the entry on some failures and not
/// on others: Spooler's restart, restart, nothing is failures 1 and 2.
///
/// <b>Here since 2026-10-07, on the owner's decision of that day (backlog 541): the sentence names the
/// failures</b> rather than saying "Windows starts it again", which was false from Spooler's third failure
/// inside the hour - measured on the throwaway machine. Not in the machine readable output, like the delays.
/// </summary>
/// <param name="Numbers">The failures that restart it, in order - never empty.</param>
/// <param name="AndLater">The last item of the list is a restart, so every failure past the list's end restarts it too.</param>
/// <param name="ResetPeriod">
/// How long without a failure before the manager counts from 1 again - <see cref="Timeout.InfiniteTimeSpan"/>
/// when it never does until the machine restarts. Never zero here: a list with a period of zero has only its
/// first item reached, so it restarts on every failure or on none.
/// </param>
public sealed record SomeFailures(IReadOnlyList<int> Numbers, bool AndLater, TimeSpan ResetPeriod);
