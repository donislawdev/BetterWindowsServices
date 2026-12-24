using System.Text.Json;
using System.Text.Json.Nodes;
using Bws.Core;
using Bws.Core.Snapshots;

namespace Bws.Cli;

/// <summary>
/// The machine readable shape of a listing.
///
/// Thin on purpose. The shape itself is <see cref="EntryDocument"/> in the core, shared
/// with the snapshot, because they are one contract and not two: <c>docs/02</c> names the
/// snapshot model as the source for the listing's fields as well. Two mappings would be two
/// things to keep in step, and that goes wrong quietly - a field added to one and missing
/// from the other, found out when a snapshot turns out not to hold something the listing
/// shows.
///
/// What is left here is the arrangement: an array, indented, one field per line.
/// </summary>
internal static class ListingJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,

        // ESCAPES SINCE 2026-10-05, AND FOR TWO MONTHS BEFORE THAT THIS LINE ARGUED THE OPPOSITE.
        // Display names were written as themselves, so that somebody reading the terminal could
        // check them against services.msc - and the console wrote them in its own code page, so
        // the same names reached a file as bytes no UTF-8 reader accepts. AsciiJson carries the
        // measurement that settled it. The snapshot keeps its names as themselves, because it is a
        // file written in UTF-8 and never passes through a console.
        Encoder = AsciiJson.Encoder
    };

    internal static string Render(IReadOnlyList<ScmEntry> entries) =>
        AsciiJson.Serialize(entries.Select(Listed).ToList(), Options);

    /// <summary>
    /// One entry on its own, for the verb that is about one entry.
    ///
    /// <b>A document rather than an array holding one, and this is a contract being decided
    /// rather than inherited.</b> `bws show NAME` takes a name and answers about that name, so
    /// an array would sentence every script that reads it to an index that can never be
    /// anything but zero. The DOCUMENT is identical either way - same fields, same names, same
    /// EntryDocument as the listing and the snapshot - so nothing here is a second shape for
    /// the same facts, which is the thing this file exists to avoid.
    /// </summary>
    internal static string One(ScmEntry entry) =>
        AsciiJson.Serialize(Listed(entry), Options);

    /// <summary>
    /// The entry's document with the tags and the note of this machine beside it - backlog 556 part (a).
    ///
    /// <b>Added here rather than to <see cref="EntryDocument"/></b>, because that document is also the
    /// snapshot's, and a snapshot is the state of the system: a tag is a person's word about it, and a
    /// comparison would report a new tag as drift of the service. Present only when there is something,
    /// the way every field of the document is, and a file that could not be read or trusted goes into
    /// <c>unreadable</c> beside the others, never into silence.
    /// </summary>
    internal static JsonObject Listed(ScmEntry entry)
    {
        var document = JsonSerializer.SerializeToNode(EntryDocument.From(entry), Options)!.AsObject();
        var at = Before(document, "unreadable");

        if (entry.Note.IsPresent)
        {
            document.Insert(at, "note", entry.Note.Value);
        }

        if (entry.Tags.IsPresent)
        {
            document.Insert(at, "tags", new JsonArray([.. entry.Tags.Value!.Select(tag => JsonValue.Create(tag))]));
        }

        Unread(document, "tags", entry.Tags.Outcome, entry.Tags.ErrorCode, entry.Tags.Reason);
        Unread(document, "note", entry.Note.Outcome, entry.Note.ErrorCode, entry.Note.Reason);

        return document;
    }

    /// <summary>Where a member goes so that it stands before <paramref name="name"/>, or before notRead, or last.</summary>
    private static int Before(JsonObject document, string name) =>
        document.ContainsKey(name) ? document.IndexOf(name)
        : document.ContainsKey("notRead") ? document.IndexOf("notRead")
        : document.Count;

    /// <summary>A field the file could not answer for, in the shape every unreadable field has.</summary>
    private static void Unread(JsonObject document, string name, ReadOutcome outcome, int errorCode, string? reason)
    {
        if (outcome != ReadOutcome.Denied)
        {
            return;
        }

        if (document["unreadable"] is not JsonObject unreadable)
        {
            unreadable = [];
            document.Insert(Before(document, "notRead"), "unreadable", unreadable);
        }

        unreadable[name] = new JsonObject { ["errorCode"] = errorCode, ["message"] = reason };
    }
}
