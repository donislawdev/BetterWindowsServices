using Bws.Core.Tools;

namespace Bws.Cli;

/// <summary>
/// The bare words of a line, read as they go past: the command, what follows it, and every word nothing has a
/// place for. The switches are <see cref="TypedSwitches"/>.
///
/// <b>A word means what it means because of the words before it</b>, never because of a switch - so this knows
/// nothing about them, and a line reads the same wherever its switches stand.
/// </summary>
internal sealed class TypedWords
{
    private readonly List<string> _recoveryItems = [];
    private readonly List<string> _pinned = [];
    private readonly List<string> _extra = [];

    // THE WORD AFTER "snapshot" IS THE FIRST ONE THAT IS NOT A SWITCH, SINCE 2026-10-05 (C-4). It used to be the
    // very next word, whatever it was, so `bws snapshot --help` answered "there is no snapshot --help" with code
    // 2, and `bws snapshot --json create` was refused although `bws --json list` has always worked.
    private bool _snapshotVerbDue;

    internal CommandKind Kind { get; private set; }

    /// <summary>The entry the command is about - see <see cref="CommandLine.ServiceName"/>.</summary>
    internal string ServiceName { get; private set; } = string.Empty;

    /// <summary>The first file named - see <see cref="CommandLine.Path"/>.</summary>
    internal string Path { get; private set; } = string.Empty;

    /// <summary>The second one - see <see cref="CommandLine.Against"/>.</summary>
    internal string Against { get; private set; } = string.Empty;

    /// <summary>The start type after the name, as typed. Empty when there was none.</summary>
    internal string StartType { get; private set; } = string.Empty;

    /// <summary>
    /// The account after the name, as typed. Null when there was none, which is not the same as an empty one: the
    /// empty one is kept, so the refusal says the account is missing and a second word is a word too many.
    /// </summary>
    internal string? Account { get; private set; }

    /// <summary>The one word after <c>mcp allow</c> or <c>mcp config</c>.</summary>
    internal string? Mcp { get; private set; }

    /// <summary>The recovery actions after the name, failure 1 first.</summary>
    internal IReadOnlyList<string> RecoveryItems => _recoveryItems;

    /// <summary>The tags, or the text of the note.</summary>
    internal IReadOnlyList<string> Pinned => _pinned;

    /// <summary>Words the command has nowhere to put - see <see cref="CommandLine.Extra"/>.</summary>
    internal IReadOnlyList<string> Extra => _extra;

    /// <summary>
    /// Whether the words themselves ask for the dependants, which a quick fix does. Not a switch somebody typed,
    /// so --dependents typed beside a fix is still refused as a switch that would do nothing.
    /// </summary>
    internal bool WithDependents { get; private set; }

    /// <summary>See <see cref="CommandLine.BadVerb"/>.</summary>
    internal string? BadVerb { get; private set; }

    /// <summary>See <see cref="CommandLine.BadSubcommand"/>.</summary>
    internal string? BadSubcommand { get; private set; }

    /// <summary>Takes the next bare word of the line.</summary>
    internal void Take(string word)
    {
        if (Kind == CommandKind.None)
        {
            TakeTheCommand(word);
        }
        else if (Kind == CommandKind.Tool && BadSubcommand is null)
        {
            TakeTheTool(word);
        }
        else if (Kind == CommandKind.Fixes && BadSubcommand is null)
        {
            TakeTheFix(word);
        }
        else if (Kind == CommandKind.Mcp && BadSubcommand is null)
        {
            // The word alone is a command too, so a word nobody has leaves it standing and is the mistake.
            Kind = Verbs.AfterMcp(word) is var kind and not CommandKind.None ? kind : Kind;
            BadSubcommand = Kind == CommandKind.Mcp ? word : null;
        }
        else
        {
            TakeWhatTheCommandIsAbout(word);
        }
    }

