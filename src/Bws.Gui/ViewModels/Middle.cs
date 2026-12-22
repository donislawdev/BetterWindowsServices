using System.ComponentModel;

namespace Bws.Gui.ViewModels;

/// <summary>What has the middle of the window, where the list is when nothing else is.</summary>
public enum MiddleView
{
    /// <summary>Nothing in front of it, so the list.</summary>
    List,

    /// <summary>The summary of this machine a new profile opens on.</summary>
    Overview,

    /// <summary>A comparison of two snapshots, or of one with this machine.</summary>
    Comparison,

    /// <summary>The form before a snapshot is taken.</summary>
    SnapshotForm,

    /// <summary>The change history of the whole machine.</summary>
    History,

    /// <summary>The tags and note of one entry.</summary>
    Notes,

    /// <summary>The check of what the list shows.</summary>
    Check
}

/// <summary>
/// Something that can stand where the list was. It knows about itself only - what it shows, and how to go -
/// and never about the others, which are <see cref="Middle"/>'s.
/// </summary>
internal interface IMiddleView : INotifyPropertyChanged
{
    /// <summary>What of it stands there now, or <see cref="MiddleView.List"/> while nothing of it does.</summary>
    MiddleView Stands { get; }

    /// <summary>The choices over its table, for a view that has one - what Ctrl+F searches and Escape empties first.</summary>
    IRowChoices? Choices => null;

    /// <summary>
    /// Takes it away - true when it was there. Asked also while it is not: a comparison still being read has
    /// to hear that somebody went elsewhere (<see cref="Snapshotting.PutAway"/>).
    /// </summary>
    bool PutAway();
}

/// <summary>
/// Who has the middle of the window. ONE VIEW AT A TIME, AND THE NEWER ONE WINS - somebody who asked for the
/// change history while a comparison was up asked for the history.
///
/// <b>ONE PLACE FOR THAT RULE.</b> Each view used to name all the others, in the method that opened it, in the
/// wiring of the window and in the question whether the list is on screen - six places, and a view missing from
/// any one of them stood there together with another. A new view implements <see cref="IMiddleView"/> and joins
/// the row handed in here, and the rule holds for it without another line.
///
/// <b>It hears an arrival rather than being told of one</b>, so nothing that opens a view can forget to say so.
/// A view raises its change as it always did, and this puts the others away.
///
/// <b>The pages of the bar are not views here</b> (<see cref="Tabs"/>): a page takes the whole window, and asks
/// for the middle to be cleared as it arrives.
/// </summary>
public sealed class Middle : Observable
{
    private readonly IReadOnlyList<IMiddleView> _views;
    private readonly Action _moved;
    private MiddleView _told;

    /// <param name="views">
    /// Every view that can stand there. The order decides only the instant in which one has arrived and
    /// another has not gone yet.
    /// </param>
    /// <param name="moved">
    /// Tells the list's model, so the line under the window says again whether it may speak about a list.
    /// </param>
    internal Middle(IReadOnlyList<IMiddleView> views, Action moved)
    {
        _views = views;
        _moved = moved;

        foreach (var view in views)
        {
            view.PropertyChanged += (_, _) => Heard(view);
        }
    }

    /// <summary>
    /// What stands there. Read from the views each time rather than kept, so it cannot disagree with them -
    /// a view may ask it in the middle of its own change, before this has heard of it.
    /// </summary>
    public MiddleView Stands => Up?.Stands ?? MiddleView.List;

    /// <summary>The choices over the table standing there, or nothing while it is the list or a view without a table.</summary>
    internal IRowChoices? Choices => Up?.Choices;

    private IMiddleView? Up => _views.FirstOrDefault(view => view.Stands != MiddleView.List);

    /// <summary>
    /// Escape's step: what somebody opened over the list goes, and the list is back - true when there was one.
    ///
    /// <b>NOT THE OVERVIEW.</b> It is the first screen of a new profile rather than something opened over the
    /// list, and it has two ways out of its own that also write down that it was seen.
    /// </summary>
    internal bool PutAway() => _views.Where(view => view is not OverviewScreen).Any(view => view.PutAway());

    /// <summary>Everything goes, the overview with it - what a page or a press on a list's tab asks for.</summary>
    internal void Clear() => PutAwayExcept(null);

    private void PutAwayExcept(IMiddleView? staying)
    {
        foreach (var view in _views.Where(view => !ReferenceEquals(view, staying)))
        {
            view.PutAway();
        }
    }

    /// <summary>
    /// A view changed: if it has just arrived, the others go, and then - once, when it is settled - everybody
    /// is told what stands there now. Putting one away comes back here, and finds the arrived one standing.
    /// </summary>
    private void Heard(IMiddleView view)
    {
        if (view.Stands is not MiddleView.List and var arrived && arrived != _told)
        {
            PutAwayExcept(view);
        }

        if (Stands is var stands && stands != _told)
        {
            _told = stands;
            Raise(nameof(Stands));
            _moved();
        }
    }
}
