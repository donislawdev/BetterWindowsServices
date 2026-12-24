using System.Diagnostics;
using Bws.Core;
using Bws.Core.Notes;
using Bws.Core.Querying;
using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// One reading of this machine, handed to the command that asked for it: the entries, the passes that
/// add to them, and where the milliseconds went.
///
/// <b>What every command that opens the service manager shares, and nothing else.</b> A command asks for
/// the readings it needs, stops the clock when its answer is known, and reports. It never counts time by
/// hand - the count is made here, once, so a pass cannot be run and left out of <c>--timing</c>.
///
/// The commands that never open the manager - two snapshot files compared, and the change history - do
/// not get one (<see cref="Commands"/>).
/// </summary>
internal sealed class MachineRun
{
    private readonly CommandLine _options;
    private readonly NetworkPaths _networkPaths;
    private readonly Stopwatch _clock;
    private readonly long _read;

    private long _inspected;
    private long _measured;
    private long _asked;
    private long _checked;

    private MachineRun(CommandLine options, NetworkPaths networkPaths, Stopwatch clock, IScmCatalog catalog, IReadOnlyList<ScmEntry> entries)
    {
        _options = options;
        _networkPaths = networkPaths;
        _clock = clock;
        _read = clock.ElapsedMilliseconds;
        Catalog = catalog;
        Entries = entries;
    }

    /// <summary>The service manager, for a command that asks it something more.</summary>
    internal IScmCatalog Catalog { get; }

    /// <summary>
    /// Every entry the manager listed, as it listed them. What a pass adds comes back from
    /// <see cref="Fill"/> and is the command's to keep.
    /// </summary>
    internal IReadOnlyList<ScmEntry> Entries { get; }

    /// <summary>
    /// Where the time has gone so far. Each pass has a number of its own, because the second one is by far
    /// the most expensive thing this tool does - 869-954 ms against 136-144 ms for the listing on sixteen
    /// processors, and 1451-1591 ms against 215-234 ms on eight, both measured 2026-09-28 - and reported
    /// under the word "filtered" it would be a true number next to a sentence about something else.
    /// </summary>
    internal Spent Spent => new(_read, _clock.ElapsedMilliseconds, _inspected, _measured, _asked, _checked);

    /// <summary>Open the manager and list everything it knows about.</summary>
    internal static MachineRun Open(CommandLine options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var clock = Stopwatch.StartNew();
        var networkPaths = Followed(options);

        return Listed(options, networkPaths, clock, new WindowsScmCatalog(networkPaths), NotesFile.Read(AdministratorsFolder.Home));
    }

    /// <summary>
    /// The same reading for a tool of the assistant server, which has no command line behind it.
    /// </summary>
    /// <param name="catalog">The service manager, this machine's or a test's.</param>
    /// <param name="notes">The tags and notes that go into the entries.</param>
    internal static MachineRun Over(IScmCatalog catalog, NotesReading notes) =>
        Listed(new CommandLine(), NetworkPaths.Skip, Stopwatch.StartNew(), catalog, notes);

    // The tags and notes of this machine go into every entry as it is listed - one small file - so a query
    // about tags means the same on every verb (NotesPass, backlog 556 a).
    private static MachineRun Listed(
        CommandLine options, NetworkPaths networkPaths, Stopwatch clock, IScmCatalog catalog, NotesReading notes) =>
        new(options, networkPaths, clock, catalog, NotesPass.Fill(catalog.ReadAll(), notes));

    /// <summary>
    /// Whether a file on a network share may be touched: skipped unless somebody said otherwise, everywhere,
    /// including the commands that never see the switch.
    ///
    /// <c>snapshot diff --live</c> is the one that reads files and never sees it. Offering it on the diff
    /// verb would also accept it on the two-file form, where it does nothing. The cost is honest rather than
    /// hidden: a live comparison reports "one side did not read this" for an entry on a share, which is an
    /// admission about the comparison and never a false difference.
    /// </summary>
    internal static NetworkPaths Followed(CommandLine options) =>
        options.FollowNetwork ? NetworkPaths.Follow : NetworkPaths.Skip;

    /// <summary>
    /// The entries with the named families read into them, each family timed on its own.
    ///
    /// <b>Memory has to be asked for over the whole machine</b>, whatever the command is about: the pass
    /// counts how many entries share each process, so over one entry it would report a service sitting in a
    /// shared svchost as having the process to itself. It is cheap - 4-6 ms over 798 entries. The other two
    /// cost by the entry, so a command about one entry asks for them over that one.
    /// </summary>
    internal IReadOnlyList<ScmEntry> Fill(IReadOnlyList<ScmEntry> entries, ExtraRead families)
    {
        if (families.HasFlag(ExtraRead.Signatures))
        {
            entries = Timed(ref _inspected, entries, listed => SecondPass.Fill(listed, new WindowsBinaryInspector(_networkPaths)));
        }

        if (families.HasFlag(ExtraRead.Memory))
        {
            entries = Timed(ref _measured, entries, listed => MemoryPass.Fill(listed, new WindowsProcessMemoryReader()));
        }

        if (families.HasFlag(ExtraRead.RequiredBy))
        {
            entries = Timed(ref _asked, entries, listed => RequiredByPass.Fill(listed, Catalog));
        }

        return entries;
    }

    /// <summary>
    /// Every driver file of this machine against the requirements of Memory integrity, timed on its own.
    /// </summary>
    internal MemoryIntegrityReport CheckDrivers(IMemoryIntegrityFacts facts)
    {
        var before = _clock.ElapsedMilliseconds;
        var report = MemoryIntegrityCheck.Run(Entries, facts, new WindowsBinaryInspector(_networkPaths));
        _checked += _clock.ElapsedMilliseconds - before;

        return report;
    }

    /// <summary>
    /// The entries as a snapshot holds them, which is every family a snapshot keeps and no switch about it -
    /// <see cref="SnapshotPasses"/> carries the argument.
    /// </summary>
    internal IReadOnlyList<ScmEntry> FillForSnapshot()
    {
        var entries = SnapshotPasses.Fill(Entries, Catalog, new WindowsBinaryInspector(_networkPaths), out var inspected, out var asked);
        _inspected += inspected;
        _asked += asked;

        return entries;
    }

    /// <summary>The answer is known: what follows is writing it down, and that is not this tool's reading.</summary>
    internal void Stop() => _clock.Stop();

    /// <summary>
    /// Everything this reading has to admit to, on the error channel. Owed by every command, refusals
    /// included: "there is no entry called X" said by a session the manager shows fewer entries to is a
    /// different sentence from the same words said by an administrator.
    ///
    /// Counted over the listing itself, because what it counts - configuration the manager refused - is
    /// settled by the listing and no pass changes it.
    /// </summary>
    /// <param name="result">What a query settled, where there was one.</param>
    internal void Report(QueryResult? result = null) => Execution.Report(Entries, result, _options, Spent);

    private IReadOnlyList<ScmEntry> Timed(
        ref long spent, IReadOnlyList<ScmEntry> entries, Func<IReadOnlyList<ScmEntry>, IReadOnlyList<ScmEntry>> pass)
    {
        var before = _clock.ElapsedMilliseconds;
        var filled = pass(entries);
        spent += _clock.ElapsedMilliseconds - before;

        return filled;
    }
}
