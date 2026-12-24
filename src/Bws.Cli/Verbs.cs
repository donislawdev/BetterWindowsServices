using Bws.Core.Planning;
using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// One command as the rest of this tool needs to know it: how it is typed, which words it has room for, and what
/// it asks of the service manager.
/// </summary>
/// <param name="Kind">Which command.</param>
/// <param name="Spelling">
/// How it is written on the command line. <b>Never worked out from the name of the enumeration value</b>:
/// <see cref="CommandKind.SnapshotCreate"/> lower-cased reads "snapshotcreate", which nobody can type, and it once
/// went out in the message telling people where a switch does work.
/// </param>
/// <param name="Takes">
/// The key of the phrase naming the words it has room for, for the sentence about a word too many (backlog 233).
/// A phrase rather than a number, because it carries what a number could not: that <c>list</c> takes no name since
/// it narrows with a query, and that <c>start-type</c> takes two words rather than one.
/// </param>
/// <param name="Asks">What it asks of the service manager. Null for a command that changes no service.</param>
/// <param name="ReadsAName">Whether a command that changes no service is about one entry somebody named.</param>
internal sealed record Verb(
    CommandKind Kind, string Spelling, string Takes, ActionKind? Asks = null, bool ReadsAName = false)
{
    /// <summary>Whether it is about one named entry - see <see cref="Verbs.TakesAName"/>. Every write is.</summary>
    internal bool TakesAName => ReadsAName || Asks is not null;
}

/// <summary>
/// Every command this tool has, one row each, and the questions the rest of the tool asks about them.
///
/// <b>One table since 2026-12-22, because a new verb used to be written into six lists in three files</b> - the
/// words the reader knows, the order they are offered in, the spelling, the words each has room for, which of them
/// write, and what each write asks. Now it is a value of <see cref="CommandKind"/>, a row here, and its switches in
/// <see cref="OptionSurface.Surface"/>, which stays a table of its own because it mirrors the one in docs/02.
///
/// <b>Nothing here is a guess about a row that is missing.</b> A kind with no row is refused loudly, and
/// CommandLinePropertyTests turns red for a kind no typed word reaches.
/// </summary>
internal static class Verbs
{
    /// <summary>
    /// The noun a snapshot command begins with. It is a word of its own rather than a command: <c>bws snapshot</c>
    /// alone is half typed, and E1 of the specification puts more than one verb under it.
    /// </summary>
    internal const string Snapshot = "snapshot";

    /// <summary>The word that is a command by itself and the beginning of four others.</summary>
    internal const string Mcp = "mcp";

    private const string OneName = "cli.takes.oneName";

    /// <summary>
    /// The commands, in the order the usage text lists them.
    ///
    /// <b>The order carries meaning.</b> A mistyped word equally close to two commands is offered the earlier one.
    /// So start-type stands after start, which is the verb somebody is far likelier to have meant, and the tools
    /// and the licence stand last, because nothing typed in a hurry on a server was meant to be either.
    /// </summary>
    private static readonly Verb[] Table =
    [
        new(CommandKind.List, "list", "cli.takes.query"),
        new(CommandKind.Show, "show", OneName, ReadsAName: true),

        // A name it does not require, because --query may stand in for it - so the phrase says both. The one
        // command here where a name nobody can find is not code 2 (CommandKind.Check).
        new(CommandKind.Check, "check", "cli.takes.nameOrQuery", ReadsAName: true),

        new(CommandKind.Stop, "stop", OneName, ActionKind.Stop),
        new(CommandKind.Start, "start", OneName, ActionKind.Start),
        new(CommandKind.Restart, "restart", OneName, ActionKind.Restart),

        // services.msc's Pause and Resume.
        new(CommandKind.Pause, "pause", OneName, ActionKind.Pause),
        new(CommandKind.Resume, "resume", OneName, ActionKind.Resume),

        new(CommandKind.SetStartType, "start-type", "cli.takes.nameAndStartType", ActionKind.SetStartType),

        // The Recovery tab and the Log On tab of services.msc.
        new(CommandKind.SetRecovery, "recovery", "cli.takes.nameAndRecovery", ActionKind.SetRecovery),
        new(CommandKind.SetAccount, "account", "cli.takes.nameAndAccount", ActionKind.SetAccount),

        // The word taskkill says it replaces, and the word PowerShell aliases Stop-Process to. With --restart it
        // asks for something else - WriteCommands.AskedFor.
        new(CommandKind.Kill, "kill", OneName, ActionKind.ForceStop),

        new(CommandKind.SnapshotCreate, "snapshot create", "cli.takes.oneFile"),
        new(CommandKind.SnapshotDiff, "snapshot diff", "cli.takes.twoFiles"),

        // A name it can do without, and the phrase says so - "one name" would send somebody who typed two looking
        // for which one is required. It takes one all the same: the first bare word belongs to it, and a name
        // nobody can find is a mistake there too.
        new(CommandKind.History, "history", "cli.takes.oneNameAtMost", ReadsAName: true),

        // Every word after the name is a tag, so tag never has a word too many. A note is one text.
        new(CommandKind.Tag, "tag", "cli.takes.nameAndTags", ReadsAName: true),
        new(CommandKind.Note, "note", "cli.takes.nameAndNote", ReadsAName: true),

        // The words after tool and tool fix are names of tools and fixes, not of services - and the phrase says so,
        // because "one name" there would send somebody to type Spooler.
        new(CommandKind.Tool, "tool", "cli.takes.oneTool"),
        new(CommandKind.Fixes, "tool fix", "cli.takes.oneFix"),

        // Two kinds with one spelling would make "--dry-run does not apply to tool fix. It works with: ..., tool
        // fix" - a sentence refusing a command and then naming it. So the one that runs a fix carries the word it
        // needs. A fix IS a restart with dependants (QuickFix.Ask in the core), and TypedWords has already put the
        // fix's service and its dependants on the line.
        new(CommandKind.Fix, "tool fix NAME", "cli.takes.oneFix", ActionKind.Restart),

        // Reads the whole machine, so it takes no word of its own.
        new(CommandKind.MemoryIntegrity, "tool memory-integrity", "cli.takes.wholeMachine"),

        // For apps with an AI assistant, and the four things a person says or asks about them. One word for all of
        // it, so that the top level stays short.
        new(CommandKind.Mcp, "mcp", "cli.takes.mcp"),
        new(CommandKind.McpAllow, "mcp allow", "cli.takes.oneReach"),
        new(CommandKind.McpDeny, "mcp deny", "cli.takes.nothing"),
        new(CommandKind.McpStatus, "mcp status", "cli.takes.nothing"),
        new(CommandKind.McpConfig, "mcp config", "cli.takes.oneApp"),

        // The word every other tool puts this under, and the spelling SPDX uses for the field - CommandKind.License.
        // The only command that takes no words at all, so the phrase says that rather than naming a shape.
        new(CommandKind.License, "license", "cli.takes.nothing")
    ];

