namespace Bws.Architecture.Tests;

/// <summary>
/// A run is red when a thread dies beside a test that passes.
///
/// <para>
/// <b>Nothing in the test says so.</b> An exception on a thread of its own reaches no assertion, so every test is
/// counted as passed, and only the exit code of the run and one line above the count tell the difference. CI reads the
/// exit code (measured 2026-12-25 with xUnit.net 4.0.4 and its adapter 4.0.2: 1 from <c>dotnet test</c>, 2 from the
/// test program itself). That is the runner's doing and not ours, and its version is raised every few weeks, so this
/// plants such a thread and asks for red.
/// </para>
/// <para>
/// <b>What it does not hold:</b> a thread that dies after the last test of the whole project has ended. The run is over
/// by then, and <c>dotnet test</c> answers 0.
/// </para>
/// </summary>
public sealed class DeadThreadGuards
{
    private const string Asked = "BWS_DEAD_THREAD_CANARY";

    [Fact]
    public void A_thread_that_dies_turns_the_run_red()
    {
        // The run below, which is this same test. It passes, and the thread beside it does not.
        if (Environment.GetEnvironmentVariable(Asked) == "1")
        {
            var planted = new Thread(() => throw new InvalidOperationException("Planted by the canary."));

            planted.Start();

            // With a limit, because the runner holds a dying thread for good, so that the process outlives it.
            _ = planted.Join(TimeSpan.FromSeconds(2));

            return;
        }

        var tests = typeof(DeadThreadGuards).Assembly.Location.Replace("'", "''", StringComparison.Ordinal);
        var (code, said) = PwshScript.Start(
            [
                "-NoProfile", "-NonInteractive", "-Command",
                $"$env:{Asked} = '1'; dotnet test '{tests}' --nologo --filter 'FullyQualifiedName~{nameof(A_thread_that_dies_turns_the_run_red)}'; exit $LASTEXITCODE"
            ],
            TimeSpan.FromSeconds(120),
            "the run with a thread that dies");

        // Red for the planted reason, and not because the run could not start.
        Assert.True(
            code != 0 && said.Contains(nameof(InvalidOperationException), StringComparison.Ordinal),
            "A test run with a thread that died in it did not come back red for that reason, so a fault on a thread in " +
            $"any test of this repository would pass unseen. The exit code was {code}, and the run said:{Environment.NewLine}{said}");
    }
}
