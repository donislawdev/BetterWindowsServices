namespace Bws.Core.Planning;

/// <summary>
/// The asks no person can make, refused loudly before anything is looked at. A file of its own since 2026-11-30, when the
/// account change took the builder past the length ceiling - these are about the SHAPE of the ask rather than about the
/// machine, which is the seam the method was cut out of Build along in the first place.
/// </summary>
public sealed partial class PlanBuilder
{
    /// <summary>
    /// The two asks no person can make, refused loudly before anything is looked at. Out of Build on
    /// 2026-09-24, when the second arrived and Build went past the length ceiling - both are about the
    /// SHAPE of the ask rather than about the machine, which is the seam.
    /// </summary>
    private static void ThrowIfNobodyCouldAsk(ServiceAction action)
    {
        if (action.Kind == ActionKind.SetStartType && action.To is null)
        {
            // NOT A REFUSAL A PERSON CAN MEET, and that is why it is loud here rather than a
            // problem in the plan. Neither interface can produce it - the command line turns it
            // back in Refusals.AboutTheAsk and the window only ever offers the four settings - so
            // a sentence for it would be user-facing text nobody could ever read, which this
            // project treats as a lie of its own.
            //
            // What it is instead is a shape the types allow: PlanStep.To is optional because a
            // stop and a start have no start type to carry, and nothing tied the one operation
            // that needs it to having one. Three places dereference it with a bang, and the worst
            // of them is PlanRunner.Configure - which would throw HALFWAY THROUGH A RUN, after
            // earlier steps had already changed the machine. Same argument as PlanRunner.Run
            // makes about a plan with problems: caught before anything happens rather than
            // discovered while it is happening.
            throw new ArgumentException(
                "Setting a start type needs a start type. A SetStartType action without one cannot "
                + "be planned - the step would have nothing to write.",
                nameof(action));
        }

        if (action.AlsoStop && action is not { Kind: ActionKind.SetStartType, To: StartSetting.Disabled })
        {
            // THE SAME KIND OF LOUD AS THE ONE ABOVE, AND FOR THE SAME REASON. The stop is offered
            // under the one sentence that says a disabled entry keeps running - the window shows the
            // offer nowhere else and the command line refuses --stop beside any other word - so a
            // stop riding on anything else is a shape no person can reach. Planning it quietly would
            // be this builder inventing an ask: "make it automatic and stop it" means nothing anybody
            // was shown.
            throw new ArgumentException(
                "A stop rides only on a startup setting of Disabled - that is the one setting that "
                + "leaves a running entry running and says so.",
                nameof(action));
        }
    }
}
