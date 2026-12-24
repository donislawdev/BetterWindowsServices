using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core;
using Bws.Core.Assistants;
using Bws.Core.Querying;
using Bws.Core.Snapshots;

namespace Bws.Cli.Mcp;

/// <summary>The tools that read services: find them, look at one, check them against an expectation, and the language to ask in.</summary>
internal static class ServiceTools
{
    /// <summary>What a list shows about each service unless asked for more: enough to recognise it and to choose the next question.</summary>
    private static readonly string[] Usual = ["serviceName", "displayName", "status", "startType", "account"];

    /// <summary>
    /// Every field of a service, by its name in <c>--json</c>. Taken from the document itself, so a field added there
    /// can be asked for here the same day.
    /// </summary>
    internal static IReadOnlyList<string> Fields { get; } =
    [
        .. typeof(EntryDocument).GetProperties()
            .Select(property => JsonNamingPolicy.CamelCase.ConvertName(property.Name))
            .Where(name => name is not ("unreadable" or "notRead")),
        "tags",
        "note"
    ];

    /// <summary>The fields nobody reads unless they are asked for, and what reading them takes.</summary>
    private static readonly Dictionary<string, ExtraRead> Costly = new(StringComparer.Ordinal)
    {
        ["signature"] = ExtraRead.Signatures,
        ["fileVersion"] = ExtraRead.Signatures,
        ["binaryHash"] = ExtraRead.Signatures,
        ["memory"] = ExtraRead.Memory,
        ["requiredBy"] = ExtraRead.RequiredBy
    };

    internal static IReadOnlyList<AssistantTool> All(AssistantWorld world) =>
    [
        new("describe_query", AssistantReach.Read, [], _ => Language()),
        new(
            "find_services",
            AssistantReach.Read,
            [
                new AssistantField("query", FieldKind.Text),
                new AssistantField("fields", FieldKind.Texts) { Choices = Fields, Range = (1, Fields.Count) },
                AssistantAnswer.Offset,
                AssistantAnswer.Limit
            ],
            call => Find(world, call)),
        new(
            "get_service",
            AssistantReach.Read,
            [new AssistantField("name", FieldKind.Text, Required: true)],
            call => One(world, call)),
        new(
            "check_services",
            AssistantReach.Read,
            [
                new AssistantField("name", FieldKind.Text),
                new AssistantField("query", FieldKind.Text),
                new AssistantField("expect", FieldKind.Text, Required: true),
                AssistantAnswer.Offset,
                AssistantAnswer.Limit
            ],
            call => Checked(world, call))
    ];

    private static JsonObject Language() => new()
    {
        ["how"] = Texts.Of("cli.mcp.query.how"),
        ["fields"] = new JsonArray([.. QueryFields.Names.Select(name => Field(name))]),
        ["words"] = McpProtocol.List(QueryFields.ReservedWords),
        ["examples"] = McpProtocol.List(Texts.Of("cli.mcp.query.examples").Split('\n'))
    };

    private static JsonObject Field(string name)
    {
        var field = new JsonObject { ["name"] = name };

        if (QueryFields.ValuesOf(name) is { Count: > 0 } values)
        {
            field["values"] = McpProtocol.List(values);
        }

        return field;
    }

    private static JsonObject Find(AssistantWorld world, AssistantCall call)
    {
        var query = Asked(call.Arguments.Text("query"));
        IReadOnlyList<string> fields = call.Arguments.Has("fields") ? call.Arguments.List("fields") : Usual;

        var machine = world.Machine();
        call.Cancelled.ThrowIfCancellationRequested();

        // Only what the question needs is read for every service. What the answer shows is read for the page alone.
        var result = query.Filter(machine.Fill(machine.Entries, query.Needs));
        var shown = fields.Aggregate(ExtraRead.None, (needs, field) => needs | Costly.GetValueOrDefault(field)) & ~query.Needs;
        call.Cancelled.ThrowIfCancellationRequested();

        // Memory is a number of a process that several services may share, so it is read over the whole list or not at all.
        var entries = shown.HasFlag(ExtraRead.Memory) ? Same(result.Entries, machine.Fill(machine.Entries, ExtraRead.Memory)) : result.Entries;

        var answer = new JsonObject { ["of"] = machine.Entries.Count };
        AssistantAnswer.Page(
            answer, "services", entries, call, entry => Picked(machine.Fill([entry], shown & ~ExtraRead.Memory)[0], fields));
        answer["notes"] = AssistantAnswer.Sentences(
            [.. NotSeen(machine.Entries, world), .. Execution.QueryAdmissions(result)]);

        return answer;
    }

    /// <summary>The chosen services, each as it stands in a list that was filled as a whole.</summary>
    private static List<ScmEntry> Same(IReadOnlyList<ScmEntry> chosen, IReadOnlyList<ScmEntry> filled)
    {
        var memory = filled.ToDictionary(entry => entry.ServiceName, entry => entry.Memory, StringComparer.Ordinal);

        return [.. chosen.Select(entry => entry with { Memory = memory[entry.ServiceName] })];
    }

