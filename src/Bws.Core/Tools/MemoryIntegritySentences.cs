namespace Bws.Core.Tools;

/// <summary>
/// Which sentences the driver check calls for, for the window and the command line alike. The words are each
/// interface's own (<see cref="Sentence"/>).
///
/// <b>An arm per member</b>, so a member nobody wrote a sentence for refuses rather than borrowing another's.
/// </summary>
public static class MemoryIntegritySentences
{
    /// <summary>Whether Memory integrity is on now, or that Windows did not say.</summary>
    public static Sentence State(Reading<MemoryIntegrityState> state) =>
        state.Outcome != ReadOutcome.Present
            ? new("state.unknown", state.Reason ?? string.Empty, state.ErrorCode)
            : state.Value switch
            {
                MemoryIntegrityState.On => new("state.on"),
                MemoryIntegrityState.AuditOnly => new("state.auditOnly"),
                _ => new("state.off")
            };

    /// <summary>The answer in one sentence, with how many files it is about.</summary>
    public static Sentence Verdict(MemoryIntegrityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var (blocked, recorded) = (report.Count(DriverFinding.WouldBeBlocked), report.Count(DriverFinding.RecordedByWindows));

        return (report.Checked, blocked, recorded) switch
        {
            (0, _, _) => new("verdict.nothing"),
            (_, 0, 0) => new("verdict.none", report.Checked),
            (_, _, 0) => new("verdict.blocked", report.Checked, blocked),
            (_, 0, _) => new("verdict.recorded", report.Checked, recorded),
            _ => new("verdict.both", report.Checked, blocked, recorded)
        };
    }

    /// <summary>What is wrong with a file.</summary>
    public static Sentence Of(DriverFault fault) => fault switch
    {
        DriverFault.SectionsNotAligned => new("fault.sectionsNotAligned"),
        DriverFault.WritableCode => new("fault.writableCode"),
        DriverFault.ImportsInCode => new("fault.importsInCode"),
        _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "No sentence is written for this fault.")
    };

    /// <summary>Why nothing can be said about a file.</summary>
    public static Sentence Unchecked(DriverHeader header)
    {
        ArgumentNullException.ThrowIfNull(header);

        return header.Unchecked switch
        {
            UncheckedReason.CouldNotRead => new("why.couldNotRead", header.Refusal ?? string.Empty, header.ErrorCode),
            UncheckedReason.NotAProgram => new("why.notAProgram"),
            UncheckedReason.OtherProcessor => new("why.otherProcessor"),
            UncheckedReason.NotLookedAt => new("why.notLookedAt"),
            UncheckedReason.NoFileNamed => new("why.noFileNamed"),
            _ => throw new ArgumentOutOfRangeException(nameof(header), header.Unchecked, "No sentence is written for this reason.")
        };
    }
}
