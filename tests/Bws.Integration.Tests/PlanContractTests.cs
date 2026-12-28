using System.Text.Json;

namespace Bws.Integration.Tests;

/// <summary>
/// The write commands, against the real manager, on the machine this session runs on.
///
/// Every case here is chosen so that nothing can be stopped or started by running it, which
/// is not a matter of care but of arithmetic. The refusal cases end before the manager is
/// asked for anything at all. The one case that does carry a plan out picks an entry that is
/// both stopped and disabled, so there is no state for the run to change and no way for the
/// entry to acquire one between choosing it and running it. Everything that could actually
/// move a service belongs on a throwaway machine, and the plan for that is in the slice.
/// </summary>
public sealed class PlanContractTests
{
    /// <summary>
    /// Whether an entry will take a stop, against a second implementation of the same question.
    ///
    /// <b>The only place the accepted-controls bit is checked against anything but ourselves.</b>
    /// It is read from a field of the enumeration buffer and turned into a warning, and every unit
    /// test of that path hands the field in - so all of them would stay green if the mask were
    /// tested against the wrong bit. This asks Windows twice, through two different pieces of code
    /// reading the same structure.
    ///
    /// <b>sc.exe is NOT the authority here, and that is measured rather than assumed.</b> Its
    /// query output on this machine prints the state and no list of accepted controls at all -
    /// for a stoppable entry and an unstoppable one alike - so it cannot tell the two apart.
    /// ServiceController, which is what Get-Service hands back, exposes the same bit as CanStop.
    ///
    /// <b>Both directions, because one of them is the assertion that could pass by accident.</b> A
    /// mask stuck at false would name every entry on the machine, and only the second half catches
    /// that. Read-only throughout: a plan that is only shown asks the manager for nothing.
    /// </summary>
    [Fact]
    public void Whether_an_entry_takes_a_stop_is_what_the_system_says_it_is()
    {
        var refuses = OneRunningService(takesAStop: false);
        var takes = OneRunningService(takesAStop: true);

        Assert.Contains(PlanWarnings(refuses), kind => kind == "DoesNotAcceptStop");
        Assert.DoesNotContain(PlanWarnings(takes), kind => kind == "DoesNotAcceptStop");
    }

    private static string OneRunningService(bool takesAStop)
    {
        var name = CommandLineTool.PowerShell(
            "(Get-Service | Where-Object { $_.Status -eq 'Running' -and $_.CanStop -eq $"
            + (takesAStop ? "true" : "false")
            + " } | Select-Object -First 1).Name");

        // A machine with none of one kind would leave this test asserting about nothing, which is
        // the one way a green run means least. Every Windows has both, so an empty answer here is
        // a broken question rather than an unusual machine.
        Assert.False(
            string.IsNullOrWhiteSpace(name),
            $"No running service on this machine reports CanStop = {takesAStop}, so there is "
            + "nothing to compare against. That is a question that failed rather than an answer.");

        return name;
    }

    private static IEnumerable<string> PlanWarnings(string serviceName)
    {
        var run = CommandLineTool.Run("stop", serviceName, "--dry-run", "--json");

        Assert.Equal(0, run.ExitCode);

        return JsonDocument.Parse(run.StandardOutput).RootElement
            .GetProperty("warnings")
            .EnumerateArray()
            .Select(warning => warning.GetProperty("kind").GetString()!)
            .ToList();
    }

    [Fact]
    public void A_plan_that_was_only_shown_says_so_in_the_document()
    {
        // The field a change process reads to know whether a machine was touched. Absent
        // results could be read as "ran and did nothing", so the answer is said outright.
        var run = CommandLineTool.Run("stop", "Spooler", "--dry-run", "--json");
        var plan = JsonDocument.Parse(run.StandardOutput).RootElement;

        Assert.Equal(0, run.ExitCode);
        Assert.True(plan.GetProperty("dryRun").GetBoolean());
        Assert.Equal(JsonValueKind.Null, plan.GetProperty("results").ValueKind);
        Assert.Equal(JsonValueKind.Null, plan.GetProperty("completed").ValueKind);
        Assert.True(plan.GetProperty("steps").GetArrayLength() > 0);
    }

