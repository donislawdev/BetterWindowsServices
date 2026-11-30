using System.Windows;
using System.Windows.Controls;
using Bws.Gui.ViewModels;

namespace Bws.Gui;

/// <summary>
/// The password box of the account form, which WPF will not bind - everything else the form means is in
/// <see cref="AccountForm"/>, which has no window (GUI rule 15).
///
/// <b>The box's text is never read as a string.</b> Each key hands the form <see cref="PasswordBox.SecurePassword"/>,
/// a protected copy, and the form turns it into the run's password at the press. A new form empties the box - a
/// password typed for one entry must never stand in the form of the next - and the form that leaves lets its copy go.
/// </summary>
public partial class AccountFormView : UserControl
{
    public AccountFormView() => InitializeComponent();

    /// <summary>Where the keyboard lands when the sheet opens on the form: the first option, top of the Tab order.</summary>
    internal Control WayIn => FirstOption;

    private void PasswordTyped(object sender, RoutedEventArgs e)
    {
        if (DataContext is AccountForm form)
        {
            // SecurePassword is a new copy on every read, and this is its owner - the form keeps a copy of its own.
            using var typed = Password.SecurePassword;
            form.Keep(typed);
        }
    }

    private void FormChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is AccountForm gone)
        {
            gone.Forget();
        }

        Password.Clear();
    }
}
