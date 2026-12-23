namespace Bws.Core.Planning;

/// <summary>What a person asked for, in their own words, before anything was worked out.</summary>
public enum ActionKind
{
    Stop,
    Start,
    Restart,

    /// <summary>
    /// Set what the manager does with this entry at boot - `docs/03` part 4 names it, and the name
    /// is singular on purpose: ONE ask carrying the type it sets, rather than one ask per type.
    /// The owner chose that shape on 2026-08-25 with the alternative beside it.
    ///
    /// <b>It is the first ask in this product that changes CONFIGURATION rather than asking the
    /// manager to move something</b>, and the difference reaches everywhere: no cascade, nothing to
    /// wait for, and nothing that puts it back yet.
    /// </summary>
    SetStartType,

    /// <summary>
    /// Stop it, and end the process behind it if that does not work. `C3` of the specification, in
    /// the shape the owner settled on 2026-09-06.
    ///
    /// <b>THE FIRST ASK IN THIS PRODUCT THAT CAN END A PROCESS, and every other sentence about it
    /// follows from that.</b> Stopping and starting hand the manager a request and let it decide.
    /// This one, at its last step, does not ask anybody - so the plan has to name the process and
    /// everything that dies with it, or the preview is not a preview.
    ///
    /// <b>A kind of its own rather than a flag on <see cref="Stop"/>.</b> The verb carries the blast
    /// radius: somebody reading a shell history, a change ticket or a runbook sees what happened
    /// from the word, where a flag hides it behind one that reads as an ordinary stop. And on
    /// Windows the word FORCE is already taken for services - Stop-Service -Force means "even if
    /// something depends on it", which is what --dependents does here.
    /// </summary>
    ForceStop,

    /// <summary>
    /// The same, and then bring it back.
    ///
    /// <b>Separate from <see cref="ForceStop"/> for the reason <see cref="Restart"/> is separate
    /// from <see cref="Stop"/>:</b> what has to be put back is decided when the plan is built, not
    /// worked out afterwards from what happened. A restart whose stop had to be forced still owes
    /// the machine everything it took down - including the entries that shared the process and were
    /// never asked about.
    /// </summary>
    ForceRestart,

    /// <summary>
    /// Set what the manager does when the entry fails - the Recovery tab of services.msc, spec `C7`, backlog
    /// 555 part (a2), on the owner's decisions of 2026-11-24.
    ///
    /// <b>The second ask that changes configuration, and it is everything <see cref="SetStartType"/> is</b> -
    /// no cascade, nothing to wait for, one step - <b>plus a reading taken while the plan is built</b>, because
    /// the parts somebody did not name have to be known to be kept, and the parts somebody did name have to be
    /// known to be put back.
    /// </summary>
    SetRecovery,

    /// <summary>
    /// Pause a running entry - spec `C1`, backlog 555 part (b), the owner's decisions of 2026-11-25.
    ///
    /// <b>One step and no cascade, and that is measured rather than chosen.</b> On the throwaway machine
    /// that day (tools/vm-service/pause-probe.ps1) an entry depending on a paused one kept running and
    /// could even be started, and the manager sends the pause to the one entry it was asked about. The plan
    /// names the running dependants in a warning and does nothing to them.
    /// </summary>
    Pause,

    /// <summary>
    /// Resume a paused entry - the way back from <see cref="Pause"/>, and the operation services.msc calls
    /// Resume. A stopped entry is refused rather than started, the owner's decision of 2026-11-25: starting
    /// runs the service's own start-up, which nobody who asked to resume asked for.
    /// </summary>
    Resume,

    /// <summary>
    /// Set the account an entry runs as - the Log On tab of services.msc, spec `C6`, backlog 555 part (c), the
    /// owner's decisions of 2026-11-25.
    ///
    /// <b>A configuration change like <see cref="SetRecovery"/>, and the first that touches something other than
    /// the entry</b>: an account other than a service account cannot run a service without the right to log on as
    /// one, and writing the account does not grant it (measured on the throwaway machine that day). So the plan
    /// can hold a step that changes the machine's security policy, and a step that tries a password - which counts
    /// towards the account's lockout when it is wrong.
    /// </summary>
    SetAccount
}

/// <summary>What one step actually does to one entry.</summary>
public enum StepOperation
{
    Stop,
    Start,

