namespace Bws.Core.Querying;

/// <summary>
/// What a check is about: the one entry with this internal name, or every entry a query picks. One of the two is
/// there and the other is null.
/// </summary>
public sealed class CheckSubject
{
    private CheckSubject(string? serviceName, Query? selection)
    {
        ServiceName = serviceName;
        Selection = selection;
    }

    /// <summary>The internal name, compared the way the manager compares names - whole, and without case.</summary>
    private string? ServiceName { get; }

    /// <summary>The query that picks the entries.</summary>
    internal Query? Selection { get; }

    /// <summary>A check of one entry.</summary>
    public static CheckSubject Named(string serviceName) => new(serviceName, null);

    /// <summary>A check of everything a query picks.</summary>
    public static CheckSubject Picked(Query selection) => new(null, selection);

    /// <summary>
    /// The entries the check may judge: the one named, or every entry the query does not certainly turn away.
    /// </summary>
    internal IReadOnlyList<ScmEntry> Candidates(IReadOnlyList<ScmEntry> entries)
    {
        if (Selection is not { } selection)
        {
            return [.. entries.Where(entry => string.Equals(entry.ServiceName, ServiceName, StringComparison.OrdinalIgnoreCase))];
        }

        var choosing = selection.Pass();

        return [.. entries.Where(entry => !choosing.Match(entry).RuledOut)];
    }
}

/// <summary>
/// A check from a fresh listing to its answer: which costly families are read, over which entries, and then the
/// judging (<see cref="QueryCheck"/>). One order for the command line and the window, because two copies of it
/// could answer differently about one machine.
/// </summary>
public static class CheckReading
{
    /// <summary>Reads what the two queries ask about and judges.</summary>
    /// <param name="entries">Everything the manager listed.</param>
    /// <param name="subject">Which of it the check is about.</param>
    /// <param name="expected">What every chosen entry should be like.</param>
    /// <param name="fill">
    /// Reads the named families into the entries it is handed, and hands them back - the caller's own passes, so
    /// each front end keeps its readers and its clock.
    /// </param>
    /// <remarks>
    /// Expecting <c>signed:yes</c> has asked for signatures just as selecting by it has. Over the whole machine go
    /// the families that choosing the entries asks about, and memory, which counts who shares a process and so has
    /// no other way to be read. The rest is read only over what the check may judge, because the costly reading is
    /// the signatures - about a second over eight hundred entries - and <c>bws check Spooler --expect signed:yes</c>
    /// run every minute by a monitor needs one file of it, not every file on the machine.
    /// </remarks>
    public static CheckResult Run(
        IReadOnlyList<ScmEntry> entries,
        CheckSubject subject,
        Query expected,
        Func<IReadOnlyList<ScmEntry>, ExtraRead, IReadOnlyList<ScmEntry>> fill)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(fill);

        var choosing = subject.Selection?.Needs ?? ExtraRead.None;
        var overAll = choosing | (expected.Needs & ExtraRead.Memory);
        var candidates = subject.Candidates(fill(entries, overAll));

        return QueryCheck.Run(fill(candidates, expected.Needs & ~overAll), subject.Selection, expected);
    }
}
