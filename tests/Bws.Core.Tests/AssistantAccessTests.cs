using Bws.Core.Assistants;
using CsCheck;

namespace Bws.Core.Tests;

/// <summary>
/// The file that says how far an assistant may go. Every way it can be damaged has one answer: not at all.
/// </summary>
public sealed class AssistantAccessTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bws-access-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(AssistantReach.Off)]
    [InlineData(AssistantReach.Read)]
    [InlineData(AssistantReach.Change)]
    [InlineData(AssistantReach.Risky)]
    public void What_was_chosen_is_what_is_read(AssistantReach reach)
    {
        AssistantAccess.Write(_folder, AssistantReach.Risky);
        AssistantAccess.Write(_folder, reach);

        Assert.Equal(new AssistantAccessReading(reach, null), AssistantAccess.Read(_folder));
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void Nobody_chose_yet_so_nothing_is_allowed_and_nothing_is_wrong()
    {
        Assert.Equal(new AssistantAccessReading(AssistantReach.Off, null), AssistantAccess.Read(_folder));
        Assert.Equal(new AssistantAccessReading(AssistantReach.Off, null), AssistantAccess.Read(string.Empty));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("risky")]
    [InlineData("""{"schemaVersion":1}""")]
    [InlineData("""{"schemaVersion":1,"allow":true}""")]
    [InlineData("""{"schemaVersion":1,"allow":3}""")]
    [InlineData("""{"schemaVersion":1,"allow":"everything"}""")]
    [InlineData("""{"schemaVersion":1,"allow":"risky","allow":"risky"}""")]
    [InlineData("""{"schemaVersion":1,"allow":"risky"} more""")]
    [InlineData("""{"schemaVersion":2,"allow":"risky"}""")]
    [InlineData("""{"schemaVersion":"1","allow":"risky"}""")]
    [InlineData("""{"allow":"risky"}""")]
    public void A_file_that_does_not_say_it_plainly_allows_nothing_and_says_why(string text)
    {
        var read = AssistantAccess.Understood(text);

        Assert.Equal(AssistantReach.Off, read.Reach);
        Assert.False(string.IsNullOrWhiteSpace(read.Fault));
    }

    private const string Reading = """{"schemaVersion":1,"allow":"read"}""";

    /// <summary>
    /// A damaged file either still says what it said or allows nothing, with a sentence about it. It never comes to
    /// allow more, and it never fails: the server asks it at every request.
    /// </summary>
    [Fact]
    [Trait("search", "weekly")]
    public void A_damaged_file_never_allows_more_than_it_said() =>
        Gen.OneOf(Damaged.In(Reading).Select(damage => damage.To(Reading, '"')), Damaged.Swapped(Reading)).Searched(
            text => AssistantAccess.Understood(text) is { } read
                && (read == new AssistantAccessReading(AssistantReach.Read, null)
                    || (read.Reach == AssistantReach.Off && Damaged.IsASentence(read.Fault))),
            new(3_000) { Print = text => text });

    [Fact]
    public void Bytes_that_are_not_text_and_a_file_too_large_allow_nothing()
    {
        Directory.CreateDirectory(_folder);
        var path = AssistantAccess.PathIn(_folder);

        File.WriteAllBytes(path, [0xFF, 0xFE, 0x00]);
        Assert.Equal(AssistantReach.Off, AssistantAccess.Read(_folder).Reach);

        File.WriteAllText(path, """{"schemaVersion":1,"allow":"risky"}""" + new string(' ', (int)PreferencesDocument.Biggest));
        var read = AssistantAccess.Read(_folder);
        Assert.Equal(AssistantReach.Off, read.Reach);
        Assert.NotNull(read.Fault);
    }

    /// <summary>A folder in the place of the file is not a person who has not chosen yet.</summary>
    [Fact]
    public void A_folder_of_that_name_allows_nothing_and_is_said()
    {
        Directory.CreateDirectory(AssistantAccess.PathIn(_folder));

        var read = AssistantAccess.Read(_folder);

        Assert.Equal(AssistantReach.Off, read.Reach);
        Assert.False(string.IsNullOrWhiteSpace(read.Fault));
    }

    [Fact]
    public void Every_step_has_a_word_and_the_word_leads_back_to_it()
    {
        Assert.All(Enum.GetValues<AssistantReach>(), reach =>
            Assert.Equal(reach, AssistantReachWords.Named(AssistantReachWords.Of(reach).ToUpperInvariant())));
        Assert.Equal(["read", "change", "risky"], AssistantReachWords.Allowable);
        Assert.Null(AssistantReachWords.Named("everything"));
    }
}
