using Bws.Core.Planning;

namespace Bws.Gui.ViewModels;

/// <summary>
/// A form on the plan sheet: a question asked by filling it in, with the plan for what it says put under it each
/// time it settles. Two since 2026-11-30 - the recovery form (backlog 555 part a2) and the account form (part c).
///
/// <b>What the sheet needs from a form, and nothing more.</b> Whether something typed does not read, the ask it
/// makes of the entries, and whether a plan that stands may still not be carried out. Each form keeps its own
/// parts and its own words, and decides no rule the plan already decides - the plan under it says that.
/// </summary>
public abstract class SheetForm : Checked
{
    /// <summary>Said whenever what the form asks changes - the window works out the plan again.</summary>
    internal event EventHandler? Edited;

    /// <summary>Whether anything typed does not read - then there is no plan, and the sheet says so.</summary>
    public abstract bool HasProblem { get; }

    /// <summary>The ask with what the form says put into it, or nothing while the form asks nothing.</summary>
    /// <param name="asking">The entries the form writes to, as an ask of its kind with nothing in it yet.</param>
    internal abstract BulkAction? Asks(BulkAction asking);

    /// <summary>
    /// Why a plan that stands under the form may not be carried out yet - nothing when it may. Something the plan
    /// cannot say because it is never in a plan, such as a password.
    /// </summary>
    internal virtual string? Withholds(BulkPlan? plan) => null;

    /// <summary>Tells the window the form moved.</summary>
    protected void Tell() => Edited?.Invoke(this, EventArgs.Empty);
}