    /// <summary>
    /// Write a start type. The type itself travels on the step - <see cref="PlanStep.To"/>.
    ///
    /// <b>Nine places branched on this enum two ways until 2026-08-25</b>, every one of them
    /// reading "a stop, otherwise a start", including the one that asks the manager to move a
    /// service. All nine refuse an unknown kind now rather than answering for it.
    /// </summary>
    SetStartType,

    /// <summary>
    /// End the process behind an entry. The process travels on the step - <see cref="PlanStep.ProcessId"/>.
    ///
    /// <b>The only operation here that does not go through the service control manager at all</b>,
    /// and the only one that cannot be refused by the entry: a process cannot decline to be ended.
    /// Everything else on this enum asks somebody who may say no.
    ///
    /// <b>It still targets Stopped, like a stop</b>, and that is not a technicality. The manager
    /// notices the process die and moves the entry itself, so the step is finished when the entry
    /// says it is - not when the call returns. Win32 documents the call as asynchronous and says a
    /// process with pending driver work cannot exit until that work finishes, so a terminate that
    /// returns success and an entry that never reaches Stopped is a real pair, reported honestly as
    /// a step that ran out of time.
    /// </summary>
    Terminate,

    /// <summary>
    /// Write recovery. What travels on the step - <see cref="PlanStep.Recovering"/>.
    ///
    /// <b>Done when the call returns, like <see cref="SetStartType"/></b>, and read once more just before
    /// the call: a list somebody changed between the preview and the press is refused rather than written
    /// over, the logic report's R05 applied to a write.
    /// </summary>
    SetRecovery,

    /// <summary>
    /// Ask the manager to pause the entry, and watch it to Paused. The same request and the same watching
    /// as a stop, aimed at a different state - measured on 2026-11-25, a slow pause reports PausePending
    /// with a rising check point and a wait hint exactly as a slow stop does.
    /// </summary>
    Pause,

    /// <summary>Ask the manager to resume a paused entry, and watch it to Running.</summary>
    Resume,

    /// <summary>
    /// Try the password of the account a later step writes, with one network logon, before anything is changed.
    ///
    /// <b>Here because the manager does not check it</b> - measured on the throwaway machine 2026-11-25: a wrong
    /// password is written without a word, and every start that follows fails and counts towards the account's
    /// lockout. One attempt here counts the same, once, and a wrong answer holds every step behind it.
    /// </summary>
    CheckPassword,

    /// <summary>
    /// Grant the account the right to log on as a service, read first - a step that finds it already granted
    /// directly is skipped as already there, which is what tells a run that granted it from one that did not.
    /// </summary>
    GrantLogonRight,

    /// <summary>Write the account the entry runs as. What travels on the step - <see cref="PlanStep.Account"/>.</summary>
    SetAccount,

    /// <summary>
    /// Take back the right to log on as a service from an account no service is set to run as - the way back from a
    /// run that granted it, the owner's decision of 2026-11-25.
    /// </summary>
    RemoveLogonRight
}

/// <summary>Why a step is in the plan, which is the part a person reads first.</summary>
public enum StepReason
{
    /// <summary>The entry that was asked about.</summary>
    Requested,

    /// <summary>Comes along because it breaks otherwise. Nobody asked for it.</summary>
    Cascade,

    /// <summary>
    /// Comes along because it lives in the process that is about to end. Nobody asked for it
    /// either, and it is here for an unrelated reason.
    ///
    /// <b>NOT <see cref="Cascade"/>, AND A LIVE MACHINE SHOWED WHY WITHIN A MINUTE OF THE FIRST
    /// PLAN.</b> Ending the process behind RpcSs takes RpcEptMapper with it, and the cascade word
    /// is "would break otherwise" - which says the second entry DEPENDS on the first. It does not.
    /// They share a process, which is a fact about how Windows packed them and nothing about
    /// either one needing the other, and a preview claiming a dependency that is not there is a
    /// preview somebody could reasonably act on.
    ///
    /// <b>It is a stop like any other</b> - asked politely, so the entry gets a chance to close its
    /// files before the process it lives in goes away.
    ///
    /// <b>Asked AFTER the entry somebody named, and only on the way to an ending that will happen,
    /// since 2026-09-29</b> (stability report W-2). A polite stop of that entry which works leaves the
    /// process where it is, and these with it - the run then skips them as
    /// <see cref="SkipReason.ProcessStays"/>. A failure of one of them holds nothing back, because it
    /// dies with the process either way.
    /// </summary>
    SharesTheProcess,

