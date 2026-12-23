using Bws.Core;
using CsCheck;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>--saved</c> over a settings file somebody edited. The window writes that file and this tool only reads
/// it, so it meets whatever a hand or a half finished copy left there - and it answers with the search asked
/// for or with a sentence and a code, never with somebody else's search.
/// </summary>
public sealed class SavedLookupPropertyTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bws-saved-").FullName;

    /// <summary>
    /// A file put together from pieces known to be right or wrong. The answer is worked out from the pieces:
    /// the first search by that name wins, a piece that is no search is passed over, and a file that is not
    /// ours gives nothing.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_file_written_by_hand_gives_the_first_search_by_that_name_or_says_why_not()
    {
        Written.Searched(
            file =>
            {
                var found = Look(file.Text, file.Asked);

                return found.Refused == file.Owed.Code
                    && found.Query == file.Owed.Query
                    && (found.Said.Count > 0) == (file.Owed.Code is not null)
                    && found.Said.All(Damaged.IsASentence);
            },
            new(600) { Threads = 1, Print = file => $"--saved <{file.Asked}> over {file.Text}, owed {file.Owed}" });
    }

    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_file_gives_a_search_or_a_sentence()
    {
        const string original = """
            {"columns":[{"id":"status","shown":true}],"savedQueries":[{"name":"Broken","query":"start:auto status:stopped"},{"name":"Ours","query":"tag:ours"}],"schemaVersion":9}
            """;

        Gen.OneOf(Damaged.Swapped(original), Damaged.In(original).Select(damage => damage.To(original, '}'))).Searched(
            text =>
            {
                var found = Look(text, "Ours");

                return found.Refused is null
                    ? found.Query is { Length: > 0 }
                    : found.Query is null && found.Said.Count > 0 && found.Said.All(Damaged.IsASentence);
            },
            new(600) { Threads = 1, Print = text => text });
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private SavedLookup Look(string text, string asked)
    {
        File.WriteAllText(Path.Combine(_folder, PreferencesDocument.Name), text);

        return SavedQueryLookup.Look(CommandLine.Read(["list", "--saved", asked]), _folder);
    }

    private sealed record Owed(string? Query, int? Code);

    private sealed record HandWritten(string Text, string Asked, Owed Owed);

    /// <summary>One element as it is typed, with the name and the query it means - or neither, where it is no search.</summary>
    private sealed record Element(string Typed, string? Name, string? Query);

    private static readonly Gen<Element> AnElement = Gen.OneOf(
        new Element("""{"name":"Ours","query":"tag:ours"}""", "Ours", "tag:ours"),
        new Element("""{"name":" ours ","query":" status:stopped "}""", "ours", "status:stopped"),
        new Element("""{"name":"Broken","query":"start:auto"}""", "Broken", "start:auto"),
        new Element("""{"name":"Broken","query":"status:runing"}""", "Broken", "status:runing"),
        new Element("""{"name":"Ours","query":""}""", null, null),
        new Element("""{"name":"Ours","query":5}""", null, null),
        new Element("""{"name":"Ours"}""", null, null),
        new Element("""{"name":["Ours"],"query":"tag:ours"}""", null, null),
        new Element("""{"name":"Ours\u0007","query":"tag:ours"}""", null, null),
        new Element("\"Ours\"", null, null),
        new Element("null", null, null));

    private static readonly Gen<HandWritten> Written =
        from elements in AnElement.List[0, 6]
        from asked in Gen.OneOf("Ours", "OURS", "Broken", "Nobody")
        from version in Gen.Frequency((8, Gen.OneOf("1", "8", "9")), (1, Gen.OneOf("0", "10", "\"9\"", "null")))
        from columns in Gen.Frequency((8, Gen.Const("[]")), (1, Gen.OneOf("{}", "null")))
        select new HandWritten(
            $$"""{"schemaVersion":{{version}},"columns":{{columns}},"savedQueries":[{{string.Join(",", elements.Select(element => element.Typed))}}]}""",
            asked,
            version is not ("1" or "8" or "9") || columns != "[]" ? new Owed(null, ExitCode.Runtime)
                : elements.Find(element => string.Equals(element.Name, asked, StringComparison.OrdinalIgnoreCase)) is not { } found ? new Owed(null, ExitCode.Usage)
                : found.Query == "status:runing" ? new Owed(null, ExitCode.Usage)
                : new Owed(found.Query, null));
}
