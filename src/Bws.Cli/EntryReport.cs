using System.Globalization;
using Bws.Core;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// Everything this tool knows about one entry, written for a person to read.
///
/// <b>The command line half of what the window shows in its details panel, and the third field
/// catalogue in this product rather than a shared one.</b> That is a consequence of rule 2 of
/// CLAUDE.md and not an oversight: the window's catalogue is Columns.All in Bws.Screens, the core may
/// not depend on it, and ListingTable already carries its own seven. What keeps the three from
/// drifting is the glossary - every name below is a term with a binding "w kodzie" column in
/// docs/03, and tools/audit/audit.ps1 compares them.
///
/// <b>The four headings and the order inside them are the window's, copied deliberately.</b>
/// Somebody who has used one of the two interfaces should recognise the shape of the other. Where
/// the window puts a field is an argument that was already had - memory beside the process id
/// because they are two halves of one measurement, the signature under Binary because it is a
/// fact about the file - and repeating it here is cheaper than having it again differently.
///
/// <b>One field is here that the window has no column for: perUserRole.</b> It arrived on
/// 2026-08-25 and the window's half of that work is a slice of its own, so for now the two
/// catalogues differ by exactly one row, and this sentence is the record of why.
/// </summary>
internal static class EntryReport
{
    /// <summary>
    /// A value ready to be printed, with the story of how it was come by still attached.
    ///
    /// The story cannot be flattened into the text, because the whole point of the report is
    /// that "there is nothing" and "nobody would tell me" print differently and one of them is
    /// never hidden.
    /// </summary>
    private readonly record struct Told(ReadOutcome Outcome, string Text, int Code);

    /// <param name="Lines">
    /// Whether the value is several lines of this tool's own making, joined by a line feed - the triggers,
    /// since 2026-10-27. Every piece of such a value has been through <see cref="Texts.Of(string, object[])"/>
    /// already, so the only line feeds left in it are the joins.
    /// </param>
    private sealed record Field(string Key, Func<ScmEntry, Told> Reads, bool Lines = false);

    private const string Identity = "cli.show.group.basics";
    private const string About = "cli.show.group.about";
    private const string Binary = "cli.show.group.binary";
    private const string Advanced = "cli.show.group.advanced";
    private const string Recovery = "cli.show.group.recovery";

    private static readonly (string Heading, Field[] Fields)[] Catalogue =
    [
        (Identity,
        [
            new Field("cli.show.serviceName", entry => Given(entry.ServiceName)),
            new Field(
                "cli.show.displayName",
                entry => Given(ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName))),
            new Field("cli.show.description", entry => Say(entry.Description, value => value)),

            // What the administrators of this machine wrote about the entry (backlog 556 a), right under
            // what its author wrote - "do not touch" is worth seeing before the status.
            new Field("cli.show.tags", entry => Say(entry.Tags, List)),
            new Field("cli.show.note", entry => Say(entry.Note, value => value)),
            new Field("cli.show.status", entry => Given(StatusWords.Of(entry.Status))),
            new Field("cli.show.startType", entry => Say(entry.StartType, value => value.ToString())),
            new Field("cli.show.delayedAuto", entry => Say(entry.DelayedAuto, YesOrNo)),
            new Field("cli.show.account", entry => Say(entry.Account, value => value)),
            new Field("cli.show.processId", entry => Say(entry.ProcessId, value => value.ToString(CultureInfo.InvariantCulture))),
            new Field("cli.show.memory", entry => Say(entry.Memory, Memory))
        ]),

        (About,
        [
            new Field("cli.show.entryType", entry => Given(entry.EntryType.ToString())),
            new Field("cli.show.perUserRole", entry => Given(entry.PerUserRole.ToString())),
            new Field("cli.show.runsAgainstItsStartType", entry => Say(entry.RunsAgainstItsStartType, YesOrNo)),
            new Field("cli.show.runsWhileDisabled", entry => Say(entry.RunsWhileDisabled, YesOrNo)),
            new Field("cli.show.sidType", entry => Say(entry.SidType, value => value.ToString()))
        ]),

        (Binary,
        [
            new Field("cli.show.binaryPath", entry => Say(entry.BinaryPath, value => value)),
            new Field("cli.show.binaryFile", entry => Say(entry.BinaryFile, value => value)),
            new Field("cli.show.binaryOnDisk", entry => Say(entry.BinaryOnDisk, YesOrNo)),
            // A word rather than ToString - backlog 260. The listing table carries the same
            // repair, and this is the second of its two surfaces.
            new Field("cli.show.signature", entry => Say(entry.Signature, value => Phrases.Signature.Of(value.Status))),
            new Field("cli.show.publisher", entry => Publisher(entry)),
            new Field("cli.show.fileVersion", entry => Say(entry.FileVersion, value => value)),
            new Field("cli.show.binaryHash", entry => Say(entry.BinaryHash, value => value))
        ]),

