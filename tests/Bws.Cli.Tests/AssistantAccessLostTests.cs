using Bws.Core.Assistants;

namespace Bws.Cli.Tests;

/// <summary>
/// The person allows less while something is being worked out. What was worked out under more is not told, and nothing
/// that stays behind is made: no window, no file.
/// </summary>
public sealed class AssistantAccessLostTests : IDisposable
{
    private readonly PretendComputer _computer = new();

    public void Dispose() => _computer.Dispose();

    [Fact]
    public void An_answer_is_kept()
    {
        _computer.WhileReading = Down(AssistantReach.Off);

        var said = _computer.Refused("find_services");

        Assert.Contains("has not allowed", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Spooler", said, StringComparison.Ordinal);
    }

    /// <summary>A refusal can carry names of services, to help with one that was misspelled.</summary>
    [Fact]
    public void A_refusal_is_kept_as_an_answer_is()
    {
        const string misspelled = """{"name":"spool"}""";
        Assert.Contains("Spooler", _computer.Refused("get_service", misspelled), StringComparison.Ordinal);

        _computer.WhileReading = Down(AssistantReach.Off);
        var said = _computer.Refused("get_service", misspelled);

        Assert.Contains("has not allowed", said, StringComparison.Ordinal);
        Assert.DoesNotContain("Spooler", said, StringComparison.Ordinal);
    }

    /// <summary>The status answers whatever is allowed, so what it needs says nothing about what is in it.</summary>
    [Fact]
    public void The_status_does_not_say_what_it_no_longer_may()
    {
        _computer.Window.WhenAsked = Down(AssistantReach.Off);

        var said = _computer.Refused("get_status");

        Assert.Contains("Ask again", said, StringComparison.Ordinal);
        Assert.DoesNotContain(_computer.Folder, said, StringComparison.Ordinal);
        Assert.Equal("off", (string?)_computer.Ask("get_status")["allowed"]);
    }

    [Theory]
    [InlineData(AssistantReach.Change)]
    [InlineData(AssistantReach.Read)]
    [InlineData(AssistantReach.Off)]
    public void A_risky_plan_does_not_come_up_on_the_screen(AssistantReach left)
    {
        const string ask = """{"action":"forceStop","services":["Spooler"]}""";
        _computer.WhileReading = Down(left);

        _computer.Refused("propose_change", ask);
        Assert.Empty(_computer.Window.Shown);

        // With nothing taken back, the same plan does.
        _computer.WhileReading = Down(AssistantReach.Risky);
        _computer.WhileReading();
        _computer.Ask("propose_change", ask);
        Assert.Single(_computer.Window.Shown);
    }

    [Fact]
    public void A_snapshot_is_not_saved()
    {
        _computer.WhileReading = Down(AssistantReach.Read);

        Assert.Contains("this needs change", _computer.Refused("take_snapshot"), StringComparison.Ordinal);
        Assert.False(Directory.Exists(_computer.Folder));
    }

    private Action Down(AssistantReach to) => () => _computer.Access = new AssistantAccessReading(to, null);
}
