namespace Bws.Architecture.Tests;

/// <summary>
/// Guards for the rules in 06-STRUKTURA-I-KONWENCJE, part 2.
///
/// These exist because a rule written in a document is a suggestion. Over enough
/// sessions it erodes one reasonable-looking exception at a time. A rule that turns
/// a build red is a rule.
///
/// They are written before any behaviour exists, because that is the only thing a
/// guard can protect at this stage, and because a guard added later would find the
/// rules already broken.
/// </summary>
public sealed class LayeringGuards
{
    private static readonly string[] UserInterfaceAssemblies =
    [
        "PresentationFramework",
        "PresentationCore",
        "WindowsBase",
        "System.Windows.Forms",
        "System.Xaml"
    ];

    // THE NAMES ASSERTED AGAINST ARE THE ASSEMBLIES' OWN, NOT THE PROJECTS'. Since 2026-09-22
    // Bws.Cli builds bws.dll and Bws.Gui builds BetterWindowsServices.dll, so a reference from the
    // core to the window would be called "BetterWindowsServices" - and DoesNotContain("Bws.Gui")
    // would stay green while the rule it guards was broken. The name comes from the project file
    // through GuardedAssemblies, and the theory below proves it is the one the compiled file carries.
    private static string Cli => GuardedAssemblies.AssemblyNameOf("Bws.Cli");
    private static string Gui => GuardedAssemblies.AssemblyNameOf("Bws.Gui");
    private static string Screens => GuardedAssemblies.AssemblyNameOf("Bws.Screens");

    [Fact]
    public void The_core_never_references_a_presentation_project()
    {
        var core = AssemblyFacts.Of("Bws.Core");

        Assert.DoesNotContain(Cli, core.AssemblyReferences);
        Assert.DoesNotContain(Gui, core.AssemblyReferences);
        Assert.DoesNotContain(Screens, core.AssemblyReferences);
    }

    [Fact]
    public void The_cli_and_the_gui_never_reference_each_other()
    {
        Assert.DoesNotContain(Gui, AssemblyFacts.Of("Bws.Cli").AssemblyReferences);
        Assert.DoesNotContain(Cli, AssemblyFacts.Of("Bws.Gui").AssemblyReferences);
    }

    /// <summary>
    /// What the screens say and do stands under the window and beside the command line. The window draws it, and an
    /// interface in the terminal is meant to draw the same thing one day - so it may name neither of the two programs,
    /// and the command line has no use for words written for a window.
    /// </summary>
    [Fact]
    public void The_screens_and_the_command_line_never_reference_each_other_and_the_screens_never_the_window()
    {
        var screens = AssemblyFacts.Of("Bws.Screens");

        Assert.DoesNotContain(Gui, screens.AssemblyReferences);
        Assert.DoesNotContain(Cli, screens.AssemblyReferences);
        Assert.DoesNotContain(Screens, AssemblyFacts.Of("Bws.Cli").AssemblyReferences);

        // The other half, without which the three lines above would hold for a project nobody uses.
        Assert.Contains(Screens, AssemblyFacts.Of("Bws.Gui").AssemblyReferences);
    }

    /// <summary>
    /// The two guards above assert that a name is absent, and an absent name is the easiest thing
    /// in the world to assert: a name nothing could ever carry is absent everywhere. This ties the
    /// name read from the project file to the name written into the compiled assembly, so that a
    /// renamed project, a mistyped AssemblyName or a stale build turns this red instead of
    /// quietly making the other two vacuous.
    /// </summary>
    [Theory]
    [ClassData(typeof(ShippedProjects))]
    public void The_name_a_guard_asks_about_is_the_name_the_assembly_carries(string project)
    {
        var facts = AssemblyFacts.Of(project);

        Assert.Equal(GuardedAssemblies.AssemblyNameOf(project), facts.Name);
    }

    /// <summary>
    /// Neither the core nor the screens know WPF. For the core that is <c>ADR-3</c>. For the screens it is what keeps them
    /// usable by an interface in the terminal, and it is lost one harmless-looking type at a time - a colour, a key, a
    /// visibility (<c>ADR-33</c>).
    /// </summary>
    [Theory]
    [InlineData("Bws.Core")]
    [InlineData("Bws.Screens")]
    public void The_core_and_the_screens_never_reference_a_user_interface_assembly(string projectName)
    {
        var assembly = AssemblyFacts.Of(projectName);

        var found = UserInterfaceAssemblies
            .Where(assembly.AssemblyReferences.Contains)
            .ToArray();

        Assert.True(
            found.Length == 0,
            $"{projectName} links against user interface assemblies: {string.Join(", ", found)}. " +
            "Only the window may know that WPF exists (ADR-3, ADR-33).");
    }

