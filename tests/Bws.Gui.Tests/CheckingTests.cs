using System.ComponentModel;
using Bws.Core;
using Bws.Core.Querying;
using Bws.Gui.ViewModels;

namespace Bws.Gui.Tests;

/// <summary>
/// The check of the list on screen (backlog 669): that it is about exactly what the list shows, that it says yes and
/// no the way the core does, and that nothing on screen ever answers a question nobody asked.
/// </summary>
public sealed class CheckingTests
{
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
            .ToArray();

        var model = new MainViewModel(new LiveMachine(entries), new SteppedClock());
        var counts = new HashSet<int>();

        await model.LoadAsync();

        var sets = new List<string[]> { Array.Empty<string>() };
        sets.AddRange(Kinds.Select(kind => new[] { kind }));
        sets.AddRange(Kinds.SelectMany((first, at) => Kinds.Skip(at + 1).Select(second => new[] { first, second })));

        var searches = sets.SelectMany(asked => sets.Select(refused => Search(asked, refused)))
            .Concat(["status:running", "Up", "name:Up\\ ", "  type:driver  ", "TYPE:Kernel-Driver status:stopped"])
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

    [Fact]
    public async Task A_no_names_every_entry_and_says_what_it_is_instead()
    {
        var model = await Asked(new LiveMachine(Rows.Entry("Spooler", "Print Spooler"), Rows.Stopped("Fax"), Rows.Driver("disk")), "status:running");
        var answer = model.Checking.Form!.Answer!;

        Assert.Equal(PlanOutcome.FellShort, answer.Outcome);
        Assert.Equal(Texts.Of("gui.check.no.many", 1, 2), answer.Verdict);
        Assert.Equal(new CheckRow("Fax display name", "Fax", "Status: Stopped", Texts.Of("gui.check.finding.notAsExpected")), Assert.Single(answer.Rows));

        // The tab is part of the question, so it is part of the line that asks it from a script.
        Assert.Equal("bws check --query \"!type:driver\" --expect \"status:running\"", answer.Command);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_yes_says_when_the_machine_was_read_and_what_a_window_without_rights_does_not_see(bool elevated)
    {
        var model = await Asked(new LiveMachine(Rows.Entry("Spooler"), Rows.Entry("Fax")), "status:running", elevated);
        var answer = model.Checking.Form!.Answer!;

        Assert.Equal(PlanOutcome.Arrived, answer.Outcome);
        Assert.Equal(Texts.Of("gui.check.yes.many", 2), answer.Verdict);
        Assert.False(answer.HasRows);
        Assert.StartsWith(Texts.Of("gui.check.read", string.Empty).TrimEnd('.', ' '), answer.Notes, StringComparison.Ordinal);
        Assert.Equal(!elevated, answer.Notes.EndsWith(Texts.Of("gui.check.unelevated"), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Nothing_to_check_is_a_no()
    {
        // The list was opened on a service that is gone by the time the machine is read.
        var machine = new LiveMachine(Rows.Entry("Spooler"), Rows.Entry("Fax"));
        var model = await Ready(machine);

        model.QueryText = "name:Fax";
        model.OpenTheCheck();
        model.Checking.Form!.Expected = "status:running";
        machine.Remove("Fax");

        await model.Checking.RunAsync();

        Assert.Equal(PlanOutcome.FellShort, model.Checking.Form.Answer!.Outcome);
        Assert.Equal(Texts.Of("gui.check.no.nothing"), model.Checking.Form.Answer.Verdict);
    }

    [Fact]
    public async Task A_machine_that_cannot_be_read_is_said_where_the_answer_would_be()
    {
        var machine = new LiveMachine(Rows.Entry("Spooler"));
        var model = await Ready(machine);

        model.OpenTheCheck();
        model.Checking.Form!.Expected = "status:running";
        machine.FailNext = new Win32Exception(5);

        await model.Checking.RunAsync();

        var answer = model.Checking.Form.Answer!;

        Assert.Equal(PlanOutcome.FellShort, answer.Outcome);
        Assert.Contains(new Win32Exception(5).Message, answer.Verdict, StringComparison.Ordinal);
        Assert.False(answer.HasCommand);
        Assert.True(model.Checking.Form.CanCheck);
    }

    [Theory]
    [InlineData("status:running", "", "")]
    [InlineData("", "", "gui.check.withheld.empty")]

    // On the way to a value: nothing in red, and the button still off with a reason.
    [InlineData("status:", "", "said")]
    [InlineData("running", "", "gui.check.withheld.noField")]
    [InlineData("status:runing", "said", "")]
    public void The_button_is_off_with_a_reason_and_red_only_over_a_mistake(string expected, string problem, string withheld)
    {
        var form = new CheckForm(CheckedList.Of(EntryScope.Services, string.Empty), string.Empty) { Expected = expected };

        Assert.Equal(expected == "status:running", form.CanCheck);
        Assert.Equal(problem.Length > 0, form.ExpectedProblem.Length > 0);
        Assert.Equal(problem.Length > 0, form.HasErrors);
        Assert.Equal(form.CanCheck, form.Asked is not null);

        if (withheld is "" or "said")
        {
            Assert.Equal(withheld.Length > 0, form.Withheld.Length > 0);
        }
        else
        {
            Assert.Equal(Texts.Of(withheld, "running"), form.Withheld);
        }
    }

    [Fact]
    public void A_mistake_in_the_search_over_the_list_leaves_nothing_to_check()
    {
        // The list goes on showing the answer to the search before the mistake, so a check of "what the list shows"
        // would be about something nobody can read on the screen.
        var form = new CheckForm(CheckedList.Of(EntryScope.Services, "stat:runing"), "status:running");

        Assert.False(form.CanCheck);
        Assert.NotEmpty(form.WhichProblem);
        Assert.Empty(form.Withheld);
        Assert.Empty(new CheckForm(CheckedList.Of(EntryScope.Services, "status:running"), "status:running").WhichProblem);
    }

    [Fact]
    public async Task Writing_something_else_takes_the_old_answer_away_and_an_answer_on_its_way_is_not_shown()
    {
        var machine = new LiveMachine(Rows.Entry("Spooler"));
        var model = await Asked(machine, "status:running");
        var form = model.Checking.Form!;

        Assert.NotNull(form.Answer);

        form.Expected = "status:stopped";

        Assert.Null(form.Answer);

        machine.HoldReadings();

        var running = model.Checking.RunAsync();

        try
        {
            Assert.False(form.CanCheck);
            Assert.Equal(Texts.Of("gui.check.checking"), form.Withheld);

            form.Expected = "start:disabled";
        }
        finally
        {
            machine.ReleaseReadings();
        }

        await running.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        // It answered "stopped", and the box says "disabled" now.
        Assert.Null(form.Answer);
        Assert.True(form.CanCheck);
    }

    [Fact]
    public async Task A_refresh_checks_again_only_what_was_checked()
    {
        var machine = new LiveMachine(Rows.Entry("Spooler"));
        var model = await Ready(machine);

        model.OpenTheCheck();
        model.Checking.Form!.Expected = "status:running";

        await model.LoadAsync();

        Assert.Null(model.Checking.Form.Answer);

        await model.Checking.RunAsync();
        Assert.Equal(PlanOutcome.Arrived, model.Checking.Form.Answer!.Outcome);

        machine.Stop("Spooler");
        await model.LoadAsync();

        Assert.Equal(PlanOutcome.FellShort, model.Checking.Form.Answer!.Outcome);
    }

    [Fact]
    public async Task What_did_not_pass_is_shown_in_the_list_by_name_and_nothing_else_is()
    {
        // A name another name begins with, and one with a space in it: both would bring strangers if they were
        // written the way a person writes a search.
        var model = await Asked(
            new LiveMachine(Rows.Stopped("Spooler"), Rows.Entry("SpoolerHelper"), Rows.Stopped("Two words"), Rows.Entry("Fax")),
            "status:running");

        model.ShowWhatDidNotPass();

        Assert.True(model.ListOnScreen);
        Assert.Equal(["Spooler", "Two words"], model.Rows.Select(row => row.ServiceName));

        // And the expectation is still there for the next check.
        model.OpenTheCheck();
        Assert.Equal("status:running", model.Checking.Form!.Expected);
    }

    [Fact]
    public void A_ready_answer_writes_into_the_box_and_a_second_press_takes_it_out()
    {
        var form = new CheckForm(CheckedList.Of(EntryScope.Services, string.Empty), string.Empty);

        foreach (var ready in form.Ready)
        {
            ready.IsOn = true;

            Assert.Equal(ready.Member, form.Expected);
            Assert.True(form.CanCheck, $"<{form.Expected}> is offered ready and cannot be checked");
            Assert.True(ready.IsOn);

            ready.IsOn = false;

            Assert.Empty(form.Expected);
        }
    }

    [Fact]
    public void Every_field_that_can_be_expected_has_something_to_show_for_it()
    {
        foreach (var field in QueryFields.Names)
        {
            Assert.True(CheckRow.ShownFor([field]).Count > 0, $"an entry that is not as {field}: says would not say what it is instead");
        }

        // The canary, and the field two columns share: a disagreement is shown as the two that disagree, once each.
        Assert.Empty(CheckRow.ShownFor(["nonsense"]));
        Assert.Equal(["status", "startType"], CheckRow.ShownFor(["status", "mismatch"]).Select(column => column.Id));
    }

    [Fact]
    public async Task An_expectation_about_signatures_reads_them()
    {
        var model = await Asked(new LiveMachine(Rows.Entry("Spooler") with { BinaryFile = Reading<string>.Present(@"C:\x.exe"), BinaryOnDisk = Reading<bool>.Present(true) }), "signed:yes");

        Assert.Equal(PlanOutcome.Arrived, model.Checking.Form!.Answer!.Outcome);
    }

    private static async Task<MainViewModel> Ready(LiveMachine machine, bool elevated = true)
    {
        var model = new MainViewModel(machine, new SteppedClock(), new Inspector()) { Says = new Says { Elevated = elevated } };

        await model.LoadAsync();

        return model;
    }

    private static async Task<MainViewModel> Asked(LiveMachine machine, string expected, bool elevated = true)
    {
        var model = await Ready(machine, elevated);

        model.OpenTheCheck();
        model.Checking.Form!.Expected = expected;

        await model.Checking.RunAsync();

        return model;
    }

    /// <summary>Every file signed and readable.</summary>
    private sealed class Inspector : IBinaryInspector
    {
        public FileInspection Inspect(string file) => new(
            Reading<BinarySignature>.Present(new BinarySignature(SignatureStatus.Trusted, 0, "Someone")),
            Reading<string>.Present("1.0.0.0"),
            Reading<string>.Present(new string('a', 64)));
    }
}
