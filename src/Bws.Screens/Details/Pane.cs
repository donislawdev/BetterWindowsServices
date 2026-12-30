using System.Globalization;
using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Screens;

/// <summary>Whose details stand beside the list.</summary>
public enum PaneShows
{
    /// <summary>Nothing is picked, so the panel says what it is for.</summary>
    Nothing,

    One,

    Several
}

/// <summary>The details beside the list: of the service that is picked, or of all the picked ones together.</summary>
public sealed class Pane : Observable
{
    private PaneShows _shows;
    private PaneSeveral _several = PaneSeveral.None;

    internal Pane(Chosen chosen) => One = new PaneOne(chosen);

    public PaneShows Shows
    {
        get => _shows;
        private set => Set(ref _shows, value);
    }

    public PaneOne One { get; }

    public PaneSeveral Several
    {
        get => _several;
        private set => Set(ref _several, value);
    }

    internal void Show(PickedServices picked)
    {
        ArgumentNullException.ThrowIfNull(picked);

        if (picked.Rows.Count == 1)
        {
            One.Show(picked.Rows[0], picked.Ties);
        }
        else
        {
            One.Leave();
        }

        Several = picked.Rows.Count > 1 ? PaneSeveral.Of(picked) : PaneSeveral.None;
        Shows = picked.Rows.Count switch
        {
            0 => PaneShows.Nothing,
            1 => PaneShows.One,
            _ => PaneShows.Several
        };
    }

    /// <summary>The panel is put away, so nothing is read for it.</summary>
    internal void Leave()
    {
        One.Leave();
        (Several, Shows) = (PaneSeveral.None, PaneShows.Nothing);
    }
}

/// <summary>What is common to several services, before somebody does one thing to all of them.</summary>
/// <param name="Heading">How many.</param>
/// <param name="States">How many of them run.</param>
/// <param name="Facts">How they are set, by how many.</param>
/// <param name="Names">The first of them by name, those that run first.</param>
/// <param name="More">How many more there are, or nothing.</param>
/// <param name="Query">The search that leaves only these in the list, or nothing where there are too many to be searched for by name.</param>
public sealed record PaneSeveral(string Heading, string States, IReadOnlyList<PaneFact> Facts, IReadOnlyList<TiedService> Names, string More, string Query)
{
    /// <summary>A search by name is read by a person too. Of more services than this nobody reads one.</summary>
    private const int MostByName = 100;

    /// <summary>As many names as fit beside a list on a small screen. The list has them all.</summary>
    private const int FirstNames = 16;

    /// <summary>As many kinds of one setting as can be read at a glance.</summary>
    private const int FirstKinds = 3;

    internal static PaneSeveral None { get; } = new(string.Empty, string.Empty, [], [], string.Empty, string.Empty);

    internal static PaneSeveral Of(PickedServices picked)
    {
        ArgumentNullException.ThrowIfNull(picked);

        var rows = picked.Rows;
        var running = rows.Count(row => row.Entry.Status == EntryStatus.Running);
        var stopped = rows.Count(row => row.Entry.Status == EntryStatus.Stopped);
        var facts = new List<PaneFact>();

        if (picked.MayStop < picked.Running)
        {
            // Said by what is left out: the copies made for signed-in users count here too, and are not among the picked rows.
            facts.Add(new(
                Texts.Of("gui.pane.mayStop"),
                picked.MayStop == 0 ? Texts.Of("gui.pane.none") : Texts.Of("gui.pane.mayStop.some", picked.Running - picked.MayStop)));
        }

        facts.Add(Kinds("startType", rows));
        if (picked.Selection.AnyService)
        {
            facts.Add(Kinds("account", [.. rows.Where(row => !row.Entry.IsDriver)]));
        }

        return new(
            Counted(rows),
            running + stopped == rows.Count
                ? Texts.Of("gui.pane.several.states", running, stopped)
                : Texts.Of("gui.pane.several.moving", running, stopped, rows.Count - running - stopped),
            facts,
            [.. TiedService.InOrder(rows).Take(FirstNames)],
            rows.Count > FirstNames ? Texts.Of("gui.pane.several.more", rows.Count - FirstNames) : string.Empty,
            rows.Count <= MostByName ? QueryMembers.Exactly(rows.Select(row => row.ServiceName)) : string.Empty);
    }

    public bool Equals(PaneSeveral? other) =>
        other is not null && (Heading, States, More, Query) == (other.Heading, other.States, other.More, other.Query) && Facts.SequenceEqual(other.Facts) && Names.SequenceEqual(other.Names);

    public override int GetHashCode() => HashCode.Combine(Heading, States, More, Query);

    private static string Counted(IReadOnlyList<EntryRow> rows)
    {
        var drivers = rows.Count(row => row.Entry.IsDriver);

        return drivers == 0 ? Texts.Of("gui.pane.several.services", rows.Count)
            : drivers == rows.Count ? Texts.Of("gui.pane.several.drivers", rows.Count)
            : Texts.Of("gui.pane.several.both", rows.Count);
    }

    /// <summary>The kinds of one setting, the commonest first: "Manual (12), Automatic (3)".</summary>
    private static PaneFact Kinds(string column, IReadOnlyList<EntryRow> rows)
    {
        var known = Columns.Of(column)!;
        var kinds = rows
            .GroupBy(row => known.Reads(row.Entry))
            .OrderByDescending(kind => kind.Count())
            .ThenBy(kind => kind.Key, StringComparer.CurrentCulture)
            .Select(kind => (Word: kind.Key.Length == 0 ? Texts.Of("gui.details.none") : kind.Key, Count: kind.Count()))
            .ToList();
        var said = kinds.Count == 1
            ? kinds[0].Word
            : string.Join(Texts.Of("gui.cell.list.separator"), kinds.Take(FirstKinds).Select(kind => kind.Word + " (" + kind.Count.ToString(CultureInfo.CurrentCulture) + ")"));

        return new(Texts.Of(known.LabelKey), kinds.Count > FirstKinds ? Texts.Of("gui.pane.several.andOthers", said) : said);
    }
}
