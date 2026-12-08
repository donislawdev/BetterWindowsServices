using System.Text.Json.Nodes;
using Bws.Core.Querying;

namespace Bws.Core.Tests;

/// <summary>
/// Saved searches - backlog 556 (b), owner's decisions D11 and D12 of 2026-12-07: a named query kept in the
/// preferences file, written by the window and read by the window and by <c>bws list --saved</c>. And the
/// core's reader of that file, which both of them go through.
/// </summary>
public sealed class SavedQueryTests
{
    private const string Usable = "status:running start:auto";

    [Fact]
    public void A_search_saved_under_a_new_name_goes_to_the_end_and_one_saved_again_keeps_its_place()
    {
        var kept = SavedQueries.With([], "Stopped auto", "status:stopped start:auto");
        kept = SavedQueries.With(kept, "  Running  ", Usable);
        kept = SavedQueries.With(kept, "Drivers", "type:driver");

        Assert.Equal(["Stopped auto", "Running", "Drivers"], kept.Select(one => one.Name));

        var again = SavedQueries.With(kept, "RUNNING", "  status:running  ");

        Assert.Equal(["Stopped auto", "RUNNING", "Drivers"], again.Select(one => one.Name));
        Assert.Equal("status:running", again[1].Query);
        Assert.Equal(3, again.Count);
    }

    [Theory]
    [InlineData("   ", Usable, SavedQueryMistake.NameMissing)]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890", Usable, SavedQueryMistake.NameTooLong)]
    [InlineData("bell\a", Usable, SavedQueryMistake.ControlCharacter)]
    [InlineData("Running", "status:running\nstart:auto", SavedQueryMistake.ControlCharacter)]
    [InlineData("Running", "status:runing", SavedQueryMistake.QueryNotUsable)]
    [InlineData("Running", "   ", SavedQueryMistake.QueryNotUsable)]
    public void A_search_that_cannot_be_saved_says_why_and_the_list_stays_as_it_was(string name, string query, SavedQueryMistake mistake)
    {
        IReadOnlyList<SavedQuery> kept = [new("Drivers", "type:driver")];

        Assert.Equal(mistake, SavedQueries.WhyNot(kept, name, query));
        Assert.Same(kept, SavedQueries.With(kept, name, query));
    }

    [Fact]
    public void The_limits_are_where_they_say_they_are()
    {
        var longestName = new string('n', SavedQueries.LongestName);
        var longQuery = "name:" + new string('q', SavedQueries.LongestQuery - "name:".Length);

        Assert.Null(SavedQueries.WhyNot([], longestName, Usable));
        Assert.Null(SavedQueries.WhyNot([], "Long", longQuery));
        Assert.Equal(SavedQueryMistake.QueryNotUsable, SavedQueries.WhyNot([], "Long", longQuery + "q"));
    }

    [Fact]
    public void A_full_list_takes_no_new_name_and_still_takes_one_it_holds()
    {
        IReadOnlyList<SavedQuery> full = [.. Enumerable.Range(0, SavedQueries.MostKept).Select(at => new SavedQuery($"Search {at}", Usable))];

        Assert.Equal(SavedQueryMistake.Full, SavedQueries.WhyNot(full, "One more", Usable));
        Assert.Null(SavedQueries.WhyNot(full, "search 7", "type:driver"));
        Assert.Equal("type:driver", SavedQueries.Named(SavedQueries.With(full, "search 7", "type:driver"), "Search 7")?.Query);
    }

    [Fact]
    public void Delete_takes_the_name_whatever_its_case_and_nothing_else()
    {
        IReadOnlyList<SavedQuery> kept = [new("Drivers", "type:driver"), new("Running", Usable)];

        Assert.Equal(["Running"], SavedQueries.Without(kept, " drivers ").Select(one => one.Name));
        Assert.Equal(2, SavedQueries.Without(kept, "Nobody").Count);
    }

    [Fact]
    public void The_list_goes_into_the_file_and_comes_back_whole_and_an_empty_one_writes_nothing()
    {
        IReadOnlyList<SavedQuery> kept = [new("Drivers", "type:driver"), new("Running", Usable)];
        var tree = new JsonObject();

        SavedQueries.Render(tree, kept);

        Assert.Equal("""[{"name":"Drivers","query":"type:driver"},{"name":"Running","query":"status:running start:auto"}]""", tree[SavedQueries.Key]!.ToJsonString());
        Assert.Equal(kept, SavedQueries.From(JsonNode.Parse(tree.ToJsonString())![SavedQueries.Key]));

        var empty = new JsonObject();

        SavedQueries.Render(empty, []);

        Assert.False(empty.ContainsKey(SavedQueries.Key));
    }

    /// <summary>
    /// The file can be edited by hand, so every element is asked for: the ones that cannot be a saved search
    /// are passed over one by one and the rest is read. A query that does not read is KEPT - a search a person
    /// named going missing without a word is worse than one that says what is wrong with it.
    /// </summary>
    [Fact]
    public void A_hand_edited_list_gives_what_can_be_read_and_keeps_a_query_that_no_longer_reads()
    {
        var listed = JsonNode.Parse($$"""
            [
              { "name": "Drivers", "query": "type:driver" },
              12,
              { "name": "No query" },
              { "name": 5, "query": "type:driver" },
              { "name": "{{new string('n', SavedQueries.LongestName + 1)}}", "query": "type:driver" },
              { "name": "Bell\u0007", "query": "type:driver" },
              { "name": "", "query": "type:driver" },
              { "name": "DRIVERS", "query": "status:running" },
              { "name": "Gone field", "query": "colour:blue" }
            ]
            """);

        var read = SavedQueries.From(listed);

        Assert.Equal([new SavedQuery("Drivers", "type:driver"), new SavedQuery("Gone field", "colour:blue")], read);
        Assert.Empty(SavedQueries.From(JsonNode.Parse("""{ "name": "Drivers" }""")));
        Assert.Empty(SavedQueries.From(null));
    }

