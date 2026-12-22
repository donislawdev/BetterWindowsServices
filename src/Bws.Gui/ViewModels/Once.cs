namespace Bws.Gui.ViewModels;

/// <summary>
/// An answer worked out once for what it is about, and handed out again until it is asked about something else.
///
/// <b>For the lists on the plan sheet</b>, which several bindings read and which are dear to draw. The same object
/// each time is what lets <see cref="Answers"/> see that a list has not moved.
///
/// <b>Keyed by what it is about rather than cleared by whoever changes it</b>, so there is no moment at which it can
/// hold the lines of one plan under the steps of another. The last answer stays until the next question, which for a
/// sheet put away is the text of one plan.
/// </summary>
/// <param name="work">Works the answer out. Asked once for each new thing it is about.</param>
internal sealed class Once<TAbout, TAnswer>(Func<TAbout, TAnswer> work)
{
    private (TAbout About, TAnswer Answer)? _kept;

    /// <summary>The answer about this, worked out now only when the last one was about something else.</summary>
    internal TAnswer For(TAbout about)
    {
        if (_kept is not { } kept || !EqualityComparer<TAbout>.Default.Equals(kept.About, about))
        {
            kept = (about, work(about));
            _kept = kept;
        }

        return kept.Answer;
    }
}
