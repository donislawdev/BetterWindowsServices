using Bws.Core;

namespace Bws.Screens;

/// <summary>The settings of one service in the details, each with the action that changes it.</summary>
internal static class PaneFacts
{
    /// <summary>
    /// The settings somebody comes for, in the order they ask. A driver has no account and no recovery of its own, and this
    /// program changes nothing about one.
    /// </summary>
    internal static IReadOnlyList<PaneFact> Of(ScmEntry entry)
    {
        var mine = !entry.IsDriver;
        var facts = new List<PaneFact> { Fact("startType", entry, mine ? OfferedActions.StartType : null) };

        if (mine)
        {
            facts.Add(Fact("account", entry, OfferedActions.Account));
            facts.Add(new(Texts.Of("gui.pane.ifItFails"), OrNone(RecoveryWords.Short(entry.Recovery)), OfferedActions.Recovery));
        }

        if (entry.Triggers is { IsPresent: true, Value.Count: > 0 })
        {
            facts.Add(Fact("triggers", entry));
        }

        if (entry.ProcessId is { IsPresent: true, Value: > 0 })
        {
            facts.Add(Fact("processId", entry) with { Label = Texts.Of("gui.pane.processId"), Copies = Columns.Of("processId")!.Reads(entry) });
            facts.Add(Fact("memory", entry));
        }

        return facts;
    }

    private static PaneFact Fact(string column, ScmEntry entry, OfferedAction? action = null)
    {
        var known = Columns.Of(column)!;

        return new(Texts.Of(known.LabelKey), OrNone(known.Reads(entry)), action);
    }

    /// <summary>Beside a label a blank reads as a value that did not load.</summary>
    private static string OrNone(string said) => said.Length == 0 ? Texts.Of("gui.pane.none") : said;
}
