using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bws.Cli.Tests;

/// <summary>
/// Every sentence the core chooses for both interfaces has words here. The window's language file is asked the same by
/// its own TextKeyGuards.
///
/// A key without words does not throw, it is printed as itself - so <c>cli.recovery.none</c> would stand where the answer
/// should, and nothing on the way there would object.
/// </summary>
public sealed class ChosenSentenceGuards
{
    private static readonly Regex Chosen = new(
        @"\b(?:new|Say)\(\s*""([^""]+)""", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    [Fact]
    public void Every_sentence_the_core_chooses_has_words_in_the_terminal()
    {
        var chosen = Directory
            .EnumerateFiles(Path.Combine(SourceTree.Root(), "src", "Bws.Core", "Sentences"), "*.cs")
            .SelectMany(path => Names(File.ReadAllText(path)))
            .ToHashSet(StringComparer.Ordinal);

        // Without a floor this passes perfectly on a folder somebody moved.
        Assert.True(chosen.Count > 60, $"Only {chosen.Count} names were found in the core.");
        Assert.Empty(Wordless(chosen));
    }

    /// <summary>The canary: a name nobody wrote words for is found, in both of the shapes the core writes one.</summary>
    [Fact]
    public void A_sentence_without_words_is_found()
    {
        var planted = Names(
            "return new(\"recovery.none\"); new(\"cell.notWritten\"); Say(\"recovery.notWritten\", 1); Say(\n    \"query.notWritten\");");

        Assert.Equal(["cell.notWritten", "query.notWritten", "recovery.notWritten"], Wordless(planted));
    }

    private static IEnumerable<string> Names(string code) => Chosen.Matches(code).Select(match => match.Groups[1].Value);

    private static List<string> Wordless(IEnumerable<string> names)
    {
        using var words = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(SourceTree.Root(), "src", "Bws.Cli", "Resources", "cli.en.json")));

        return [.. names.Where(name => !words.RootElement.TryGetProperty("cli." + name, out _)).Order(StringComparer.Ordinal)];
    }
}
