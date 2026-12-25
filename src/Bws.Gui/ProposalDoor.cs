using System.ComponentModel;
using Bws.Core.Assistants;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// A change an AI assistant asked for through <c>bws mcp</c>, on its way onto the plan sheet of this window.
///
/// <para>
/// <b>It opens a question and does nothing else.</b> The plan is worked out here, from what this window read, and the
/// person presses the button or closes the sheet (owner's decision, 2026-12-24).
/// </para>
/// <para>
/// <b>What the assistant may do is looked up here again</b> and not believed because <c>bws</c> looked: any program of
/// this account can start this window with the same argument. <b>After "Restart as admin" the window goes by what the
/// one before it was allowed</b>: it may run as another account, whose own file says nothing about this person's
/// choice. Only a window with administrator rights does that, because Windows asked the person before it opened.
/// </para>
/// <para>
/// <b>One proposed plan waits at a time.</b> For as long as it does, this window holds the mutex <c>bws</c> looks for.
/// </para>
/// </summary>
internal sealed class ProposalDoor
{
    /// <summary>
    /// How long the button stays off once the plan is on the screen. The sheet comes up by itself, over a list
    /// somebody may just be clicking in, and a click that was meant for the list may not carry a plan out. A person
    /// needs longer than this to read one line of it, so nobody waits for the button.
    /// </summary>
    private static readonly TimeSpan BeforeThePress = TimeSpan.FromSeconds(1);

    /// <summary>How often a window that replaces one looks whether that one is gone, and how long it waits in between.</summary>
    private const int Looks = 8;
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(250);

    private readonly MainViewModel _model;
    private readonly PlanDoors _plans;
    private readonly Func<AssistantAccessReading> _access;

    private AssistantProposal? _shown;
    private AssistantReach _allowed;
    private SheetReason? _reason;
    private Mutex? _waiting;

    internal ProposalDoor(MainViewModel model, PlanDoors plans, Func<AssistantAccessReading> access)
    {
        _model = model;
        _plans = plans;
        _access = access;

        model.Planned.PropertyChanged += SheetMoved;
    }

    /// <summary>
    /// The mutex this window holds while a proposed plan is open. Another one only in a test, for the reason
    /// AssistantWindow of the command line gives.
    /// </summary>
    internal string HeldAs { get; set; } = AssistantProposal.Waiting;

    /// <summary>
    /// The proposal on the sheet as it stands now, with what the person changed in it - for a restart of this window,
    /// which opens the same sheet again. Nothing once the plan was carried out or the sheet was closed.
    /// </summary>
    internal AssistantProposal? Now
    {
        get
        {
            if (_shown is not { } proposed)
            {
                return null;
            }

            var asked = _model.Planned.Question is { } question ? question.Form.Asks(question.Asking) : _plans.Behind?.Action;

            return asked is not null && AssistantProposal.Fits(asked) ? proposed with { Action = asked } : proposed;
        }
    }

    /// <summary>
    /// How far an assistant may go in the window that replaces this one, with the proposal on its sheet: as far as it
    /// was allowed here, and at least as far as the plan on the sheet goes. The person has that one in front of them,
    /// and may have made it a risky one by taking an offer on it.
    /// </summary>
    internal AssistantReach? Allowed =>
        _shown is null ? null
        : _model.Planned.Plan is { } plan && AssistantRules.Needs(plan) is var needed && needed > _allowed ? needed
        : _allowed;

    /// <summary>Everything the window that replaces this one is started with.</summary>
    internal IReadOnlyList<string> CarriedBy(HandOver handed) => handed.Arguments(Now);

    /// <summary>Opens the plan of what this window was started with, or says why it does not.</summary>
    /// <param name="proposed">The proposal, when the window was started with one.</param>
    /// <param name="refused">Whether there was one that could not be read.</param>
    /// <param name="before">
    /// How far an assistant was allowed to go in the window this one replaces, when that one had the proposal on its
    /// sheet (<see cref="Allowed"/>).
    /// </param>
    internal async Task Take(AssistantProposal? proposed, bool refused, AssistantReach? before = null)
    {
        if (refused)
        {
            _model.Says.AboutTheHandOver(Texts.Of("gui.proposal.unreadable"));
        }

        if (proposed is null)
        {
            return;
        }

        if (await Refusal(proposed, before).ConfigureAwait(true) is { } refusal)
        {
            LetGo();
            _model.Says.AboutTheHandOver(refusal);

            return;
        }

        _shown = proposed;
        LetGoOnceDecided();

        // The form of an account waits for its plan with the sheet already open, so the person may have closed it.
        if (_shown is null)
        {
            return;
        }

        SayItIsOnScreen(proposed);

        await Task.Delay(BeforeThePress).ConfigureAwait(true);
        _reason?.Arrived(justNow: false);
    }

