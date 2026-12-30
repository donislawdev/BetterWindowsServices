using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Screens;

/// <summary>
/// Why an action is not on offer for the entries somebody picked, in a sentence for its tooltip.
///
/// <b>The first reason that would still hold after the others were fixed</b>, in this order: nothing picked, only
/// drivers, more than one entry for an action that takes one, and the state last. "Pick ONE" over five stopped
/// services is the instruction somebody can follow - "already stopped" would send them to look at a state.
///
/// <b>Every key is written out where it is chosen</b>, for the reason <see cref="PlanWords"/> gives: a key that
/// travels as a variable is invisible to TextKeyGuards.
/// </summary>
internal static class WhyNot
{
    /// <summary>The reason over what is picked, with what Windows would refuse known beforehand.</summary>
    internal static string Of(OfferedAction action, PickedServices picked)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(picked);

        return action.Kind is not { } kind ? Notes(picked.Rows.Count)
            : picked.Rows.Count == 1 && picked.Selection.Count > 1 && OneAtATime(kind) is not null ? Texts.Of("gui.action.rowOfCopies")
            : Of(kind, picked.Selection) is { Length: > 0 } why ? why
            : kind is ActionKind.Stop or ActionKind.Restart ? Refused(picked)
            : string.Empty;
    }

    /// <summary>
    /// Windows would answer a stop with a refusal, so it is not offered - the owner's decision of 2026-12-30. Said only where
    /// it is true of everything that is picked: of a few that may be stopped the button stops those.
    /// </summary>
    private static string Refused(PickedServices picked) =>
        picked.MayStop > 0 || picked.Running == 0 ? string.Empty
        : picked.InTheWay is not { } other ? Texts.Of("gui.action.stop.refused.many")
        : picked.InTheWayOfItself ? Texts.Of("gui.action.stop.refused.one")
        : Texts.Of("gui.action.stop.refused.through", other.DisplayName);

    /// <summary>The tags and the note belong to one entry, and a driver has them too.</summary>
    private static string Notes(int rows) => rows switch
    {
        0 => Texts.Of("gui.action.needsPick"),
        1 => string.Empty,
        _ => Texts.Of("gui.notes.onlyOne")
    };

    /// <summary>The reason, or nothing when the action is on offer.</summary>
    internal static string Of(ActionKind kind, Selection picked) =>
        picked.Fits(kind) ? string.Empty
        : picked.Count == 0 ? Texts.Of("gui.action.needsPick")
        : picked.OnlyDrivers ? Texts.Of("gui.action.onlyDrivers")
        : picked.Count > 1 && OneAtATime(kind) is { } one ? one
        : ByState(kind, picked);

    /// <summary>
    /// The sentence of an action that takes one entry, or nothing for the rest. The doors of the plan sheet say it
    /// too, for a press that arrives by another way than a button.
    /// </summary>
    internal static string? OneAtATime(ActionKind kind) => kind switch
    {
        ActionKind.ForceStop or ActionKind.ForceRestart => Texts.Of("gui.action.force.onlyOne"),
        ActionKind.SetAccount => Texts.Of("gui.action.account.onlyOne"),
        _ => null
    };

    private static string ByState(ActionKind kind, Selection picked) => kind switch
    {
        ActionKind.Start => Start(picked),
        ActionKind.Pause => Pause(picked),
        ActionKind.Resume => Texts.Of("gui.action.resume.notPaused"),
        ActionKind.Restart => picked.Count == 1
            ? Texts.Of("gui.action.restart.stopped.one")
            : Texts.Of("gui.action.restart.stopped.many"),
        _ => picked.Count == 1
            ? Texts.Of("gui.action.stop.stopped.one")
            : Texts.Of("gui.action.stop.stopped.many")
    };

    private static string Start(Selection picked) =>
        picked.Count > 1 ? Texts.Of("gui.action.start.running.many")
        : picked.Any(EntryStatus.Paused) ? Texts.Of("gui.action.start.paused")
        : Texts.Of("gui.action.start.running.one");

    private static string Pause(Selection picked) =>
        !picked.Any(EntryStatus.Running) ? Texts.Of("gui.action.pause.notRunning")
        : picked.Count == 1 ? Texts.Of("gui.action.pause.notAccepted.one")
        : Texts.Of("gui.action.pause.notAccepted.many");
}