    private void TakeTheCommand(string word)
    {
        if (_snapshotVerbDue)
        {
            _snapshotVerbDue = false;
            Kind = Verbs.AfterSnapshot(word);

            // Its own answer rather than "unknown option". Snapshot is not an option and it is not unknown - it is
            // a noun waiting for its verb, and calling it an option sends somebody to check their spelling of a
            // word they spelled correctly.
            BadSubcommand = Kind == CommandKind.None ? word : null;
        }
        else if (Arguments.Matches(word, Verbs.Snapshot))
        {
            // Empty until a word arrives, so that "bws snapshot" with nothing after it is answered as a noun
            // missing its verb.
            _snapshotVerbDue = true;
            BadSubcommand = string.Empty;
        }
        else if (Verbs.Typed(word) is var kind and not CommandKind.None)
        {
            Kind = kind;
        }
        else
        {
            // A first word that is not a verb is somebody reaching for a command, not an unknown option. Recorded
            // as its own thing so the answer can say which command they probably meant.
            //
            // Not when a subcommand has already gone wrong: `bws snapshot restore baseline.json` leaves the verb
            // unset, so the file name lands here, and "there is no command baseline.json" would answer a question
            // nobody asked in place of the true one, "there is no snapshot restore".
            BadVerb ??= BadSubcommand is null ? word : null;
        }
    }

    /// <summary>
    /// The word after <c>tool</c> names a tool, never a service. One that names nothing is kept as the half typed
    /// subcommand it is, the way the word after snapshot is, and further words are words with nowhere to go.
    /// </summary>
    private void TakeTheTool(string word)
    {
        if (Verbs.AfterTool(word) is var tool and not CommandKind.None)
        {
            Kind = tool;
        }
        else
        {
            BadSubcommand = word;
        }
    }

    /// <summary>
    /// The word after <c>tool fix</c> names a fix.
    ///
    /// <b>A FIX TURNS INTO ITS SERVICE AND ITS DEPENDANTS HERE, AT ONCE</b>, and that is what makes
    /// `bws tool fix printer` and `bws restart Spooler --dependents` the same command from this point on - the same
    /// branch, plan, text, JSON and codes.
    /// </summary>
    private void TakeTheFix(string word)
    {
        if (QuickFixes.Named(word) is not { } fix)
        {
            BadSubcommand = word;
            return;
        }

        Kind = CommandKind.Fix;
        ServiceName = fix.ServiceName;
        WithDependents = true;
    }

    private void TakeWhatTheCommandIsAbout(string word)
    {
        if (Kind is CommandKind.SnapshotCreate or CommandKind.SnapshotDiff)
        {
            TakeAFile(word);
        }
        else if (Verbs.TakesAName(Kind) && ServiceName.Length == 0)
        {
            // The first bare word after a verb that takes a name is the entry it is about. A second one is a mistake
            // rather than a second target - this tool acts on one named entry at a time, and --query belongs to
            // `list` and `check` alone. After "list" there is no such word at all (Verbs.TakesAName).
            ServiceName = word;
        }
        else
        {
            TakeWhatFollowsTheName(word);
        }
    }

    /// <summary>
    /// Where a snapshot goes, or the two files a comparison reads in the order typed. The first is optional when
    /// one is written: E1's own example gives none, and then a name is worked out from the machine and the time. A
    /// third is a mistake rather than a third side to compare.
    /// </summary>
    private void TakeAFile(string word)
    {
        if (Path.Length == 0)
        {
            Path = word;
        }
        else if (Kind == CommandKind.SnapshotDiff && Against.Length == 0)
        {
            Against = word;
        }
        else
        {
            _extra.Add(word);
        }
    }

    private void TakeWhatFollowsTheName(string word)
    {
        switch (Kind)
        {
            // Every word after the name is an item of the list, in order. The verb has room for as many as
            // somebody types, so none of them is a word too many.
            case CommandKind.SetRecovery:
                _recoveryItems.Add(word);
                break;

            // A bare word rather than a switch, because it is not optional - "bws start-type Spooler" is not a
            // shorter way of asking the same thing, and a switch reads as something that can be left off.
            case CommandKind.SetStartType when StartType.Length == 0:
                StartType = word;
                break;

            case CommandKind.SetAccount when Account is null:
                Account = word;
                break;

            case CommandKind.McpAllow or CommandKind.McpConfig when Mcp is null:
                Mcp = word;
                break;

            case CommandKind.Tag or CommandKind.Note:
                _pinned.Add(word);
                break;

            // Not an unknown option. The word is spelled perfectly and is one more than the verb has room for, and
            // calling it an option sent somebody looking for a typo they had not made. Backlog 233.
            default:
                _extra.Add(word);
                break;
        }
    }
}
