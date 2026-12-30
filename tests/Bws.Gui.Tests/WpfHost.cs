// Explicit, because UseWPF swaps the implicit using set and takes System.IO out of it.
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Bws.Core.Planning;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// One single threaded apartment, one Application, and the dictionaries the window really merges.
///
/// <b>Shared because it has to be, not because it is tidier.</b> An Application is a singleton
/// with thread affinity: built on a thread that then ends, it stays in
/// <see cref="Application.Current"/> and every later use of its resources throws about the wrong
/// thread. So a second test class cannot have its own, and the alternative to sharing is a
/// second test that will not run.
///
/// <b>The order below is App.xaml's order and that is load bearing.</b> Our theme files refer to
/// WPF UI's keys with StaticResource, which is resolved WHILE THE FILE IS READ - so read on its
/// own each one fails outright on DefaultDataGridStyle. The merge in App.xaml works because they
/// are parsed in order with the application's own resources as the fallback for the lookup. That
/// is a fact about the shipped window as much as about these tests.
///
/// It costs a live thread and whatever it holds. Named here because this assembly measures the
/// managed heap over a thousand ticks and Parallelism.cs records what happened the last time
/// something allocated beside that measurement - the difference is that this allocates once, on
/// the first call, rather than while anything is being measured.
/// </summary>
internal static class WpfHost
{
    /// <summary>
    /// What failed on the interface thread by itself: in a timer, a template, a callback nobody waited for. Left alone it
    /// ends the thread, and then every later test waits for it for ever and the run says nothing at all (2026-12-30).
    /// </summary>
    private static Exception? _stray;

    /// <summary>Runs something on the interface thread and brings back what it returned.</summary>
    internal static T On<T>(Func<T> work)
    {
        SayWhatFailed();

        return Turn(work, DispatcherPriority.Send);
    }

    /// <summary>Runs something on the interface thread.</summary>
    internal static void On(Action work)
    {
        SayWhatFailed();
        Turn(work, DispatcherPriority.Send);
    }

    private static void Turn(Action work, DispatcherPriority priority) => Turn(
        () =>
        {
            work();

            return true;
        },
        priority);

    /// <summary>How long a test waits for the thread before it says that it got no turn.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The same for the next test. After one that got no turn it is short, or a thousand tests would each take two minutes
    /// to say the same of a thread that is gone. Once the thread answers again, everybody waits as long as before.
    /// </summary>
    private static TimeSpan _patience = Patience;

    /// <summary>
    /// One turn on the thread. It can be refused by a thread that is gone, that is busy for ever, or that always has
    /// something more urgent to do. All three stopped a whole run without naming a test.
    /// </summary>
    private static T Turn<T>(Func<T> work, DispatcherPriority priority)
    {
        if (Thread.Value.CheckAccess())
        {
            return Thread.Value.Invoke(work, priority);
        }

        var turn = Thread.Value.InvokeAsync(work, priority);
        var state = turn.Wait(_patience);

        if (state == DispatcherOperationStatus.Completed)
        {
            _patience = Patience;

            return turn.Result;
        }

        turn.Abort();
        var waited = _patience;
        _patience = TimeSpan.FromMilliseconds(100);

        throw new TimeoutException($"The thread of the window gave this test no turn in {waited} ({state}, {priority}). If other tests say the same, only the first of them is about something.");
    }

    /// <summary>
    /// The first test that comes here afterwards turns red with it. That can be the one after the test that caused it,
    /// because they share the thread, and the stack inside says whose it was.
    /// </summary>
    private static void SayWhatFailed()
    {
        if (Interlocked.Exchange(ref _stray, null) is { } stray)
        {
            throw new InvalidOperationException("Something the window did by itself failed: " + stray.Message, stray);
        }
    }