    /// <summary>Every word a line can begin with, in the order of the table. Snapshot once, though two commands follow it.</summary>
    internal static IReadOnlyList<string> Words { get; } =
        [.. Table.Select(verb => verb.Spelling.Split(' ')[0]).Distinct(StringComparer.Ordinal)];

    /// <summary>The words that can follow <c>snapshot</c>, for the message offering them.</summary>
    internal static IReadOnlyList<string> Subcommands { get; } = Under(Snapshot);

    /// <summary>The words that can follow <c>mcp</c>.</summary>
    internal static IReadOnlyList<string> McpWords { get; } = Under(Mcp);

    /// <summary>
    /// Which command a word typed first stands for, or <see cref="CommandKind.None"/>. A command of two words is
    /// never reached by one: <c>bws "tool fix"</c> in quotes is a word nobody has.
    /// </summary>
    internal static CommandKind Typed(string word)
    {
        var lower = word.ToLowerInvariant();

        return lower.Contains(' ', StringComparison.Ordinal)
            ? CommandKind.None
            : KindOf(Table.FirstOrDefault(verb => string.Equals(verb.Spelling, lower, StringComparison.Ordinal)));
    }

    /// <summary>Which command the word after <c>snapshot</c> stands for, or <see cref="CommandKind.None"/>.</summary>
    internal static CommandKind AfterSnapshot(string word) =>
        KindOf(Table.FirstOrDefault(verb => Arguments.Matches(Snapshot + " " + word, verb.Spelling)));

    /// <summary>Which command the word after <c>mcp</c> stands for, or <see cref="CommandKind.None"/>.</summary>
    internal static CommandKind AfterMcp(string word) =>
        KindOf(Table.FirstOrDefault(verb => Arguments.Matches(Mcp + " " + word, verb.Spelling)));

    /// <summary>
    /// Which command the word after <c>tool</c> stands for, or <see cref="CommandKind.None"/> when no tool is
    /// called that.
    ///
    /// <b>The catalogue decides which tools exist, and this decides what each is on the command line</b> - the same
    /// split the window makes between the catalogue and the section it draws for each tool. An arm per tool rather
    /// than a rule, and the default refuses: a tool added to the catalogue and not here is caught by a test walking
    /// the catalogue (ToolCommandTests), not discovered by a person.
    /// </summary>
    internal static CommandKind AfterTool(string word) => ToolCatalog.Named(word) switch
    {
        { } tool when tool == ToolCatalog.Fix => CommandKind.Fixes,
        { } tool when tool == ToolCatalog.MemoryIntegrity => CommandKind.MemoryIntegrity,
        _ => CommandKind.None
    };

    /// <summary>How a command is written on the command line - see <see cref="Verb.Spelling"/>.</summary>
    internal static string Spelling(CommandKind kind) => Of(kind).Spelling;

    /// <summary>How many bare words a command has room for, as the key of a phrase saying so - see <see cref="Verb.Takes"/>.</summary>
    internal static string TakesWhat(CommandKind kind) => Of(kind).Takes;

    /// <summary>
    /// Whether the command is about ONE entry somebody named, rather than about whatever a query selects.
    ///
    /// <b>This line, not read against write, is the one the reader and the exit code both need.</b> A bare word
    /// after a verb belongs to the verb only when the verb takes a name - after "list" there is no such word at
    /// all, and taking one there would mean `bws list Spooler` quietly printed the whole machine. And a name that
    /// matches nothing is a mistake worth code 2, while a query that matches nothing is an answer worth code 0.
    /// That a name may be left out, on history and check, is said in Refusals.
    /// </summary>
    internal static bool TakesAName(CommandKind kind) => Row(kind) is { TakesAName: true };

    /// <summary>What a command asks of the service manager, or null when it changes no service.</summary>
    internal static ActionKind? Asks(CommandKind kind) => Row(kind)?.Asks;

    private static IReadOnlyList<string> Under(string noun) =>
    [
        .. Table
            .Where(verb => verb.Spelling.StartsWith(noun + " ", StringComparison.Ordinal))
            .Select(verb => verb.Spelling[(noun.Length + 1)..])
    ];

    private static CommandKind KindOf(Verb? verb) => verb?.Kind ?? CommandKind.None;

    private static Verb? Row(CommandKind kind) => Table.FirstOrDefault(verb => verb.Kind == kind);

    private static Verb Of(CommandKind kind) => Row(kind) ?? throw new ArgumentOutOfRangeException(
        nameof(kind), kind, "This is not a command, or it has no row in the table of them.");
}
