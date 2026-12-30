using Bws.Core.Planning;

namespace Bws.Screens;

/// <summary>What stands on the screen after an action was asked for. None of them changes anything by itself.</summary>
internal enum ActionOpens
{
    /// <summary>What it would do, step by step.</summary>
    Plan,

    /// <summary>The settings there are to choose from, and then the plan for the chosen one.</summary>
    Settings,

    /// <summary>A form, with its plan under it.</summary>
    Form,

    /// <summary>The tags and the note, which are kept by this program and change no service.</summary>
    Notes
}

/// <summary>
/// One thing that can be done to services. The buttons over the list, the menu of a row and the details are made from the
/// table of these, so a new action is a new line there, and it is offered, refused and explained the same way everywhere.
/// </summary>
/// <param name="Id">What the code and the tests call it. Never shown.</param>
/// <param name="WordKey">Its word on a button and in a menu.</param>
/// <param name="HintKey">What pressing it does, for somebody who points at it.</param>
public sealed record OfferedAction(string Id, string WordKey, string HintKey)
{
    internal ActionKind? Kind { get; init; }

    internal ActionOpens Opens { get; init; }

    /// <summary>The name of its picture and of the colour it is drawn in. Only the ones with a button of their own have them.</summary>
    public string Picture { get; init; } = string.Empty;

    public string Paint { get; init; } = string.Empty;

    /// <summary>The picture is drawn with a line and has nothing to fill.</summary>
    public bool Outlined { get; init; }

    /// <summary>It can lose what a service has not saved, and that is said where it is offered.</summary>
    public bool MayLoseData { get; init; }

    public string Word => Texts.Of(WordKey);

    public string Hint => Texts.Of(HintKey);
}

/// <summary>Every action there is, and where it stands.</summary>
internal static class OfferedActions
{
    internal static OfferedAction Start { get; } =
        new OfferedAction("actionStart", "gui.action.start", "gui.action.start.hint") { Kind = ActionKind.Start, Picture = "IconStart", Paint = "MeaningRunning" };

    internal static OfferedAction Stop { get; } =
        new OfferedAction("actionStop", "gui.action.stop", "gui.action.stop.hint") { Kind = ActionKind.Stop, Picture = "IconStop", Paint = "MeaningProblem" };

    internal static OfferedAction Restart { get; } =
        new OfferedAction("actionRestart", "gui.action.restart", "gui.action.restart.hint") { Kind = ActionKind.Restart, Picture = "IconRestart", Paint = "AccentText", Outlined = true };

    internal static OfferedAction StartType { get; } =
        new OfferedAction("actionStartType", "gui.action.startType", "gui.action.startType.hint") { Kind = ActionKind.SetStartType, Opens = ActionOpens.Settings };

    internal static OfferedAction Pause { get; } =
        new OfferedAction("actionPause", "gui.action.pause", "gui.action.pause.hint") { Kind = ActionKind.Pause };

    internal static OfferedAction Resume { get; } =
        new OfferedAction("actionResume", "gui.action.resume", "gui.action.resume.hint") { Kind = ActionKind.Resume };

    internal static OfferedAction Recovery { get; } =
        new OfferedAction("actionRecovery", "gui.action.recovery", "gui.action.recovery.hint") { Kind = ActionKind.SetRecovery, Opens = ActionOpens.Form };

    internal static OfferedAction Account { get; } =
        new OfferedAction("actionAccount", "gui.action.account", "gui.action.account.hint") { Kind = ActionKind.SetAccount, Opens = ActionOpens.Form };

    internal static OfferedAction Notes { get; } =
        new OfferedAction("actionNotes", "gui.action.notes", "gui.action.notes.hint") { Opens = ActionOpens.Notes };

    internal static OfferedAction ForceStop { get; } =
        new OfferedAction("actionForceStop", "gui.action.forceStop", "gui.action.forceStop.hint") { Kind = ActionKind.ForceStop, MayLoseData = true };

    internal static OfferedAction ForceRestart { get; } =
        new OfferedAction("actionForceRestart", "gui.action.forceRestart", "gui.action.forceRestart.hint") { Kind = ActionKind.ForceRestart, MayLoseData = true };

    /// <summary>The ones with a button over the list.</summary>
    internal static IReadOnlyList<OfferedAction> Main { get; } = [Start, Stop, Restart, StartType];

    /// <summary>The ones under "More", in groups with a line between them.</summary>
    internal static IReadOnlyList<IReadOnlyList<OfferedAction>> More { get; } =
        [[Pause, Resume], [Recovery, Account, Notes], [ForceStop, ForceRestart]];

    /// <summary>
    /// What is said of an action over what is picked: why it cannot be used, or what it does and to how many. The words on
    /// the buttons never change, because a button that grows under the pointer is pressed by mistake.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="picked">What is picked.</param>
    /// <param name="rights">Whether this window may carry a plan out.</param>
    internal static (bool May, string Tip) Offer(OfferedAction action, PickedServices picked, bool rights)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(picked);

        if (WhyNot.Of(action, picked) is { Length: > 0 } why)
        {
            return (false, why);
        }

        var some = action.Kind is ActionKind.Stop or ActionKind.Restart && picked.MayStop < picked.Running
            ? Texts.Of("gui.action.stop.some", picked.MayStop, picked.Running)
            : null;
        var needs = rights || action.Opens == ActionOpens.Notes ? null : Texts.Of("gui.action.needsRights");

        return (true, string.Join(" ", new[] { action.Hint, some, needs }.OfType<string>()));
    }

    /// <summary>"More" itself is closed only where nothing under it can be used.</summary>
    internal static (bool May, string Tip) OfferMore(PickedServices picked)
    {
        ArgumentNullException.ThrowIfNull(picked);

        return picked.Selection.AnyService || picked.Selection.Count == 1
            ? (true, Texts.Of("gui.action.more.hint"))
            : (false, WhyNot.Of(Recovery, picked));
    }
}