    /// <summary>The chosen fields of one service, and what about them could not be read. A null alone would say there is nothing.</summary>
    private static JsonObject Picked(ScmEntry entry, IReadOnlyList<string> fields)
    {
        var whole = ListingJson.Listed(entry);
        var picked = new JsonObject();

        foreach (var field in fields.Distinct(StringComparer.Ordinal))
        {
            picked[field] = whole[field]?.DeepClone();
        }

        if (whole["unreadable"] is JsonObject refused)
        {
            var about = new JsonObject([.. refused.Where(one => picked.ContainsKey(one.Key))
                .Select(one => KeyValuePair.Create(one.Key, one.Value?.DeepClone()))]);

            if (about.Count > 0)
            {
                picked["unreadable"] = about;
            }
        }

        return picked;
    }

    private static JsonObject One(AssistantWorld world, AssistantCall call)
    {
        var name = call.Arguments.Text("name")!;
        var machine = world.Machine();
        var found = ShowCommand.Whole(machine, name) ?? throw NoSuch(machine, name);

        var service = ListingJson.Listed(found);

        return new JsonObject
        {
            ["service"] = service,

            // What could not be read is named in the service itself. The rights are only worth a word when it is something.
            ["notes"] = AssistantAnswer.Sentences(
                world.Elevated || service["unreadable"] is null ? [] : [Texts.Of("cli.mcp.note.rights.fields")])
        };
    }

    /// <summary>
    /// What a reading of all services may lack. Never left out, because a list with something missing looks like a
    /// whole one. Short, because it comes with every answer - <c>get_status</c> says the rest once.
    /// </summary>
    private static IEnumerable<string> NotSeen(IReadOnlyList<ScmEntry> entries, AssistantWorld world)
    {
        if (!world.Elevated)
        {
            yield return Texts.Of("cli.mcp.note.rights");
        }

        if (entries.Count(entry => entry.StartType.Outcome == ReadOutcome.Denied) is > 0 and var refused)
        {
            yield return Texts.Of("cli.mcp.note.refused", refused, entries.Count);
        }
    }

    /// <summary>
    /// The refusal of a name nothing carries. It offers the services shown under that name, because the name a person
    /// says is the one on the screen, and the one Windows goes by is another.
    /// </summary>
    internal static ToolRefusedException NoSuch(MachineRun machine, string name)
    {
        var alike = machine.Entries
            .Where(entry => entry.DisplayName.Contains(name, StringComparison.CurrentCultureIgnoreCase)
                || entry.ServiceName.Contains(name, StringComparison.OrdinalIgnoreCase))
            .Take(5)
            .Select(entry => entry.ServiceName)
            .ToList();

        return new ToolRefusedException(alike.Count == 0 || name.Length < 3
            ? Texts.Of("cli.mcp.service.unknown", McpText.Short(name, 120))
            : Texts.Of("cli.mcp.service.unknownAlike", McpText.Short(name, 120), string.Join(", ", alike)));
    }

    private static JsonObject Checked(AssistantWorld world, AssistantCall call)
    {
        var name = call.Arguments.Text("name");

        if ((name is null) == !call.Arguments.Has("query"))
        {
            throw new ToolRefusedException(Texts.Of("cli.mcp.check.oneOfTwo"));
        }

        var expectation = CheckExpectation.Read(call.Arguments.Text("expect"));

        if (expectation.Fault is { } fault)
        {
            throw new ToolRefusedException(string.Join(
                " ", [CheckCommand.Said(fault, expectation), .. expectation.Problems.Select(QueryMessages.Of)]));
        }

        var subject = name is null ? CheckSubject.Picked(Asked(call.Arguments.Text("query"))) : CheckSubject.Named(name);
        var machine = world.Machine();
        call.Cancelled.ThrowIfCancellationRequested();
        var result = CheckReading.Run(machine.Entries, subject, expectation.Query!, machine.Fill);

        if (result.Checked == 0)
        {
            throw name is null ? new ToolRefusedException(Texts.Of("cli.check.nothingMatched")) : NoSuch(machine, name);
        }

        var answer = JsonNode.Parse(CheckCommand.Json(result))!.AsObject();
        var failed = answer["failed"]!.AsArray().ToList();
        answer.Remove("failed");
        AssistantAnswer.Page(answer, "failed", failed, call, one => one!.DeepClone());
        answer["notes"] = AssistantAnswer.Sentences(NotSeen(machine.Entries, world));

        return answer;
    }

    private static Query Asked(string? text)
    {
        var parsed = QueryParser.Parse(text);

        return parsed.IsValid
            ? parsed.Query!
            : throw new ToolRefusedException(
                string.Join(" ", parsed.Problems.Select(QueryMessages.Of)) + " " + Texts.Of("cli.mcp.query.see"));
    }
}
