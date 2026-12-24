namespace Bws.Core.Assistants;

/// <summary>
/// How far an assistant app may go through <c>bws mcp</c>. Each step takes in the ones before it.
///
/// <b>One choice and not three switches</b>, because switches would allow a set that means nothing: risky changes
/// without reading. <b>And no step lets an assistant change anything by itself.</b> The furthest it gets is a plan put
/// in front of a person, who presses the button or closes the window (owner's decision, 2026-12-24).
/// </summary>
public enum AssistantReach
{
    /// <summary>Nothing. Where every computer starts.</summary>
    Off,

    /// <summary>Reads services, their history and the snapshots, and works out what a change would do.</summary>
    Read,

    /// <summary>Also puts a plan of a change in front of the person, and takes a snapshot.</summary>
    Change,

    /// <summary>Also plans that can cost data, security or a working Windows - <see cref="AssistantRules"/>.</summary>
    Risky
}

/// <summary>The words of the steps, in the file and in <c>bws mcp allow</c>.</summary>
public static class AssistantReachWords
{
    private static readonly (AssistantReach Reach, string Word)[] Words =
    [
        (AssistantReach.Off, "off"),
        (AssistantReach.Read, "read"),
        (AssistantReach.Change, "change"),
        (AssistantReach.Risky, "risky")
    ];

    /// <summary>What a person may allow, in the order the steps grow.</summary>
    public static IReadOnlyList<string> Allowable { get; } =
        [.. Words.Where(one => one.Reach != AssistantReach.Off).Select(one => one.Word)];

    public static string Of(AssistantReach reach) => Words.Single(one => one.Reach == reach).Word;

    /// <summary>The step a word names, or null. Letter case does not matter, since a person types it.</summary>
    public static AssistantReach? Named(string word)
    {
        foreach (var (reach, spelled) in Words)
        {
            if (string.Equals(spelled, word, StringComparison.OrdinalIgnoreCase))
            {
                return reach;
            }
        }

        return null;
    }
}