    /// <summary>
    /// The guard above asserts that names are absent, so it has to be shown a program that carries them. A WPF whose
    /// assemblies were renamed would otherwise leave it green for good.
    /// </summary>
    [Fact]
    public void The_window_is_where_those_assemblies_are()
    {
        var window = AssemblyFacts.Of("Bws.Gui");

        Assert.Contains("PresentationFramework", window.AssemblyReferences);
        Assert.Contains("PresentationCore", window.AssemblyReferences);
        Assert.Contains("WindowsBase", window.AssemblyReferences);
        Assert.Contains("System.Console", AssemblyFacts.Of("Bws.Cli").TypeReferences);
    }

    [Theory]
    [InlineData("Bws.Core")]
    [InlineData("Bws.Screens")]
    public void The_core_and_the_screens_never_write_to_the_console(string projectName)
    {
        var assembly = AssemblyFacts.Of(projectName);

        // Not a style preference. The core returning data instead of printing it is what
        // keeps the CLI output contract intact: data on standard output, everything else
        // on standard error. A core that prints breaks that the first time it is piped.
        Assert.False(
            assembly.TypeReferences.Contains("System.Console"),
            $"{projectName} names System.Console. It returns results, the layer above decides " +
            "what happens to them (06-STRUKTURA-I-KONWENCJE, part 2, rule 3).");
    }

