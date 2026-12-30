using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Bws.Gui.Tests;

/// <summary>
/// Shows a part of the new window in a window nobody sees, with the real look: the same files, read the same way, as
/// the program reads them.
///
/// <b>In a real window and not only laid out</b>, because a part that was never loaded behaves differently: it hears no
/// change of the look and has no place on the screen to tell a reader of it.
/// </summary>
internal sealed class LookHost : IDisposable
{
    /// <summary>A window for messages only. It is never on the desktop and never takes the keyboard from anybody.</summary>
    private static readonly IntPtr Nowhere = new(-3);

    /// <summary>WS_POPUP: a window that is only its content.</summary>
    private const int Popup = int.MinValue;

    private const double Tall = 600;

    /// <summary>Lent to the application as the program does it, because a template looks up its names there and nowhere else.</summary>
    private readonly ResourceDictionary _look = [];

    private readonly HwndSource _window;
    private readonly Border _root;

    /// <summary>
    /// Holds the resources of the application for as long as the tests run. Two older tests give them to an element of
    /// their own. WPF remembers such an owner weakly, and once the last one was collected, the next file added to the
    /// resources ends the whole program without a word about why (2026-12-30, only on machines with four cores).
    /// </summary>
    private static FrameworkElement? _holds;

    private LookHost(double wide, LookChoice choice)
    {
        _holds ??= new FrameworkElement { Resources = Application.Current.Resources };

        // Windows older tests left open would put on the new look as well, all of them and at every change of it. On four
        // cores that never came to rest.
        foreach (var older in Application.Current.Windows.Cast<Window>().ToList())
        {
            older.Close();
        }

        _root = new Border { Width = wide, Height = Tall };
        // The words first, while nobody uses the dictionary. Put into one the application holds, every single word makes all
        // windows older tests left open look for their resources again, and four cores of CI never got to the end of it.
        App.PutTheWordsIn(_look);
        // Before the look is read into it: a file that is read looks for the names of the ones before it.
        Application.Current.Resources.MergedDictionaries.Add(_look);
        Look.Begin(_look, choice);
        _root.SetResourceReference(Border.BackgroundProperty, "SurfacePage");
        // As large as what it holds, in the pixels of whichever screen the test runs on, and with no frame around it.
        _window = new HwndSource(new HwndSourceParameters("bws tests") { ParentWindow = Nowhere, WindowStyle = Popup })
        {
            RootVisual = _root,
            SizeToContent = SizeToContent.WidthAndHeight,
        };
    }

    /// <summary>Shows what is made here. It is made after the look is there, on the thread of the window.</summary>
    internal static (LookHost Host, T Shown) Of<T>(Func<T> make, LookChoice? choice = null, double wide = 1000)
        where T : FrameworkElement
    {
        // The words and the application of the tests, which the packed files are read through.
        _ = WpfHost.Resources;
        var made = WpfHost.On(() =>
        {
            var host = new LookHost(wide, choice ?? new LookChoice());
            var shown = make();
            host._root.Child = shown;

            return (host, shown);
        });

        try
        {
            WpfHost.Settled();
        }
        catch (InvalidOperationException)
        {
            made.host.Dispose();
            throw;
        }

        return made;
    }

    /// <summary>Takes the part off the screen, as when somebody goes to another page.</summary>
    internal void Leave()
    {
        WpfHost.On(() => _root.Child = null);
        WpfHost.Settled();
    }

    internal void Return(FrameworkElement shown)
    {
        WpfHost.On(() => _root.Child = shown);
        WpfHost.Settled();
    }

    /// <summary>Our own files of the look, without those of the library.</summary>
    internal IEnumerable<ResourceDictionary> Files =>
        _look.MergedDictionaries.Where(one => one.Source?.OriginalString.Contains("component/Look/", StringComparison.Ordinal) == true);

    /// <summary>The window as another program sees it, which is how a reader of the screen meets it.</summary>
    internal AutomationElement FromOutside() => AutomationElement.FromHandle(WpfHost.On(() => _window.Handle));

    /// <summary>What is on the screen now, a pixel for every unit.</summary>
    internal BitmapSource Picture() => WpfHost.On(() =>
    {
        var picture = new RenderTargetBitmap((int)_root.Width, (int)_root.Height, 96, 96, PixelFormats.Pbgra32);
        picture.Render(_root);
        picture.Freeze();

        return picture;
    });

    /// <summary>How many pixels of this part of the screen have exactly this colour.</summary>
    internal int Count(Rect where, string brush)
    {
        var picture = Picture();
        var part = new Int32Rect((int)where.X, (int)where.Y, (int)where.Width, (int)where.Height);
        var pixels = new uint[part.Width * part.Height];
        picture.CopyPixels(part, pixels, part.Width * 4, 0);
        var colour = WpfHost.On(() => ((SolidColorBrush)Look.Brush(brush)).Color);
        var wanted = ((uint)colour.A << 24) | ((uint)colour.R << 16) | ((uint)colour.G << 8) | colour.B;

        return pixels.Count(pixel => pixel == wanted);
    }

    /// <summary>What was still on its way comes first, so that a failure in it belongs to this test and not to the next.</summary>
    public void Dispose()
    {
        try
        {
            WpfHost.Settled();
        }
        finally
        {
            WpfHost.On(() =>
            {
                _root.Child = null;
                _window.Dispose();
                Application.Current.Resources.MergedDictionaries.Remove(_look);
            });
        }
    }
}
