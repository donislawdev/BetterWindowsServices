using System.Diagnostics;
using Bws.Core;
using Bws.Core.History;

namespace Bws.Cli;

/// <summary>
/// <c>bws history [NAME] [--since TIME]</c>: who changed the configuration of an entry, and when, out of
/// the System log.
///
/// <b>The service manager is not read unless it has to be.</b> The history is the System log alone,
/// so the whole machine's history never opens the manager - and the one question that needs it is
/// asked last: a NAME with no change behind it, which is either an entry nobody has touched or a
/// typo, and only the manager can say which.
/// </summary>
internal static class HistoryCommand
{
    /// <summary>
    /// The text for the data channel and the code to end on - or no text, when the run ends on a
    /// mistake that was already said on the error channel.
    /// </summary>
    /// <param name="options">What was typed.</param>
    /// <param name="reader">Where the history comes from.</param>
    /// <param name="clock">What <c>--since 24h</c> counts back from.</param>
    /// <param name="entryNames">The names of the entries on this machine, asked only when needed.</param>
    /// <param name="elevated">Whether this session is an administrator's, and so shown every entry there is.</param>
    internal static (string? Data, int Exit) Run(
        CommandLine options, IChangeHistoryReader reader, IClock clock, Func<IEnumerable<string>> entryNames, bool elevated)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(entryNames);

        // Before the log is read, the way every other mistake in the words is answered. Here rather than
        // among the refusals because it needs the clock, and reading the clock twice could answer twice.
        DateTimeOffset? since = null;

        if (options.Since is { } typed)
        {
            since = HistoryPeriod.Since(typed, clock.Now);

            if (since is null)
            {
                Console.Error.WriteLine(Texts.Of("cli.history.badSince", typed));

                return (null, ExitCode.Usage);
            }
        }

        var stopwatch = Stopwatch.StartNew();
        var history = reader.Read();
        stopwatch.Stop();

        var name = options.ServiceName.Length > 0 ? options.ServiceName : null;
        var known = name is null ? history.Changes : history.Of(name);

        // CODE 2 FOR A NAME NOTHING ANSWERS TO, the way show answers it. Without this a misspelt name
        // and an entry nobody ever touched print the same sentence, and the first one is a mistake
        // somebody needs told about. An entry that is GONE but has changes in the log is not a typo -
        // it got past the first condition already. Asked of the whole log and not of --since: an entry
        // nobody touched this week is not a typo either.
        if (name is not null && known.Count == 0
            && !entryNames().Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine(Texts.Of("cli.history.noSuchEntry", name));
            Execution.AdmitNotElevated(elevated, options.Kind);

            return (null, ExitCode.Usage);
        }

        var asked = since is { } from ? history.Since(from) : history;
        var shown = name is null ? asked.Changes : asked.Of(name);
        var groups = options.Full ? ChangeGroup.Each(shown) : ChangeGroup.Of(shown);

        foreach (var line in HistoryText.Admissions(asked, shown, name, since))
        {
            Console.Error.WriteLine(line);
        }

        if (!options.Json && groups.Count < shown.Count)
        {
            Console.Error.WriteLine(Texts.Of("cli.history.gathered"));
        }

        if (options.Timing)
        {
            Console.Error.WriteLine(Texts.Of("cli.info.timingHistory", stopwatch.ElapsedMilliseconds));
        }

        return (options.Json ? HistoryJson.Render(history.Log, shown) : HistoryText.Render(groups), ExitCode.Ok);
    }
}
