using System.Text;
using Bws.Core;
using Bws.Core.History;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// The changed entries the way a person reads them first: what somebody set differently, then whose
/// program is another file, then what was running - owner's decision of 2026-12-22.
///
/// <b>Sorted and gathered, never cut.</b> Every changed entry is named in here, and what a line leaves out
/// is only what another line already says (<see cref="ChangedEntry.InBrief"/>). <c>--full</c> prints every
/// field of every entry, and the last line says so whenever anything was gathered.
/// </summary>
internal static class DiffBrief
{
    /// <summary>
    /// How wide a list of names may grow before it goes on on the next line. A number rather than the
    /// width of the window, so the same comparison written to a file twice is the same file.
    /// </summary>
    private const int Width = 100;

    private const string Continued = "    ";

    internal static void Changed(StringBuilder text, IReadOnlyList<ChangedEntry> entries, ChangeTrail trail)
    {
        DiffText.Changed(text, "cli.diff.settings", Of(entries, DifferenceKind.Setting), entry => entry.InBrief.Where(NotState), trail);
        Programs(text, Of(entries, DifferenceKind.ProgramFile), trail);
        States(text, entries, trail);
    }

    /// <summary>
    /// The entries with nothing different and something nobody could compare, one line per set of fields -
    /// a session without administrator rights has the same one field missing on a dozen of them.
    /// </summary>
    internal static void NotFullyCompared(StringBuilder text, IReadOnlyList<ChangedEntry> entries)
    {
        if (entries.Count == 0)
        {
            return;
        }

        text.AppendLine(Texts.Of("cli.diff.notFullyCompared", entries.Count));

        foreach (var group in entries.GroupBy(entry => string.Join(", ", entry.Incomparable)).OrderByDescending(group => group.Count()))
        {
            Named(text, "cli.diff.fields", [.. group], group.Key);
        }

        text.AppendLine();
    }

    /// <summary>The last line of the report proper, and the way to the rest of it.</summary>
    internal static void Summary(StringBuilder text, SnapshotDiff diff)
    {
        text.AppendLine(Texts.Of(
            "cli.diff.summaryBrief",
            diff.Added.Count,
            diff.Removed.Count,
            Of(diff.Changed, DifferenceKind.Setting).Count,
            Of(diff.Changed, DifferenceKind.ProgramFile).Count,
            diff.Changed.Count(entry => entry.State is not null)));

        if (diff.Changed.Any(entry => entry.Kind != DifferenceKind.Setting || entry.InBrief.Count < entry.Differences.Count))
        {
            text.AppendLine(Texts.Of("cli.diff.gathered"));
        }
    }

    private static List<ChangedEntry> Of(IReadOnlyList<ChangedEntry> entries, DifferenceKind kind) =>
        [.. entries.Where(entry => entry.Kind == kind)];

    private static bool NotState(FieldDifference difference) => difference.Kind != DifferenceKind.RunningState;

    /// <summary>
    /// The entries whose program is another file: first the ones with something of their own to say, then
    /// the ones whose file changed and whose version did not, and then one line per step from one version
    /// to another, the most common first.
    /// </summary>
    private static void Programs(StringBuilder text, List<ChangedEntry> entries, ChangeTrail trail)
    {
        if (entries.Count == 0)
        {
            return;
        }

        text.AppendLine(Texts.Of("cli.diff.program", entries.Count));

        DiffText.Entries(
            text,
            entries.Where(entry => entry.OnlyVersion is null && !entry.OnlyFile),
            entry => entry.InBrief.Where(NotState),
            trail);

        // The version was the same before and after, or nobody knows one - two sentences, because the first
        // is worth a second look and the second only says there is nothing to go by.
        Named(text, "cli.diff.sameVersion", [.. entries.Where(entry => entry.OnlyFile && entry.VersionOnBothSides is not null)]);
        Named(text, "cli.diff.unknownVersion", [.. entries.Where(entry => entry.OnlyFile && entry.VersionOnBothSides is null)]);

        Steps(text, entries, entry => entry.OnlyVersion is { } step ? (step.Before, step.After) : null);

        text.AppendLine();
    }

    /// <summary>
    /// Everything whose running state differs, whichever section it already stands in - somebody asking
    /// what is stopped now gets the whole answer in one place, and the heading says so when it repeats.
    /// </summary>
    private static void States(StringBuilder text, IReadOnlyList<ChangedEntry> entries, ChangeTrail trail)
    {
        var moved = entries.Where(entry => entry.State is not null).ToList();

        if (moved.Count == 0)
        {
            return;
        }

        text.AppendLine(Texts.Of(
            moved.TrueForAll(entry => entry.Kind == DifferenceKind.RunningState) ? "cli.diff.state" : "cli.diff.stateToo",
            moved.Count));

        // One that also holds a field nobody could compare is listed on its own, because this is the only
        // place it stands and a gathered line has no room to admit it.
        var partly = moved.Where(entry => entry.Kind == DifferenceKind.RunningState && entry.Incomparable.Count > 0).ToList();

        DiffText.Entries(text, partly, entry => entry.Differences, trail);
        Steps(text, [.. moved.Except(partly)], entry => (entry.State!.Before, entry.State.After));

        text.AppendLine();
    }

    /// <summary>One line per step from one value to another with every entry that took it, the most common first.</summary>
    private static void Steps(StringBuilder text, List<ChangedEntry> entries, Func<ChangedEntry, (string? Before, string? After)?> step)
    {
        var steps = entries
            .Select(entry => (Entry: entry, Step: step(entry)))
            .Where(taken => taken.Step is not null)
            .GroupBy(taken => taken.Step!.Value, taken => taken.Entry)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key.Before, StringComparer.Ordinal)
            .ThenBy(group => group.Key.After, StringComparer.Ordinal);

        foreach (var group in steps)
        {
            Named(text, "cli.diff.step", [.. group], DiffText.Value(group.Key.Before), DiffText.Value(group.Key.After));
        }
    }

    /// <summary>What a line is about, how many, and the name of every one, going on underneath where they do not fit.</summary>
    private static void Named(StringBuilder text, string key, List<ChangedEntry> entries, params string[] values)
    {
        if (entries.Count == 0)
        {
            return;
        }

        var said = Texts.Of(key, [entries.Count, .. values]);
        var taken = ListingTable.Wide(said);

        text.Append(said);

        for (var index = 0; index < entries.Count; index++)
        {
            var name = Printable.Of(entries[index].ServiceName) + (index < entries.Count - 1 ? "," : string.Empty);
            var needs = ListingTable.Wide(name);

            if (taken + 1 + needs > Width)
            {
                text.AppendLine().Append(Continued);
                taken = Continued.Length;
            }
            else
            {
                text.Append(' ');
                taken++;
            }

            text.Append(name);
            taken += needs;
        }

        text.AppendLine();
    }
}
