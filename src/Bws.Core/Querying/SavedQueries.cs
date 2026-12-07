using System.Text.Json.Nodes;

namespace Bws.Core.Querying;

/// <summary>What is wrong with a search somebody asked to save under a name.</summary>
public enum SavedQueryMistake
{
    /// <summary>A name with nothing in it but spaces.</summary>
    NameMissing,

    /// <summary>A name longer than <see cref="SavedQueries.LongestName"/>.</summary>
    NameTooLong,

    /// <summary>A character in the name or the query that moves the cursor or rings a bell rather than being read.</summary>
    ControlCharacter,

    /// <summary>
    /// A query with a mistake in it, one that asks for nothing, or one longer than
    /// <see cref="SavedQueries.LongestQuery"/> - none of them a search anybody could use again.
    /// </summary>
    QueryNotUsable,

    /// <summary><see cref="SavedQueries.MostKept"/> are kept already, and this name is not one of them.</summary>
    Full
}

/// <summary>
/// A query somebody named in the window, to ask for again by that name - in the window under an empty search
/// box, and on the command line with <c>--saved</c>. Glossary <c>docs/03</c>: <c>savedQuery</c>, "Saved search"
/// on screen.
/// </summary>
/// <param name="Name">The name as it was saved, spaces around it taken off.</param>
/// <param name="Query">The query as it was typed, spaces around it taken off.</param>
public sealed record SavedQuery(string Name, string Query);

/// <summary>
/// The rules of the saved searches a person keeps in the preferences file - owner's decisions D11 and D12 of
/// 2026-12-07 (<c>docs/PROJEKT-WYGODA-556-20261201.md</c>, section 12).
///
/// <para>
/// <b>Here rather than in the window</b>, because the command line reads the same list (<c>--saved</c>) and may
/// not depend on the window. The window keeps the list and writes it, and both read it through
/// <see cref="From"/>.
/// </para>
/// <para>
/// <b>In the order they were saved, a new one at the end, and a name saved again keeps its place</b> - the rows
/// under the search box do not move when somebody adds one, so a hand that has learnt where a search stands
/// finds it there tomorrow. <b>A name is the same name whatever its case</b>, because <c>--saved</c> is typed in
/// scripts and a name that worked as <c>Stopped-Auto</c> and not as <c>stopped-auto</c> would be one more thing to
/// remember.
/// </para>
/// <para>
/// <b>The limits are an estimate, not a measurement:</b> sixty characters names anything a person would type,
/// five hundred is the ceiling the recent searches already use for a query, and fifty keeps the list under the
/// box something one can read through and the file small.
/// </para>
/// </summary>
public static class SavedQueries
{
    /// <summary>The key in the preferences file, schema 8.</summary>
    public const string Key = "savedQueries";

    /// <summary>The most saved searches kept.</summary>
    public const int MostKept = 50;

    /// <summary>The longest name, in characters.</summary>
    public const int LongestName = 60;

    /// <summary>The longest query, in characters - the ceiling the recent searches use.</summary>
    public const int LongestQuery = 500;

    /// <summary>A name or a query as it is kept: without the spaces around it.</summary>
    public static string Tidy(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Trim();
    }

