using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using Bws.Cli.Mcp;

namespace Bws.Cli.Tests;

/// <summary>
/// What <c>bws mcp</c> puts on the wire, against the two eras of the protocol it speaks. The rules are the
/// specification's own (modelcontextprotocol.io, versions 2026-07-28, 2025-11-25 and 2025-06-18, read 2026-12-24).
/// </summary>
public sealed class McpProtocolTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void An_app_of_the_newest_version_needs_no_handshake()
    {
        var answers = McpTalk.Of(McpTalk.Ask("1", "server/discover"), McpTalk.Ask("2", "tools/list"));

        var met = answers.To("1")["result"]!;
        Assert.Equal(["2026-07-28", "2025-11-25", "2025-06-18"], met["supportedVersions"]!.AsArray().Select(one => (string?)one));
        Assert.Equal("Say hello first.", (string?)met["instructions"]);
        Assert.Equal("complete", (string?)met["resultType"]);
        Assert.Equal("better-windows-services", (string?)met["_meta"]!["io.modelcontextprotocol/serverInfo"]!["name"]);

        var list = answers.To("2")["result"]!;
        Assert.Equal(["work", "refuse"], list["tools"]!.AsArray().Select(one => (string?)one!["name"]));
        Assert.Equal("private", (string?)list["cacheScope"]);
        Assert.True((int)list["ttlMs"]! > 0);
        Assert.True((bool)list["tools"]![0]!["annotations"]!["readOnlyHint"]!);
        Assert.False((bool)list["tools"]![1]!["annotations"]!["readOnlyHint"]!);
    }

    [Theory]
    [InlineData("2025-11-25", "2025-11-25")]
    [InlineData("2025-06-18", "2025-06-18")]
    [InlineData("2024-11-05", "2025-11-25")]
    public void An_older_app_agrees_on_a_version_once_and_is_answered_in_it(string asked, string agreed)
    {
        var answers = McpTalk.Of(
            McpTalk.Initialize(asked),
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"work","arguments":{"a":1}}}""");

        Assert.Equal(agreed, (string?)answers.To("\"open\"")["result"]!["protocolVersion"]);
        Assert.Equal(3, answers.Count);

        // Fields of the newest version have no business in an answer of an older one.
        Assert.Null(answers.To("2")["result"]!["resultType"]);
        Assert.Null(answers.To("2")["result"]!["ttlMs"]);
        Assert.Equal("""{"a":1}""", answers.To("3").Said());
    }

    [Fact]
    public void A_request_of_the_newest_version_is_answered_in_it_even_after_an_old_handshake()
    {
        var answers = McpTalk.Of(McpTalk.Initialize(), McpTalk.Ask("2", "tools/list"));

        Assert.Equal("complete", (string?)answers.To("2")["result"]!["resultType"]);
    }

    [Theory]
    [InlineData("this is not json", -32700, null)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"id":2,"method":"tools/list"}""", -32700, null)]
    [InlineData("""[{"jsonrpc":"2.0","id":1,"method":"tools/list"}]""", -32600, null)]
    [InlineData("null", -32600, null)]
    [InlineData("""{"id":1,"method":"tools/list"}""", -32600, "1")]
    [InlineData("""{"jsonrpc":"1.0","id":1,"method":"tools/list"}""", -32600, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":1}""", -32600, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":7}""", -32600, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":null,"method":"tools/list"}""", -32600, null)]
    [InlineData("""{"jsonrpc":"2.0","id":1.5,"method":"tools/list"}""", -32600, null)]
    [InlineData("""{"jsonrpc":"2.0","id":{},"method":"tools/list"}""", -32600, null)]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/list","params":[]}""", -32602, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/list"}""", -32602, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{"_meta":{"io.modelcontextprotocol/protocolVersion":"2026-07-28"}}}""", -32602, "1")]
    [InlineData("""{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{"_meta":{"io.modelcontextprotocol/protocolVersion":"2099-01-01"}}}""", -32022, "1")]
    public void What_is_not_a_message_of_the_protocol_is_refused_with_its_own_code(string line, int code, string? id)
    {
        var answers = McpTalk.Of(line, McpTalk.Ask("99", "server/discover"));

        var refused = answers[0];
        Assert.Equal(code, refused.Code());
        Assert.Equal(id, refused["id"]?.ToJsonString());

        // And the connection goes on.
        Assert.NotNull(answers.To("99")["result"]);
    }

    [Fact]
    public void An_app_that_speaks_an_unknown_version_is_told_which_ones_are_spoken()
    {
        var refused = Assert.Single(McpTalk.Of(McpTalk.Ask("1", "tools/list").Replace("2026-07-28", "2099-01-01", StringComparison.Ordinal)));

        Assert.Equal("2099-01-01", (string?)refused["error"]!["data"]!["requested"]);
        Assert.Equal("2026-07-28", (string?)refused["error"]!["data"]!["supported"]![0]);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("\"1\"")]
    [InlineData("12345678901234567890")]
    [InlineData("-7")]
    [InlineData("\"a b\"")]
    public void An_id_comes_back_exactly_as_it_was_sent(string id)
    {
        Assert.Equal(id, Assert.Single(McpTalk.Of(McpTalk.Ask(id, "tools/list")))["id"]!.ToJsonString());
    }

    [Fact]
    public void Nothing_answers_a_message_that_asks_nothing()
    {
        Assert.Empty(McpTalk.Of(
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":4}}""",
            """{"jsonrpc":"2.0","method":"something/unknown"}""",
            """{"jsonrpc":"2.0","id":3,"result":{}}""",
            "",
            "   "));
    }

    [Fact]
    public void A_tool_that_cannot_do_its_work_says_so_in_its_answer_and_not_as_a_fault_of_the_protocol()
    {
        var answers = McpTalk.Of(
            McpTalk.Ask("1", "tools/call", "\"name\":\"refuse\""),
            McpTalk.Ask("2", "tools/call", "\"name\":\"missing\""),
            McpTalk.Ask("3", "tools/call", "\"name\":\"work\",\"arguments\":[]"));

        Assert.True((bool)answers.To("1")["result"]!["isError"]!);
        Assert.Equal("This one always says no.", answers.To("1").Said());
        Assert.Equal(-32602, answers.To("2").Code());
        Assert.Equal(-32602, answers.To("3").Code());
    }

    [Fact]
    public void A_tool_that_fails_ends_its_own_call_and_nothing_else()
    {
        var host = new PretendHost { Work = (_, _) => throw new InvalidOperationException("The secret inside.") };
        var (answers, log) = McpTalk.Bytes(host, Encoding.UTF8.GetBytes(
            McpTalk.Ask("1", "tools/call", "\"name\":\"work\"") + "\n" + McpTalk.Ask("2", "tools/list") + "\n"));

        Assert.Equal(-32603, answers.To("1").Code());
        Assert.DoesNotContain("secret", answers.To("1").ToJsonString(), StringComparison.Ordinal);
        Assert.Contains("The secret inside.", log, StringComparison.Ordinal);
        Assert.NotNull(answers.To("2")["result"]);
    }

    [Fact]
    public void A_ready_conversation_comes_with_its_blanks_filled_in()
    {
        var answers = McpTalk.Of(
            McpTalk.Ask("1", "prompts/list"),
            McpTalk.Ask("2", "prompts/get", "\"name\":\"greet\",\"arguments\":{\"name\":\"Ada\"}"),
            McpTalk.Ask("3", "prompts/get", "\"name\":\"greet\""),
            McpTalk.Ask("4", "prompts/get", "\"name\":\"greet\",\"arguments\":{\"name\":7}"),
            McpTalk.Ask("5", "prompts/get", "\"name\":\"nobody\""));

        Assert.True((bool)answers.To("1")["result"]!["prompts"]![0]!["arguments"]![0]!["required"]!);
        Assert.Equal("Hello, Ada", (string?)answers.To("2")["result"]!["messages"]![0]!["content"]!["text"]);
        Assert.Equal([-32602, -32602, -32602], new[] { "3", "4", "5" }.Select(id => answers.To(id).Code()));
    }

    [Fact]
    public void A_flood_of_requests_is_answered_up_to_a_point_and_refused_after_it()
    {
        // The clock of these tests stands still, so nothing is given back while they run.
        var answers = McpTalk.Of([.. Enumerable.Range(0, McpPace.Burst + 30)
            .Select(id => McpTalk.Ask(id.ToString(System.Globalization.CultureInfo.InvariantCulture), "tools/list"))]);

        Assert.Equal(McpPace.Burst, answers.Count(answer => answer["result"] is not null));
        Assert.All(answers.Skip(McpPace.Burst), answer => Assert.Equal(-31001, answer.Code()));
        Assert.Equal(McpPace.Burst + 30, answers.Count);
    }

    [Fact]
    public void A_line_too_long_to_be_a_message_is_dropped_and_the_next_one_is_read()
    {
        var answers = McpTalk.Of(new string('x', McpLines.Longest + 1), McpTalk.Ask("1", "tools/list"));

        Assert.Equal(-32600, answers[0].Code());
        Assert.NotNull(answers.To("1")["result"]);
    }

    [Fact]
    public void Bytes_that_are_not_text_are_refused_and_never_read_as_other_text()
    {
        byte[] sent = [.. "{\"jsonrpc\":\"2.0\",\"method\":\"a"u8, 0xC3, 0x28, .. "\"}\n"u8, .. Encoding.UTF8.GetBytes(McpTalk.Ask("1", "tools/list"))];
        var (answers, _) = McpTalk.Bytes(new PretendHost(), sent);

        Assert.Equal(-32700, answers[0].Code());
        Assert.NotNull(answers.To("1")["result"]);
    }

    [Fact]
    public async Task A_cancelled_call_is_told_to_stop_and_gets_no_answer()
    {
        using var began = new SemaphoreSlim(0);
        var stopped = false;
        var host = new PretendHost
        {
            Work = (_, cancelled) =>
            {
                began.Release();
                stopped = cancelled.WaitHandle.WaitOne(TimeSpan.FromSeconds(20));

                return ToolAnswer.Of("too late");
            }
        };

        using var app = new LiveTalk(host);
        app.Send(McpTalk.Ask("1", "tools/call", "\"name\":\"work\""));
        Assert.True(await began.WaitAsync(TimeSpan.FromSeconds(20), Token));

        // While it runs, its id is taken and everything else is answered.
        app.Send(McpTalk.Ask("1", "tools/list"));
        Assert.Equal(-32600, app.Next().Code());
        app.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":1}}""");
        app.Close();

        await app.Ended.WaitAsync(TimeSpan.FromSeconds(20), Token);
        Assert.True(stopped);
        Assert.Null(app.TryNext());
    }

    [Fact]
    public async Task Only_so_many_calls_run_at_once()
    {
        using var began = new SemaphoreSlim(0);
        using var open = new ManualResetEventSlim();
        var host = new PretendHost
        {
            Work = (_, cancelled) =>
            {
                began.Release();
                open.Wait(TimeSpan.FromSeconds(20), cancelled);

                return ToolAnswer.Of("done");
            }
        };

        using var app = new LiveTalk(host);

        for (var id = 1; id <= McpCalls.Most; id++)
        {
            app.Send(McpTalk.Ask(id.ToString(System.Globalization.CultureInfo.InvariantCulture), "tools/call", "\"name\":\"work\""));
            Assert.True(await began.WaitAsync(TimeSpan.FromSeconds(20), Token));
        }

        app.Send(McpTalk.Ask("99", "tools/call", "\"name\":\"work\""));
        Assert.Equal(-31001, app.Next().Code());

        open.Set();
        Assert.All(Enumerable.Range(0, McpCalls.Most), _ => Assert.Equal("done", app.Next().Said()));
        app.Close();
        await app.Ended.WaitAsync(TimeSpan.FromSeconds(20), Token);
    }

    [Fact]
    public void An_app_that_stops_reading_ends_the_connection_instead_of_hanging_it()
    {
        // A pipe nobody reads: its few kilobytes fill up, and the next write does not come back.
        using var out1 = new AnonymousPipeServerStream(PipeDirection.In);
        using var out2 = new AnonymousPipeClientStream(PipeDirection.Out, out1.ClientSafePipeHandle);
        using var from = new EndlessRequests();
        using var said = new MemoryStream();

        var serving = new Thread(() => McpTalk.Serve(new PretendHost(), new McpPipes(from, out2, said), room: 10)) { IsBackground = true };
        serving.Start();

        Assert.True(serving.Join(TimeSpan.FromSeconds(30)));
        Assert.Contains("stopped reading", Encoding.UTF8.GetString(said.ToArray()), StringComparison.Ordinal);
    }

    /// <summary>The same valid request for as long as anybody reads.</summary>
    private sealed class EndlessRequests : Stream
    {
        private readonly byte[] _line = Encoding.UTF8.GetBytes(McpTalk.Ask("1", "tools/list") + "\n");
        private int _at;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            buffer[offset] = _line[_at];
            _at = (_at + 1) % _line.Length;

            return 1;
        }

        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    /// <summary>A conversation held line by line, over pipes like the ones an app starts the server with.</summary>
    private sealed class LiveTalk : IDisposable
    {
        private readonly AnonymousPipeServerStream _toServer = new(PipeDirection.Out);
        private readonly AnonymousPipeServerStream _fromServer = new(PipeDirection.In);
        private readonly StreamReader _answers;

        internal LiveTalk(IMcpHost host)
        {
            _answers = new StreamReader(_fromServer);
            Ended = Task.Run(() =>
            {
                using var from = new AnonymousPipeClientStream(PipeDirection.In, _toServer.ClientSafePipeHandle);
                using var to = new AnonymousPipeClientStream(PipeDirection.Out, _fromServer.ClientSafePipeHandle);
                using var said = new MemoryStream();
                McpTalk.Serve(host, new McpPipes(from, to, said) { AnswersWithin = TimeSpan.FromMilliseconds(150) });
            });
        }

        internal Task Ended { get; }

        internal void Send(string line) => _toServer.Write(Encoding.UTF8.GetBytes(line + "\n"));

        internal JsonObject Next() => TryNext() ?? throw new InvalidOperationException("The server closed without an answer.");

        internal JsonObject? TryNext() => _answers.ReadLine() is { } line ? JsonNode.Parse(line)!.AsObject() : null;

        internal void Close() => _toServer.Dispose();

        public void Dispose()
        {
            _toServer.Dispose();
            _answers.Dispose();
        }
    }
}
