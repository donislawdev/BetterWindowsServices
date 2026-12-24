using System.Text.Json.Nodes;
using Bws.Cli.Mcp;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.History;
using Bws.Core.Tests.Fakes;

namespace Bws.Cli.Tests;

/// <summary>What an assistant gets to read, and what is kept from it.</summary>
public sealed class AssistantReadingTests : IDisposable
{
    private readonly PretendComputer _computer = new();

    public void Dispose() => _computer.Dispose();

    [Fact]
    public void Nothing_but_how_to_allow_it_is_said_while_nothing_is_allowed()
    {
        _computer.Access = new AssistantAccessReading(AssistantReach.Off, null);

        var status = _computer.Ask("get_status");
        Assert.Equal("off", (string?)status["allowed"]);
        Assert.Contains("bws mcp allow", (string?)status["change"], StringComparison.Ordinal);
        Assert.False(status.ContainsKey("snapshotFolder"));
        Assert.False(status.ContainsKey("administrator"));

        foreach (var tool in _computer.Host.Needs.Keys.Where(name => name != "get_status"))
        {
            Assert.Contains("has not allowed", _computer.Refused(tool), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_file_of_access_that_cannot_be_used_allows_nothing_and_says_why()
    {
        _computer.Access = new AssistantAccessReading(AssistantReach.Off, "It is damaged.");

        Assert.Contains("It is damaged.", _computer.Refused("find_services"), StringComparison.Ordinal);
        Assert.Contains("It is damaged.", (string?)_computer.Ask("get_status")["fault"], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AssistantReach.Read, "take_snapshot")]
    [InlineData(AssistantReach.Read, "propose_change")]
    public void A_tool_that_needs_more_says_how_far_the_person_went(AssistantReach allowed, string tool)
    {
        _computer.Access = new AssistantAccessReading(allowed, null);

        var said = _computer.Refused(tool);

        Assert.Contains("as far as read, and this needs change", said, StringComparison.Ordinal);
        Assert.Contains("Only the person decides", said, StringComparison.Ordinal);
    }

    [Fact]
    public void Services_are_found_with_the_usual_fields_or_the_ones_asked_for()
    {
        var usual = _computer.Ask("find_services", """{"query":"spool"}""");
        Assert.Equal(1, (int?)usual["total"]);
        Assert.Equal(4, (int?)usual["of"]);
        Assert.Equal(
            ["serviceName", "displayName", "status", "startType", "account"],
            Assert.Single(usual["services"]!.AsArray())!.AsObject().Select(field => field.Key));

        var asked = _computer.Ask("find_services", """{"query":"name:Fax","fields":["dependsOn"]}""");
        Assert.Equal("""{"dependsOn":["Spooler"]}""", asked["services"]![0]!.ToJsonString());
    }

    /// <summary>
    /// A field that is read only when somebody asks has to be named beside what reads it (ServiceTools). One that is not
    /// comes back empty, as if the service had nothing there.
    /// </summary>
    [Fact]
    public void Every_field_a_list_can_show_is_the_one_a_single_service_shows()
    {
        var whole = _computer.Ask("get_service", """{"name":"Spooler"}""")["service"]!.AsObject();

        Assert.All(ServiceTools.Fields, field =>
        {
            var listed = _computer.Ask(
                "find_services", new JsonObject { ["query"] = "name:Spooler", ["fields"] = new JsonArray(field) }.ToJsonString())["services"]![0]!;

            Assert.Equal(whole[field]?.ToJsonString(), listed[field]?.ToJsonString());
            Assert.Equal(whole["unreadable"]?[field]?.ToJsonString(), listed["unreadable"]?[field]?.ToJsonString());
        });
    }

    [Fact]
    public void A_field_nobody_could_read_is_not_shown_as_empty()
    {
        var found = _computer.Ask("find_services", """{"query":"name:BITS"}""")["services"]![0]!;

        Assert.Null(found["account"]);
        Assert.NotNull(found["unreadable"]!["account"]);
    }

    /// <summary>A file on another computer is not opened for an assistant, and nothing about it is said to be absent.</summary>
    [Fact]
    public void A_field_nobody_looked_at_is_not_shown_as_empty()
    {
        const string far = @"\\server\share\far.exe";
        _computer.Services.Add(Entries.Plain("Far", "Far") with
        {
            BinaryPath = Reading<string>.Present(far), BinaryFile = Reading<string>.Present(far)
        });

        var whole = _computer.Ask("get_service", """{"name":"Far"}""")["service"]!;
        var listed = _computer.Ask("find_services", """{"query":"name:Far","fields":["signature","status"]}""")["services"]![0]!;

        Assert.Contains("signature", whole["notRead"]!.AsArray().Select(field => (string?)field));
        Assert.Equal("""["signature"]""", listed["notRead"]!.ToJsonString());
        Assert.Null(listed["signature"]);
    }

    /// <summary>Services that share a file are looked into together, so it is read once for a page and not once for each.</summary>
    [Fact]
    public void A_page_is_made_ready_in_one_go_and_nothing_outside_it_is()
    {
        var asked = new List<IReadOnlyList<int>>();
        var answer = new JsonObject();
        var arguments = new AssistantArguments(
            new JsonObject { ["offset"] = 2, ["limit"] = 3 }, [AssistantAnswer.Offset, AssistantAnswer.Limit]);

        AssistantAnswer.Page(
            answer,
            "numbers",
            [.. Enumerable.Range(0, 10)],
            new AssistantCall(arguments, AssistantReach.Read, () => AssistantReach.Read, TestContext.Current.CancellationToken),
            number => JsonValue.Create(number),
            page =>
            {
                asked.Add(page);

                return [.. page.Select(number => number * 10)];
            });

        Assert.Equal([2, 3, 4], Assert.Single(asked));
        Assert.Equal("[20,30,40]", answer["numbers"]!.ToJsonString());
        Assert.Equal(5, (int?)answer["nextOffset"]);
    }

    [Fact]
    public void A_list_comes_in_pages_and_every_service_is_on_one_of_them()
    {
        _computer.Services.Clear();
        _computer.Services.AddRange(Enumerable.Range(0, 130).Select(number => Entries.Plain($"Service{number:D3}", $"Number {number}")));

        var seen = new List<string>();
        int? next = 0;

        while (next is { } offset)
        {
            var page = _computer.Ask("find_services", $$"""{"offset":{{offset}}}""");
            seen.AddRange(page["services"]!.AsArray().Select(one => (string)one!["serviceName"]!));
            next = (int?)page["nextOffset"];
        }

        Assert.Equal(_computer.Services.Select(one => one.ServiceName), seen);
        Assert.Empty(_computer.Ask("find_services", """{"offset":500}""")["services"]!.AsArray());
    }

    [Fact]
    public void A_name_from_the_screen_leads_to_the_name_of_the_service()
    {
        Assert.Contains("Spooler", _computer.Refused("get_service", """{"name":"Print Spooler"}"""), StringComparison.Ordinal);
        Assert.Contains("find_services", _computer.Refused("get_service", """{"name":"nothing like it"}"""), StringComparison.Ordinal);
        Assert.Equal("Spooler", (string?)_computer.Ask("get_service", """{"name":"SPOOLER"}""")["service"]!["serviceName"]);
    }

    /// <summary>
    /// The folder of the person holds their name, and an account of this computer the name it goes by. The answer keeps
    /// both back, wherever they stand.
    /// </summary>
    [Fact]
    public void The_person_and_the_computer_are_not_named()
    {
        var whole = _computer.Call("get_service", """{"name":"Spooler"}""").Text;

        Assert.DoesNotContain(@"People\\Ada", whole, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(PretendComputer.Name, whole, StringComparison.OrdinalIgnoreCase);

        var service = JsonNode.Parse(whole)!["service"]!;
        Assert.Equal(@"~\tools\spool.exe -run", (string?)service["binaryPath"]);
        Assert.Equal(@".\Ada", (string?)service["account"]);
    }

    [Theory]
    [InlineData(@"D:\People\Ada\x.exe", @"~\x.exe")]
    [InlineData(@"""d:\people\ada\x.exe"" -a", @"""~\x.exe"" -a")]
    [InlineData(@"D:\People\Adamek\x.exe", @"D:\People\Adamek\x.exe")]
    [InlineData(@"D:\People\Ada", "~")]
    [InlineData(@"It lies in D:\People\Ada.", "It lies in ~.")]
    [InlineData(@"D:\People\Ada.old\x.exe", @"D:\People\Ada.old\x.exe")]
    [InlineData("D:/People/Ada/x.exe", "~/x.exe")]
    [InlineData(@"lab-7\Ada, LAB-7\Eve", @".\Ada, .\Eve")]
    [InlineData(@"MYLAB-7\Ada", @"MYLAB-7\Ada")]
    [InlineData("The computer LAB-7 is on.", "The computer LAB-7 is on.")]
    [InlineData("", "")]
    public void Only_a_whole_folder_and_a_whole_name_are_covered(string text, string covered) =>
        Assert.Equal(covered, new AssistantVeil(PretendComputer.Home, PretendComputer.Name).Over(text));

    [Fact]
    public void A_check_counts_what_is_as_expected_and_names_what_is_not()
    {
        var answer = _computer.Ask("check_services", """{"query":"name:Spooler,Fax","expect":"status:running"}""");

        Assert.Equal(2, (int?)answer["checked"]);
        Assert.Equal("Fax", (string?)Assert.Single(answer["failed"]!.AsArray())!["serviceName"]);

        Assert.Contains("either name or query", _computer.Refused("check_services", """{"expect":"status:running"}"""), StringComparison.Ordinal);
        Assert.Contains(
            "either name or query",
            _computer.Refused("check_services", """{"name":"Fax","query":"x","expect":"status:running"}"""),
            StringComparison.Ordinal);
        Assert.Contains("find_services", _computer.Refused("check_services", """{"name":"Nope","expect":"status:running"}"""), StringComparison.Ordinal);
        Assert.NotEmpty(_computer.Refused("check_services", """{"name":"Fax","expect":"running"}"""));
    }

    [Theory]
    [InlineData("find_services", """{"query":"colour:red"}""", "describe_query")]
    [InlineData("find_services", """{"query":7}""", "must be a string")]
    [InlineData("find_services", """{"colour":"red"}""", "no argument colour")]
    [InlineData("find_services", """{"fields":["colour"]}""", "cannot be colour")]
    [InlineData("find_services", """{"fields":[]}""", "from 1 to")]
    [InlineData("find_services", """{"limit":0}""", "number from 1")]
    [InlineData("find_services", """{"limit":1.5}""", "whole number")]
    [InlineData("find_services", """{"limit":"ten"}""", "whole number")]
    [InlineData("get_service", "{}", "name is missing")]
    [InlineData("get_service", """{"name":null}""", "name is missing")]
    [InlineData("describe_query", """{"about":"x"}""", "takes no arguments")]
    [InlineData("find_services", """{"query":"path:~\\tools"}""", "path:AppData")]
    [InlineData("find_services", """{"query":"path:~/tools"}""", "path:AppData")]
    [InlineData("check_services", """{"name":"Fax","expect":"path:~\\tools"}""", "path:AppData")]
    [InlineData("change_history", """{"since":"yesterday"}""", "yesterday")]
    [InlineData("change_history", """{"name":"Nope"}""", "find_services")]
    public void A_question_that_cannot_be_answered_says_what_is_wrong_with_it(string tool, string arguments, string says) =>
        Assert.Contains(says, _computer.Refused(tool, arguments), StringComparison.Ordinal);

    [Fact]
    public void The_language_of_queries_is_described_from_the_language_itself()
    {
        var answer = _computer.Ask("describe_query");

        Assert.Equal(Bws.Core.Querying.QueryFields.Names, answer["fields"]!.AsArray().Select(field => (string)field!["name"]!));
        Assert.All(answer["examples"]!.AsArray(), example => _computer.Ask("find_services", new JsonObject { ["query"] = (string?)example }.ToJsonString()));
    }

    [Fact]
    public void The_same_change_made_again_and_again_is_one_item()
    {
        var change = new ServiceChange
        {
            At = PretendComputer.Clock.Now.AddDays(-1),
            Kind = ChangeKind.StartTypeChanged,
            ServiceName = "BITS",
            DisplayName = "Background transfer",
            By = new Actor("S-1-5-21-1-2-3-1001", @"LAB-7\Ada"),
            Words = new WindowsWords("auto start", "demand start", null, null)
        };
        _computer.Log = _computer.Log with { Changes = [change, change with { At = change.At!.Value.AddHours(-1) }] };

        var answer = _computer.Ask("change_history", """{"name":"BITS"}""");

        var item = Assert.Single(answer["changes"]!.AsArray())!;
        Assert.Equal(2, (int?)item["times"]);
        Assert.DoesNotContain(PretendComputer.Name, answer.ToJsonString(), StringComparison.Ordinal);
        Assert.Empty(_computer.Ask("change_history", """{"since":"1h"}""")["changes"]!.AsArray());
    }

    [Fact]
    public void Characters_nobody_sees_are_spelled_out()
    {
        // Written with the numbers of the characters, so that this file does not carry them either.
        var tag = char.ConvertFromUtf32(0xE0041);
        _computer.Services[0] = _computer.Services[0] with { DisplayName = "Print" + tag + (char)0x200B + "Spooler" };

        var said = _computer.Call("get_service", """{"name":"Spooler"}""").Text;

        Assert.DoesNotContain(tag, said, StringComparison.Ordinal);
        Assert.DoesNotContain(((char)0x200B).ToString(), said, StringComparison.Ordinal);
        Assert.Equal(_computer.Services[0].DisplayName, (string?)JsonNode.Parse(said)!["service"]!["displayName"]);
    }

    [Fact]
    public void Every_ready_fix_can_be_planned_the_way_it_is_described()
    {
        var fixes = _computer.Ask("list_quick_fixes")["fixes"]!.AsArray();

        Assert.NotEmpty(fixes);

        foreach (var plan in fixes.Select(fix => fix!["plan"]!))
        {
            var name = (string)plan["services"]![0]!;

            if (_computer.Services.All(service => service.ServiceName != name))
            {
                _computer.Services.Add(Entries.Plain(name, name));
            }

            Assert.Equal((string?)plan["action"], (string?)_computer.Ask("plan_change", plan.ToJsonString())["action"]);
        }
    }

    [Fact]
    public void The_check_of_drivers_counts_all_and_lists_the_ones_with_something_to_say()
    {
        const string folder = @"C:\Windows\System32\drivers\";
        _computer.Drivers
            .Packaged(folder + "good.sys", "oem1.inf", FakeMemoryIntegrityFacts.Good)
            .Packaged(folder + "bad.sys", "oem2.inf", FakeMemoryIntegrityFacts.Bad);

        var answer = _computer.Ask("check_memory_integrity");

        Assert.NotNull(answer["verdict"]);
        Assert.Equal(1, (int?)answer["total"]);
        Assert.Contains("bad.sys", Assert.Single(answer["drivers"]!.AsArray())!.ToJsonString(), StringComparison.Ordinal);
        Assert.Contains("2", answer["checked"]?.ToJsonString() ?? answer.ToJsonString(), StringComparison.Ordinal);
    }
}