    /// <summary>
    /// A lone surrogate written as an escape is valid JSON and is not text: System.Text.Json throws
    /// InvalidOperationException when it is made a string, and for a KEY it throws while parsing - measured on
    /// .NET 10.0.15 (CodeRabbit on #149 found the half about values). The file is refused like bytes that are not
    /// UTF-8, whichever key or value holds it, and never throws. A correct pair is text and is read.
    /// </summary>
    [Fact]
    public void A_file_holding_an_escape_that_is_not_text_is_refused_wherever_it_stands_and_never_throws()
    {
        const string Escape = "\\";
        const string Lone = Escape + "uD800";
        const string LoneLow = Escape + "uDC00";

        string[] broken =
        [
            "{ \"" + Lone + "\": 1, \"columns\": [], \"schemaVersion\": 8 }",
            "{ \"columns\": [], \"schemaVersion\": 8, \"language\": \"" + Lone + "\" }",
            "{ \"columns\": [{ \"id\": \"name" + LoneLow + "\" }], \"schemaVersion\": 8 }",
            "{ \"columns\": [], \"schemaVersion\": 8, \"recentQueries\": [\"name:" + Lone + "\"] }",
            "{ \"columns\": [], \"schemaVersion\": 8, \"savedQueries\": [{ \"name\": \"" + LoneLow + "\", \"query\": \"type:driver\" }] }"
        ];

        Assert.All(broken, content =>
        {
            var opened = PreferencesDocument.Open(content);

            Assert.Null(opened.Root);
            Assert.Null(opened.OtherSchemaVersion);
            Assert.False(string.IsNullOrWhiteSpace(opened.Unreadable));
        });

        var paired = PreferencesDocument.Open(
            "{ \"columns\": [], \"schemaVersion\": 8, \"savedQueries\": [{ \"name\": \"Pair " + Escape + "uD83D" + Escape + "uDE00\", \"query\": \"type:driver\" }] }");

        Assert.Equal(["Pair " + char.ConvertFromUtf32(0x1F600)], SavedQueries.From(paired.Root![SavedQueries.Key]).Select(one => one.Name));
    }

    [Fact]
    public void Reading_stops_at_the_most_kept()
    {
        var listed = new JsonArray([.. Enumerable.Range(0, SavedQueries.MostKept + 5)
            .Select(at => (JsonNode)new JsonObject { ["name"] = $"Search {at}", ["query"] = Usable })]);

        var read = SavedQueries.From(listed);

        Assert.Equal(SavedQueries.MostKept, read.Count);
        Assert.Equal($"Search {SavedQueries.MostKept - 1}", read[^1].Name);
    }

    [Theory]
    [InlineData("""{ "columns": [], "schemaVersion": 9 }""", 9, null)]
    [InlineData("""{ "columns": [], "schemaVersion": 8 }""", 8, null)]
    [InlineData("""{ "columns": [], "schemaVersion": 1 }""", 1, null)]
    [InlineData("""{ "columns": [], "schemaVersion": 10 }""", null, 10)]
    [InlineData("""{ "columns": [], "schemaVersion": 0 }""", null, 0)]
    public void The_file_is_read_by_its_schema_number(string content, int? read, int? other)
    {
        var opened = PreferencesDocument.Open(content);

        Assert.Equal(read, opened.Root is null ? (int?)null : opened.Version);
        Assert.Equal(other, opened.OtherSchemaVersion);
        Assert.Null(opened.Unreadable);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{ "columns": [] }""")]
    [InlineData("""{ "columns": [], "schemaVersion": "8" }""")]
    [InlineData("""{ "schemaVersion": 8 }""")]
    [InlineData("""{ "columns": {}, "schemaVersion": 8 }""")]
    [InlineData("""{ "columns": [], "schemaVersion": 8, "schemaVersion": 8 }""")]
    public void Text_that_is_not_a_file_of_ours_says_why_and_never_throws(string content)
    {
        var opened = PreferencesDocument.Open(content);

        Assert.Null(opened.Root);
        Assert.Null(opened.OtherSchemaVersion);
        Assert.False(string.IsNullOrWhiteSpace(opened.Unreadable));
    }

    [Fact]
    public void A_change_of_syntax_has_to_start_writing_its_number_beside_every_saved_query()
    {
        // A TRIPWIRE, NOT A RULE ABOUT TODAY. A saved query carries no syntax number, and an absent one means 3 -
        // true only while 3 is the syntax every saved query was written in. The build that raises the number
        // reads this, adds the number to what SavedQueries.Render writes, and moves this line on (docs/07).
        Assert.True(
            QueryParser.SyntaxVersion == 3,
            "The query syntax moved past 3: saved queries must now carry the syntax they were written in - docs/07, the durability of the syntax.");
    }
}
