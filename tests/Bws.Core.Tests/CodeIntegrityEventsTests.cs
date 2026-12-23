using System.Xml;
using System.Xml.Linq;
using Bws.Core.Tools;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// What Windows writes when a file does not meet Memory integrity, read back.
///
/// <b>Written from the provider's manifest and not from a real event</b>: neither machine this program is
/// tried on holds one. The spelling of the path is a real one, from event 3033 of the same provider.
/// </summary>
public sealed class CodeIntegrityEventsTests
{
    private const string Provider = "Microsoft-Windows-CodeIntegrity";
    private const string Recorded = @"\Device\HarddiskVolume3\Windows\System32\drivers\old.sys";

    [Theory]
    [InlineData(3087, Provider, true)]
    [InlineData(3111, Provider, true)]
    [InlineData(3033, Provider, false)]
    [InlineData(3087, "Some-Other-Provider", false)]
    public void Only_the_two_events_about_Memory_integrity_count(int id, string provider, bool counts)
    {
        var refusal = CodeIntegrityEvents.Refusal(Rendered(id, provider, Recorded));

        Assert.Equal(counts ? new RecordedRefusal(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero), Recorded) : null, refusal);
    }

    [Fact]
    public void An_event_that_names_no_file_is_not_a_refusal_of_anything()
    {
        Assert.Null(CodeIntegrityEvents.Refusal(Rendered(3087, Provider, file: null)));
        Assert.Null(CodeIntegrityEvents.Refusal(Rendered(3087, Provider, file: string.Empty)));
    }

    [Fact]
    public void The_newest_refusal_of_a_file_stands_for_all_of_them()
    {
        var newest = new RecordedRefusal(DateTimeOffset.UnixEpoch.AddDays(2), Recorded);
        var older = new RecordedRefusal(DateTimeOffset.UnixEpoch, Recorded.ToUpperInvariant());
        var other = new RecordedRefusal(DateTimeOffset.UnixEpoch, @"\Device\HarddiskVolume3\other.sys");

        Assert.Equal([newest, other], CodeIntegrityEvents.Newest([newest, null, older, other]));
    }

    [Theory]
    [InlineData(Recorded, @"D:\Windows\System32\drivers\old.sys")]
    [InlineData(@"\device\harddiskvolume12\a.sys", @"D:\a.sys")]
    [InlineData(@"\Device\HarddiskVolume3\a.sys", null)]
    [InlineData(@"\Device\HarddiskVolume1\a.sys", null)]
    [InlineData(@"\Device\HarddiskVolume3\Windows.old\a.sys", null)]
    [InlineData(@"\Device\HarddiskVolume3\", null)]
    [InlineData(@"\Device\HarddiskVolume3", null)]
    [InlineData(@"\Device\Mup\server\share\a.sys", null)]
    [InlineData(@"C:\Windows\a.sys", null)]
    [InlineData("", null)]
    public void A_recorded_path_is_looked_for_on_the_disk_Windows_runs_from(string recorded, string? expected) =>
        Assert.Equal(expected, CodeIntegrityEvents.OnThisDisk(recorded, @"D:\Windows", @"\Device\HarddiskVolume12"));

    /// <summary>
    /// Outside the Windows folder the number decides, so without it such a path leads nowhere. The real disk of the
    /// real Windows has a name in the log's own spelling, which is what makes the comparison above mean something.
    /// </summary>
    [Fact]
    public void A_volume_nobody_could_name_leads_only_into_the_Windows_folder()
    {
        Assert.Null(CodeIntegrityEvents.OnThisDisk(@"\Device\HarddiskVolume12\a.sys", @"D:\Windows", windowsVolume: null));
        Assert.Equal(@"D:\Windows\a.sys", CodeIntegrityEvents.OnThisDisk(@"\Device\HarddiskVolume12\Windows\a.sys", @"D:\Windows", windowsVolume: null));

        Assert.StartsWith(
            @"\Device\HarddiskVolume",
            WindowsMemoryIntegrityFacts.VolumeOf(Environment.GetFolderPath(Environment.SpecialFolder.Windows)),
            StringComparison.OrdinalIgnoreCase);
        Assert.Null(WindowsMemoryIntegrityFacts.VolumeOf(@"\\server\share\Windows"));
    }

    /// <summary>
    /// The name of a file is whatever somebody called it, and an event can be damaged. Either way it comes back
    /// as it was written or is refused as XML, and nothing else - the log is read inside a net that expects
    /// exactly that one refusal.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void Any_name_comes_back_as_written_and_any_damage_is_refused_as_xml()
    {
        RenderedEvents.Value
            .SelectMany(file => Damaged.In(Rendered(3087, Provider, file)).Select(damage => (file, damage)))
            .Searched(
                drawn =>
                {
                    var whole = Rendered(3087, Provider, drawn.file);

                    return CodeIntegrityEvents.Refusal(whole)?.File == (drawn.file.Length == 0 ? null : drawn.file)
                           && Answers(drawn.damage.To(whole, '<'));
                },
                new(5_000) { Print = drawn => $"{drawn.damage} of {drawn.file}" });
    }

    private static bool Answers(string xml)
    {
        try
        {
            if (CodeIntegrityEvents.Refusal(xml) is { } refusal)
            {
                _ = CodeIntegrityEvents.OnThisDisk(refusal.File, @"C:\Windows", @"\Device\HarddiskVolume3");
            }
        }
        catch (XmlException)
        {
            // The one way out the reader of the log plans for.
        }

        return true;
    }

    private static string Rendered(int id, string provider, string? file)
    {
        XNamespace space = RenderedEvents.Space;

        return new XElement(
            space + "Event",
            new XElement(
                space + "System",
                new XElement(space + "Provider", new XAttribute("Name", provider)),
                new XElement(space + "EventID", id),
                new XElement(space + "TimeCreated", new XAttribute("SystemTime", "2026-12-01T10:00:00.0000000Z"))),
            new XElement(
                space + "EventData",
                file is null ? null : new XElement(space + "Data", new XAttribute("Name", "FileNameBuffer"), file)))
            .ToString(SaveOptions.DisableFormatting);
    }
}