    /// <summary>
    /// Gives back what an earlier step took down. The whole second half of a restart,
    /// including the start of the service somebody actually asked about.
    ///
    /// This is the reason a run that fails or is interrupted still finishes: a step that
    /// only gives something back can never make things worse by running, and skipping it
    /// leaves a machine trimmed by a plan that did not finish.
    /// </summary>
    Restore,

    /// <summary>
    /// The stronger attempt, standing behind one that may not work. `C3`, rung three.
    ///
    /// <b>ONE PROPERTY, AND IT IS THE OPPOSITE OF THE ONE ABOVE.</b> A step marked this way is
    /// still attempted after an earlier step failed to arrive - because failing to arrive is
    /// exactly when it is needed. <see cref="Restore"/> has the same immunity for the opposite
    /// reason: that one runs after a failure because it cannot make anything worse, and this one is
    /// the most harmful step this product has. <b>Folding the two into one word would put "runs
    /// after a failure" and "is harmless" behind a single name, and the second would stop being
    /// true without anybody noticing.</b>
    ///
    /// <b>What keeps it safe is not this flag but the reading before it.</b> Every step is read
    /// before it is attempted, and one whose entry has already reached the state it wanted is
    /// skipped - so an escalation behind a stop that worked in the end does nothing at all.
    ///
    /// <b>An earlier step failing does not hold it back, and somebody asking to stop does.</b>
    /// Those are different asks and they were nearly folded into one: a step before it that did not
    /// go down is exactly the situation this exists for, and the preview named every entry that
    /// dies either way - so declining to run it would deliver LESS than what was shown, which is
    /// the same fault as delivering more. An interruption is the opposite: somebody has said stop,
    /// and ending a process after that would be acting on an instruction that was withdrawn.
    ///
    /// <b>With one exception since 2026-09-29, the owner's decision on the stability report (W-2):
    /// a CASCADE step that did not arrive holds it.</b> That dependant is still running on the process,
    /// and ending the process under it is what the manager's own refusal was protecting. The entry
    /// itself or a neighbour failing is still exactly the situation this step is for.
    /// </summary>
    Escalation
}

/// <summary>
/// What a person asked for. Their words, before any analysis.
///
/// Kept apart from the plan on purpose. The action is what was wanted, the plan is what
/// would happen, and the whole value of the pattern is that those two are different
/// objects a person can compare.
/// </summary>
/// <param name="IncludeDependents">
/// Whether the entries that break may be taken down as well.
///
/// Off by default, and that is a safety property rather than a default worth arguing
/// about. Asking to stop one service is not asking to stop seven, and the manager refuses
/// the stop anyway when something running depends on it - so the honest answer to a plain
/// stop is a plan of one step and a warning naming who is in the way.
/// </param>
/// <param name="To">
/// The startup setting an ask of kind <see cref="ActionKind.SetStartType"/> writes, and nothing at
/// all for every other kind. Nullable rather than a default value, because "no setting is being
/// written" is a real state and none of the four settings means it.
/// </param>
/// <param name="AlsoStop">
/// Whether a setting that leaves the entry running also stops it, as a second step of the same
/// plan. Meaningless for every kind but <see cref="ActionKind.SetStartType"/>.
///
/// <b>Spec C4 in one field, the owner's decision of 2026-09-24.</b> A startup setting changes what
/// happens at the next boot and nothing now, so somebody who disables a running service and walks
/// away has left it running - and almost always wanted both. The plan offers the stop, and taking
/// the offer rebuilds the plan with it: one preview showing both steps and one press carrying out
/// both, rather than a second plan somebody has to remember to open.
/// </param>
/// <param name="Immediate">
/// Whether to skip asking politely and go straight to ending the process. Meaningless for every
/// kind but the two forcing ones.
///
/// <b>Off by default, and a plan built without it still ends the process</b> - it just asks first
/// and only ends what did not stop. What this buys is the entry's own chance to close its files,
/// which is the whole difference between stopping a service and losing whatever it was writing.
///
/// <b>It changes the PLAN rather than the running of it, and that is the property worth having.</b>
/// A preview taken with it shows one step and a preview taken without it shows several, so the
/// difference is visible before anybody presses anything. An escalation decided while a run is
/// under way could not be shown at all.
/// </param>
/// <param name="Recovery">
/// What an ask of kind <see cref="ActionKind.SetRecovery"/> changes - the parts somebody named and their
/// values - and nothing at all for every other kind. The parts nobody named stay as each entry has them,
/// the owner's decision of 2026-11-24, which is what lets one ask go to fifteen entries with fifteen lists.
/// </param>
/// <param name="Account">
/// What an ask of kind <see cref="ActionKind.SetAccount"/> sets - the account as somebody typed it, and the two
/// things that may ride on it - and nothing at all for every other kind. Never a password: that is handed to the
/// run beside the plan, so no plan, document or line can carry one.
/// </param>
public sealed record ServiceAction(
    ActionKind Kind,
    string ServiceName,
    bool IncludeDependents = false,
    StartSetting? To = null,
    bool Immediate = false,
    bool AlsoStop = false,
    RecoveryChange? Recovery = null,
    AccountChange? Account = null);