    [Theory]
    [ClassData(typeof(ShippedProjects))]
    public void No_shipped_assembly_reaches_for_the_network(string projectName)
    {
        var assembly = AssemblyFacts.Of(projectName);

        // ADR-19 promises the program never sends anything anywhere. This turns that
        // promise from a sentence in a README into something a build can refuse.
        var networkTypes = assembly.TypeReferences
            .Where(type => type.StartsWith("System.Net.", StringComparison.Ordinal))
            .OrderBy(type => type, StringComparer.Ordinal)
            .ToArray();

        var networkAssemblies = assembly.AssemblyReferences
            .Where(name => name.StartsWith("System.Net.", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            networkTypes.Length == 0 && networkAssemblies.Length == 0,
            $"{projectName} reaches for the network. " +
            $"Types: [{string.Join(", ", networkTypes)}]. " +
            $"Assemblies: [{string.Join(", ", networkAssemblies)}]. " +
            "Zero telemetry is a decision, not an aspiration (ADR-19).");
    }

    /// <summary>
    /// Nothing that ships starts a process, loads an assembly by name, or builds a type from
    /// one.
    ///
    /// Written 2026-08-02, after a security review elsewhere put it plainly: <b>a tool must not
    /// execute anything, and the guard for that is the same shape as the guard for the
    /// network.</b> This one holds today - checked by reading the
    /// whole of <c>src</c> before writing it, and nothing in the product names any of these -
    /// so it costs nothing now and exists for what comes next.
    ///
    /// <b>What comes next is the point.</b> S7 brings an event log panel and Faza 2 brings a
    /// binary path editor, and both are exactly the slice where somebody reaches for
    /// <c>Process.Start</c> to open a viewer or test a command. A tool that runs elevated on
    /// somebody else's production machine, and whose whole subject is which programs the
    /// machine launches, is the last place a quiet process start belongs.
    ///
    /// <b>What it does not prove, and this is the same caveat the network guard carries:</b>
    /// a reference graph shows what our own code names. A dependency could reach the same
    /// place without us naming it. Three packages are declared and none of them ships, so the
    /// exposure today is small - but the guard is PARTIAL and is described that way in the
    /// regression surface rather than being allowed to look complete.
    /// </summary>
    [Theory]
    [ClassData(typeof(ShippedProjects))]
    public void No_shipped_assembly_runs_anything(string projectName)
    {
        var assembly = AssemblyFacts.Of(projectName);

        // Named types rather than a namespace prefix, because System.Diagnostics is where
        // Stopwatch lives and the command line times itself with one. Forbidding the
        // namespace would forbid a clock, which is the sort of guard people switch off.
        //
        // System.Reflection.Assembly is DELIBERATELY NOT HERE, and the first version of this
        // guard had it and went red on all three projects. The reason is good: every one of
        // them reads its own embedded language file, which is what `ADR-21` prescribes, and
        // that goes through Assembly. Forbidding the type would forbid the translations.
        //
        // The cost of leaving it out is stated rather than hidden: this guard sees types, not
        // the members called on them, so Assembly.Load would walk past it. What it does hold
        // is the two shapes that cannot be mistaken for anything innocent - starting a process
        // and building a type from a name.
        // THE WINDOW MAY NAME A PROCESS SINCE 2026-08-25, AND ONLY THE WINDOW - the owner's
        // decision, taken with the alternatives beside it. The button that restarts this tool with
        // administrator rights has no other mechanism: elevation IS a new process, and the sentence
        // this window has said since 2026-08-05 about a short list had no way out at all.
        //
        // <b>The exception is narrow in three ways rather than one.</b> It is the window and not
        // the core or the screens. Activator and AppDomain stay forbidden here, so the shape that
        // catches a stale generated file in obj still catches it. And
        // <see cref="Only_the_named_files_may_start_a_process"/> reads the sources, so
        // the name may appear in the files it names and any other one reddens the build. There were
        // one until 2026-09-23 and there are two since - the Donate button, the owner's decision.
        //
        // THE COMMAND LINE MAY NAME ONE SINCE 2026-12-24, IN ONE FILE - the owner's decision. An assistant asks for a
        // change and a person decides about it in the window, and somebody has to open that window. It is this
        // program's own one, beside bws.exe, and never a program somebody named. The core still may not.
        string[] forbidden = projectName is "Bws.Gui" or "Bws.Cli"
            ?
            [
                "System.Activator",
                "System.AppDomain"
            ]
            :
            [
                "System.Diagnostics.Process",
                "System.Diagnostics.ProcessStartInfo",
                "System.Activator",
                "System.AppDomain"
            ];

        var found = assembly.TypeReferences
            .Where(type => forbidden.Contains(type, StringComparer.Ordinal))
            .OrderBy(type => type, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            found.Length == 0,
            $"{projectName} names something that runs code: [{string.Join(", ", found)}]. " +
            "This tool reads a machine and changes services through a plan. It does not start " +
            "programs, and it does not build types a file asked for. If a slice genuinely " +
            "needs one of these, that is a conversation and an entry here with its reason - " +
            "not a reference that arrives while somebody is doing something else.");
    }
    /// <summary>
    /// Something may be started from two files in the window and one of the command line, and all are named here.
    ///
    /// <b>This is the other half of the exception the theory above describes</b>, and without it
    /// that exception would be an assembly-wide door: anything in the window could reach for
    /// Process.Start and nothing would say a word.
    ///
    /// <b>It reads the SOURCES rather than the assembly</b>, because that is the only place the
    /// question "which file" can be asked at all - a compiled assembly knows which types it names
    /// and not which of its files named them. The cost is the usual one for a text scan and is
    /// stated rather than hidden: a file could reach the same place through a name this does not
    /// look for, exactly as the theory above says about a dependency.
    ///
    /// <b>The allowed files are spelled out rather than pattern matched</b>, the same shape
    /// <c>PlanOnlyGuards</c> uses for the two files allowed to build a writer. A list somebody has
    /// to add a line to is a list somebody has to think about.
    ///
    /// <b>The second file arrived on 2026-09-23 and brought a third name to look for.</b> The
    /// Donate button hands its address to the desktop's shell through COM, and that starts a
    /// browser without the word Process appearing anywhere - so a file asking the shell to execute
    /// something is counted as starting it, which is what it does.
    /// </summary>
    /// <param name="project">Whose files.</param>
    /// <param name="files">
    /// Elevation, 2026-08-25: the button that starts this program again with administrator rights. ExternalLinks,
    /// 2026-09-23: the Donate button, one constant address handed to a browser. AssistantWindow, 2026-12-24: the window
    /// of this program, opened with the plan an assistant asks for.
    /// </param>
    [Theory]
    [InlineData("Bws.Gui", "Elevation.cs ExternalLinks.cs")]
    [InlineData("Bws.Cli", "AssistantWindow.cs")]
    public void Only_the_named_files_may_start_a_process(string project, string files)
    {
        var allowed = files.Split(' ');

        var named = Directory
            .EnumerateFiles(Path.Combine(SourceTree.Root(), "src", project), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => Names(File.ReadAllText(file)))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(
            named.SequenceEqual(allowed, StringComparer.Ordinal),
            "Starting something is allowed in " + string.Join(" and ", allowed) + " and nowhere "
            + $"else in {project} - the owner decided each of them, with the reason "
            + "written at the head of the file. These files name one: "
            + string.Join(", ", named));
    }

    /// <summary>
    /// Whether a source file names the two types that start a program, or asks a shell object to.
    /// </summary>
    private static bool Names(string source) =>
        source.Contains("Process.Start", StringComparison.Ordinal)
        || source.Contains("ProcessStartInfo", StringComparison.Ordinal)
        || source.Contains(".ShellExecute(", StringComparison.Ordinal);
}