    /// <summary>The search saved under this name, whatever its case, or nothing.</summary>
    public static SavedQuery? Named(IReadOnlyList<SavedQuery> kept, string name)
    {
        ArgumentNullException.ThrowIfNull(kept);
        ArgumentNullException.ThrowIfNull(name);

        var tidy = Tidy(name);

        return kept.FirstOrDefault(one => string.Equals(one.Name, tidy, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// What is wrong with saving this query under this name on top of what is kept, or nothing when it can be
    /// saved. A name already kept is not a mistake - saving under it replaces that search.
    /// </summary>
    public static SavedQueryMistake? WhyNot(IReadOnlyList<SavedQuery> kept, string name, string query)
    {
        ArgumentNullException.ThrowIfNull(kept);

        var tidyName = Tidy(name);
        var tidyQuery = Tidy(query);

        if (tidyName.Length == 0)
        {
            return SavedQueryMistake.NameMissing;
        }

        if (tidyName.Length > LongestName)
        {
            return SavedQueryMistake.NameTooLong;
        }

        if (tidyName.Any(char.IsControl) || tidyQuery.Any(char.IsControl))
        {
            return SavedQueryMistake.ControlCharacter;
        }

        if (!Usable(tidyQuery))
        {
            return SavedQueryMistake.QueryNotUsable;
        }

        return Named(kept, tidyName) is null && kept.Count >= MostKept ? SavedQueryMistake.Full : null;
    }

    /// <summary>
    /// Whether this query can be saved at all, whatever it is called: it reads, it asks for something, and it
    /// fits - what the window asks before it offers to save the search in the box.
    /// </summary>
    public static bool Usable(string query)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tidy = Tidy(query);

        return tidy.Length <= LongestQuery && !tidy.Any(char.IsControl)
            && QueryParser.Parse(tidy) is { IsValid: true, Query.IsEmpty: false };
    }

    /// <summary>
    /// The list with this search saved: in the place of the one under the same name, or else at the end. The
    /// list as it was when <see cref="WhyNot"/> has something to say.
    /// </summary>
    public static IReadOnlyList<SavedQuery> With(IReadOnlyList<SavedQuery> kept, string name, string query)
    {
        if (WhyNot(kept, name, query) is not null)
        {
            return kept;
        }

        var saved = new SavedQuery(Tidy(name), Tidy(query));

        for (var at = 0; at < kept.Count; at++)
        {
            if (string.Equals(kept[at].Name, saved.Name, StringComparison.OrdinalIgnoreCase))
            {
                return [.. kept.Take(at), saved, .. kept.Skip(at + 1)];
            }
        }

        return [.. kept, saved];
    }

    /// <summary>The list without the search saved under this name - Delete on its row.</summary>
    public static IReadOnlyList<SavedQuery> Without(IReadOnlyList<SavedQuery> kept, string name)
    {
        ArgumentNullException.ThrowIfNull(kept);

        var tidy = Tidy(name);

        return [.. kept.Where(one => !string.Equals(one.Name, tidy, StringComparison.OrdinalIgnoreCase))];
    }

    /// <summary>
    /// Writes the list into the file's tree, or nothing when it is empty - the rule every optional key in that
    /// file follows: what is not there is what the program does on its own. Each search is an object with its
    /// keys in ordinal order, as the file's own keys are.
    /// </summary>
    public static void Render(JsonObject tree, IReadOnlyList<SavedQuery> kept)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(kept);

        if (kept.Count > 0)
        {
            tree[Key] = new JsonArray([.. kept.Select(one => (JsonNode)new JsonObject { ["name"] = one.Name, ["query"] = one.Query })]);
        }
    }

    /// <summary>
    /// The list read back from the file's tree, or none at all.
    ///
    /// <para>
    /// <b>Every element is asked for rather than assumed</b>, the rule the rest of the file follows: it can be
    /// edited by hand, so a number where a search belongs, a name of a megabyte or a hundred of them are
    /// ordinary. An element that is not an object with a name and a query, a name or query past its limit or
    /// with a control character in it, and a name already read are passed over, and reading stops at
    /// <see cref="MostKept"/>. Never an exception and never a refusal of the whole file over one element.
    /// </para>
    /// <para>
    /// <b>A query that does not read is KEPT</b>, unlike in the recent searches. A later build can take away a
    /// field somebody saved a search on, and a search they named themselves going missing without a word is
    /// worse than one that says what is wrong with it when it is asked for.
    /// </para>
    /// <para>
    /// <b>No syntax number is kept beside a query, and a query without one is in syntax 3</b>
    /// (<see cref="QueryParser.SyntaxVersion"/> on the day saved searches arrived). None was saved under 1 or 2,
    /// so that reading of the absence holds for good - and the first change of meaning in the language is what
    /// has to start writing the number, since only then is there a second value to tell apart (docs/07, the
    /// durability of the syntax).
    /// </para>
    /// </summary>
    public static IReadOnlyList<SavedQuery> From(JsonNode? node)
    {
        if (node is not JsonArray listed)
        {
            return [];
        }

        var kept = new List<SavedQuery>();

        foreach (var element in listed)
        {
            if (kept.Count == MostKept)
            {
                break;
            }

            if (element is JsonObject one && TextOf(one["name"]) is { } name && TextOf(one["query"]) is { } query
                && Fits(Tidy(name), LongestName) && Fits(Tidy(query), LongestQuery) && Named(kept, name) is null)
            {
                kept.Add(new SavedQuery(Tidy(name), Tidy(query)));
            }
        }

        return kept;
    }

    private static string? TextOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static bool Fits(string text, int longest) =>
        text.Length > 0 && text.Length <= longest && !text.Any(char.IsControl);
}
