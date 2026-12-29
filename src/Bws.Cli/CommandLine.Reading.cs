using Bws.Core.Planning;

namespace Bws.Cli;

/// <summary>
/// Turning the words somebody typed into the record beside this file.
///
/// Everything beside this is the SHAPE of what was asked for, and everything here is the reading that produces it:
/// the bare words go to <see cref="TypedWords"/>, the switches to <see cref="TypedSwitches"/>, and what the two
/// collected becomes the record.
/// </summary>
internal sealed partial record CommandLine
{
    internal static CommandLine Read(string[] arguments)
    {
        var words = new TypedWords();
        var switches = new TypedSwitches();

        // EVERY WORD AFTER `--` IS A NAME, SINCE 2026-10-05 (stability report C-4). Windows lets a service be
        // called "-anything", and until then such an entry could not be named here at all: the word was read as a
        // switch nobody has. The convention is the one every command line on every platform shares, so it needs no
        // switch table entry of its own.
        var namesOnly = false;

        for (var index = 0; index < arguments.Length; index++)
        {
            var argument = arguments[index];

            if (namesOnly || !argument.StartsWith('-'))
            {
                words.Take(argument);
            }
            else if (string.Equals(argument, "--", StringComparison.Ordinal))
            {
                namesOnly = true;
            }
            else
            {
                switches.Take(arguments, ref index);
            }
        }

        // Nothing typed at all is a question about the tool, and it is answered like one.
        return Asked(words, switches, help: switches.Help || arguments.Length == 0);
    }

    private static CommandLine Asked(TypedWords words, TypedSwitches switches, bool help)
    {
        var timeout = StepCeiling.Default;
        var badTimeout = switches.ValueOf("--timeout") is { } seconds ? Arguments.Seconds(seconds, ref timeout) : null;

        return new CommandLine
        {
            Kind = words.Kind,
            ServiceName = words.ServiceName,
            Path = words.Path,
            Against = words.Against,
            Values = ValuesOf(words, switches),
            Text = new TextValues(
                switches.ValueOf("--note"), switches.ValueOf("--expect"), switches.ValueOf("--saved"), switches.ValueOf("--since"),
                words.Mcp),
            Query = switches.ValueOf("--query"),
            Timeout = timeout,

            Json = switches.Has("--json"),
            Timing = switches.Has("--timing"),
            DryRun = switches.Has("--dry-run"),
            Dependents = switches.Has("--dependents") || words.WithDependents,
            RequiredBy = switches.Has("--required-by"),
            Signatures = switches.Has("--signatures"),
            Memory = switches.Has("--memory"),
            FollowNetwork = switches.Has("--follow-network"),
            Force = switches.Has("--force"),
            Restart = switches.Has("--restart"),
            Full = switches.Has("--full"),
            ExitCodeAsked = switches.Has("--exit-code"),
            Live = switches.Has("--live"),
            Components = switches.Has("--components"),

            Help = help,
            Version = switches.Version,

            BadVerb = words.BadVerb,
            BadSubcommand = words.BadSubcommand,
            BadTimeout = badTimeout,
            Extra = words.Extra,
            Rejected = switches.Rejected,
            Incomplete = switches.Incomplete,
            Repeated = switches.Repeated,
            Misplaced = switches.NotFor(words.Kind)
        };
    }

    private static WriteValues ValuesOf(TypedWords words, TypedSwitches switches) => new(
        new StartTypeAsk(words.StartType, switches.Has("--stop"), switches.ValueOf("--timeout") is not null),
        new RecoveryAsk(
            words.RecoveryItems,
            switches.ValueOf(RecoveryCommandWords.Reset),
            switches.ValueOf(RecoveryCommandWords.Program),
            switches.ValueOf(RecoveryCommandWords.Message),
            switches.ValueOf(RecoveryCommandWords.OnErrorStops)),
        new AccountAsk(words.Account ?? string.Empty, switches.Has("--password-stdin"), switches.ValueOf("--remove-logon-right")),
        new NotesAsk(words.Pinned, switches.Has("--remove")));
}
