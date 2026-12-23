using System.Text.Json.Nodes;
using Bws.Core.Querying;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// Searches saved and forgotten in any order, beside a plain list that keeps the rule in the simplest way it can
/// be written. One name in two cases is one search, and saving over it keeps its place - which is what somebody
/// sees in the window's list, and what <c>--saved</c> then finds.
/// </summary>
public sealed class SavedQueryPropertyTests
{
    [Fact]
    [Trait("search", "weekly")]
    public void Searches_saved_and_forgotten_in_any_order_are_the_ones_a_plain_list_would_hold()
    {
        Steps.Searched(Holds, new(4_000) { Print = steps => string.Join(", ", steps) });
    }

    private static bool Holds(List<Step> steps)
    {
        IReadOnlyList<SavedQuery> kept = [];
        var plain = new List<SavedQuery>();

        foreach (var step in steps)
        {
            var at = plain.FindIndex(one => string.Equals(one.Name, step.Name.Trim(), StringComparison.OrdinalIgnoreCase));

            if (step.Query is null)
            {
                kept = SavedQueries.Without(kept, step.Name);
                plain.RemoveAll(one => string.Equals(one.Name, step.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                var may = step.Good && (at >= 0 || plain.Count < SavedQueries.MostKept);

                if (may != SavedQueries.WhyNot(kept, step.Name, step.Query) is null)
                {
                    return false;
                }

                kept = SavedQueries.With(kept, step.Name, step.Query);
                Put(plain, may ? at : null, new SavedQuery(step.Name.Trim(), step.Query.Trim()));
            }

            if (!kept.SequenceEqual(plain) || !Again(kept).SequenceEqual(plain))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Over the search at a place, at the end for a place below zero, and nowhere for none.</summary>
    private static void Put(List<SavedQuery> plain, int? at, SavedQuery saved)
    {
        if (at >= 0)
        {
            plain[at.Value] = saved;
        }
        else if (at is not null)
        {
            plain.Add(saved);
        }
    }

    /// <summary>What the settings file gives back.</summary>
    private static IReadOnlyList<SavedQuery> Again(IReadOnlyList<SavedQuery> kept)
    {
        var tree = new JsonObject();

        SavedQueries.Render(tree, kept);

        return SavedQueries.From(JsonNode.Parse(tree.ToJsonString())![SavedQueries.Key]);
    }

    /// <summary>One thing somebody does: save a query under a name, or forget the name when there is no query.</summary>
    private sealed record Step(string Name, bool NameIsGood, string? Query, bool QueryIsGood)
    {
        internal bool Good => NameIsGood && QueryIsGood;

        public override string ToString() => Query is null ? $"forget <{Name}>" : $"save <{Name}> as <{Query}>";
    }

    /// <summary>Few names, so that saving over one and forgetting one that is there both happen often - and enough to reach the bound.</summary>
    private static readonly Gen<(string Text, bool Good)> Name = Gen.Frequency(
        (6, Gen.OneOf(("Ours", true), ("OURS", true), (" ours ", true), ("Audit", true), (new string('n', SavedQueries.LongestName), true))),
        (2, Gen.OneOf(("", false), ("   ", false), (new string('n', SavedQueries.LongestName + 1), false), ("a\nb", false))),
        (6, Gen.Int[0, 70].Select(number => ($"Search {number}", true))));

    private static readonly Gen<(string? Text, bool Good)> Query = Gen.OneOf<(string? Text, bool Good)>(
        (null, true), ("status:running", true), (" tag:ours ", true), ("spool", true),
        ("", false), ("status:runing", false), ("name:a\tb", false), ("name:" + new string('a', SavedQueries.LongestQuery), false));

    private static readonly Gen<List<Step>> Steps = Gen.Frequency(
        (4, Gen.Select(Name, Query)
            .Select(drawn => new Step(drawn.Item1.Text, drawn.Item1.Good, drawn.Item2.Text, drawn.Item2.Good)).List[1, 15]),
        (1, Name.Select(name => new Step(name.Text, name.Good, "status:running", true)).List[50, 120]));
}
