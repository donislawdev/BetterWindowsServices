using System.Text.Json;
using Bws.Core.Querying;

namespace Bws.Cli;

/// <summary>
/// <c>bws check</c> - whether every entry a name or a query picks out is as <c>--expect</c> describes,
/// answered with exit code 0 or 6 and a line for every entry that is not. Since 2026-12-01, backlog 556 part
/// (c), the owner's decision D1. The reading and the judging are the core's (<see cref="CheckReading"/>), so the
/// window asks the same question without a second copy of the answer.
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
    /// read. Null with no code for every other verb. What may be asked is the core's rule
    /// (<see cref="CheckExpectation"/>), and only the sentences are this file's.
    /// </summary>
    internal static Query? Expected(CommandLine options, out int? refused)
    {
        refused = null;

        if (options.Kind != CommandKind.Check)
        {
            return null;
        }

        var expectation = CheckExpectation.Read(options.Expect);

        if (expectation.Fault is not { } fault)
        {
            return expectation.Query;
        }

        // Said which of the two it is about, because the query beside it speaks the same language and its
        // mistakes read exactly the same.
        Console.Error.WriteLine(Said(fault, expectation));

        foreach (var problem in expectation.Problems)
        {
            Console.Error.WriteLine(QueryMessages.Of(problem));
        }

        refused = ExitCode.Usage;

        return null;
    }

    /// <summary>The sentence for an expectation that cannot be checked.</summary>
    internal static string Said(ExpectationFault fault, CheckExpectation expectation) => fault switch
    {
        ExpectationFault.Mistaken => Texts.Of("cli.check.expectInvalid"),
        ExpectationFault.Empty => Texts.Of("cli.check.expectMissing"),
        _ => Texts.Of("cli.check.expectNeedsFields", string.Join(", ", expectation.WordsWithoutAField))
    };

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

        // By name the way the manager compares names - case-insensitively, and the internal name only, for the
        // reason show gives.
        var subject = options.ServiceName.Length > 0 ? CheckSubject.Named(options.ServiceName) : CheckSubject.Picked(selection);
        var check = CheckReading.Run(machine.Entries, subject, expected, machine.Fill);

        machine.Stop();

        var data = options.Json ? Json(check) : Text(check, options);

        machine.Report();

        return (data, check.AsExpected ? ExitCode.Ok : ExitCode.NotAsExpected);
    }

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
