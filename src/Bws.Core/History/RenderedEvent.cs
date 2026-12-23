using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Bws.Core.History;

/// <summary>
/// The parts of one event, rendered as XML by Windows, that somebody here reads - and nothing else.
///
/// <b>Read with a DTD refused and nothing resolved.</b> Windows renders these itself and would never put
/// one in, but the values inside are written by whoever installed a service or a driver, and the parser
/// is the one place that should not have to trust that.
/// </summary>
internal sealed record RenderedEvent(
    string? Provider,
    int? Id,
    DateTimeOffset? At,
    Actor? By,
    IReadOnlyDictionary<string, string> Values,
    string? ClearedChannel)
{
    /// <summary>
    /// The most one event may take once rendered as XML, in bytes of UTF-16 - and so half that in
    /// characters for the parser.
    ///
    /// <b>A bound with a reason, not a guess.</b> An event record lives inside one 64 KB chunk of the
    /// log file (the evtx format, written down by people who read it rather than by Microsoft - the
    /// same outside source as <see cref="LogFacts.Chunk"/>), so its XML, with the template's markup
    /// and every value doubled into UTF-16, stays far under a megabyte. Anything bigger is not an
    /// event this history should read, and it is refused rather than allocated. Added after the review
    /// of #70.
    /// </summary>
    internal const int LargestRendering = 1024 * 1024;

    internal static RenderedEvent Of(string xml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = LargestRendering / sizeof(char)
        };

        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text, settings);

        var root = XDocument.Load(reader).Root
                   ?? throw new XmlException("A rendered event has no root element.");

        var space = root.Name.Namespace;
        var system = root.Element(space + "System");

        return new RenderedEvent(
            system?.Element(space + "Provider")?.Attribute("Name")?.Value,
            Number(system?.Element(space + "EventID")?.Value),
            Time(system?.Element(space + "TimeCreated")?.Attribute("SystemTime")?.Value),
            Who(system?.Element(space + "Security")?.Attribute("UserID")?.Value),
            Fields(root.Element(space + "EventData")?.Elements(space + "Data")),

            // By local name, because the element under UserData carries a namespace of its own
            // (the eventlog manifest's), and the channel is the one child named Channel.
            root.Element(space + "UserData")?.Elements().FirstOrDefault()?.Elements()
                .FirstOrDefault(element => element.Name.LocalName == "Channel")?.Value);
    }

    /// <summary>
    /// A field the event names, or null when it is missing OR EMPTY. Windows writes an empty
    /// AccountName for a driver, and an empty string beside a null would be two spellings of
    /// "no account" for whoever reads the document.
    /// </summary>
    internal string? Data(string name) =>
        Values.TryGetValue(name, out var value) && value.Length > 0 ? value : null;

    private static Dictionary<string, string> Fields(IEnumerable<XElement>? data)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var field in data ?? [])
        {
            if (field.Attribute("Name")?.Value is { } name)
            {
                // The first one wins. A template never names a field twice, and taking the last
                // would let a repeated name decide what an earlier one meant.
                fields.TryAdd(name, field.Value);
            }
        }

        return fields;
    }

    private static int? Number(string? text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>
    /// The time Windows wrote, which is in UTC and says so with a trailing Z - kept to the full
    /// precision it carries, because two changes a few milliseconds apart are two changes, and
    /// rounding them into one second would put them in no particular order.
    ///
    /// <b>And kept in UTC, so the document says the same whatever time zone reads the log.</b> The
    /// trailing Z is what does it: measured 2026-10-15, this parse gives an offset of zero with or
    /// without AdjustToUniversal. A comment here claimed for an hour that it did not - from a JSON
    /// document shown through PowerShell 7's ConvertFrom-Json, which turns dates into local time
    /// by itself. The mutation registry found that, by failing to make the claim matter.
    /// </summary>
    private static DateTimeOffset? Time(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
            ? at
            : null;

    private static Actor? Who(string? sid) => string.IsNullOrEmpty(sid) ? null : new Actor(sid, null);
}
