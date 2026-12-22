using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>The answer of a check, under the question - the markup says the rest.</summary>
public partial class CheckAnswerView : UserControl
{
    public CheckAnswerView()
    {
        InitializeComponent();

        // By name, with the mark on the heading saying so - the order the list opens in.
        FirstSort.Keep(Lines, nameof(CheckRow.DisplayName), ListSortDirection.Ascending);
    }

    /// <summary>Somebody asked for the list of exactly these entries.</summary>
    internal event EventHandler? ShowRequest;

    /// <summary>Somebody asked for the command on the clipboard.</summary>
    internal event EventHandler<PlanView.CommandAsked>? CopyRequest;

    private void ShowThese(object sender, RoutedEventArgs e) => ShowRequest?.Invoke(this, EventArgs.Empty);

    private void CopyCommandRequested(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button pressed || pressed.Tag is not string command)
        {
            return;
        }

        CopyRequest?.Invoke(this, new PlanView.CommandAsked(command));
        CopiedWord.SaySoOn(pressed);
    }
}
