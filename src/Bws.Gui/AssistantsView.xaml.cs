using System.Windows;
using System.Windows.Controls;

namespace Bws.Gui;

/// <summary>The card about AI assistants on the settings page - the markup says the rest.</summary>
public partial class AssistantsView : UserControl
{
    public AssistantsView() => InitializeComponent();

    /// <summary>Somebody asked for the text for their app on the clipboard.</summary>
    internal event EventHandler<PlanView.CommandAsked>? CopyRequest;

    internal Button Copy => CopyButton;

    internal TextBox Snippet => SnippetField;

    private void CopyRequested(object sender, RoutedEventArgs e) => CopiedWord.Ask(this, e, CopyRequest);
}