    /// <summary>
    /// Waits until bindings and triggers have caught up, before anything asks what the window shows.
    ///
    /// <b>Because a property somebody sets and a property WPF then works out are not the same
    /// moment.</b> A trigger hanging off a binding is re-evaluated by the dispatcher at a lower
    /// priority than the code that changed the source - so reading the result immediately gets the
    /// value from before, and only when the machine is busy enough to make the gap visible.
    ///
    /// <b>Found the hard way, twice, on 2026-08-13:</b> a guard over the details panel passed on
    /// its own, passed with its whole project, and failed in a full solution run - which is the
    /// worst shape a test can have, because it looks like a regression somewhere else.
    ///
    /// ContextIdle rather than Background: it is below every priority WPF uses for binding and
    /// layout, so an empty callback at that level cannot run until they have.
    /// </summary>
    internal static void Settled()
    {
        Turn(() => { }, DispatcherPriority.ContextIdle);
        SayWhatFailed();
    }

    /// <summary>
    /// The words a TextBlock draws, run by run - for a block built from runs, whose Text answers
    /// with nothing (measured 2026-09-24 on the plan panel's title, PlanView.xaml says it there).
    /// A block that holds plain Text has one run, so this answers the same for both.
    /// </summary>
    internal static string Drawn(System.Windows.Controls.TextBlock block) =>
        On(() => string.Concat(block.Inlines.OfType<System.Windows.Documents.Run>().Select(run => run.Text)));