/// <summary>One thing that will happen, to one entry.</summary>
/// <param name="To">
/// The startup setting this step writes, and nothing at all for a stop or a start.
/// </param>
/// <param name="From">
/// The startup setting the entry had when the plan was built, for a step that writes one.
///
/// <b>READ AT PLAN TIME BECAUSE THERE IS NOWHERE ELSE TO READ IT, and its absence is what kept a
/// start type change from having a way back until 2026-08-25.</b> A step knows what it set. A
/// result knows what came of it. Neither knows what was replaced, so the arithmetic in
/// <see cref="NetEffect"/> had no before to compare against and skipped these steps outright.
///
/// <b>Null is a real answer and not a missing one.</b> The manager can refuse a configuration
/// read - measured on a real machine under a restricted token, 3 refusals over 810 entries - and
/// an entry whose start type could not be read has no before that anybody knows. So does an entry
/// whose previous type this tool has no word for. Both come through as null, and what they buy is
/// silence rather than a wrong way back.
/// </param>
/// <param name="ProcessId">
/// The process a step of kind <see cref="StepOperation.Terminate"/> will end, and nothing at all
/// for the other three.
///
/// <b>READ WHEN THE PLAN IS BUILT AND SHOWN IN THE PREVIEW, because a step that ends a process has
/// to name the process it ends.</b> "Force stop Spooler" is not a preview of anything - the thing
/// that dies is a process, and everything else living in it dies too.
///
/// <b>It is also what the run checks against.</b> Windows hands out process numbers again after a
/// process is gone, and a plan is built at one moment and carried out at another - so the runner
/// reads the number again immediately before ending anything and refuses the step if it moved.
/// That is not the runner working the plan out afresh, which it never does: it is the runner
/// declining to carry out a step that stopped meaning what the preview said.
/// </param>
/// <param name="ProcessCreatedAt">
/// When that process started, read at the same moment as the number, and nothing at all when
/// nobody read it.
///
/// <b>THE OTHER HALF OF AN IDENTITY, AND IT IS CARRIED RATHER THAN SHOWN.</b> A process number on
/// its own stops meaning what the preview said the moment the process behind it exits, because
/// Windows gives numbers out again. The pair is the nearest thing to an identity Windows hands
/// over, and the second half is only worth reading if it travels with the first - so it is frozen
/// into the plan beside it rather than looked up again later.
///
/// <b>Never printed.</b> The preview names the process by number because a person can check that
/// against Task Manager. A file time would be noise carrying no decision.
///
/// <b>Nothing here is a state, not an oversight.</b> A plan built without anything to ask carries
/// no time, and the run then checks the number alone - exactly what it did before this existed.
/// </param>
/// <param name="TakesWithIt">
/// The entries that die with the process a step of kind <see cref="StepOperation.Terminate"/> ends,
/// by service name, and nothing at all for the other three.
///
/// <b>ON THE STEP BECAUSE A PLAN THAT SKIPS THE COURTESY HAS NO OTHER STEP NAMING THEM.</b> Without
/// <c>--force</c> every neighbour is a stop step of its own, and the way back could be worked out
/// from those. With it there is one step, and until 2026-09-29 the neighbours it took down were
/// simply missing from the way back - and a forced restart handed back "stop it" for a neighbour
/// that had been running before and was running after. The same list is what the run will one day
/// compare the process against just before ending it (paczka B2 of the stability report), which is
/// the second reason it is frozen here rather than looked up again.
///
/// <b>The same names as the warning that says so</b>, <see cref="PlanWarningKind.TerminationTakesWithIt"/>,
/// taken from the same list at the same moment. Empty for a process holding nobody else.
/// </param>
/// <param name="Recovery">
/// What the manager does to the entry and to each neighbour once the process a step of kind
/// <see cref="StepOperation.Terminate"/> ends is gone, as it answered when the plan was built - the lists
/// the preview's sentences about recovery were made from. Nothing at all for the other three.
///
/// <b>Frozen here so the run can ask the same question again and compare, on the owner's decision of
/// 2026-10-26</b> (logic report R05). A recovery list can be changed between the preview and the press -
/// to restarting the computer, say - and until that day the ending went ahead on the preview's answer.
/// The run now reads every list once more just before the process dies and refuses when any of them is
/// not the one shown. Never printed: the warnings already say what the lists mean.
/// </param>
/// <param name="Recovering">
/// What a step of kind <see cref="StepOperation.SetRecovery"/> writes, and the whole recovery the entry had
/// when the plan was built. Nothing at all for every other kind - and NOT the same thing as
/// <see cref="Recovery"/> beside it, which is what an ending sets off rather than what a write puts down.
/// </param>
/// <param name="Account">
/// The account a step of the four account kinds is about - the one written, the one whose password is tried, or the
/// one whose right is granted or taken back - with what the entry ran as when the plan was built. Nothing at all for
/// every other kind.
/// </param>
public sealed record PlanStep(
    string ServiceName,
    string DisplayName,
    StepOperation Operation,
    StepReason Reason,
    StartSetting? To = null,
    StartSetting? From = null,
    int? ProcessId = null,
    long? ProcessCreatedAt = null,
    IReadOnlyList<string>? TakesWithIt = null,
    IReadOnlyList<RecoveryReading>? Recovery = null,
    RecoveryWrite? Recovering = null,
    AccountStep? Account = null);

