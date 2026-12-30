namespace Bws.Gui;

/// <summary>
/// The list under the search box, as this window uses it. What a press in the box does is <see cref="SearchTyping"/>,
/// which the new window shares.
/// </summary>
public partial class MainWindow
{
    private SearchTyping? _typed;

    /// <summary>Made by whoever asks first: the overview puts the keyboard in the box before anything listens to it.</summary>
    private SearchTyping Typing => _typed ??= new SearchTyping(this, Search, _model);

    /// <summary>Puts the keyboard in the search box without opening the list - <see cref="SearchTyping.GiveTheKeyboard"/>.</summary>
    internal void GiveTheBoxTheKeyboard() => Typing.GiveTheKeyboard();
}
