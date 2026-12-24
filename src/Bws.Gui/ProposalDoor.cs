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
/// this account can start this window with the same argument. <b>Except after a restart of this window</b>, which
/// brings the proposal along: a window with administrator rights may run as another account, whose own file says
/// nothing about what this person allowed, and the person has seen the plan already.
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

    private readonly MainViewModel _model;
    private readonly PlanDoors _plans;
    private readonly Func<AssistantAccessReading> _access;

    private AssistantProposal? _shown;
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

    /// <summary>Everything the window that replaces this one is started with.</summary>
    internal IReadOnlyList<string> CarriedBy(HandOver handed) => handed.Arguments(Now);

    /// <summary>Opens the plan of what this window was started with, or says why it does not.</summary>
    /// <param name="proposed">The proposal, when the window was started with one.</param>
    /// <param name="refused">Whether there was one that could not be read.</param>
    /// <param name="again">Whether another window of this program had it on its screen and was restarted.</param>
    internal async Task Take(AssistantProposal? proposed, bool refused, bool again)
    {
        if (refused)
        {
            _model.Says.AboutTheHandOver(Texts.Of("gui.proposal.unreadable"));
        }

        if (proposed is null)
        {
            return;
        }

        if (await Refusal(proposed, again).ConfigureAwait(true) is { } refusal)
        {
            LetGo();
            _model.Says.AboutTheHandOver(refusal);

            return;
        }

        _shown = proposed;
        SayItIsOnScreen(proposed);
        LetGoOnceDecided();

        await Task.Delay(BeforeThePress).ConfigureAwait(true);
        _reason?.Arrived(justNow: false);
    }

    /// <summary>Puts the plan on the sheet, or answers with the sentence that says why not.</summary>
    private async Task<string?> Refusal(AssistantProposal proposed, bool again)
    {
        // The window before this one may still be closing, and holds the mutex until it is gone.
        if (!Claim() && !again)
        {
            return Texts.Of("gui.proposal.another");
        }

        var plan = await _model.PlanAsync(proposed.Action).ConfigureAwait(true);
        var risks = AssistantRules.Risks(plan);

        if (!again && _access().Reach is var reach && reach < AssistantRules.Needs(plan))
        {
            return reach < AssistantReach.Change ? Texts.Of("gui.proposal.notAllowed") : Texts.Of("gui.proposal.notRisky");
        }

        _reason = new SheetReason(Because(risks));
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

    /// <summary>Takes the mutex of a waiting plan - false when another window holds it.</summary>
    private bool Claim()
    {
        try
        {
            _waiting = new Mutex(initiallyOwned: false, AssistantProposal.Waiting, out var first);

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
