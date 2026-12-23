using Bws.Core;
using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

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
    /// <summary>The reason, or nothing when the action is on offer.</summary>
    internal static string Of(ActionKind kind, Selection picked) =>
        picked.Fits(kind) ? string.Empty
        : picked.Count == 0 ? Texts.Of("gui.action.needsPick")
        : picked.OnlyDrivers ? Texts.Of("gui.action.onlyDrivers")
        : picked.Count > 1 && OneAtATime(kind) is { } one ? one
        : ByState(kind, picked);

    /// <summary>
    /// The sentence of an action that takes one entry, or nothing for the rest. The doors of the plan sheet say it
    /// too, for a press that arrives by another way than the bar (<see cref="PlanDoors"/>).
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
