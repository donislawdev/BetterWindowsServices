using Bws.Cli.Mcp;
using Bws.Core.Assistants;
using Bws.Core.Planning;

namespace Bws.Cli.Tests;

/// <summary>The commands a person types about assistants, and the way a proposal takes to the window.</summary>
public sealed class McpCommandTests
{
    [Fact]
    public void What_is_allowed_is_said_in_other_words_for_every_step()
    {
        var said = Enum.GetValues<AssistantReach>()
            .Select(reach => McpCommand.Status(new AssistantAccessReading(reach, null)))
            .ToArray();

        Assert.Equal(said.Length, said.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("bws mcp allow read", said[(int)AssistantReach.Off], StringComparison.Ordinal);
        Assert.Contains("It is damaged.", McpCommand.Status(new AssistantAccessReading(AssistantReach.Off, "It is damaged.")), StringComparison.Ordinal);
    }

    [Fact]
    public void Connecting_an_app_shows_where_and_what_to_add() => Assert.All(
        AssistantApps.All,
        app =>
        {
            var said = McpCommand.Connection(app, @"C:\x\bws.exe");

            Assert.EndsWith(AssistantApps.Snippet(app, @"C:\x\bws.exe"), said, StringComparison.Ordinal);
            Assert.True(said.IndexOf(Environment.NewLine, StringComparison.Ordinal) > 20, said);
        });

    [Theory]
    [InlineData("mcp", "allow")]
    [InlineData("mcp", "allow", "everything")]
    [InlineData("mcp", "allow", "off")]
    [InlineData("mcp", "config", "notepad")]
    public void A_step_or_an_app_nobody_knows_is_refused_and_changes_nothing(params string[] typed) =>
        Assert.Equal(ExitCode.Usage, Refusals.Answer(CommandLine.Read(typed)));

    [Theory]
    [InlineData("mcp", "allow", "read")]
    [InlineData("mcp", "allow", "RISKY")]
    [InlineData("mcp", "config")]
    [InlineData("mcp", "config", "Claude-Code")]
    [InlineData("mcp", "deny")]
    [InlineData("mcp", "status")]
    [InlineData("mcp")]
    public void The_commands_as_they_are_described_are_taken(params string[] typed) =>
        Assert.Null(Refusals.Answer(CommandLine.Read(typed)));

    [Fact]
    public void An_account_without_a_profile_folder_is_told_and_nothing_is_written() =>
        Assert.Equal(ExitCode.Runtime, McpCommand.Allow(string.Empty, AssistantReach.Read));

    /// <summary>
    /// One plan at a time, and closing one is not answered by the next. The mutex is the one a window holds while a
    /// proposed plan is open in it.
    /// </summary>
    [Fact]
    public void No_second_window_is_opened_while_a_proposed_plan_waits()
    {
        var name = Name();
        var window = new AssistantWindow(name);
        Assert.False(window.Waits);

        using (new Mutex(false, name))
        {
            Assert.True(window.Waits);
            Assert.Equal(WindowOutcome.AnotherWaits, window.Show(Stopping("Fax"), TestContext.Current.CancellationToken).Outcome);
        }

        Assert.False(window.Waits);
        Assert.Equal(WindowOutcome.TooSoon, window.Show(Stopping("Fax"), TestContext.Current.CancellationToken).Outcome);
    }

    /// <summary>These tests lie in a folder without the window, so nothing can come up.</summary>
    [Fact]
    public void Without_the_window_beside_it_nothing_is_started()
    {
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, "BetterWindowsServices.exe")));

        var window = new AssistantWindow(Name());

        Assert.Contains(
            window.Show(Stopping("Fax"), TestContext.Current.CancellationToken).Outcome,
            new[] { WindowOutcome.NoWindow, WindowOutcome.NoScreen });
        Assert.Equal(
            WindowOutcome.TooLong,
            window.Show(
                Stopping([.. Enumerable.Range(0, AssistantProposal.MostServices).Select(number => new string('n', 200) + number)]),
                TestContext.Current.CancellationToken).Outcome);
    }

    /// <summary>A mutex nobody else holds, neither the tests of the window beside these nor a window that is open.</summary>
    private static string Name() => @"Local\Bws.Cli.Tests." + Guid.NewGuid();

    private static AssistantProposal Stopping(params string[] services) => AssistantProposal.Of(new BulkAction(ActionKind.Stop, services));
}
