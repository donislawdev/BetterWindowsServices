using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bws.Gui;

/// <summary>The details of one service, for somebody who picked it in the list.</summary>
public partial class PaneOneView : UserControl
{
    /// <summary>A path may be broken after every one of these. The space has no width, and a copied path does not have it.</summary>
    private const char Breaks = (char)0x200B;

    public PaneOneView()
    {
        InitializeComponent();

        CloseButton.Click += (_, _) => Closes?.Invoke();
        NotesButton.Click += (_, _) => Asked?.Invoke(OfferedActions.Notes, NotesButton);
        OpenFolder.Click += (_, _) => Folder?.Invoke(Pane!.File.Path);
        Facts.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
        {
            if (e.OriginalSource is ButtonBase { DataContext: PaneFact { Action: { } action } } button)
            {
                Asked?.Invoke(action, button);
            }
        }));
        Tied.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) => Follow(e.OriginalSource)));


        // Not the click: a screen reader turns the button over without one.
        AboutAll.Checked += (_, _) => Unfold(all: true);
        AboutAll.Unchecked += (_, _) => Unfold(all: false);
        Lines.SizeChanged += (_, e) => Refold(e.WidthChanged);
        DataContextChanged += (_, e) => Watch(e.OldValue as PaneOne, e.NewValue as PaneOne);
    }

    internal Action? Closes { get; set; }

    /// <summary>Somebody wants to change one of the settings.</summary>
    internal Action<OfferedAction, ButtonBase>? Asked { get; set; }

    /// <summary>Somebody wants to see a service this one is tied to.</summary>
    internal Action<string>? Goes { get; set; }

    /// <summary>Somebody wants all of them in the list.</summary>
    internal Action<PaneTie>? Lists { get; set; }

    internal Action<string>? Folder { get; set; }

    private PaneOne? Pane => DataContext as PaneOne;

    private void Follow(object source)
    {
        switch ((source as FrameworkElement)?.DataContext)
        {
            case TiedService one:
                Goes?.Invoke(one.ServiceName);
                break;
            case TieShown all:
                Lists?.Invoke(all.Said);
                break;
        }
    }

    private void Watch(PaneOne? before, PaneOne? now)
    {
        before?.PropertyChanged -= Heard;
        now?.PropertyChanged += Heard;
        Heard(now, new PropertyChangedEventArgs(string.Empty));
    }

    private void Heard(object? sender, PropertyChangedEventArgs changed)
    {
        if (Pane is not { } pane)
        {
            return;
        }

        // By the name Windows knows it by, because two services can be shown under the same words.
        if (changed.PropertyName is "" or nameof(PaneOne.ServiceName))
        {
            Body.ScrollToTop();
            Unfold(all: false);
        }

        Refold(changed.PropertyName == nameof(PaneOne.About));

        if (changed.PropertyName is "" or nameof(PaneOne.File))
        {
            ShowTheFile(pane.File);
        }

        if (changed.PropertyName is "" or nameof(PaneOne.Changes) or nameof(PaneOne.EveryChange))
        {
            EveryChange.Content = pane.EveryChange ? Texts.Of("gui.pane.about.less") : pane.Changes.Rest;
            EveryChange.Visibility = pane.EveryChange || pane.Changes.Rest.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (changed.PropertyName is "" or nameof(PaneOne.EveryValue))
        {
            EveryValue.Content = pane.EveryValue ? Texts.Of("gui.pane.values.hide") : Texts.Of("gui.pane.values.show");
        }
    }

    private void ShowTheFile(PaneFile file)
    {
        Command.Text = file.Command.Replace("\\", "\\" + Breaks, StringComparison.Ordinal);
        FileButtons.Visibility = file.Path.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        OpenFolder.Visibility = file.OnThisComputer ? Visibility.Visible : Visibility.Collapsed;
        Trust.Visibility = file.Trusted is null ? Visibility.Collapsed : Visibility.Visible;
        Trust.SetResourceReference(Icon.PictureProperty, file.Trusted == true ? "IconShield" : "IconWarning");
        Trust.SetResourceReference(Icon.ForegroundProperty, file.Trusted == true ? "MeaningRunning" : "MeaningWarning");
    }

    private void Refold(bool needed)
    {
        if (needed)
        {
            Unfold(AboutAll.IsChecked == true);
        }
    }

    /// <summary>
    /// A long description takes a few lines until somebody wants all of it. The button is there only where something is cut
    /// off, which is asked of a copy of the words that is free to be as tall as it likes, in the width of the panel. The
    /// words themselves have none while there are none of them.
    /// </summary>
    private void Unfold(bool all)
    {
        if (all)
        {
            About.MaxHeight = double.PositiveInfinity;
        }
        else
        {
            About.SetResourceReference(MaxHeightProperty, "HeightAbout");
        }

        var free = new TextBlock { Text = Pane?.About, Style = About.Style };
        free.Measure(new Size(Math.Max(1, Lines.ActualWidth), double.PositiveInfinity));

        AboutAll.IsChecked = all;
        AboutAll.Content = all ? Texts.Of("gui.pane.about.less") : Texts.Of("gui.pane.about.all");
        AboutAll.Visibility = Lines.ActualWidth > 0 && free.DesiredSize.Height > (double)FindResource("HeightAbout") ? Visibility.Visible : Visibility.Collapsed;
    }
}
