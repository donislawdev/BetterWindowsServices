using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core;
using Bws.Core.Assistants;
using CsCheck;

namespace Bws.Cli.Tests;

/// <summary>
/// The server against an app and an assistant that get it wrong. A model writes the arguments of a call, so a value of
/// the wrong kind in the wrong place is an ordinary day, and an app may stop in the middle of a line.
/// </summary>
public sealed class McpPropertyTests
{
    private static readonly string Conversation = string.Join(
        '\n',
        McpTalk.Initialize(),
        "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}",
        McpTalk.Ask("1", "tools/list"),
        McpTalk.Ask("2", "tools/call", "\"name\":\"work\",\"arguments\":{\"a\":1}"),
        McpTalk.Ask("3", "prompts/get", "\"name\":\"greet\",\"arguments\":{\"name\":\"Ada\"}"),
        "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/cancelled\",\"params\":{\"requestId\":2}}");

    /// <summary>
    /// Whatever arrives, every line that goes out is a message of the protocol, and a good question at the end still
    /// gets its one answer.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_conversation_never_ends_the_server() => Damaged.In(Conversation).Searched(
        damage =>
        {
            var answers = McpTalk.Of(damage.To(Conversation, '}'), McpTalk.Ask("\"last\"", "tools/list"));

            return answers.All(Holds) && answers.Count(answer => answer["id"]?.ToJsonString() == "\"last\"" && answer["result"] is not null) == 1;
        },
        new(1_500));

    [Fact]
    [Trait("search", "weekly")]
    public void A_message_with_an_odd_value_in_it_gets_an_answer_of_the_protocol() =>
        Gen.OneOf([.. Conversation.Split('\n').Select(Damaged.Swapped)]).Searched(
            line => McpTalk.Of(line, McpTalk.Ask("\"last\"", "tools/list")) is var answers
                && answers.All(Holds)
                && answers.Any(answer => answer["id"]?.ToJsonString() == "\"last\"" && answer["result"] is not null),
            new(1_500) { Print = line => line });

    /// <summary>
    /// A tool given an odd argument answers or says what is wrong with it, in words made for reading. It never fails,
    /// and it opens no window with anything that would not survive the way there.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_tool_given_an_odd_argument_answers_or_says_why_not()
    {
        using var computer = new PretendComputer();
        var host = computer.Host;

        Gen.OneOf([.. Good.Select(call => Damaged.Swapped(call.Arguments).Select(arguments => (call.Tool, arguments)))]).Searched(
            call =>
            {
                // Read by the door every message comes through. Half of a character ends there.
                if (StrictJson.Read(call.arguments).Tree is not JsonObject arguments)
                {
                    return true;
                }

                var said = host.Call(call.Tool, arguments, CancellationToken.None);

                return (!said.Refused || Damaged.IsASentence(said.Text))
                    && !said.Text.Contains("cli.", StringComparison.Ordinal)
                    && computer.Window.Shown.TrueForAll(shown => shown.Encode() is not null && AssistantProposal.Fits(shown.Action));
            },
            // One at a time: the pretend window keeps a plain list of what it was shown.
            new(3_000) { Threads = 1, Print = call => $"{call.Tool} {call.arguments}" });
    }

    private static bool Holds(JsonObject answer) =>
        (string?)answer["jsonrpc"] == "2.0"
        && (answer["result"] is null) != (answer["error"] is null)
        && (answer["error"] is not { } error || (error["code"]!.GetValueKind() == JsonValueKind.Number && ((string?)error["message"])!.Length > 0));

    private static readonly (string Tool, string Arguments)[] Good =
    [
        ("find_services", """{"query":"spool","fields":["serviceName"],"offset":0,"limit":5}"""),
        ("get_service", """{"name":"Spooler"}"""),
        ("check_services", """{"name":"Fax","expect":"status:running","offset":0,"limit":5}"""),
        ("change_history", """{"name":"BITS","since":"30d","offset":0,"limit":5}"""),
        ("check_memory_integrity", """{"offset":0,"limit":5}"""),
        ("compare_snapshot", """{"earlier":"a.json","later":"b.json","offset":0,"limit":5}"""),
        ("propose_change", """{"action":"stop","services":["Spooler"],"withDependents":true}"""),
        ("propose_change", """{"action":"setStartType","services":["Spooler"],"startType":"disabled","alsoStop":true}"""),
        ("propose_change", """{"action":"setRecovery","services":["Spooler"],"failures":["restart:1m"],"resetAfter":"1d","program":"x","message":"y","onErrorStops":true}"""),
        ("propose_change", """{"action":"setAccount","services":["Spooler"],"account":"LocalService","restartAfter":true,"withDependents":true,"removeLogonRight":".\\Old"}""")
    ];
}