/// <summary>Why a plan could not be made at all.</summary>
public enum PlanProblemKind
{
    /// <summary>No entry by that name.</summary>
    UnknownService,

    /// <summary>The entry is a driver, and operating on drivers is not something this does.</summary>
    NotOperable,

    /// <summary>
    /// Getting to the entry would mean stopping a driver, which this does not do either.
    ///
    /// A problem rather than a warning, and the difference matters. Listing the steps and
    /// noting an objection underneath would show eight things happening when the first of
    /// them is one we have already said we will not do. A preview that does not match what
    /// execution would do is the one thing this whole pattern exists to prevent.
    /// </summary>
    CascadeNotOperable,

    /// <summary>
    /// A restart would take something down that it could not start again, because the
    /// entry is disabled.
    ///
    /// Found by restarting a disabled but running service on a real machine: it stopped,
    /// the manager refused to start it back, and the report explained it afterwards. A
    /// warning would not have helped - a command without --dry-run has no moment at which
    /// anybody reads one, so the warning arrives after the outage it describes.
    ///
    /// The line this holds: we never predict whether a start will succeed, because the
    /// manager is the authority on that and the reasons go beyond start type. We do refuse
    /// to take something down when what we already read says we could not put it back.
    /// Stopping such an entry is untouched, because stopping is exactly what was asked for.
    /// </summary>
    CannotComeBack,

    /// <summary>
    /// There is no process to end.
    ///
    /// <b>Four quite different situations arrive here and all four end the same way</b>, because
    /// what they have in common is the only thing that matters: nothing can be named in the
    /// preview. The manager did not answer where the process is. The manager answered that there
    /// is none, which is ordinary for an entry already stopped. The number is one no service
    /// process ever has - zero, which is what the manager reports for an entry that is not running,
    /// or four, which is the kernel. Or it is this tool's own process.
    ///
    /// <b>Refused when the plan is built rather than checked while it runs</b>, which is where
    /// every other impossible ask in this class is answered. A plan naming a process it cannot name
    /// is the shape `ADR-11` exists to prevent.
    /// </summary>
    NoProcessToEnd,

    /// <summary>
    /// The entries that would die alongside could not be read in full, so the list of them would be
    /// shorter than the truth.
    ///
    /// <b>THE SAME FACT AS <see cref="PlanWarningKind.CascadeUnreadable"/> AND A DIFFERENT ANSWER,
    /// and the difference is what the preview is a preview OF.</b> On an ordinary stop an
    /// incomplete cascade means the plan may do more than it shows, which is said out loud and left
    /// to a person. On a plan that ends a process it is a list of what dies, known to be short -
    /// and rule 5 of the untouchable rules says the preview shows exactly what execution does.
    /// There is no wording that makes an incomplete casualty list acceptable.
    /// </summary>
    CascadeUnreadable,