    /// <summary>
    /// Waits until something on the window is true, and fails rather than waiting forever.
    ///
    /// <b>Needed since 2026-09-03, and only where a press starts work off this thread</b> -
    /// backlog 301. A preview is worked out on the pool now, so a click and the panel it opens are
    /// two moments rather than one, and <see cref="Settled"/> answers about the dispatcher rather
    /// than about the pool: it comes straight back with the work still running.
    ///
    /// <b>A deadline rather than a wait, and that is not politeness.</b> A test that simply waited
    /// for a condition the code no longer produces would hang the run instead of reddening it, and
    /// a run that never ends reports nothing at all - which has cost this project a mutation run
    /// once, and is written at the top of tools/mutate/mutate.ps1 for that reason.
    ///
    /// Use it only where something really is happening elsewhere. Everywhere else
    /// <see cref="Settled"/> is the honest call, because it says the window has caught up rather
    /// than that it eventually did.
    /// </summary>
    internal static void Until(Func<bool> ready, string what)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);

        while (DateTime.UtcNow < deadline)
        {
            Settled();

            if (On(ready))
            {
                return;
            }

            System.Threading.Thread.Sleep(10);
        }

        Assert.Fail($"Waited ten seconds and this never became true: {what}");
    }

    /// <summary>Everything the window merges, in the order it merges it.</summary>
    internal static ResourceDictionary Resources => Merged.Value;

    /// <summary>
    /// A window, with the resources it needs already in place.
    ///
    /// <b>The forcing line is the whole point of this method existing.</b> Every StaticResource in
    /// MainWindow.xaml is resolved as the file is read, against the application's resources - so a
    /// window built before those are merged throws, and a window built after one another test
    /// happened to merge them does not. The first arrangement of these tests passed for exactly
    /// that reason and failed the moment the coverage run put the classes in a different order,
    /// which is a test that was green because of its neighbours.
    /// </summary>
    internal static MainWindow Window()
    {
        _ = Resources;

        return Attached(On(() => new MainWindow(Nowhere())));
    }

    /// <summary>
    /// A window whose presses on Donate, GitHub and the help menu's page reach the caller rather
    /// than a browser - backlog 568. The argument is at <see cref="MainWindow.PagesOpenedBy"/>, and
    /// the short of it is that the real hand-over would open a browser on whoever ran the suite.
    /// </summary>
    internal static MainWindow Window(Func<ExternalLinks.Destination, Task<string?>> pagesOpenedBy)
    {
        _ = Resources;

        return Attached(On(() => new MainWindow(Nowhere()) { PagesOpenedBy = pagesOpenedBy }));
    }

    /// <summary>
    /// Hands the window back only once its bindings are attached - backlog 502, 2026-10-07.
    ///
    /// <b>A window built inside one call to this thread does not have its bindings yet.</b> WPF
    /// attaches them from a task it queues on the dispatcher, and every call through
    /// <see cref="On(Action)"/> runs at Send priority, ahead of that task. So a test that wrote into
    /// a bound control straight after building the window could have its text overwritten by the
    /// model's value when the binding attached. Caught by its stack: DataBindEngine.Run, then
    /// BindingExpression.AttachToContext, Activate and TransferValue, putting the model's empty
    /// QueryText into a search box the test had just set to "spool" - which is how the Ctrl+F test in
    /// KeyboardTests failed twice on CI and never locally, and 10 and 9 times in 400 rounds of the
    /// same steps on this machine.
    ///
    /// <b>Input priority, not <see cref="Settled"/></b>, because that is the line a person's
    /// keystroke stands behind: everything queued above it has run before a key can arrive. With
    /// this drain the same 400 rounds failed none. Waiting for ContextIdle would also run background
    /// work no keystroke waits for, and tests that look at the window before that work would change
    /// meaning without a word.
    /// </summary>
    internal static MainWindow Attached(MainWindow window)
    {
        Turn(() => { }, DispatcherPriority.Input);

        return window;
    }

    /// <summary>
    /// A window looking at a machine the caller chose.
    ///
    /// <b>Handed to the window rather than assigned afterwards, and that distinction cost an
    /// afternoon on 2026-08-18.</b> This window keeps its model in a field as well as in its
    /// DataContext, so a test that replaced the DataContext moved every binding and left every
    /// handler talking to the model the window had built for itself. A plan opened on one and a panel
    /// watching the other looks exactly like markup that was never wired up, and the build says
    /// nothing.
    /// </summary>
    /// <param name="seenTheOverview">
    /// Whether the profile this window opens against has already put the machine overview away.
    /// False gives a genuine first run, which is what the tests about that screen need.
    /// </param>
    /// <param name="carriedOutBy">
    /// How this window carries a plan out. Nothing means the real one, which no test may reach -
    /// the argument is at <see cref="MainWindow.CarriedOutBy"/>, and the short of it is that the
    /// only run this window can start on its own would stop services on whoever's machine ran the
    /// suite. Without the password the window hands the run since 2026-11-30 (the account form) - no test here
    /// reaches a plan that checks one, so every one keeps its five arguments.
    /// </param>
    internal static MainWindow Window(
        MainViewModel model,
        bool seenTheOverview = true,
        Func<BulkPlan, TimeSpan, CancellationToken, CancellationToken, Action<PlanStep, int>, Task<BulkRun>>? carriedOutBy = null)
    {
        _ = Resources;

        return Attached(On(() => carriedOutBy is null
            ? new MainWindow(Nowhere(seenTheOverview), model)
            : new MainWindow(Nowhere(seenTheOverview), model)
            {
                CarriedOutBy = (plan, ceiling, stopping, abandoning, announce, _) => carriedOutBy(plan, ceiling, stopping, abandoning, announce)
            }));
    }

    /// <summary>
    /// Somewhere to keep a layout that is not the profile of whoever is running the tests.
    ///
    /// <b>Without this every test that builds a window reads the layout of the person at the
    /// keyboard and then writes over it.</b> Both halves are faults: a test asserting six columns
    /// would fail because somebody had turned one off last night, and a test run would silently
    /// rearrange their window. The same seam is what keeps the width probes measuring the theme
    /// rather than a layout they saved themselves.
    ///
    /// <b>ONE DIRECTORY PER CALL SINCE 2026-08-25, AND THE DECISION IT REVERSES IS WORTH KEEPING
    /// BECAUSE IT WAS RIGHT UNTIL THE DAY IT WAS NOT.</b> This used to hand every caller the same
    /// directory and empty it - "so a run never inherits the file the previous run left and the
    /// temporary folder does not grow one directory per run". That works while the fixture only ever
    /// DELETES. The moment it also had to WRITE one, deleting and writing stopped being one step:
    /// these tests run in parallel, so a window built while another call was between the two saw no
    /// file at all - and a window with no file opens on the machine overview with its grid collapsed.
    ///
    /// <b>It cost three clipboard tests and they blamed the machine.</b> They failed with "the
    /// clipboard belonged to another process", because a window showing the overview has no rows to
    /// copy, so nothing reached the clipboard and whatever was there before was read back instead.
    /// Backlog 206 predicts a race in exactly those three tests, which is what made it easy to file
    /// this under a known fault rather than find it - it reproduced on every run and that is what
    /// gave it away.
    ///
    /// The parent is still emptied, once per process, so the old reason survives the change.
    ///
    /// <b>A PROFILE THAT HAS USED THIS TOOL BEFORE, since 2026-08-25, and an empty directory is no
    /// longer that.</b> `G` opens the window on the machine overview instead of the list until
    /// somebody has put it away once, so a test that wanted a window with rows in it was suddenly
    /// getting a window with numbers in it - and every assertion about the grid, the columns and the
    /// empty state went with it. The fixture now says what it always meant: not the person's layout,
    /// and not a first run either.
    ///
    /// <b>The file names NO columns, which is a shape this product already has a test for.</b> An
    /// empty <c>columns</c> array is read, accepted, says nothing worth reporting, and leaves every
    /// scope on its defaults - so the six columns these tests assert about are still the theme's
    /// rather than this fixture's. Writing a real layout here would make every column test a test of
    /// this method.
    /// </summary>
    /// <param name="seenTheOverview">
    /// Whether this profile has already put the machine overview away. False gives a genuine first
    /// run, which is what the tests about that screen need and what no other test wants.
    /// </param>
    internal static PreferencesFile Nowhere(bool seenTheOverview = true)
    {
        var directory = Path.Combine(
            Parent.Value,
            Interlocked.Increment(ref profiles).ToString(System.Globalization.CultureInfo.InvariantCulture));

        Directory.CreateDirectory(directory);

        if (seenTheOverview)
        {
            File.WriteAllText(
                Path.Combine(directory, PreferencesFile.Name),
                $$"""{ "columns": [], "overviewSeen": true, "schemaVersion": {{ColumnLayout.CurrentSchemaVersion}} }""");
        }

        return new PreferencesFile(directory);
    }

    /// <summary>Which profile this is, so two parallel tests never share one.</summary>
    private static int profiles;

    /// <summary>
    /// The folder every profile of this process lives under, made on the first call and taken away when the process ends.
    ///
    /// <b>Named after the process</b>, because two of these run side by side, and with one folder between them the second
    /// deleted the profiles the first was reading.
    ///
    /// <b>A run somebody stopped never reaches its own end</b>, so its folder waits here for a later one. A day old,
    /// because a younger one may belong to a run still going on beside this.
    /// </summary>
    private static readonly Lazy<string> Parent = new(() =>
    {
        const string Prefix = "bws-gui-tests-";

        foreach (var left in new DirectoryInfo(Path.GetTempPath()).EnumerateDirectories(Prefix + "*")
            .Where(folder => folder.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-1)))
        {
            TakeAway(left.FullName);
        }

        var parent = Directory.CreateTempSubdirectory(Prefix).FullName;

        AppDomain.CurrentDomain.ProcessExit += (_, _) => TakeAway(parent);

        return parent;
    });

    /// <summary>A small folder that will not go must not turn a test red: it is held, and a later run tries again.</summary>
    private static void TakeAway(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The colour the theme declares under a name, so no expected value is written twice.</summary>
    internal static Color Declared(string name) =>
        On(() => ((SolidColorBrush)Resources[name]).Color);

    private static readonly Lazy<Dispatcher> Thread = new(() =>
    {
        Dispatcher? dispatcher = null;

        using var ready = new ManualResetEventSlim();

        var thread = new System.Threading.Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;

            ready.Set();

            while (!dispatcher.HasShutdownStarted)
            {
                try
                {
                    Dispatcher.Run();
                }
                catch (Exception failed)
                {
                    // Out here and not in a handler, because a test may have a handler of its own, and what that one took
                    // care of never comes this far.
                    _stray = failed;
                }
            }
        })
        {
            IsBackground = true,
            Name = "gui tests"
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        ready.Wait();

        return dispatcher!;
    });

    /// <summary>
    /// The theme files, in App.xaml's order.
    ///
    /// <b>A named array since 2026-09-10, and it was a literal inside the merge before that.</b>
    /// Nothing anywhere compared this list with App.xaml's, so the two could disagree and the only
    /// symptom would be a test suite building a window subtly unlike the one that ships - a style
    /// missing here throws at parse time, and a style missing THERE does not throw at all.
    /// <c>CatalogueGuards</c> compares them now, which is why this had to have a name.
    /// </summary>
    internal static readonly string[] ThemeFiles =
                 [
                     "Values.xaml", "Spacing.xaml", "Type.xaml", "Colours.xaml", "Surfaces.xaml", "Columns.xaml",
                     "Text.xaml", "Overview.xaml", "Tools.xaml", "Settings.xaml", "Tabs.xaml", "Chips.xaml", "Filters.xaml",

                     // Menus.xaml after Controls.xaml, which is App.xaml's order and is load
                     // bearing: the menu styles extend the implicit MenuItem style found there.
                     // Suggestions.xaml beside it, after Text.xaml whose names it resolves.
                     // Actions.xaml after Menus.xaml, as in App.xaml - it extends the implicit Button
                     // style the same way. The write buttons and their shield, 2026-09-23.
                     // SearchField.xaml after Suggestions.xaml, as in App.xaml - its panel of
                     // messages wears SuggestionPanel. The search field, 2026-09-25.
                     "Controls.xaml", "Menus.xaml", "Actions.xaml", "QueryHelp.xaml", "Suggestions.xaml", "SearchField.xaml",

                     // PlanLines.xaml before Plan.xaml, for the same reason and from the same
                     // list in App.xaml. They were one file until 2026-09-07. PlanOffers.xaml
                     // between them since 2026-09-24 - it extends a style PlanLines.xaml declares.
                     "Scroll.xaml", "PlanLines.xaml", "PlanOffers.xaml", "Plan.xaml", "PlanRun.xaml",

                     // After Plan.xaml, whose close mark the form's remove mark extends (2026-11-24).
                     "SheetForm.xaml", "Assistants.xaml",

                     "List.xaml", "Marks.xaml", "Cells.xaml",

                     // After Marks.xaml, whose mark styles it extends - the panel about one
                     // entry took a theme file of its own on 2026-09-16.
                     "Details.xaml",

                     // LAST, exactly as in App.xaml, and for the ordinary reason: the catalogue's
                     // own look is drawn out of names declared above it. Arrived 2026-09-10 with
                     // the component catalogue, and CatalogueGuards checks that this list and
                     // App.xaml's still say the same thing - nothing did until that day.
                     "Catalogue.xaml"
                 ];

    private static readonly Lazy<ResourceDictionary> Merged = new(() => On(() =>
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;

        var application = Application.Current
            ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        application.Resources.MergedDictionaries.Add(
            new Wpf.Ui.Markup.ThemesDictionary { Theme = Wpf.Ui.Appearance.ApplicationTheme.Dark });

        application.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ControlsDictionary());

        // The product's real files, read off disk rather than copied. A copy would answer a
        // question about the copy - the same rule tools/wpfui-probe is built on.
        //
        // SIX FILES SINCE 2026-08-17 AND THE LOOP IS ORDERED, NOT A CONVENIENCE. Every styles
        // file names keys declared in a value file, StaticResource resolves them as the file is
        // read, and each dictionary is added to the application before the next one is parsed - so
        // the later ones find the earlier the same way all of them find WPF UI's. Backlog 156 for
        // the first split, 163 for the second, 166 for the third and 189 for the values splitting
        // into three, and this is App.xaml's order in every case.
        //
        // SPELLED OUT RATHER THAN GLOBBED, unlike the guards that read these files looking for a
        // declaration. Those want every file and do not care in which order they see them. This
        // one is building a real application, so the order IS the behaviour - a directory listing
        // happens to be alphabetical, which would put Cells.xaml first and leave every name in it
        // resolving to nothing.
        var themes = Path.Combine(SourceTree.Root(), "src", "Bws.Gui", "Themes");

        foreach (var name in ThemeFiles)
        {
            using var stream = File.OpenRead(Path.Combine(themes, name));

            application.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
        }

        // And the language, the same way App.xaml.cs puts it there. Without it every heading and
        // every menu item in the markup resolves to nothing - which is not an error and would
        // make a window built here quietly unlike the one that ships. The product's own method
        // rather than a copy of it, because a copy would drift.
        App.PutTheWordsIn(application.Resources);

        return application.Resources;
    }));
}
