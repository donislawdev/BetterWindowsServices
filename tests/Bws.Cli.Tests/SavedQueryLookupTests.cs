using Bws.Core;

namespace Bws.Cli.Tests;

/// <summary>
/// <c>--saved NAME</c> on list and check - backlog 556 part (b), owner's decision D12 of 2026-12-07: how the switch
/// is read, what is refused before anything is read, and what each kind of preferences file answers. The file is
/// looked for in a folder of the test's own, through the seam the window's PreferencesFile has too.
/// </summary>
public sealed class SavedQueryLookupTests : IDisposable
{
    private const string TwoKept =
        """[{ "name": "Stopped automatic", "query": "status:stopped start:automatic" }, { "name": "Print", "query": "name:spooler" }]""";

    private readonly string _folder = Directory.CreateTempSubdirectory("bws-cli-saved-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Preferences => Path.Combine(_folder, PreferencesDocument.Name);

    [Fact]
    public void A_saved_name_is_read_with_or_without_an_equals_sign_on_list_and_check()
    {
        Assert.Equal("Stopped automatic", CommandLine.Read(["list", "--saved", "Stopped automatic"]).Saved);
        Assert.Equal("Print", CommandLine.Read(["CHECK", "--saved=Print", "--expect", "status:running"]).Saved);
        Assert.Null(CommandLine.Read(["list"]).Saved);
        Assert.Equal(["--saved"], CommandLine.Read(["show", "Spooler", "--saved", "Print"]).Misplaced);
        Assert.Equal(["--saved"], CommandLine.Read(["list", "--saved", "a", "--saved=b"]).Repeated);
    }

    [Theory]
    [InlineData("--saved")]
    [InlineData("--saved=")]
    [InlineData("--saved=   ")]
    public void A_saved_name_with_nothing_in_it_is_a_value_missing(string written)
    {
        // No search can be saved under an empty name, so this is the mistake an empty --query is.
        var read = CommandLine.Read(["list", written]);

        Assert.Equal(["--saved"], read.Incomplete);
        Assert.Null(read.Saved);
    }

    [Theory]
    [InlineData("list --saved Print --query start:auto")]
    [InlineData("check --saved Print --query start:auto --expect status:running")]
    [InlineData("check Spooler --saved Print --expect status:running")]
    [InlineData("check --saved Print")]
    public void A_saved_search_beside_a_query_or_a_name_is_refused_before_anything_is_read(string line)
    {
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(line.Split(' '))));
    }

    [Fact]
    public void A_saved_search_alone_is_not_refused()
    {
        // The canary for the row above: the refusals are about what stands beside the switch, not about it.
        Assert.Null(Refusals.Answer(CommandLine.Read(["list", "--saved", "Print"])));
        Assert.Null(Refusals.Answer(CommandLine.Read(["check", "--saved", "Print", "--expect", "status:running"])));
    }

    [Fact]
    public void Without_the_switch_the_query_typed_goes_on_and_the_file_is_not_asked()
    {
        // A file that is not one of ours would answer 1 if it were asked.
        File.WriteAllText(Preferences, "not json");

        var typed = Look("list", "--query", "start:auto");
        var none = Look("list");

        Assert.Equal(("start:auto", (int?)null), (typed.Query, typed.Refused));
        Assert.Equal(((string?)null, (int?)null), (none.Query, none.Refused));
        Assert.Empty(typed.Said);
    }

    [Fact]
    public void A_saved_name_stands_for_its_query_whatever_its_case()
    {
        Keep(TwoKept);

        var found = Look("list", "--saved", "STOPPED automatic");

        Assert.Equal("status:stopped start:automatic", found.Query);
        Assert.Null(found.Refused);
        Assert.Empty(found.Said);
        Assert.Equal("name:spooler", Look("check", "--saved", "print", "--expect", "status:running").Query);
    }

    [Fact]
    public void A_name_not_saved_is_code_2_with_the_nearest_name_or_every_name_and_whose_they_are()
    {
        Keep(TwoKept);

        var near = Look("list", "--saved", "Stoped automatic");
        var far = Look("list", "--saved", "Something else");

        Assert.Equal((null, ExitCode.Usage), (near.Query, near.Refused));
        Assert.Contains("Did you mean \"Stopped automatic\"?", near.Said[0], StringComparison.Ordinal);
        Assert.Contains(Preferences, near.Said[1], StringComparison.Ordinal);
        Assert.Equal(ExitCode.Usage, far.Refused);
        Assert.Contains("\"Stopped automatic\", Print.", far.Said[0], StringComparison.Ordinal);
    }

    [Fact]
    public void An_account_with_no_file_has_no_saved_searches_and_that_is_code_2()
    {
        var missing = Look("list", "--saved", "Print");

        Assert.Equal(ExitCode.Usage, missing.Refused);
        Assert.Contains("none saved", missing.Said[0], StringComparison.Ordinal);

        // A command line that reads never writes - not even an empty file to say there is nothing.
        Assert.False(File.Exists(Preferences));

        // The profile folder not there at all is the same account that never saved one.
        var noFolder = SavedQueryLookup.Look(CommandLine.Read(["list", "--saved", "Print"]), Path.Combine(_folder, "never made"));

        Assert.Equal(ExitCode.Usage, noFolder.Refused);
        Assert.Contains("none saved", noFolder.Said[0], StringComparison.Ordinal);
    }

    /// <summary>
    /// CodeRabbit on #149: the file was asked about with File.Exists first, which answers false for a folder at
    /// the path, so a folder read as "none saved", code 2. And a key holding an escape that is not text threw out
    /// of the reader (PreferencesDocument.Open). Both are a file that cannot be read - code 1, the path named.
    /// </summary>
    [Fact]
    public void A_folder_at_the_path_and_an_escape_that_is_not_text_are_code_1_with_the_file_named()
    {
        Directory.CreateDirectory(Preferences);

        var folder = Look("list", "--saved", "Print");

        Assert.Equal((null, ExitCode.Runtime), (folder.Query, folder.Refused));
        Assert.Contains(Preferences, folder.Said.Single(), StringComparison.Ordinal);

        Directory.Delete(Preferences);
        File.WriteAllText(Preferences, "{ \"" + "\\" + "uD800\": 1, \"columns\": [], \"schemaVersion\": 8 }");

        var lone = Look("list", "--saved", "Print");

        Assert.Equal((null, ExitCode.Runtime), (lone.Query, lone.Refused));
        Assert.Contains(Preferences, lone.Said.Single(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_saved_query_this_version_cannot_read_is_code_2_with_its_name_and_the_mistake()
    {
        Keep("""[{ "name": "Old one", "query": "status:runing" }]""");

        var broken = Look("list", "--saved", "old one");

        Assert.Equal((null, ExitCode.Usage), (broken.Query, broken.Refused));
        Assert.Contains("\"Old one\"", broken.Said[0], StringComparison.Ordinal);
        Assert.Contains("status:runing", broken.Said[0], StringComparison.Ordinal);
        Assert.True(broken.Said.Count > 1, "The mistake in the query is said under the sentence naming the search.");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "columns": [], "schemaVersion": 99 }""")]
    [InlineData("""{ "savedQueries": [{ "name": "Print", "query": "name:spooler" }], "schemaVersion": 8 }""")]
    public void A_file_this_version_does_not_read_is_code_1_with_the_file_named_and_left_as_it_was(string content)
    {
        File.WriteAllText(Preferences, content);

        var unread = Look("list", "--saved", "Print");

        Assert.Equal((null, ExitCode.Runtime), (unread.Query, unread.Refused));
        Assert.Contains(Preferences, unread.Said.Single(), StringComparison.Ordinal);
        Assert.Equal(content, File.ReadAllText(Preferences));
    }

    [Fact]
    public void Bytes_that_are_not_text_too_many_bytes_a_locked_file_and_no_profile_are_code_1()
    {
        File.WriteAllBytes(Preferences, [0x7B, 0xFF, 0xFE, 0x7D]);
        Assert.Equal(ExitCode.Runtime, Look("list", "--saved", "Print").Refused);

        File.WriteAllText(Preferences, new string(' ', (int)PreferencesDocument.Biggest + 1));
        Assert.Contains("KB", Look("list", "--saved", "Print").Said.Single(), StringComparison.Ordinal);

        Keep(TwoKept);

        using (File.Open(Preferences, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(ExitCode.Runtime, Look("list", "--saved", "Print").Refused);
        }

        Assert.Equal(ExitCode.Runtime, SavedQueryLookup.Look(CommandLine.Read(["list", "--saved", "Print"]), string.Empty).Refused);

        // The canary for every line above: the same file, unlocked, is read.
        Assert.Equal("name:spooler", Look("list", "--saved", "Print").Query);
    }

    private SavedLookup Look(params string[] line) => SavedQueryLookup.Look(CommandLine.Read(line), _folder);

    private void Keep(string savedQueries) =>
        File.WriteAllText(Preferences, "{ \"columns\": [], \"savedQueries\": " + savedQueries + ", \"schemaVersion\": 8 }");
}