    /// <summary>
    /// Windows will not let this tool end that process, and it said so before anything was tried.
    ///
    /// <b>RUNG FIVE OF SPECIFICATION <c>C3</c>, WHICH ASKED FOR THIS FROM THE START: say straight
    /// away that it cannot be done, rather than trying.</b> Until 2026-09-08 the tool tried, took
    /// error 5 after the fact, and reported it as a step that failed - which is a true report of a
    /// worse experience, because by then the plan had already asked several other services to stop.
    ///
    /// <b>The question asked is a handle, not a protection level, and that distinction was
    /// measured rather than reasoned.</b> Opening a handle with the right to end a process changes
    /// nothing and answers exactly what the ending needs to know. The protection level also reads
    /// perfectly and does NOT answer it: on 2026-09-08, seven protected processes on one machine
    /// and three refusals, four and two on the other, with one program answering opposite ways on
    /// the two machines at the same level. A refusal built on protection would have turned away
    /// four processes out of seven that this tool can in fact end. See
    /// <c>docs/POMIAR-ZABIJANIE-20260908.md</c> and backlog 320.
    ///
    /// <b>A refusal rather than a warning, for the reason <see cref="CascadeNotOperable"/> gives.</b>
    /// Listing the steps and noting underneath that the last one cannot work would show a machine
    /// being taken apart to reach something unreachable. Rule 5 of the untouchable rules says the
    /// preview shows exactly what execution does, and a preview whose last step is known to be
    /// impossible does not.
    /// </summary>
    ProcessCannotBeEnded,

    /// <summary>
    /// The entry belongs to a load order group, and Windows does not let such an entry start late.
    ///
    /// <b>Measured rather than read, 2026-09-24:</b> Microsoft's page on the late start says only
    /// that a delayed entry cannot be in a group. On the throwaway machine the manager answers the
    /// flag with 87 on Spooler (SpoolerGroup) and SCardSvr (SmartCardGroup), automatic or not, and
    /// sc.exe gets the same answer. Spooler is the commonest example in this project and it is one
    /// of them - 30 of 80 automatic services on the owner's machine have a group.
    ///
    /// <b>A refusal rather than a warning, for the reason <see cref="CascadeNotOperable"/> gives.</b>
    /// A step the manager is known to refuse is not a preview of anything. Related names the group,
    /// because "which group" is the one fact a person could act on.
    /// </summary>
    CannotStartLate,

    /// <summary>
    /// Entries depending on the one somebody asked to force are running and the plan does not stop
    /// them. Related names them.
    ///
    /// <b>THE SAME FACT AS <see cref="PlanWarningKind.DependentsInTheWay"/> AND A HARDER ANSWER, the
    /// owner's decision of 2026-09-29.</b> On an ordinary stop the manager refuses with error 1051 and
    /// nothing is harmed, so a warning is enough. A forced stop does not ask the manager at its last
    /// step - it ends the process under entries that still need it, which is exactly what that 1051
    /// exists to prevent. Found by the external stability report (W-4): the window offered a forced
    /// stop under a 1051, and the plan behind the offer ended the process.
    ///
    /// The command line answers it with <c>--dependents</c>, which puts them in the plan as a
    /// cascade. The window has no such tick box and says to stop them first.
    /// </summary>
    DependentsInTheWay,

    /// <summary>
    /// A running entry the plan does not stop depends on an entry that shares the process, and that
    /// neighbour dies when the process does. Related names the running entries.
    ///
    /// <b>Apart from <see cref="DependentsInTheWay"/> because the way out is different.</b>
    /// <c>--dependents</c> reaches what depends on the TARGET - these depend on something that merely
    /// lives beside it, so the only answer is to stop them first. The same decision of 2026-09-29.
    /// </summary>
    NeighbourNeeded,

    /// <summary>
    /// Windows marks the process critical, and ending one stops the whole machine with
    /// <c>CRITICAL_PROCESS_DIED</c>. Refused before anything is worked out, like
    /// <see cref="ProcessCannotBeEnded"/>, on the owner's decision of 2026-09-30 (stability report W-3).
    /// </summary>
    ProcessIsCritical,

    /// <summary>
    /// An entry that dies with the process has "restart the computer" somewhere in its recovery list.
    /// Related names them.
    ///
    /// <b>Anywhere rather than first, on the owner's decision of 2026-09-30</b>: the manager runs item N
    /// for failure N since the machine started, and no call hands out N. On the owner's machine all seven
    /// such services have it first, and all seven live in the four critical processes.
    /// </summary>
    RecoveryRestartsComputer,