    /// <summary>Puts the plan on the sheet, or answers with the sentence that says why not.</summary>
    private async Task<string?> Refusal(AssistantProposal proposed, AssistantReach? before)
    {
        // Any program of this account can start a window with both arguments, so without the rights the file decides.
        var brought = _model.Planned.Elevated ? before : null;

        if (!await Claim(looks: before is not null && brought is null ? Looks : 1).ConfigureAwait(true) && brought is null)
        {
            return Texts.Of("gui.proposal.another");
        }

        var plan = await _model.PlanAsync(proposed.Action).ConfigureAwait(true);

        // Asked of this plan, which may be another one than the window before it had: the computer moves meanwhile.
        _allowed = brought ?? _access().Reach;

        if (_allowed < AssistantRules.Needs(plan))
        {
            return _allowed < AssistantReach.Change ? Texts.Of("gui.proposal.notAllowed") : Texts.Of("gui.proposal.notRisky");
        }

        _reason = new SheetReason(on => Because(on is null ? [] : AssistantRules.Risks(on)));
        _reason.Arrived(justNow: true);

        return await _plans.OpenProposed(plan, _reason).ConfigureAwait(true) ? null : Texts.Of("gui.proposal.nothing");
    }

    /// <summary>Lets the mutex go, when the plan no longer waits for anybody.</summary>
    internal void LetGo()
    {
        _shown = null;
        _reason = null;
        _waiting?.Dispose();
        _waiting = null;
    }

    private void SheetMoved(object? sender, PropertyChangedEventArgs moved) => LetGoOnceDecided();

    /// <summary>
    /// Lets go when the plan was carried out, when the sheet was closed, and when the person asked for a plan of their
    /// own over it - the list beside the sheet stays usable, and what they ask for is not an assistant's.
    /// </summary>
    private void LetGoOnceDecided()
    {
        var sheet = _model.Planned;

        if (_shown is not null && (!sheet.Showing || sheet.HasResult || !ReferenceEquals(sheet.OpenedFor, _reason)))
        {
            LetGo();
        }
    }

    /// <summary>
    /// Takes the mutex of a waiting plan - false when another window holds it. A window that replaces one looks more
    /// than once, because the one before it may still be closing.
    /// </summary>
    private async Task<bool> Claim(int looks)
    {
        while (!Took())
        {
            if (--looks == 0)
            {
                return false;
            }

            // A handle of our own would keep the name alive after the window that holds it is gone.
            _waiting?.Dispose();
            _waiting = null;

            await Task.Delay(BetweenLooks).ConfigureAwait(true);
        }

        return true;
    }

    private bool Took()
    {
        try
        {
            _waiting = new Mutex(initiallyOwned: false, HeldAs, out var first);

            return first;
        }
        catch (Exception held) when (held is UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            // A window with administrator rights holds it, and this one may not even look at it.
            return false;
        }
    }

    /// <summary>Tells <c>bws</c>, which waits for this for a moment. It may be gone, and nothing here depends on it.</summary>
    private static void SayItIsOnScreen(AssistantProposal proposed)
    {
        try
        {
            _ = EventWaitHandle.TryOpenExisting(proposed.OnScreen, out var found);

            using var onScreen = found;
            _ = onScreen?.Set();
        }
        catch (UnauthorizedAccessException)
        {
            // Another account started bws. It says by itself that it did not hear from the window.
        }
    }

    /// <summary>
    /// Who asked, and what about the plan the sheet does not say by itself. That a process ends, that Windows needs a
    /// service and that an account changes stand on the sheet anyway, as warnings, as steps and in the title.
    /// </summary>
    internal static string Because(IReadOnlyList<AssistantRiskFound> risks) => string.Join(
        " ", [Texts.Of("gui.proposal.because"), .. risks.Select(Said).OfType<string>()]);

    private static string? Said(AssistantRiskFound found)
    {
        var names = string.Join(", ", found.ServiceNames);

        return found.Risk switch
        {
            AssistantRisk.RunsAProgram => Texts.Of("gui.proposal.risk.runsAProgram", names),
            AssistantRisk.RestartsTheComputer => Texts.Of("gui.proposal.risk.restartsTheComputer", names),
            AssistantRisk.WeakensProtection => Texts.Of("gui.proposal.risk.weakensProtection", names),
            AssistantRisk.OpensToOthers => Texts.Of("gui.proposal.risk.opensToOthers", names),
            _ => null
        };
    }
}
