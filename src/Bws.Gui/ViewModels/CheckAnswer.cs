using System.Globalization;
using Bws.Core;
using Bws.Core.Planning;
using Bws.Core.Querying;

namespace Bws.Gui.ViewModels;

/// <summary>
/// One answer of a check, as the window shows it: yes or no in words, when the machine was read, every entry that did
/// not pass, and the line that asks the same from a script. Worked out once and never changed - a new check is a new
/// answer.
/// </summary>
public sealed class CheckAnswer
{
    private CheckAnswer(PlanOutcome outcome, string verdict)
    {
        Outcome = outcome;
        Verdict = verdict;
    }

    /// <summary>
    /// Which mark and edge the answer wears. The plan sheet's own two outcomes, so a yes here looks like a run that
    /// arrived and a no like one that fell short - one meaning, one look.
    /// </summary>
    public PlanOutcome Outcome { get; }

    /// <summary>The answer in one sentence, yes or no first.</summary>
    public string Verdict { get; }

    /// <summary>
    /// When the machine was read, and what the reading could not see. Under a yes as much as under a no: a window
    /// without administrator rights was handed fewer entries, and a yes about fewer entries has to say so.
    /// </summary>
    public string Notes { get; private init; } = string.Empty;

    /// <summary>Every entry that did not pass.</summary>
    public IReadOnlyList<CheckRow> Rows { get; private init; } = [];

    /// <summary>Whether there is a table to show.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>The <c>bws check</c> line that asks the same question, or nothing when the check could not be made.</summary>
    public string Command { get; private init; } = string.Empty;

    /// <summary>What the line is for and what its codes say - and which PowerShell it needs, when it matters.</summary>
    public string CommandHeading { get; private init; } = string.Empty;

    /// <summary>Whether there is such a line.</summary>
    public bool HasCommand => Command.Length > 0;

    /// <summary>The answer to a check that was made.</summary>
    /// <param name="result">What the core found.</param>
    /// <param name="fields">The fields somebody expected something of - what each row says it has instead.</param>
    /// <param name="read">When the machine was read.</param>
    /// <param name="elevated">Whether it was read with administrator rights.</param>
    /// <param name="command">The same check for a script.</param>
    internal static CheckAnswer Of(CheckResult result, IReadOnlyList<string> fields, DateTimeOffset read, bool elevated, CheckLine command)
    {
        ArgumentNullException.ThrowIfNull(result);

        var when = Texts.Of("gui.check.read", read.ToLocalTime().ToString("T", CultureInfo.CurrentCulture));

        return new CheckAnswer(result.AsExpected ? PlanOutcome.Arrived : PlanOutcome.FellShort, Said(result))
        {
            Notes = elevated ? when : when + " " + Texts.Of("gui.check.unelevated"),
            Rows = [.. result.Failures.Select(failure => CheckRow.Of(failure, fields))],
            Command = command.Text,
            CommandHeading = command.PowerShell7Only ? Texts.Of("gui.check.command.powershell7") : Texts.Of("gui.check.command")
        };
    }

    /// <summary>The check could not be made at all: the service manager did not answer.</summary>
    internal static CheckAnswer Failed(string why) => new(PlanOutcome.FellShort, Texts.Of("gui.check.failed", why));

    private static string Said(CheckResult result) => (result.Checked, result.Failures.Count) switch
    {
        // A no, and not a quiet one: a search that finds nothing is how a service somebody removed looks.
        (0, _) => Texts.Of("gui.check.no.nothing"),
        (1, 0) => Texts.Of("gui.check.yes.one"),
        (1, _) => Texts.Of("gui.check.no.one"),
        (var all, 0) => Texts.Of("gui.check.yes.many", all),
        _ => Texts.Of("gui.check.no.many", result.Failures.Count, result.Checked)
    };
}

/// <summary>One entry that did not pass, as a line of the table.</summary>
/// <param name="DisplayName">What a person calls it.</param>
/// <param name="ServiceName">Its internal name - what a search for it is written with.</param>
/// <param name="Now">What the fields somebody asked about hold now, in the words the list uses for them.</param>
/// <param name="Finding">Why it did not pass.</param>
public sealed record CheckRow(string DisplayName, string ServiceName, string Now, string Finding)
{
    internal static CheckRow Of(CheckFailure failure, IReadOnlyList<string> fields)
    {
        ArgumentNullException.ThrowIfNull(failure);

        var entry = failure.Entry;
        var held = ShownFor(fields).Select(column => Texts.Of("gui.check.now", Texts.Of(column.LabelKey), Columns.OneLine(column.Reads(entry))));

        return new CheckRow(
            ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName),
            entry.ServiceName,
            string.Join(Texts.Of("gui.cell.list.separator"), held),
            Said(failure.Finding));
    }

    /// <summary>
    /// The columns that say what these fields hold, each once. A disagreement is the one field that is about two
    /// others, so it is shown as those two - "Stopped" beside "Automatic" says more than "yes".
    /// </summary>
    internal static IReadOnlyList<Column> ShownFor(IReadOnlyList<string> fields) =>
        [.. fields.SelectMany(field => field == "mismatch" ? ["status", "startType"] : new[] { Columns.ShowsField(field) })
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Select(Columns.Of)
            .OfType<Column>()];

    private static string Said(CheckFinding finding) => finding switch
    {
        CheckFinding.NotAsExpected => Texts.Of("gui.check.finding.notAsExpected"),
        CheckFinding.Unconfirmed => Texts.Of("gui.check.finding.unconfirmed"),
        CheckFinding.Undecided => Texts.Of("gui.check.finding.undecided"),
        _ => throw new ArgumentOutOfRangeException(nameof(finding), finding, "A check has no other finding.")
    };
}
