using Bws.Core;
using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// Which entries a check from the window is about (backlog 669): exactly the ones the list shows, whatever tab and
/// search it stands on.
/// </summary>
public sealed class CheckedListTests
{
    /// <summary>A name with a space after "Print": the space is asked for, because a backslash stands in front of it.</summary>
    private const string SpaceAtTheEnd = "display:Print\\ ";

    private static readonly string[] Kinds = ["driver", "kernelDriver", "fileSystemDriver", "ownProcess", "sharedProcess", "unknown"];

    /// <summary>
    /// The tab and the search as one query pick what the list shows - for every tab, and every search that asks for up
    /// to two kinds and turns up to two away. The language joins values of one field, so this is where the two could
    /// part: <c>type:driver</c> beside <c>type:kernelDriver</c> picks every driver.
    /// </summary>
    [Fact]
    public async Task A_check_is_about_exactly_what_the_list_shows()
    {
        var entries = Enum.GetValues<EntryType>()
            .SelectMany(type => new[]
            {
                Rows.Entry(type + "Up") with { EntryType = type },
                Rows.Stopped(type + "Down") with { EntryType = type }
            })
            .Concat([Rows.Entry("Spaced", "Print Spooler"), Rows.Entry("Joined", "PrintSpooler")])
            .ToArray();

        var model = new MainViewModel(new LiveMachine(entries), new SteppedClock());
        var counts = new HashSet<int>();

        await model.LoadAsync();

        var sets = new List<string[]> { Array.Empty<string>() };
        sets.AddRange(Kinds.Select(kind => new[] { kind }));
        sets.AddRange(Kinds.SelectMany((first, at) => Kinds.Skip(at + 1).Select(second => new[] { first, second })));

        var searches = sets.SelectMany(asked => sets.Select(refused => Search(asked, refused)))
            .Concat(["status:running", "Up", "name:Up\\ ", SpaceAtTheEnd, SpaceAtTheEnd + "  ", "name:Up\\", "  type:driver  ", "TYPE:Kernel-Driver status:stopped"])
            .ToList();

        foreach (var scope in Enum.GetValues<EntryScope>())
        {
            model.Scope = scope;

            foreach (var search in searches)
            {
                model.QueryText = search;

                var list = CheckedList.Of(scope, model.QueryText);

                Assert.True(list.Parsed.IsValid, $"{scope} and <{search}> became <{list.Query}>, which does not read");

                var picked = QueryCheck.Run(entries, list.Parsed.Query!, QueryParser.Parse("name:nobody-at-all").Query!);

                Assert.True(
                    model.Rows.Select(row => row.ServiceName).Order(StringComparer.Ordinal)
                        .SequenceEqual(picked.Failures.Select(failure => failure.Entry.ServiceName).Order(StringComparer.Ordinal), StringComparer.Ordinal),
                    $"{scope} and <{search}> show {model.Rows.Count} and <{list.Query}> checks {picked.Checked}");

                counts.Add(picked.Checked);

                // The one entry with the space, or the two sides could agree on nothing at all.
                Assert.True(search != SpaceAtTheEnd || scope == EntryScope.Drivers || picked.Checked == 1, $"{scope} and <{search}> check {picked.Checked}");
            }
        }

        // The canary: searches that all picked everything, or nothing, would agree whatever the joining did.
        Assert.True(counts.Count > 5, "the searches here pick too few different sets to tell two queries apart");
    }

    private static string Search(string[] asked, string[] refused) => string.Join(
        ' ',
        new[]
        {
            asked.Length > 0 ? "type:" + string.Join(',', asked) : string.Empty,
            refused.Length > 0 ? "!type:" + string.Join(',', refused) : string.Empty
        }.Where(member => member.Length > 0));

    [Fact]
    public void Which_entries_is_said_in_words_and_asked_in_one_query()
    {
        (EntryScope Scope, string Search, string Words, string Query)[] lists =
        [
            (EntryScope.Services, "", "All services", "!type:driver"),
            (EntryScope.Drivers, " ", "All drivers", "type:driver"),
            (EntryScope.Everything, "", "All services and drivers", "name:any"),
            (EntryScope.Services, " start:auto ", "Services matching start:auto", "start:auto !type:driver"),
            (EntryScope.Drivers, "start:auto", "Drivers matching start:auto", "start:auto type:driver"),
            (EntryScope.Everything, "start:auto", "Services and drivers matching start:auto", "start:auto")
        ];

        foreach (var (scope, search, words, query) in lists)
        {
            var list = CheckedList.Of(scope, search);

            Assert.Equal((words, query), (list.Words, list.Query));
        }
    }
}
