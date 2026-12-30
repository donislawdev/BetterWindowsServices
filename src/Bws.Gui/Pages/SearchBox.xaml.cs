using System.Windows;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>The search box of the list. What typing, choosing and saving do is wired from outside, see <see cref="ISearchField"/>.</summary>
public partial class SearchBox : UserControl, ISearchField
{
    public SearchBox()
    {
        InitializeComponent();
        QueryBox.LostKeyboardFocus += (_, _) => Commit();
        GuideIt.Click += (_, _) => OpenGuide();
    }

    TextBox ISearchField.Box => QueryBox;

    ListBox ISearchField.List => Suggestions;

    SearchGuide ISearchField.GuideCard => Guide;

    Button ISearchField.SaveButton => SaveIt;

    SaveSearchSheet ISearchField.SaveSheet => Sheet;

    bool ISearchField.Holds(object? pressed) =>
        pressed is DependencyObject node && (Trees.Within(node, Field) || Trees.Within(node, Under.Child));

    void ISearchField.Commit() => Commit();

    /// <summary>Hands over what is in the box now, without the moment the binding waits for the next letter.</summary>
    internal void Commit() => QueryBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

    /// <summary>The keyboard to the box, with everything in it chosen, so that the next letter starts a new search.</summary>
    internal void Begin()
    {
        QueryBox.Focus();
        QueryBox.SelectAll();
    }

    /// <summary>The keyboard behind the last letter, where somebody goes on typing.</summary>
    internal void ToTheEnd()
    {
        QueryBox.Focus();
        QueryBox.CaretIndex = QueryBox.Text.Length;
    }

    internal bool OpenGuide() => DataContext is MainViewModel model && SearchTyping.OpenGuide(this, model);
}
