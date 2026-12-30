using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>
/// A search field with everything that opens from it, as the code that listens to it needs it: the list of
/// suggestions, the guide to the language and the sheet that saves a search.
///
/// <b>Between two views and one behaviour.</b> The window of 0.7.0 and the new one draw the field differently, and
/// what a press in it does is the same - <see cref="SearchTyping"/>, <see cref="SavedSearches"/>. When the old
/// window goes, the new field is the only one left and this can go with it.
/// </summary>
internal interface ISearchField
{
    /// <summary>The box somebody types into.</summary>
    TextBox Box { get; }

    /// <summary>The rows offered under it.</summary>
    ListBox List { get; }

    /// <summary>The fields of the language, under the rows while they are the guide.</summary>
    SearchGuide GuideCard { get; }

    /// <summary>Opens the sheet that saves the search in the box.</summary>
    Button SaveButton { get; }

    /// <summary>That sheet.</summary>
    SaveSearchSheet SaveSheet { get; }

    /// <summary>Whether a press landed in the field or in the list under it - the two places that keep the list open.</summary>
    bool Holds(object? pressed);

    /// <summary>Hands what is in the box to the model now, rather than after the pause that ends typing.</summary>
    void Commit();
}