    [Fact]
    public void A_name_nobody_has_is_refused_without_the_word_dry_run()
    {
        // The refusal has to hold for the real command, not only for the preview. This is
        // the case that would quietly start being a stop if the check moved.
        var run = CommandLineTool.Run("stop", "NoSuchServiceAnywhere");

        Assert.Equal(2, run.ExitCode);
        Assert.Equal(string.Empty, run.StandardOutput.Trim());
        Assert.False(string.IsNullOrWhiteSpace(run.StandardError));
    }

    /// <summary>
    /// The two refusals that come after the reading still say what the reading has to admit -
    /// stability report C-3, 2026-10-05. Both returned before the admissions, so a session without
    /// administrator rights heard "there is no entry called X" without hearing that the manager shows
    /// it fewer entries. --timing is asked for because it travels the same path as that sentence and
    /// prints on every machine, elevated or not - so this holds on a developer's elevated session too.
    /// </summary>
    [Theory]
    [InlineData("show", "NoSuchServiceAnywhere", "--timing")]
    [InlineData("stop", "NoSuchServiceAnywhere", "--dry-run", "--timing")]
    public void A_refusal_after_the_reading_still_says_what_the_reading_has_to_admit(params string[] line)
    {
        var run = CommandLineTool.Run(line);

        Assert.Equal(2, run.ExitCode);
        Assert.Equal(string.Empty, run.StandardOutput.Trim());
        Assert.Contains("Read ", run.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void A_driver_is_refused_without_the_word_dry_run()
    {
        var driver = CommandLineTool.Listing()
            .First(entry => CommandLineTool.Text(entry, "entryType") is "KernelDriver" or "FileSystemDriver");

        var run = CommandLineTool.Run("stop", CommandLineTool.Text(driver, "serviceName"));

        Assert.Equal(2, run.ExitCode);
        Assert.Equal(string.Empty, run.StandardOutput.Trim());
    }

    [Theory]
    [InlineData("list", "--dry-run")]
    [InlineData("list", "--dependents")]
    [InlineData("list", "--timeout", "30")]
    [InlineData("stop", "Spooler", "--query", "status:running")]

    // Starting is not the mirror of stopping. The manager brings up whatever the entry
    // needs by itself and nothing that depends on it has to move, so the plan ignores this
    // word - and a word the plan ignores must not be one the command line takes.
    [InlineData("start", "Spooler", "--dependents")]
    public void An_option_that_does_not_belong_to_the_verb_is_refused_rather_than_ignored(params string[] line)
    {
        // The whole point of the change: none of these used to be an error. They were taken,
        // dropped, and the command carried on doing something other than what the line said.
        // A runbook is read more often than it is run, and a switch that does nothing reads
        // exactly like one that works.
        var run = CommandLineTool.Run(line);

        Assert.Equal(2, run.ExitCode);
        Assert.Equal(string.Empty, run.StandardOutput.Trim());

        // And the message says where the option does work, because "not here" alone leaves
        // somebody guessing at the surface.
        Assert.Contains("It works with:", run.StandardError, StringComparison.Ordinal);
    }

    /// <summary>
    /// Setting a startup type waits for nothing unless it stops the service too, so the seconds alone are refused with
    /// a sentence naming what they go with - and beside the stop the same line is a plan.
    /// </summary>
    [Fact]
    public void Seconds_on_a_startup_type_go_only_with_the_stop_and_the_refusal_says_so()
    {
        var alone = CommandLineTool.Run("start-type", "Spooler", "disabled", "--timeout", "90", "--dry-run");

        Assert.Equal(2, alone.ExitCode);
        Assert.Equal(string.Empty, alone.StandardOutput.Trim());
        Assert.Contains("--stop", alone.StandardError, StringComparison.Ordinal);

        Assert.Equal(0, CommandLineTool.Run("start-type", "Spooler", "disabled", "--stop", "--timeout", "90", "--dry-run").ExitCode);
    }

    [Fact]
    public void The_diagnostic_switch_applies_to_every_command_because_every_command_reads()
    {
        // The same silence seen from the other side: --timing used to be accepted on a write
        // command and honoured only when listing. Now it applies, and reports the half E4a
        // asks for - the reading, which is the part that belongs to us.
        var run = CommandLineTool.Run("stop", "Spooler", "--dry-run", "--timing");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("Read ", run.StandardError, StringComparison.Ordinal);

        // Not the filtering line, which would be a measurement of something that never ran.
        Assert.DoesNotContain("filtered in", run.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void A_timeout_that_is_not_a_number_of_seconds_is_a_mistake_rather_than_a_default()
    {
        var run = CommandLineTool.Run("stop", "Spooler", "--dry-run", "--timeout", "30s");

        Assert.Equal(2, run.ExitCode);
        Assert.Equal(string.Empty, run.StandardOutput.Trim());
    }

    [Fact]
    public void Carrying_out_a_plan_with_nothing_left_to_do_reports_it_as_done()
    {
        // The whole path end to end - plan, run, outcome per step, exit code - on an entry
        // where the run has nothing to do. Disabled and stopped, confirmed with sc.exe
        // immediately before and after, so the run cannot change anything and neither can
        // anybody else in the meantime.
        var target = DisabledAndStopped();

        var run = CommandLineTool.Run("stop", target, "--json");
        var document = JsonDocument.Parse(run.StandardOutput).RootElement;
        var result = document.GetProperty("results").EnumerateArray().Single();

        Assert.Equal(0, run.ExitCode);
        Assert.False(document.GetProperty("dryRun").GetBoolean());
        Assert.True(document.GetProperty("completed").GetBoolean());
        Assert.False(document.GetProperty("cancelled").GetBoolean());

        Assert.Equal("Skipped", result.GetProperty("outcome").GetString());
        Assert.Equal("AlreadyThere", result.GetProperty("skippedBecause").GetString());
        Assert.Equal("Stopped", result.GetProperty("status").GetString());

        // And the machine agrees, according to something that is not us.
        Assert.Contains(
            "STOPPED", CommandLineTool.ServiceControl("query", target).StandardOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void The_line_a_person_reads_is_the_plan_line_with_what_came_of_it_alongside()
    {
        // Written down as an exact prediction rather than as a shape, because the value of
        // this rendering is that somebody who read the preview recognises it. A search for
        // some substring would pass on a line the preview never had.
        var target = DisabledAndStopped();
        var run = CommandLineTool.Run("stop", target);

        Assert.Equal(0, run.ExitCode);
        Assert.Contains($"Plan: stop {target}  (1 step)", run.StandardOutput, StringComparison.Ordinal);
        Assert.Contains(
            $"  1. stop  {target}   (asked for)   already there, nothing to do",
            run.StandardOutput,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// An entry that is stopped and cannot start, taken from this machine rather than named
    /// in advance. A name written into a test is a name that is running on somebody else's
    /// machine, and the point of choosing here is that there is nothing to break.
    /// </summary>
    private static string DisabledAndStopped()
    {
        foreach (var entry in CommandLineTool.Listing("--query", "status:stopped start:disabled !type:driver"))
        {
            var name = CommandLineTool.Text(entry, "serviceName");

            // sc.exe is the authority, not our own listing. Checking with the tool under
            // test whether the tool under test is safe to run would prove nothing.
            var stopped = CommandLineTool.ServiceControl("query", name).StandardOutput.Contains("STOPPED", StringComparison.Ordinal);
            var disabled = CommandLineTool.ServiceControl("qc", name).StandardOutput.Contains("DISABLED", StringComparison.Ordinal);

            if (stopped && disabled)
            {
                return name;
            }
        }

        throw new InvalidOperationException(
            "No disabled and stopped entry on this machine, so the one safe way to carry a " +
            "plan out here is not available. Run this on a machine that has one.");
    }
}
