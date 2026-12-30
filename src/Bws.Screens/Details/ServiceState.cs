using Bws.Core;

namespace Bws.Screens;

/// <summary>What a state asks for of somebody who looks at it.</summary>
public enum StateLook
{
    /// <summary>The usual thing, with nothing to notice.</summary>
    Quiet,

    Running,

    /// <summary>On its way from one state to another.</summary>
    Moving,

    /// <summary>It should run and does not.</summary>
    Attention
}

/// <summary>
/// The state of one service in the details: the word, and after it the answer to what somebody asks next - why it does not
/// run, what starts it, why it cannot be stopped.
/// </summary>
/// <param name="Word">The state, in the word the list uses.</param>
/// <param name="More">The sentence after it, or nothing.</param>
/// <param name="Look">How it should look.</param>
public sealed record ServiceState(string Word, string More, StateLook Look)
{
    internal static ServiceState None { get; } = new(string.Empty, string.Empty, StateLook.Quiet);

    internal static ServiceState Of(EntryRow row, Ties ties)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(ties);

        var entry = row.Entry;
        var word = Columns.Of("status")!.Reads(entry);

        return entry.Status switch
        {
            EntryStatus.Running => new(word, WhileRunning(row, ties), StateLook.Running),
            EntryStatus.Paused => new(word, Texts.Of("gui.pane.state.paused"), StateLook.Quiet),
            EntryStatus.Stopped => entry.RunsAgainstItsStartType is { IsPresent: true, Value: true }
                ? new(word, Texts.Of("gui.pane.state.shouldRun"), StateLook.Attention)
                : new(word, WhileStopped(entry), StateLook.Quiet),
            _ => new(word, string.Empty, StateLook.Moving)
        };
    }

    private static string WhileRunning(EntryRow row, Ties ties) =>
        row.Entry.RunsWhileDisabled is { IsPresent: true, Value: true } ? Texts.Of("gui.pane.state.runsDisabled")
        : row.Entry.IsDriver || ties.InTheWay(row) is not { } other ? string.Empty
        : other == row ? Texts.Of("gui.action.stop.refused.one")
        : Texts.Of("gui.action.stop.refused.through", other.DisplayName);

    /// <summary>What would start it, because that is what somebody wants to know of a service that does not run.</summary>
    private static string WhileStopped(ScmEntry entry) =>
        entry.PerUserRole == PerUserRole.Template ? Texts.Of("gui.pane.state.template")
        : entry.StartType is { IsPresent: true, Value: StartType.Disabled } ? Texts.Of("gui.pane.state.disabled")
        : entry.Triggers is { IsPresent: true, Value.Count: > 0 } ? Texts.Of("gui.pane.state.trigger")
        : entry.StartType is { IsPresent: true, Value: StartType.Manual } ? Texts.Of("gui.pane.state.manual")
        : string.Empty;
}