        (Advanced,
        [
            new Field("cli.show.loadOrderGroup", entry => Say(entry.LoadOrderGroup, value => value)),
            new Field("cli.show.errorControl", entry => Say(entry.ErrorControl, value => value.ToString())),
            new Field("cli.show.dependsOn", entry => Say(entry.DependsOn, List)),
            new Field("cli.show.triggers", entry => Say(entry.Triggers, Triggers), Lines: true),
            new Field("cli.show.requiredPrivileges", entry => Say(entry.RequiredPrivileges, List)),
            new Field("cli.show.securityDescriptor", entry => Say(entry.SecurityDescriptor, value => value))
        ]),

        // services.msc's recovery tab, backlog 555 (2026-11-23). Last, as the tab is last there, and in the
        // window's details panel in the same order. Every part is worded from the document's form, so this
        // reads the same as a comparison of two snapshots.
        (Recovery,
        [
            new Field("cli.show.recovery.actions", entry => Part(entry, recovery => Phrases.Recovery.Actions(recovery, "\n")), Lines: true),
            new Field("cli.show.recovery.reset", entry => Part(entry, Phrases.Recovery.Reset)),
            new Field("cli.show.recovery.onNonCrashFailures", entry => Part(entry, OnNonCrashFailures)),
            new Field("cli.show.recovery.command", entry => Part(entry, Phrases.Recovery.Command)),
            new Field("cli.show.recovery.rebootMessage", entry => Part(entry, Phrases.Recovery.RebootMessage))
        ])
    ];

    /// <summary>
    /// One part of the recovery reading: the reading's own state when it was not read, and absent when the
    /// part says nothing for this entry - a program nobody named, a period of a list with no items.
    /// </summary>
    private static Told Part(ScmEntry entry, Func<RecoveryDocument, string?> render)
    {
        var told = Say(entry.Recovery, settings => render(RecoveryDocument.Of(settings)) ?? string.Empty);

        return told.Outcome == ReadOutcome.Present && told.Text.Length == 0
            ? new Told(ReadOutcome.Absent, string.Empty, 0)
            : told;
    }

    /// <summary>
    /// The report for one entry.
    ///
    /// <b>What <paramref name="full"/> governs is exactly one of the four read states.</b> A field
    /// that is genuinely absent is left out without it, because most entries have more empty fields
    /// than filled ones and a wall of "none" is a report nobody reads to the end. A field nobody
    /// could read is printed either way - rule 8 of CLAUDE.md forbids swallowing a failed read, and
    /// a switch able to hide one would be that rule broken and spelled as an option.
    ///
    /// A heading with nothing under it is left out too, for the same reason and by the same rule:
    /// it is empty because its fields were, not because anything went wrong.
    /// </summary>
    internal static string Render(ScmEntry entry, bool full)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var lines = new List<string>();

        foreach (var (heading, fields) in Catalogue)
        {
            var shown = fields
                .Select(field => (field.Key, Told: field.Reads(entry), field.Lines))
                .Where(pair => full || pair.Told.Outcome != ReadOutcome.Absent)
                .ToList();

            if (shown.Count == 0)
            {
                continue;
            }

            if (lines.Count > 0)
            {
                lines.Add(string.Empty);
            }

            lines.Add(Texts.Of(heading));

            // The width of the widest label in THIS section rather than in the whole report, so a
            // long name in one section does not push every other section's values across the
            // screen. Sections are read one at a time and a column that lines up inside one is
            // what makes it scannable.
            var width = shown.Max(pair => Texts.Of(pair.Key).Length);

            lines.AddRange(shown.SelectMany(pair => Aligned(Texts.Of(pair.Key).PadRight(width), Spell(pair.Told), pair.Lines)));
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// One field as the lines it prints: the label and the value, and for a value of several lines of this
    /// tool's own making - the triggers, since 2026-10-27 (backlog 625) - every further line under the
    /// first one's value rather than at the left edge.
    ///
    /// <b>ONLY those values are split, and that is the half that matters.</b> A line break inside a value
    /// that came from outside - a description, a path, a name out of a snapshot - is written out as
    /// <c>&lt;U+000A&gt;</c> by <see cref="Texts.Of(string, object[])"/> since stability report C-4, because a
    /// value free to break the line can print a line that looks like a field of this report. The first
    /// version of this method split every value and <c>TerminalTextTests</c> went red on it.
    /// </summary>
    private static IEnumerable<string> Aligned(string label, string value, bool lines)
    {
        var parts = lines ? value.Split('\n') : [value];
        var first = Texts.Of("cli.show.line", label, parts[0]);
        var under = new string(' ', first.Length - Printable.Of(parts[0]).Length);

        return parts.Skip(1).Select(part => under + part).Prepend(first);
    }

    /// <summary>
    /// How one value reads once its state is taken into account.
    ///
    /// The refusal carries its number, because the number is the only thing that tells "you are
    /// not allowed" from "it was gone by the time we asked" - ReadOutcome.Denied says so at
    /// length, and flattening the two into one sentence is the mistake it warns about.
    /// </summary>
    private static string Spell(Told told) => told.Outcome switch
    {
        ReadOutcome.Present => told.Text,
        ReadOutcome.Absent => Texts.Of("cli.show.absent"),
        ReadOutcome.Denied => told.Code == AccessDenied.Code
            ? Texts.Of("cli.show.denied", told.Code)
            : Texts.Of("cli.show.unreadable", told.Code),
        _ => Texts.Of("cli.show.notRead")
    };

    /// <summary>A value that is always there, because it came with the enumeration itself.</summary>
    private static Told Given(string text) => new(ReadOutcome.Present, text, 0);

    private static Told Say<T>(Reading<T> reading, Func<T, string> render) => reading.Outcome switch
    {
        ReadOutcome.Present => new Told(ReadOutcome.Present, render(reading.Value!), 0),
        ReadOutcome.Denied => new Told(ReadOutcome.Denied, string.Empty, reading.ErrorCode),
        var outcome => new Told(outcome, string.Empty, 0)
    };

    /// <summary>
    /// Who signed the file, which is a field of the signature rather than a reading of its own.
    ///
    /// A signature that was read and names nobody is absent here rather than present and empty -
    /// an unsigned file has no publisher, and printing a blank beside the word would be the empty
    /// cell this tool spends its rules avoiding.
    ///
    /// A name the signature does not vouch for carries "(not verified)", the window's words for
    /// the same thing - on its own line it would otherwise read as a fact two lines below
    /// "Tampered" (security report S-6, 2026-10-06). The JSON keeps the bare name.
    /// </summary>
    private static Told Publisher(ScmEntry entry)
    {
        var signature = entry.Signature;

        if (signature.Outcome != ReadOutcome.Present)
        {
            return Say(signature, value => value.Status.ToString());
        }

        var publisher = signature.Value!.Publisher;

        if (string.IsNullOrEmpty(publisher))
        {
            return new Told(ReadOutcome.Absent, string.Empty, 0);
        }

        return signature.Value.VouchesForPublisher
            ? new Told(ReadOutcome.Present, publisher, 0)
            : new Told(ReadOutcome.Present, Texts.Of("cli.cell.publisherNotVerified", publisher), 0);
    }

    private static string YesOrNo(bool value) => Texts.Of(value ? "cli.show.yes" : "cli.show.no");

    /// <summary>Whether a stop with an error counts as a failure too - null with no items, where it decides nothing.</summary>
    private static string? OnNonCrashFailures(RecoveryDocument recovery) =>
        recovery.Actions.Count == 0 ? null : YesOrNo(recovery.OnNonCrashFailures);

    private static string List(IReadOnlyList<string> values) => string.Join(", ", values);

    // THE KIND GETS A WORD AND THE ACTION KEEPS ITS NAME, and that asymmetry is measured rather
    // than careless - backlog 260. Seven of the nine kinds read as words jammed together, so they
    // get words the way the state and the signature do. The action has three members
    // - Unknown, Start and Stop - so its value name and the word for a person are the same string
    // and there is nothing to disagree about. Turning it into a lookup would buy one more file and
    // three more keys to say what it already says.
    //
    // A TRIGGER PER LINE WITH ITS SUBTYPE AND DATA SINCE 2026-10-27 (backlog 625), where it used to be
    // the kinds and actions joined by commas - through the document form, so a live entry reads the
    // way a comparison reads the same trigger. The kind, the action and the subtype stand on the first line
    // and each data item on a line of its own under it, indented (owner's decision "B - data under the
    // trigger", 2026-10-27).
    private static string Triggers(IReadOnlyList<ServiceTrigger> triggers) => string.Join(
        '\n',
        triggers.Select(TriggerDocument.Of).SelectMany(trigger => Phrases.Trigger.Items(trigger)
            .Select(item => Texts.Of("cli.show.trigger.data", item))
            .Prepend(Phrases.Trigger.Head(trigger))));

    /// <summary>
    /// Megabytes with one decimal, the same as the listing, so the two agree about one entry.
    ///
    /// The sharing is said rather than left to be worked out, for the reason ListingTable gives at
    /// length: five entries quoting the same 36 MB is correct and adds up to five times the truth.
    /// </summary>
    private static string Memory(ProcessMemory memory)
    {
        var size = Texts.Of(
            "cli.cell.megabytes",
            (memory.WorkingSet / (1024.0 * 1024)).ToString("N1", CultureInfo.InvariantCulture));

        return memory.IsShared
            ? Texts.Of("cli.cell.memoryShared", size, memory.SharedBy)
            : size;
    }
}
