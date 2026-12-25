using System.Text.Json;

namespace Bws.Site.Tests;

/// <summary>
/// The list of features on the front page: the same one README.md has, and the one a search engine is given.
/// </summary>
public sealed class FeatureTests : SiteTestBase
{
    private const string Snapshots = "<li><strong>Snapshots.</strong>";

    /// <summary>Damaged on the page's side, so one renamed feature is missing twice: once from each list.</summary>
    [Fact]
    public void A_feature_only_one_of_the_two_lists_names_is_reported_both_ways()
    {
        DamagePage("home", "en", Snapshots, "<li><strong>Frozen machines.</strong>");

        var problems = Build();

        Assert.Contains("features: README.md names 'Snapshots' and the front page does not.", problems);
        Assert.Contains("features: the front page names 'Frozen machines' and README.md does not.", problems);
    }

    [Fact]
    public void A_front_page_without_the_list_is_reported()
    {
        DamagePage("home", "en", "id=\"features\"", "id=\"abilities\"");

        var problems = Build();

        Assert.Contains(problems, problem => problem.StartsWith("features: README.md lists", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.StartsWith("schema: home/en", StringComparison.Ordinal));
    }

    /// <summary>Read back as JSON, in two languages: a quotation mark in a sentence would otherwise break the whole block.</summary>
    [Theory]
    [InlineData("index.html", "Snapshots. ")]
    [InlineData("pl/index.html", "Snapshoty. ")]
    public void The_description_for_search_engines_carries_every_feature(string page, string starts)
    {
        Build();

        var html = File.ReadAllText(Path.Combine(Output, page));
        var open = html.IndexOf("<script type=\"application/ld+json\">", StringComparison.Ordinal);
        var from = html.IndexOf('{', open);
        using var data = JsonDocument.Parse(html[from..html.IndexOf("</script>", from, StringComparison.Ordinal)]);
        var features = data.RootElement.GetProperty("featureList").EnumerateArray().Select(one => one.GetString()!).ToList();

        var section = html[html.IndexOf("id=\"features\"", StringComparison.Ordinal)..];
        var shown = section[..section.IndexOf("</section>", StringComparison.Ordinal)].Split("<li>").Length - 1;

        Assert.True(shown > 0, "The section has no items, so this compared nothing.");
        Assert.Equal(shown, features.Count);
        Assert.Contains(features, one => one.StartsWith(starts, StringComparison.Ordinal));
        Assert.DoesNotContain(features, one => one.Contains('<', StringComparison.Ordinal) || one.Contains("  ", StringComparison.Ordinal));
    }
}