    /// <summary>
    /// What ending the process sets off could not be read in full - whether it is critical, or the recovery
    /// list of an entry that dies with it. Related names the entries whose list was refused.
    ///
    /// <b>The rule <see cref="CascadeUnreadable"/> holds for a forced stop</b>, the owner's decision of
    /// 2026-09-30: the preview of the one step nobody can undo is not shown when it is known to be missing
    /// a consequence.
    /// </summary>
    AftermathUnreadable,

    /// <summary>
    /// The process is shared, and the manager did not list to this account some entries that could live in
    /// it - or the list of names to check could not be read. Related names the entries it did not list.
    ///
    /// <b>The rule <see cref="CascadeUnreadable"/> holds, for a list that is short without anybody saying
    /// so</b> (logic report R04, the owner's decision of 2026-10-26). Microsoft's enumeration silently leaves
    /// out every entry the caller may not query, so "who else lives here" read from it can be short with
    /// every call succeeding, and the preview of the one step nobody can undo would name fewer casualties
    /// than the process has.
    /// </summary>
    NeighboursUnreadable,

    /// <summary>
    /// A recovery write names one half of the list - its items or its reset period - and the entry's recovery
    /// could not be read, so the half nobody named is not known and the manager writes both.
    ///
    /// <b>Refused rather than written with a guess</b> (backlog 555 part a2, 2026-11-24): keeping what is not
    /// named is the promise, and a period of zero put down under a list somebody changed would break it without
    /// a word. A write that names neither half, or both, has nothing to guess and is planned without a way back.
    /// </summary>
    RecoveryUnreadable,

    /// <summary>
    /// A recovery write touches the list, and the list holds an item of a type this tool cannot name -
    /// <c>Schedule</c> carries type 4, which Microsoft does not document.
    ///
    /// <b>Refused because the way back could not be written</b>: the manager accepts type 4 (measured on the
    /// throwaway machine 2026-11-24), but neither the command line nor the window has a word for it, so the
    /// list a person replaced would be gone with no line that puts it back. A program, a message or the flag
    /// can still be changed on such an entry - those writes leave the list alone.
    /// </summary>
    RecoveryUnnamed,

    /// <summary>
    /// A recovery write sets a reset period and leaves the items as they are, and the entry has none. The
    /// manager keeps no period beside an empty list - it zeroes it when the list goes (measured 2026-11-24) -
    /// so the write would put down something other than what the preview says.
    /// </summary>
    NoActionsToReset,

    /// <summary>
    /// A pause of an entry that is stopped or stopping - the manager answers 1062 (measured on the throwaway
    /// machine 2026-11-25).
    /// </summary>
    NotRunning,

    /// <summary>
    /// A resume of an entry that is stopped or stopping - the same 1062, and a kind of its own because its
    /// sentence points at a start. The resume is not turned into one, the owner's decision of 2026-11-25: a
    /// start runs the service's own start-up, which nobody who asked to resume asked for.
    /// </summary>
    StoppedNotPaused,

    /// <summary>
    /// A pause of a running entry that does not take pauses - the manager answers 1052 (measured 2026-11-25),
    /// and no stronger way to pause exists the way ending a process stands behind a stop.
    /// </summary>
    PauseNotAccepted,

    /// <summary>
    /// An account change on a per-user entry - the template is copied for each session that signs in, and the copy
    /// runs as that session's user, so the account the template names is not the one anything runs as.
    /// </summary>
    PerUserAccount,

    /// <summary>
    /// The account was typed without a domain or a dot in front - the manager answers 1057 to a bare name (measured
    /// on the throwaway machine 2026-11-25), and the sentence says to write <c>.\NAME</c> for an account of this
    /// computer.
    /// </summary>
    AccountWithoutDomain,

    /// <summary>
    /// The account was typed as <c>name@domain</c> - the manager answers 1355 (measured the same day), and the
    /// sentence says to write <c>DOMAIN\NAME</c>.
    /// </summary>
    AccountAsUpn,

    /// <summary>
    /// The account is the virtual account of another service. The manager takes <c>NT SERVICE\</c> only with the
    /// entry's own name and answers 1057 to any other, an existing service's included (measured the same day).
    /// </summary>
    VirtualAccountOfAnother,

    /// <summary>No account by that name - Windows answered 1332 when asked for its SID.</summary>
    AccountNotFound,

    /// <summary>
    /// The name could not be turned into a SID for a reason other than "there is none" - a domain controller that
    /// does not answer, say. ErrorCode and Error carry the system's own words.
    ///
    /// <b>Refused rather than written</b>: without the SID the right cannot be granted, and the account cannot be told
    /// apart from the one the entry runs as now - rule 3 of the untouchable rules.
    /// </summary>
    AccountUnresolvable,

