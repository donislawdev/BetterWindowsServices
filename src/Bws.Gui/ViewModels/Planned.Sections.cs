using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// Which parts of the plan panel are on the screen at all.
///
/// <b>Its own file since 2026-08-19, and the size ratchet is what asked - for the sixth time in this
/// window and the sixth time pointing at a real seam.</b> The rest of <see cref="Planned"/> decides
/// what the panel SAYS: the three states, the heading, the steps, the sentences. This decides what
/// is THERE, and the two are different questions that happen to be answered by the same object.
///
/// <b>The whole group exists for one recorded decision, which is why it belongs together.</b>
/// Backlog 203: a heading reading "Not included, and why" over nothing states something false, and
/// the owner saw exactly that on the first look at this panel. Every one of these is a bound
/// boolean whose only consumer is markup, and whose only job is to take a heading off the screen
/// with the thing it labelled.
///
/// <b>Bound properties rather than a style trigger per section, and that was a size decision
/// too.</b> Six trigger blocks would have said one thing six times and taken the markup past its
/// own ceiling - which is the room the empty state had just been moved out to make.
/// </summary>
public sealed partial class Planned
{
    /// <summary>
    /// Whether there is anything in the way of carrying this out.
    ///
    /// <b>The block backlog 203 missed, found 2026-08-19 by reading the markup rather than by any
    /// test.</b> Every other conditional block in that panel took its heading off the screen with
    /// it, and this one - alone - had no visibility of its own. It stood in the tree always, empty,
    /// carrying its margin, which is a gap nobody put there sitting between the state sentence and
    /// the first section. A section closed everywhere but one place is a section that looks closed.
    /// </summary>
    public bool HasBlocked => Blocked.Length > 0;

    /// <summary>
    /// Whether the manager's own name for the entry belongs under the title.
    ///
    /// False whenever the title is already using it, so no empty line is ever reserved under a
    /// heading - the fault the property above this one was written for.
    /// </summary>
    public bool HasSubtitle => Subtitle.Length > 0;

    /// <summary>
    /// The command that would ask for the same thing from a terminal, one line per entry, as the sheet shows
    /// it - and nothing once something was asked.
    ///
    /// Rendered by the core, so these are commands this tool really accepts rather than text that looks like
    /// them - a guard in the command line's own tests holds that, and it caught a switch rendered onto a
    /// verb that refuses it.
    ///
    /// <b>Empty once there is a result, and that is `E5` read as it was written rather than as a
    /// field that happens to be full.</b> The equivalent command is part of the PREVIEW - the plan
    /// rendered as something a person could type INSTEAD of pressing - which is why it was built
    /// before this window could run anything at all. After a run it describes something that has
    /// already happened, and it sits directly under the way back, so the last thing a reader meets
    /// scanning up from the button is the command they do not want.
    ///
    /// <b>A block rather than a list and five questions about it since 2026-09-29</b> - W6, where
    /// what the sheet shows past twenty lines became one field. <see cref="ViewModels.CommandBlock"/>
    /// says why, and the section binds it as its data so the same markup serves the way back.
    ///
    /// <b>With the seconds typed in the box since 2026-12-28</b>, the owner's decision: a line copied from a
    /// plan told to wait ninety seconds used to wait the usual sixty.
    /// </summary>
    public CommandBlock CommandBlock =>
        _run is null && _plan is { ChangesNothing: false } plan ? _commands.For((plan, Waiting)) : CommandBlock.None;

    private readonly Once<(BulkPlan Plan, int Seconds), CommandBlock> _commands = new(about =>
        new CommandBlock(EquivalentCommand.For(about.Plan, TimeSpan.FromSeconds(about.Seconds))));

    /// <summary>
    /// Whether each section has anything in it.
    ///
    /// <b>These exist so a section can take its heading off the screen with it.</b> A heading
    /// reading "Not included, and why" over nothing states something false, and the owner saw
    /// exactly that on the first look at this panel - backlog 203. Bound properties rather than a
    /// style trigger per section, because a section is a heading and a list, and six trigger blocks
    /// would have said one thing six times. The two sections that are one sentence each - the
    /// entries that come along and the ones named twice - wear PlanAside instead, which says it once.
    /// This one is whether there is anything worth knowing before pressing.
    /// </summary>
    public bool HasWarnings => Warnings.Count > 0;

    /// <summary>Whether any entry got no plan at all.</summary>
    public bool HasProblems => Problems.Count > 0;

    /// <summary>Whether anything failed. Never true before a run.</summary>
    public bool HasFailures => Failures.Count > 0;

    /// <summary>
    /// What somebody would type to put the machine back where this run found it, as the sheet shows it -
    /// empty before a run. `ADR-11`'s reversible promise, in the cheapest honest form it has.
    ///
    /// One answer for the whole selection rather than one per plan, worked out as a net effect per entry - so
    /// a restart that ended where it began says nothing, and a selection dealt with dependants first hands
    /// the lines back in an order whose first line works. All of that is `NetEffect` in the core.
    /// </summary>
    public CommandBlock WayBackBlock => _run is { } run ? _wayBack.For(run) : CommandBlock.None;

    private readonly Once<BulkRun, CommandBlock> _wayBack = new(run =>
        new CommandBlock([.. run.Reversal.Select(EquivalentCommand.For)]));
}
