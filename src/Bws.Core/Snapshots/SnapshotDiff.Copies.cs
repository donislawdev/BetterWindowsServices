namespace Bws.Core.Snapshots;

/// <summary>
/// What is taken away before two entries are laid side by side: the per-user session copies, out of the
/// entries and out of the lists that name them. And the version a changed file still has. A file of its own
/// because the comparison itself stood close to the shape guard's ceiling.
/// </summary>
public sealed partial record SnapshotDiff
{
    /// <summary>The version a file states about itself - what tells an update from a file put in its place.</summary>
    private const string Version = "fileVersion";

    /// <summary>
    /// The entries a comparison looks at: everything but the per-user session copies, and how many
    /// of those there were.
    ///
    /// <b>By the role, never by the name</b> - stability report D-1, owner's decision of 2026-09-30.
    /// A copy's name carries a session suffix, and a rule reading that shape would take a real
    /// service whose name happens to end the same way for one. The role comes from the type bits the
    /// manager hands over with every entry (docs/03, "Rola per-uzytkownik"), and it is spelled the
    /// way the enumeration spells it, like every value in the file. The template the copies are made
    /// from is not a copy and is compared field by field as before.
    /// </summary>
    private static List<EntryDocument> Kept(IReadOnlyList<EntryDocument> entries, out int leftOut)
    {
        var kept = entries.Where(entry => !IsCopy(entry)).ToList();

        leftOut = entries.Count - kept.Count;

        return kept;
    }

    /// <summary>
    /// The names one side's lists are read without: its own per-user session copies, and the other side's as
    /// far as this side does not hold an entry of that name. <b>What a snapshot says about a name itself
    /// wins</b> - an ordinary service somebody installed under the name a copy once had is a service, and a
    /// driver needing it is a change worth reporting.
    /// </summary>
    private static HashSet<string> Copies(IReadOnlyList<EntryDocument> side, IReadOnlyList<EntryDocument> other)
    {
        var copies = other.Where(IsCopy).Select(entry => entry.ServiceName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        copies.ExceptWith(side.Select(entry => entry.ServiceName));
        copies.UnionWith(side.Where(IsCopy).Select(entry => entry.ServiceName));

        return copies;
    }

    private static bool IsCopy(EntryDocument entry) =>
        string.Equals(entry.PerUserRole, nameof(PerUserRole.Instance), StringComparison.Ordinal);

    /// <summary>
    /// The entry without the session copies in the list of what needs it - owner's decision of 2026-12-22,
    /// a change of meaning under an unchanged shape.
    ///
    /// <b>The comparison said it left the copies out and still reported them.</b> A driver some copy depends
    /// on lists that copy by name, and the name gets a new suffix at every sign-in - measured that day:
    /// five entries reported as changed on a machine where nobody had touched them, and --exit-code
    /// answering 5. <b>Names of copies on either side</b>, because a copy one side was not shown is still
    /// a copy - <see cref="Copies"/>.
    ///
    /// <b>A list only copies were on becomes no list</b>, because that is how a snapshot holds an entry nothing
    /// needs - 715 of 801 that day, and an empty list on none. Left empty, it would differ from the same
    /// entry read while nobody was signed in.
    /// </summary>
    private static EntryDocument WithoutCopies(EntryDocument entry, HashSet<string> copies)
    {
        if (entry.RequiredBy is not { } needed || !needed.Any(copies.Contains))
        {
            return entry;
        }

        var kept = needed.Where(name => !copies.Contains(name)).ToList();

        return entry with { RequiredBy = kept.Count == 0 ? null : kept };
    }

    /// <summary>The version both sides read and agree on, or null - also when it was not compared at all.</summary>
    private static string? SharedVersion(System.Text.Json.Nodes.JsonObject was, System.Text.Json.Nodes.JsonObject now, IEnumerable<string> leftOut) =>
        !leftOut.Contains(Version, StringComparer.Ordinal) && Text(was[Version]) is { } version && version == Text(now[Version])
            ? version
            : null;
}
