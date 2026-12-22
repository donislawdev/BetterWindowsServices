using System.Text.Json;
using Bws.Core;
using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// <c>bws check</c> - whether every entry a name or a query picks out is as <c>--expect</c> describes,
/// answered with exit code 0 or 6 and a line for every entry that is not. Since 2026-12-01, backlog 556 part
/// (c), the owner's decision D1. The judging itself is the core's (<see cref="QueryCheck"/>), so the window
/// could ask the same question one day without a second copy of the answer.
/// </summary>
internal static class CheckCommand
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,

        // The escaping AsciiJson argues for, so a service name nobody expected survives the console.
        Encoder = AsciiJson.Encoder
    };

    /// <summary>
    /// The expectation, read before the manager is opened - or null, with the code to end on when it does not
    /// read. Null with no code for every other verb.
    /// </summary>
    /// <remarks>
    /// <b>Every word in it has to name a field.</b> <c>--expect running</c> is how the specification first
    /// wrote this line, and in the query language a bare word searches names and descriptions - so that line
    /// would run, pass on any entry with "running" in its description, and answer a question nobody asked. A
    /// refusal naming the word costs one retry. Loosening this later is an addition, where tightening it after
    /// people had scripts on it would not be.
    /// </remarks>
    internal static Query? Expected(CommandLine options, out int? refused)
    {
        refused = null;

        if (options.Kind != CommandKind.Check)
        {
            return null;
        }

        var parsed = QueryParser.Parse(options.Expect);

        if (!parsed.IsValid)
        {
            // Said which of the two it is about, because the query beside it speaks the same language and
            // its mistakes read exactly the same.
            Console.Error.WriteLine(Texts.Of("cli.check.expectInvalid"));

            foreach (var problem in parsed.Problems)
            {
                Console.Error.WriteLine(QueryMessages.Of(problem));
            }

            refused = ExitCode.Usage;

            return null;
        }

        var expected = parsed.Query!;

        if (expected.IsEmpty || expected.WordsWithoutAField.Count > 0)
        {
            Console.Error.WriteLine(expected.IsEmpty
                ? Texts.Of("cli.check.expectMissing")
                : Texts.Of("cli.check.expectNeedsFields", string.Join(", ", expected.WordsWithoutAField)));

            refused = ExitCode.Usage;

            return null;
        }

        return expected;
    }

    /// <summary>
    /// What has to be read over every entry before the check can choose among them: what the query asks
    /// about, and nothing for a name.
    /// </summary>
    internal static ExtraRead ChoosingNeeds(CommandLine options, Query selection) =>
        options.ServiceName.Length > 0 ? ExtraRead.None : selection.Needs;

    /// <summary>
    /// The entries the check may judge: the one named, or every entry the query does not certainly turn away.
    /// </summary>
    /// <remarks>
    /// What only the expectation asks about is read over these and not over the machine, because the costly
    /// reading is the signatures - about a second over eight hundred entries (ListCommand says where it was
    /// measured) - and <c>bws check Spooler --expect signed:yes</c> run every minute by a monitor needs one file
    /// of it, not every file on the machine.
    /// </remarks>
    internal static IReadOnlyList<ScmEntry> Candidates(IReadOnlyList<ScmEntry> entries, CommandLine options, Query selection)
    {
        if (options.ServiceName.Length > 0)
        {
            return [.. entries.Where(entry => Named(entry, options))];
        }

        var choosing = selection.Pass();

        return [.. entries.Where(entry => !choosing.Match(entry).RuledOut)];
    }

    /// <summary>
    /// Read what the two queries ask about, judge, and answer with code 0 or 6. What could not be settled is
    /// in the answer itself, an entry at a time, so nothing about the query is reported beside it.
    /// </summary>
    internal static (string? Data, int Exit) Run(CommandLine options, MachineRun machine, Query selection, Query expected)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(expected);

        // Expecting signed:yes has asked for signatures just as selecting by it has. Over the machine go the
        // families that choosing the entries asks about, and memory, which counts who shares a process and so
        // has no other way to be read. The rest is read over what the check may judge.
        var needs = selection.Needs | expected.Needs;
        var overAll = ChoosingNeeds(options, selection) | (needs & ExtraRead.Memory);
        var entries = machine.Fill(machine.Entries, overAll);
        var judged = machine.Fill(Candidates(entries, options, selection), needs & ~overAll);
        var check = Judge(judged, options, selection, expected);
        machine.Stop();

        var data = options.Json ? Json(check) : Text(check, options);

        machine.Report();

        return (data, check.AsExpected ? ExitCode.Ok : ExitCode.NotAsExpected);
    }

    /// <summary>
    /// The check, over the entry named or over what the query selects. By name the way the manager compares
    /// names - case-insensitively, and the internal name only, for the reason <c>show</c> gives.
    /// </summary>
    internal static CheckResult Judge(IReadOnlyList<ScmEntry> entries, CommandLine options, Query selection, Query expected) =>
        options.ServiceName.Length > 0
            ? QueryCheck.Run([.. entries.Where(entry => Named(entry, options))], selection: null, expected)
            : QueryCheck.Run(entries, selection, expected);

    private static bool Named(ScmEntry entry, CommandLine options) =>
        string.Equals(entry.ServiceName, options.ServiceName, StringComparison.OrdinalIgnoreCase);

    /// <summary>The answer for a person: one line with the verdict, then one per entry that did not pass.</summary>
    internal static string Text(CheckResult result, CommandLine options)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(options);

        // Nothing checked is a no, and it gets a sentence of its own: "0 of 0" would read as a pass to anybody
        // skimming, and the cause is the useful part - a name that is not there, or a query that found nothing.
        if (result.Checked == 0)
        {
            return options.ServiceName.Length > 0
                ? Texts.Of("cli.check.noSuchEntry", options.ServiceName)
                : Texts.Of("cli.check.nothingMatched");
        }

        var lines = new List<string>
        {
            result.AsExpected
                ? Texts.Of("cli.check.asExpected", result.Checked)
                : Texts.Of("cli.check.notAsExpected", result.Checked, result.Failures.Count)
        };

        lines.AddRange(result.Failures.Select(failure => Texts.Of(
            FindingKey(failure.Finding), failure.Entry.ServiceName, StatusWords.Of(failure.Entry.Status))));

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// The answer for a script. The verdict first, because it qualifies everything after it, and every count
    /// written out, so "nothing was checked" is <c>checked: 0</c> rather than something to infer.
    /// </summary>
    internal static string Json(CheckResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var document = new CheckDocument(
            result.AsExpected,
            result.Checked,
            result.Passed,

            // Spelled as the enumerations spell them, rule 5 of docs/03 - MachineDocumentValueGuards holds
            // both to that.
            [.. result.Failures.Select(failure => new FailureDocument(
                failure.Entry.ServiceName, failure.Entry.Status.ToString(), failure.Finding.ToString()))]);

        return AsciiJson.Serialize(document, Options);
    }

    /// <summary>The sentence for one finding, written out per member so a missing key fails loudly.</summary>
    private static string FindingKey(CheckFinding finding) => finding switch
    {
        CheckFinding.NotAsExpected => "cli.check.finding.notAsExpected",
        CheckFinding.Unconfirmed => "cli.check.finding.unconfirmed",
        CheckFinding.Undecided => "cli.check.finding.undecided",
        _ => throw new ArgumentOutOfRangeException(nameof(finding), finding, "A check has no other finding.")
    };

    // The order of the members below IS the order of the keys in the document.
    private sealed record CheckDocument(bool AsExpected, int Checked, int Passed, IReadOnlyList<FailureDocument> Failed);

    private sealed record FailureDocument(string ServiceName, string Status, string Finding);
}
