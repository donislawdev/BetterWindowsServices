using System.Reflection;

namespace Bws.Cli.Tests;

/// <summary>
/// Every switch this tool accepts changes what was read from the line.
///
/// <b>The hole this closes was opened by a good change.</b> The reader takes every switch it finds in
/// <c>OptionSurface.Surface</c>, so a switch added there and asked about by nothing would be accepted, would do
/// nothing, and would say nothing - a runbook line that looks right and is not. Until 2026-12-22 such a switch came
/// out as unknown, because each one had a line of its own in the reader.
/// </summary>
public sealed class SwitchReadingTests
{
    /// <summary>What says that a line is wrong, rather than what it asked for.</summary>
    private static readonly string[] Complaints =
    [
        nameof(CommandLine.BadVerb), nameof(CommandLine.BadSubcommand), nameof(CommandLine.BadTimeout),
        nameof(CommandLine.Rejected), nameof(CommandLine.Extra), nameof(CommandLine.Incomplete),
        nameof(CommandLine.Repeated), nameof(CommandLine.Misplaced), nameof(CommandLine.NothingWrong)
    ];

    [Fact]
    public void Every_switch_of_the_table_changes_what_was_asked()
    {
        var idle = OptionSurface.Surface.Select(entry => entry.Option).Where(option => !Changes(option)).ToArray();

        Assert.True(idle.Length == 0, "Accepted, and nothing asks about them: " + string.Join(", ", idle));
    }

    [Fact]
    public void A_switch_nothing_asks_about_is_one_the_check_above_would_name()
    {
        // The canary: a comparison that saw a difference everywhere would pass every switch there is.
        Assert.False(Changes("--nobody-asks-about-this"));
    }

    [Fact]
    public void Every_command_has_a_row_and_a_phrase_for_the_words_it_takes()
    {
        foreach (var kind in Enum.GetValues<CommandKind>().Where(kind => kind != CommandKind.None))
        {
            var key = Verbs.TakesWhat(kind);

            Assert.NotEqual(key, Texts.Of(key));
            Assert.Contains(Verbs.Spelling(kind).Split(' ')[0], Verbs.Words);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => Verbs.Spelling(CommandKind.None));
    }

    /// <summary>Given alone, and with a value when alone it is incomplete.</summary>
    private static bool Changes(string option)
    {
        var read = CommandLine.Read([option]);
        var whole = read.Incomplete.Contains(option) ? CommandLine.Read([option + "=5"]) : read;

        return !Facts(CommandLine.Read(["--"])).SequenceEqual(Facts(whole));
    }

    private static IEnumerable<string> Facts(CommandLine read) => typeof(CommandLine)
        .GetProperties(BindingFlags.Instance | BindingFlags.NonPublic)
        .Where(property => !Complaints.Contains(property.Name) && property.Name is not ("EqualityContract" or nameof(CommandLine.Action)))
        .Select(property => $"{property.Name} = {property.GetValue(read)}");
}
