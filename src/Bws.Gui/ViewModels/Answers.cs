using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Bws.Gui.ViewModels;

/// <summary>
/// What a view model last told the screen, answer by answer, so that it can say exactly what has moved since.
///
/// <b>INSTEAD OF A LIST OF NAMES WRITTEN BESIDE EVERY CHANGE.</b> The plan sheet works nearly everything it shows
/// out of a handful of fields, so one field moves a dozen answers at once. A name missing from a list written by
/// hand reddens nothing: the answer is right whenever it is asked for, and the screen was never told to ask. Here
/// nobody writes the list - every public answer is asked again, and the ones that differ are the list.
///
/// <b>ONLY WHAT MOVED, BECAUSE SAYING ALL OF IT IS DEAR.</b> Measured 2026-12-22 over a plan of 200 entries: asking
/// for every answer of the sheet takes 1-2 ms, and telling the screen that all of them changed takes 0.4 s,
/// because it builds every line of the plan again.
///
/// <b>SO A LIST HAS TO STAY THE SAME OBJECT UNTIL IT CHANGES</b>, which <see cref="Once{TAbout, TAnswer}"/> is for.
/// One built anew on every read would count as moved every time, and be drawn again every time.
/// </summary>
internal sealed class Answers
{
    /// <summary>Stands for an answer nobody has been told - none yet, or none that could be given.</summary>
    private static readonly object Untold = new();

    private readonly object _model;
    private readonly PropertyInfo[] _asked;
    private readonly object?[] _told;

    /// <param name="model">The model whose own public answers are watched - what it inherits is not.</param>
    internal Answers(object model)
    {
        ArgumentNullException.ThrowIfNull(model);

        _model = model;
        _asked = model.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        _told = [.. Enumerable.Repeat(Untold, _asked.Length)];
    }

    /// <summary>
    /// Names the answers that differ from what was last told, which from here on counts as told.
    ///
    /// <b>All of them asked before any is named.</b> Naming one can move another: a box on the screen that hears
    /// about its text may write it back, and that lands here again before the first call is done.
    ///
    /// <b>AN ANSWER THAT THROWS COSTS THE SCREEN THAT ONE ANSWER AND NO OTHER.</b> The sheet reports what was done
    /// to services, and a fault in one sentence must not take the rest of that report with it. It is named like one
    /// that moved, so the screen drops the old text, and again every time until it can be given. What it threw comes
    /// out once everything else has been said, to whoever changed the model - a binding would have dropped it into a
    /// trace nobody reads.
    /// </summary>
    /// <param name="name">Told the name of each answer that moved.</param>
    internal void Tell(Action<string> name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var now = new object?[_asked.Length];
        ExceptionDispatchInfo? thrown = null;

        for (var at = 0; at < now.Length; at++)
        {
            (now[at], var failure) = Ask(_asked[at]);
            thrown ??= failure;
        }

        var moved = new List<string>();

        for (var at = 0; at < now.Length; at++)
        {
            if (ReferenceEquals(now[at], Untold) || !Equals(now[at], _told[at]))
            {
                _told[at] = now[at];
                moved.Add(_asked[at].Name);
            }
        }

        moved.ForEach(name);
        thrown?.Throw();
    }

    /// <summary>One answer as it is now, or nothing that was ever told together with what it threw.</summary>
    private (object? Answer, ExceptionDispatchInfo? Failure) Ask(PropertyInfo answer)
    {
        try
        {
            return (answer.GetValue(_model, BindingFlags.DoNotWrapExceptions, null, null, null), null);
        }
#pragma warning disable CA1031 // Broad because it is thrown again, by Tell, once the other answers are out.
        catch (Exception failure)
        {
            return (Untold, ExceptionDispatchInfo.Capture(failure));
        }
#pragma warning restore CA1031
    }
}
