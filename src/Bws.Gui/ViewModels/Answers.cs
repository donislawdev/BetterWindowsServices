using System.Reflection;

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
    /// <summary>Stands for an answer nobody has been told yet, so the first call names every one of them.</summary>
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
    /// The names of the answers that differ from what was last told, which from here on counts as told.
    ///
    /// <b>All of them asked before any counts as told or is named.</b> An answer that throws leaves nothing marked as
    /// told that the screen never heard. And naming one can move another: a box on the screen that hears about its
    /// text may write it back, and that lands here again before the first call is done.
    /// </summary>
    internal IReadOnlyList<string> Moved()
    {
        // Not wrapped, so an answer that cannot be given is reported as what it is, to whoever changed the model.
        // A binding asking the same question would drop it into a trace nobody reads.
        object?[] now = [.. _asked.Select(one => one.GetValue(_model, BindingFlags.DoNotWrapExceptions, null, null, null))];
        var moved = new List<string>();

        for (var at = 0; at < now.Length; at++)
        {
            if (!Equals(now[at], _told[at]))
            {
                _told[at] = now[at];
                moved.Add(_asked[at].Name);
            }
        }

        return moved;
    }
}