    /// <summary>
    /// The name is a group, or something else that is not an account a service can run as - the manager takes a group
    /// without a word and the start then fails with 1068 (measured the same day), so the plan says it first.
    /// </summary>
    NotAnAccount,

    /// <summary>
    /// The right to log on as a service was to be taken back from a built-in or virtual account. Those hold it as
    /// Windows set them up, and a service running as one needs it - so the plan takes it back only from an ordinary
    /// account or a managed one, which is where a run of this tool grants it.
    /// </summary>
    LogonRightNotRemovable,

    /// <summary>
    /// What the entry runs as now could not be read - ErrorCode and Error carry the system's own words.
    ///
    /// <b>Refused rather than written</b>: the way back names the account the entry ran as, and without it the change
    /// could not be put back. Nor could the run tell, just before writing, that somebody changed the account after the
    /// preview. A token that cannot read an entry's configuration cannot change it either, so nothing is lost.
    /// </summary>
    AccountUnread
}

/// <summary>A reason there is no plan. Facts only, wording belongs above.</summary>
/// <param name="Kind">Which reason.</param>
/// <param name="ServiceName">The entry somebody asked about.</param>
/// <param name="Related">Other entries the reason names, when it names any.</param>
/// <param name="ProcessId">
/// The process the refusal is about, for <see cref="PlanProblemKind.ProcessCannotBeEnded"/> and
/// nothing else. Zero everywhere else, the way <see cref="PlanStep.To"/> is nothing for every
/// operation but one.
/// </param>
/// <param name="ErrorCode">
/// The system's own number for the refusal, for the same one kind. Kept beside the sentence
/// because the two are for different readers and only the number keeps its meaning across
/// machines - <see cref="Reading{T}.ErrorCode"/> makes the same argument at length.
/// </param>
/// <param name="Error">The system's own words for that number, in the system's language.</param>
public sealed record PlanProblem(
    PlanProblemKind Kind,
    string ServiceName,
    IReadOnlyList<string> Related,
    int ProcessId = 0,
    int ErrorCode = 0,
    string? Error = null)
{
    internal PlanProblem(PlanProblemKind kind, string serviceName)
        : this(kind, serviceName, [])
    {
    }
}

/// <summary>
/// Everything that would happen, worked out and frozen.
///
/// ADR-11 in one type. A plan can be shown, counted, turned into a command and executed,
/// and those are the same object seen from different sides rather than four features that
/// have to be kept in step. The dry run is not a mode: it is this object, not executed.
///
/// Frozen because it is evidence. An object that can be quietly changed after a person has
/// looked at it stops being a preview of anything.
///
/// Steps are a flat ordered list. Running independent steps together is promised by C2 and
/// belongs to bulk operations in a later phase - here the whole plan concerns one service
/// and its cascade, where there is nothing to run side by side. Written down so the next
/// session knows it was decided rather than forgotten.
/// </summary>
public sealed record OperationPlan
{
    public required ServiceAction Action { get; init; }

    /// <summary>In the order they happen. Empty when <see cref="Problems"/> is not.</summary>
    public required IReadOnlyList<PlanStep> Steps { get; init; }

    public required IReadOnlyList<PlanWarning> Warnings { get; init; }

    /// <summary>Reasons there is no plan. A plan with any of these must never be executed.</summary>
    public required IReadOnlyList<PlanProblem> Problems { get; init; }

    public bool IsRunnable => Problems.Count == 0 && Steps.Count > 0;

    /// <summary>
    /// Whether carrying this out would leave the machine exactly as it is - the entry is already where it was asked
    /// to be, and nothing else rides on the ask.
    ///
    /// <b>One step and the sentence that says so, never the sentence alone.</b> An entry can be set the way it was
    /// asked and still be stopped by the same plan (<see cref="ServiceAction.AlsoStop"/>), and an account that stays
    /// the same can still lose its access to the desktop (<see cref="AccountStep.DropsInteractive"/>).
    /// </summary>
    public bool ChangesNothing =>
        Steps is [{ Account: not { DropsInteractive: true } }]
        && Warnings.Any(warning => warning.Kind == PlanWarningKind.AlreadyThere);

    /// <summary>Entries the plan touches that nobody asked about.</summary>
    public IEnumerable<PlanStep> Cascade => Steps.Where(step => step.Reason == StepReason.Cascade);
}
