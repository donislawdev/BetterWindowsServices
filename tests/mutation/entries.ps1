# The mutation registry: the guards that are proved by breaking what they watch. Each entry names a
# behaviour, the edit that breaks it and the test that is supposed to notice.
#
# MOST GUARDS HAVE NO ENTRY HERE, AND THAT IS THE RULE. What shows that a test can fail is a canary
# inside the test itself: it runs its check on a planted fault and demands that it fails, on every
# run, at no cost. An entry is an anchor in the code that somebody has to move with every change to
# that code, so it is kept for a guard whose silence would let a person
#
#   - have something done to their machine that the plan did not show
#   - lose a file, or be left with a damaged one
#   - be told something untrue about their system, or not be told that something was not read
#   - have a secret kept, a right widened or a connection opened
#   - download a release that is not what it says it is
#
# The engine, src/Bws.Core, answers for most of those and is held here nearly whole. What a window
# looks like, how the keyboard moves, how a sentence is worded, what is suggested while somebody types,
# the website and the measures of the code are held by their own tests and have no entry. The list was
# cut by that rule on 2026-12-21, from 1525 entries to 692 - no test was removed with them, and what
# left is in the history of this file.
#
# DATA ONLY. tests/mutation/mutate.ps1 runs it - on GitHub through .github/workflows/mutation.yml,
# once a week and whenever somebody starts it, in sixteen parts, and on a developer machine by hand.
# This file returns the list and nothing else: every object it writes to the pipeline is taken as an
# entry.
#
# When writing a new entry, prefer flipping a condition to "cond && false" over replacing it
# with "false" - the second orphans variables and gives you BROKEN instead of a result.
#
# THREE WAYS AN ENTRY IS WRONG, COUNTED ON 2026-08-03 WHEN TWELVE OF THEM WERE WRONG IN ONE
# SESSION. The owner said so out loud, and the three causes have different fixes.
#
#   STALE, six times.  The entry anchored in code that the author then MOVED. The size ratchet
#                      forces splits, a split carries methods into a new file, and the entry
#                      still names the old one. GREP THIS FILE FOR EVERY FILE YOU SPLIT, before
#                      running anything - it takes seconds and this run takes minutes.
#
#   MISSED, three.     The mutation did not remove the behaviour, most often because the
#                      behaviour had TWO gates and taking one away changed nothing. Ask the
#                      question before writing the entry: does this one edit really remove it,
#                      or does something else still hold it? If something does, the entry is not
#                      the problem - the code has one rule in two places.
#
#   BROKEN, twice.     The mutation did not compile. Once because weakening `if (x is null)`
#                      left the compiler unable to prove the next line safe, once because it
#                      named a parameter that had been removed. Mutate a VERDICT or a VALUE, not
#                      a condition that is proving something to the compiler.
#
# EIGHT MORE WAYS, COUNTED BETWEEN 2026-08-11 AND 2026-09-07. They lived in the assistant's
# memory outside the repository until 2026-09-21, where the sessions that needed them mostly did
# not look - cause 5 was repeated on 2026-09-06 with the note already written. They are here
# now because this is the file a session opens before writing an entry.
#
#   4. MISSED because the guard asked for a VALUE and the mutation broke the NOTIFICATION
#      (2026-08-11). A computed property answers correctly on every read whether or not anyone
#      was told it changed, so breaking the loop that raises PropertyChanged leaves the test
#      green - rightly. For a COMPUTED property ask which is the test: the value, or the
#      notification. If the value will always be right, the test has to be the notification.
#      The runner says "fix the SENTENCE or the guard, never the mutation", and it is right.
#
#   5. MISSED because the mutation DID NOT COMPILE and the runner could not tell that apart
#      from a guard that caught nothing (2026-08-13, and AGAIN 2026-09-06 with this note in
#      hand). `if (false)` makes the code below it unreachable, unreachable code is a warning,
#      and warnings are errors in this tree - so the mutation never went in and the verdict read
#      MISSED, which reads exactly like a guard that does not work. Worse than BROKEN, because
#      BROKEN at least says something went wrong. NEVER zero a condition with a constant. Invert
#      the comparison (`==` to `!=`), or mutate the VALUE the condition asks about - an enum
#      member to a sibling member compiles, is false in the case the test sets up, and leaves
#      nothing unreachable.
#
#   6. THE ENTRY SURVIVED A REVERSAL OF THE BEHAVIOUR AND WENT ON PROVING THE OPPOSITE OF THE
#      PRODUCT - IN GREEN (2026-08-25). An entry proving "no command is offered for an ask the
#      command line cannot make" broke the product by ADDING a fourth kind to the list of things
#      with a verb. When the command line grew that verb, the entry still compiled, still had a
#      live anchor, still came back caught - and proved the opposite rule to the one the product
#      now holds. stale-check.ps1 cannot see it: the anchor exists. When you close an ABSENCE,
#      search this file for that absence by name - an entry proving something is NOT there has
#      to be reversed in the same change that makes it be there. Swapping From and To and
#      renaming the test was all it took.
#
#   7. MISSED because the entry pointed at a guard STANDING ON A CLOCK, so it stopped firing
#      exactly when the suite was busiest (2026-08-26, backlog 238). A parallelism entry came
#      back MISSED in the full run and caught alone. Measured: the same mutation on a QUIET
#      machine passed silently one time in five, so load was the symptom, not the cause. The
#      cause was the shape of the measurement - every pair timed the slow variant first, then
#      the fast one, always in that order, so warm-up went to the fast one's account. Two-part
#      cure: interleave the order AND point the entry at a guard with no clock. The clock test
#      keeps its job and DELIBERATELY has no entry here - an entry that can come back MISSED
#      through nobody's fault is worse than no entry. What NOT to do: loosen the threshold. A
#      threshold chosen to pass under load will not catch a regression on a quiet machine, which
#      turns the guard into decoration in both directions at once.
#
#   8. A SEAM IN A FILE ORPHANS ENTRIES, SEVERAL TIMES IN ONE SESSION - cause 1 counted again
#      (2026-08-26). Four seams in one day, all forced by the size ratchet striking five times,
#      orphaned seven entries. stale-check.ps1 caught every one before anything ran, and that is
#      its whole worth: seconds where the full run costs twenty minutes. Run it AFTER EVERY SEAM,
#      not at the end of the packet - and remember that right after a mutation run its test
#      count is wrong, because the binaries are mid-restore (it once said 1033 against 1079).
#
#   9. MISSED because the test SPECIMEN FAILED IN BOTH DIRECTIONS - the default way a guard for
#      "we REFUSE this" proves nothing (2026-08-26). The guard was to show that a file with bytes
#      outside UTF-8 is refused rather than silently guessed. The specimen was five bytes of
#      nonsense - and the substituting decoder ALSO turns those into something that does not
#      parse, so both sides gave the same answer. General cure for every guard of a refusal: the
#      specimen must be something the version WITHOUT the guard ACCEPTS. Here, a real settings
#      file plus one key nobody reads with one bad byte inside: after silent substitution it
#      reads fine, with the refusing decoder it does not. Ask before writing the specimen: what
#      will the code this guard watches do with it when the guard is gone?
#
#  10. BROKEN because a `when (false)` filter is a CONSTANT and warnings are errors here -
#      cause 5 in new clothes (2026-08-26). To disarm `catch (JsonException)` the entry added
#      `when (false)`; the compiler sees a constant and the build refuses. `when (template is
#      null)` on a NON-NULLABLE parameter is the same thing. The filter has to be NEVER TRUE, not
#      CONSTANT: `when (source is null)` where null was excluded five lines up, or `when
#      (values.Length < 0)` on an array - neither folds, neither fires.
#
#  11. MISSED NOT FROM THE ENTRY BUT FROM THIS TOOL - the first cause on this list outside the
#      entry (2026-09-07, backlog 327). Two new entries came back MISSED while the same mutation
#      applied by hand reddened the named test at once. The run covers the WHOLE solution and the
#      test class name existed in TWO suites - on purpose, both surfaces have PlanSentenceGuards
#      asking the same questions. The suite the mutation did not touch printed zero failures
#      next to the one that went red, and the verdict read that FIRST. Why this is the worst
#      verdict this script can get wrong: MISSED says "the guard does not check what it claims",
#      so the next session deletes or rewrites a guard that worked. Fixed here - the xUnit
#      failure marker is asked first, because the filter names one test, so any such hit in the
#      output is that test - and both entries name the test with its namespace. The general cure
#      that stays regardless: having seen MISSED, apply the mutation by hand and run the named
#      test BEFORE touching the guard. One build, and it separates a guard fault from a tool
#      fault.
#
# BEFORE A FULL RUN, three things dry: grep this file for every file you touched, ask the
# two-gates question for every new entry, and compile the mutation in your head. Run the whole
# registry once per closed packet, not after every entry - `-Touched` in between.

# Each entry names one behaviour, the edit that breaks it, and the test that is supposed to
# notice. The test name is the whole point: "some test went red" is not the claim being
# made - the claim is that THIS guard covers THIS behaviour.
$mutations = @(
    # RELEASE-001 of the pre-release audit, 2026-09-09. The list of seven names, the warning kind
    # and the sentence all existed since 2026-09-06 and only ForcedStop asked - so `stop PlugPlay`
    # said nothing about it. THESE TWO WERE VERIFIED BY HAND BEFORE BEING WRITTEN DOWN: breaking
    # the call reddened four of the eight guards in CriticalEntryGuards, and the four that stayed
    # green are the ones asserting an ABSENCE plus the forcing path, which that break does not
    # touch. So the registry is recording a check that was watched failing, not one assumed to.
    @{
        Name = 'critical entry: an ordinary stop names the ones the machine needs'
        File = 'src\Bws.Core\Planning\CriticalEntries.cs'
        #
        # RE-ANCHORED 2026-09-24: the condition became PlanBuilder.StopsPolitely when a startup
        # setting of disabled learned to carry a stop. The swap it makes is unchanged. Again on
        # 2026-10-27, when StopsPolitely lost the entry it no longer asks about (logic report R03).
        From = 'if (PlanBuilder.StopsPolitely(action))
        {
            var stopping = Named([.. cascade, target]);'
        To = 'if (PlanBuilder.StopsPolitely(action))
        {
            var stopping = Named([]);'
        Test = 'CriticalEntryGuards.A_stop_names_the_entry_the_machine_does_not_work_without'
    },
    @{
        # ASKED OF THE CASUALTY LIST RATHER THAN THE TARGET, which is the half a person never
        # types. This mutation leaves the target answered and drops the cascade, so a plan for an
        # entry somebody named still warns and one that drags a critical entry in silently does
        # not - the exact shape the warning exists for.
        Name = 'critical entry: a cascade is asked as well as the entry somebody named'
        File = 'src\Bws.Core\Planning\CriticalEntries.cs'
        From = 'var stopping = Named([.. cascade, target]);'
        To = 'var stopping = Named([target]);'
        Test = 'CriticalEntryGuards.A_critical_entry_arriving_in_the_cascade_is_named_as_well'
    },
    @{
        # The deferred half, owner's decision of 2026-09-09. Its own kind because the harm lands at
        # the next boot rather than now, and this mutation is what would happen if somebody decided
        # the distinction was not worth two enum values.
        Name = 'critical entry: disabling one is said in its own words'
        File = 'src\Bws.Core\Planning\CriticalEntries.cs'
        From = 'PlanWarningKind.CriticalStartType, target.ServiceName, disabling));'
        To = 'PlanWarningKind.CriticalService, target.ServiceName, disabling));'
        Test = 'CriticalEntryGuards.Disabling_one_is_its_own_sentence_rather_than_the_stop_one'
    },
    @{
        # The window half of RELEASE-001, and it is a decision rather than a mechanism: the box
        # appeared on an ordinary stop by itself the moment the core raised the warning there,
        # because NeedsTyping reads warnings rather than action kinds. Owner's decision of
        # 2026-09-09 was to keep it. This entry is what would notice somebody deciding otherwise.
        Name = 'critical entry: the window asks for the name on an ordinary stop too'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        # Anchored on Heavy since 2026-09-16, the day NeedsTyping and the footer's danger line
        # started reading one list of kinds instead of two copies of it.
        From = 'warning.Kind is PlanWarningKind.TerminationTakesWithIt
            or PlanWarningKind.CriticalService
            or PlanWarningKind.CriticalStartType;'
        To = 'warning.Kind is PlanWarningKind.TerminationTakesWithIt;'
        Test = 'CriticalEntryWindowGuards.An_ordinary_stop_of_a_critical_entry_asks_for_the_name_as_well'
    },
    @{
        # RELEASE-003. PublishSingleFile produced six files from the day the window existed, and
        # every build was green throughout - nothing in the suite had ever looked at what a publish
        # writes. The guard reads the declaration rather than the output, so this mutation is the
        # shape the loss would really take: somebody deleting a property they did not recognise.
        Name = 'portable executable: the window bundles the native halves of WPF'
        File = 'src\Bws.Gui\Bws.Gui.csproj'
        From = '<IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>'
        To = '<IncludeNativeLibrariesForSelfExtract>false</IncludeNativeLibrariesForSelfExtract>'
        Test = 'PortableExecutableGuards.The_window_publishes_as_one_file_including_the_native_halves_of_wpf'
    },
    @{
        # RELEASE-008, and the one that would matter on a real machine: a box somebody types ninety
        # into, and a run that waits sixty. Everything else about this control could be right and
        # this one line makes the whole of it a lie.
        Name = 'waiting: what was typed into the box is what the run is given'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = 'TimeSpan.FromSeconds(_model.Planned.Waiting),'
        # The default moved to the core on 2026-09-15 - this said Carrying.Ceiling, which no
        # longer exists, and stale-check does not see a To that does not compile.
        To = 'StepCeiling.Default,'
        Test = 'WaitingGuards.What_was_typed_into_the_box_is_what_the_run_is_given'
    },
    # RELEASE-007 of the same audit. The window has said this since it learned to plan and the
    # terminal never did - an entry the manager did not hand over leaves nothing to count, so this
    # is the only admission that cannot be worked out from the reading afterwards.
    @{
        Name = 'elevation: a run without administrator rights says so'
        File = 'src\Bws.Cli\Execution.cs'
        From = '!elevated && kind != CommandKind.SnapshotCreate;'
        To = 'false && kind != CommandKind.SnapshotCreate;'
        Test = 'ElevationNoticeGuards.An_unelevated_run_says_so_on_every_command_but_the_one_that_says_it_better'
    },
    # RELEASE-010 of the same audit. Two entries because the change has two halves that fail
    # independently: dropping the serialiser's vocabulary, and keeping the position it carried.
    # A repair that did only the first would read cleanly and send nobody to the right line.
    @{
        Name = 'unreadable snapshot: the serialiser vocabulary does not reach a person'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'failure = JsonTrouble.Said(problem);'
        To = 'failure = problem.Message;'
        Test = 'SnapshotTests.A_parser_failure_is_said_in_this_tool_s_words_rather_than_the_serialiser_s'
    },
    @{
        # Counting from zero is the version of this that looks right and points at the wrong line -
        # confidently, which is the failure this project treats as worse than saying nothing.
        Name = 'unreadable snapshot: the position is counted the way an editor counts'
        File = 'src\Bws.Core\JsonTrouble.cs'
        From = 'var where = (line + 1).ToString(CultureInfo.InvariantCulture);'
        To = 'var where = line.ToString(CultureInfo.InvariantCulture);'
        Test = 'SnapshotTests.The_position_of_the_trouble_survives_and_is_counted_from_one'
    },
    @{
        # S-11 of the performance report, 2026-09-29. Chosen because NO other test in the core
        # suite sees it: every Polish display name would come out as \u escapes, the file would
        # still parse, still sort and still end with a newline - and every snapshot anybody keeps
        # would differ from the next one on each of those lines. Only the kept copy notices.
        Name = 'snapshot golden: characters are written as themselves, not escaped'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping'
        To = 'Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Default'
        Test = 'SnapshotGoldenTests.The_file_is_written_byte_for_byte_as_the_kept_copy'
    },
    # Backlog 8, 2026-09-06. The field behind these four went unread from the day the enumeration
    # was written, so a stop the manager was never going to take looked exactly like one that was
    # going to work - and the difference arrived afterwards, as an error number.
    @{
        Name = 'refused stop: an entry that will not take one is named before anything runs'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '.Where(entry => entry.AcceptsStop is { IsPresent: true, Value: false })'
        To = '.Where(entry => false)'
        Test = 'PlanPreflightTests.An_entry_that_will_not_take_a_stop_is_named_before_anything_runs'
    },
    @{
        # The four read states earning their keep. An empty set of accepted controls is what the
        # manager reports for anything not running, so a check that forgot to ask whether the field
        # was READ would tell somebody a stopped service refuses to be stopped.
        Name = 'refused stop: an entry already stopped is not called a refusal'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '.Where(entry => entry.AcceptsStop is { IsPresent: true, Value: false })'
        To = '.Where(entry => !entry.AcceptsStop.IsPresent || !entry.AcceptsStop.Value)'
        Test = 'PlanPreflightTests.An_entry_that_is_already_stopped_is_not_reported_as_refusing_a_stop'
    },
    @{
        # The one entry here that no unit test could hold. Every test of the path above hands the
        # field in already decided, so all of them stay green if the mask tests the wrong bit. Only
        # the comparison against ServiceController on a real machine can see it.
        Name = 'refused stop: the bit read is the stop bit'
        File = 'src\Bws.Core\ManagerBlocks.cs'
        # Re-anchored 2026-10-05: the recognizer bit (stability R-7) now follows on the next line.
        From = 'AcceptsStop: (status.dwControlsAccepted & PInvoke.SERVICE_ACCEPT_STOP) != 0,'
        To = 'AcceptsStop: true,'
        Test = 'PlanContractTests.Whether_an_entry_takes_a_stop_is_what_the_system_says_it_is'
    },
    @{
        # The other half of the same slice: an entry stuck in StopPending cannot be moved by asking
        # again, so the process still holding it is the only thing a person can act on. Dropping
        # the reading leaves the sentence true and useless.
        Name = 'refused stop: a step that gave up names the process holding the entry'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            _ => Result(step, StepOutcome.TimedOut, Where(seen), Holding(seen), Elapsed(started))'
        To = '            _ => Result(step, StepOutcome.TimedOut, Where(seen), Reading<int>.NotRead(), Elapsed(started))'
        Test = 'PlanRunnerTests.An_entry_that_stops_reporting_progress_is_given_up_on_when_its_own_promise_runs_out'
    },
    @{
        # The machine readable half of the same fact. Owner's decision 2026-09-06: a number readable
        # only out of an English sentence is a number a script has to match prose for, which the
        # contract in docs/02 forbids one field over.
        Name = 'refused stop: the document names the process as well as the sentence does'
        File = 'src\Bws.Cli\PlanJson.cs'
        From = 'result.ProcessId.IsPresent ? result.ProcessId.Value : null,'
        To = 'null,'
        Test = 'PlanDocumentGuards.A_step_that_gave_up_names_the_process_still_holding_the_entry'
    },
    # The forcing verb, 2026-09-06. Seven entries, and two of them hold decisions that came out the
    # other way round when the edge cases were walked before any of this was written.
    @{
        Name = 'forced stop: an entry already asked to stop is not asked again'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'if (!ProcessNeighbours.AlreadyAsked(target))'
        To = 'if (true)'
        Test = 'ForcedStopTests.An_entry_already_asked_to_stop_is_not_asked_again'
    },
    @{
        # Sharing a process is not depending on one. The cascade word is "would break otherwise",
        # which claims a dependency that is not there - found on a live machine within a minute of
        # the first plan, where ending RpcSs takes RpcEptMapper with it.
        Name = 'forced stop: a housemate is not called a dependant'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'steps.Add(step(sharing, StepOperation.Stop, StepReason.SharesTheProcess));'
        To = 'steps.Add(step(sharing, StepOperation.Stop, StepReason.Cascade));'
        Test = 'ForcedStopTests.Entries_living_in_the_same_process_are_steps_with_a_reason_of_their_own'
    },
    @{
        # The ordinary rule stops the plan once a step fails to arrive, and under it the only step
        # that was ever going to help would be skipped on the exact plan built for that situation.
        Name = 'forced stop: the escalation runs after the stop it stands behind'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = '(forwardFailed && !putsBack && !behind)'
        To = '(forwardFailed && !putsBack)'
        Test = 'EscalationRunTests.The_process_is_ended_when_the_stop_before_it_ran_out_of_time'
    },
    @{
        # And the other half of that decision, which is the opposite of how a restoring step behaves.
        Name = 'forced stop: nothing is ended after somebody asks to stop'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'if (abandoned || (cancelled && !putsBack))'
        To = 'if (abandoned || (cancelled && !putsBack && !behind))'
        Test = 'EscalationRunTests.Nothing_is_ended_after_somebody_asks_to_stop'
    },
    @{
        # Windows hands out process numbers again once a process is gone, and a plan is built one
        # moment and carried out the next.
        # Re-filed 2026-10-27: the check moved to PlanRunner.Ending.cs with the size ratchet.
        Name = 'forced stop: a process that moved since the preview is left alone'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'return holding.IsPresent && holding.Value == step.ProcessId'
        To = 'return holding.IsPresent'
        Test = 'EscalationRunTests.A_process_that_is_no_longer_the_one_the_plan_named_is_left_alone'
    },
    # Package B of the external stability report, 2026-09-29 (W-4, W-2, W-6, W-10, W-12). Every
    # entry below is a preview that promised less than its run, or a run that did more than its
    # preview, on the one ask that ends a process.
    @{
        # Running dependants outside the plan are a refusal on a forced stop, where an ordinary stop
        # gets a warning - the last step asks no manager, so nothing else would stop the ending.
        Name = 'forced stop: running dependants outside the plan are a refusal'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'action.IncludeDependents || blocking.Count == 0'
        To = 'true'
        Test = 'ForcedStopRefusalTests.A_forced_stop_refuses_while_entries_depending_on_it_run_outside_the_plan'
    },
    @{
        # Skipping the courtesy skips the cascade too, so the pair would promise dependants stopped.
        Name = 'forced stop: skipping the courtesy cannot carry the dependants'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'if (action is { Immediate: true, IncludeDependents: true })'
        To = 'if (action is { Immediate: true, IncludeDependents: true, AlsoStop: true })'
        Test = 'ForcedStopRefusalTests.Skipping_the_courtesy_cannot_carry_the_dependants'
    },
    @{
        # A running entry outside the plan that needs a neighbour would lose it with the process.
        Name = 'forced stop: a running entry needing a neighbour is a refusal'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'needing.AddRange(Running(entries, dependents).Where(name => !dying.Contains(name)));'
        To = 'needing.AddRange(Running(entries, dependents).Where(name => false));'
        Test = 'ForcedStopRefusalTests.A_running_entry_that_needs_a_neighbour_is_a_refusal'
    },
    @{
        Name = 'forced stop: a neighbour whose dependants cannot be read is a refusal'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'if (dependents.Outcome == ReadOutcome.Denied)'
        To = 'if (dependents.Outcome == ReadOutcome.NotRead)'
        Test = 'ForcedStopRefusalTests.A_neighbour_whose_dependants_cannot_be_read_is_a_casualty_list_known_to_be_short'
    },
    @{
        Name = 'forced stop: a critical entry arriving with the cascade is named'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'CriticalEntries.Named([.. cascade, .. ending.Sharing, target])'
        To = 'CriticalEntries.Named([.. ending.Sharing, target])'
        Test = 'ForcedStopRefusalTests.A_critical_entry_arriving_with_the_cascade_is_named_on_a_forced_stop'
    },
    @{
        # With --force the neighbours have no steps, and this list is all a way back can learn them from.
        # Re-anchored 2026-10-27: the recovery lists the preview read now ride on the same step (R05).
        Name = 'forced stop: the ending names what it takes with it'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'TakesWithIt: [.. ending.Sharing.Select(entry => entry.ServiceName)],'
        To = 'TakesWithIt: [],'
        Test = 'ForcedStopRefusalTests.The_ending_names_the_neighbours_it_takes_with_it'
    },
    @{
        # Neighbours first let a neighbour's refusal skip the entry's own polite stop (W-2).
        Name = 'forced stop: the entry is asked before its neighbours'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'steps.Add(step(sharing, StepOperation.Stop, StepReason.SharesTheProcess));'
        To = 'steps.Insert(steps.Count - 1, step(sharing, StepOperation.Stop, StepReason.SharesTheProcess));'
        Test = 'ForcedStopRefusalTests.The_entry_is_asked_before_its_neighbours_and_the_neighbours_before_the_ending'
    },
    @{
        Name = 'forced restart: a disabled neighbour could not come back'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'StuckDown(asked.Kind, target, [.. cascade, .. ending?.Sharing ?? []])'
        To = 'StuckDown(asked.Kind, target, cascade)'
        Test = 'ForcedStopRefusalTests.A_disabled_neighbour_of_a_forced_restart_could_not_come_back'
    },
    @{
        Name = 'refused stop: a neighbour that will not take one is named'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'IEnumerable<ScmEntry> asked = [.. cascade, target, .. ending?.Sharing ?? []];'
        To = 'IEnumerable<ScmEntry> asked = [.. cascade, target];'
        Test = 'ForcedStopRefusalTests.A_neighbour_that_will_not_take_a_stop_is_named_before_anything_runs'
    },
    @{
        # A dependant that refused is still running on the process - the owner's decision of 2026-09-29.
        # Re-anchored 2026-10-27: a refused second look holds the steps behind as well (R03).
        Name = 'forced stop: a dependant that did not stop holds the ending'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'cascadeFailed |= step.Reason == StepReason.Cascade || wholePlan;'
        To = 'cascadeFailed |= step.Reason == StepReason.Restore || wholePlan;'
        Test = 'ForcedRunTests.A_dependant_that_will_not_stop_holds_the_ending'
    },
    @{
        # A neighbour dies with the process either way, so its refusal must not skip the ending.
        Name = 'forced stop: a neighbour refusing holds nothing back'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'var behind = reason is StepReason.Escalation or StepReason.SharesTheProcess;'
        To = 'var behind = reason is StepReason.Escalation;'
        Test = 'ForcedRunTests.A_neighbour_that_will_not_stop_holds_nothing_back'
    },
    @{
        # An entry that stops politely leaves the process, and its neighbours, where they are.
        Name = 'forced stop: neighbours stay running when the entry stops by itself'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'return !(holding.IsPresent && holding.Value == ending.ProcessId);'
        To = 'return holding.IsPresent && holding.Value != ending.ProcessId;'
        Test = 'ForcedRunTests.Neighbours_stay_running_when_the_entry_stops_by_itself'
    },
    @{
        Name = 'forced stop: a neighbour is left alone when the entry cannot be read'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'return !(holding.IsPresent && holding.Value == ending.ProcessId);'
        To = 'return holding.IsPresent && holding.Value != ending.ProcessId;'
        Test = 'ForcedRunTests.A_neighbour_is_left_alone_when_the_entry_cannot_be_read'
    },
    @{
        Name = 'forced stop: a neighbour is left alone when the process moved'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'return !(holding.IsPresent && holding.Value == ending.ProcessId);'
        To = 'return !holding.IsPresent;'
        Test = 'ForcedRunTests.A_neighbour_is_left_alone_when_the_process_is_not_the_one_the_plan_named'
    },
    @{
        # Re-anchored 2026-10-07 (backlog 539): the filter became a switch over the skip reason, and this
        # still takes the neighbour's stop back into the count.
        Name = 'completed: a neighbour the plan did not need is not counted'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        SkipReason.ProcessStays => true,'
        To = '        SkipReason.ProcessStays => false,'
        Test = 'ForcedRunTests.Neighbours_stay_running_when_the_entry_stops_by_itself'
    },
    @{
        # Backlog 539: a forced restart whose polite stop worked ended with exit code 3, because the starts
        # that would have put the neighbours back were counted as not arrived.
        Name = 'completed: the start of a neighbour whose process stayed is not counted'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        SkipReason.NothingToPutBack => Stayed(result.Step.ServiceName),'
        To = '        SkipReason.NothingToPutBack => false,'
        Test = 'ForcedRunTests.A_forced_restart_whose_polite_stop_works_is_complete'
    },
    @{
        # The other half of 539: nothing to put back stays "not arrived" for the entry itself (W-5 c).
        Name = 'completed: nothing to put back still counts for an entry whose own stop was not skipped'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        SkipReason.NothingToPutBack => Stayed(result.Step.ServiceName),'
        To = '        SkipReason.NothingToPutBack => true,'
        Test = 'ForcedRunTests.A_forced_restart_of_an_entry_somebody_stopped_first_is_not_complete'
    },
    @{
        # A run with one neighbour skipped must not take every put-back out of the count, the entry's own
        # included - the name is what ties the start to the stop.
        Name = 'completed: a neighbour stays out of the count by its own name'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        && string.Equals(result.Step.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase));'
        To = '        && serviceName.Length > 0);'
        Test = 'ForcedRunTests.A_forced_restart_of_an_entry_somebody_stopped_first_is_not_complete'
    },
    @{
        # W-10: a neighbour the ending took down had no line on the way back.
        Name = 'way back: a neighbour that died with the process is handed back'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = 'if (!moves.ContainsKey(name) && !foundStopped.Contains(name))'
        To = 'if (!moves.ContainsKey(name) && foundStopped.Contains(name))'
        Test = 'ForcedRunTests.A_neighbour_that_died_with_the_process_is_handed_back'
    },
    @{
        # Re-anchored 2026-10-27: a stop that only watched the entry arrive found it stopped as well (R01).
        Name = 'way back: a neighbour found already stopped is not handed back'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '(result.SkippedBecause == SkipReason.AlreadyThere || result.ArrivedUnasked))'
        To = '(result.SkippedBecause == SkipReason.Cancelled || result.ArrivedUnasked))'
        Test = 'ForcedRunTests.A_neighbour_found_already_stopped_is_not_handed_back'
    },
    @{
        # W-12: kill takes --dependents, and a line without it plans a different ask.
        Name = 'command: kill hands back its dependants'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'or ActionKind.ForceStop or ActionKind.ForceRestart)'
        To = ')'
        Test = 'EquivalentCommandTests.A_forced_stop_with_its_dependants_hands_back_the_switch_it_was_planned_with'
    },
    @{
        Name = 'command line: force and dependents are refused together and not apart'
        File = 'src\Bws.Cli\Refusals.cs'
        From = 'if (options.Kind != CommandKind.Kill || !options.Force || !options.Dependents)'
        To = 'if (options.Kind != CommandKind.Kill || !options.Force || options.Dependents)'
        Test = 'ArgumentRefusalTests.Force_and_dependents_on_kill_are_refused_together_and_not_apart'
    },
    @{
        # No offer under 1051 or 5 - the forced plan refuses the first and cannot answer the second.
        Name = 'forcing: no offer under a refusal forcing does not answer'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = '|| result.ErrorCode is DependentsStillRunning or AccessDenied'
        To = '|| result.ErrorCode is DependentsStillRunning + AccessDenied'
        Test = 'ForcedStopGuards.A_stop_refused_for_a_reason_forcing_does_not_answer_offers_nothing'
    },
    @{
        # Zero is what the manager reports for an entry that is not running, and it is also the
        # system idle process. Four is the kernel.
        Name = 'forced stop: a number no service process has is refused'
        File = 'src\Bws.Core\Planning\ProcessNeighbours.cs'
        From = 'return processId is 0 or TheKernel || processId == Environment.ProcessId ? null : processId;'
        To = 'return processId;'
        Test = 'ForcedStopTests.A_number_no_service_process_ever_has_is_refused_rather_than_ended'
    },
    @{
        # On an ordinary stop an incomplete cascade is said out loud. Here it is a list of what
        # dies, known to be short, and rule 5 of the untouchable rules leaves no wording for that.
        Name = 'forced stop: a casualty list known to be short is a refusal'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        # THE KIND LOOKED FOR RATHER THAN THE CONDITION, AND THE FIRST ATTEMPT WAS `if (false)` -
        # which made the return under it unreachable, which is an error in this build. A mutation
        # that does not compile proves nothing in either direction.
        From = 'warning.Kind == PlanWarningKind.CascadeUnreadable'
        To = 'warning.Kind == PlanWarningKind.AlreadyThere'
        Test = 'ForcedStopTests.A_casualty_list_known_to_be_short_is_a_refusal_rather_than_a_warning'
    },
    @{
        Name = 'second pass: answers stay attached to their own file'
        File = 'src\Bws.Core\SecondPass.cs'
        From = 'byFile[files[index]] = answers[index];'
        To = 'byFile[files[index]] = answers[(index + 1) % files.Count];'
        Test = 'SecondPassConcurrencyTests.Every_answer_belongs_to_the_file_it_is_attached_to'
    },
    @{
        Name = 'second pass: result keeps the order of the input'
        File = 'src\Bws.Core\SecondPass.cs'
        From = @'
        foreach (var entry in entries)
        {
            filled.Add(Fill(entry, answers));
        }
'@
        To = @'
        foreach (var entry in entries.OrderBy(entry => entry.ServiceName, StringComparer.Ordinal))
        {
            filled.Add(Fill(entry, answers));
        }
'@
        Test = 'SecondPassTests.The_order_of_the_result_is_the_order_of_the_input_whoever_answered_first'
    },
    @{
        Name = 'signatures: the catalogue path is walked'
        File = 'src\Bws.Core\WindowsBinaryInspector.Catalogue.cs'
        # Forces the catalogue lookup to find nothing, rather than skipping the branch. The
        # obvious edit - turning the condition above into "if (true)" - makes the next
        # statement unreachable, and warnings are errors here, so it comes back BROKEN and
        # proves nothing. This is the "cond && false" advice from the header, in the shape
        # this particular guard needs.
        From = 'var catalogue = PInvoke.CryptCATAdminEnumCatalogFromHash(admin, hash);'
        To = 'var catalogue = PInvoke.CryptCATAdminEnumCatalogFromHash(admin, hash) & 0;'
        Test = 'SignatureContractTests.The_catalogue_path_is_walked_and_not_quietly_skipped'
    },
    @{
        Name = 'diff: a refused field is not compared'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '.Union(refused, StringComparer.Ordinal)'
        To = ''
        Test = 'SnapshotDiffTests.A_field_one_side_could_not_read_is_named_and_not_counted_as_a_change'
    },
    @{
        Name = 'diff: only the elevated side can hide an entry'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'private static bool Invisible(bool elevationDiffers, bool blind) => elevationDiffers && !blind;'
        To = 'private static bool Invisible(bool elevationDiffers, bool blind) => elevationDiffers;'
        Test = 'SnapshotDiffTests.An_entry_only_the_restricted_snapshot_holds_really_did_appear'
    },
    @{
        Name = 'diff: a new process identifier is never a difference'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'field != Identity && field != Unstable &&'
        To = 'field != Identity &&'
        Test = 'SnapshotDiffTests.A_new_process_identifier_is_never_a_difference'
    },
    @{
        Name = 'diff: running state is not filed as configuration'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'field == State ? DifferenceGroup.RunningState : DifferenceGroup.Configuration'
        To = 'DifferenceGroup.Configuration'
        Test = 'SnapshotDiffTests.What_was_running_is_reported_apart_from_how_it_is_set_up'
    },
    @{
        # New on 2026-08-04 with the breaking change that made the engine total. Before it, a
        # snapshot holding one service name twice ended the comparison from inside a dictionary,
        # with a message naming neither side - and the engine was safe only because every document
        # reaching it had come through the reader that refuses such a file.
        Name = 'diff: a broken snapshot is refused, not thrown over'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'if (snapshot.MissingParts(out var fault) || snapshot.BrokenEntries(out fault))'
        To = 'if ((snapshot.MissingParts(out var fault) || snapshot.BrokenEntries(out fault)) && false)'
        Test = 'DiffPropertyTests.Any_two_snapshots_give_back_a_comparison_or_a_reason'
    },
    @{
        # The worst fault this engine can have: every field one side never asked about reported as
        # drift. A field NEITHER side read is comparable, because both hold nothing - a field
        # exactly one side read is not. Widening that intersection to a union collapses the two.
        #
        # Found by asking what the property would let through, before writing the entry rather
        # than after. The first version of this comment claimed nothing else would catch it, and
        # MEASURING IT SAID OTHERWISE: with the mutation applied, the whole suite reddens in two
        # places - this property, and DiffContractTests.A_snapshot_taken_now_has_no_configuration
        # _differences_against_the_machine_it_came_from. No UNIT test sees it, because every
        # fixture leaves the same fields unread on both sides, so the union and the intersection
        # agree. The integration test does, and it needs a live machine to do it.
        Name = 'diff: a field only one side asked about is not compared'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'var neither = NotAsked(before).Intersect(NotAsked(after), StringComparer.Ordinal)'
        To = 'var neither = NotAsked(before).Union(NotAsked(after), StringComparer.Ordinal)'
        Test = 'DiffPropertyTests.A_field_one_side_could_not_read_is_never_a_difference'
    },
    @{
        # Measured on a real pair of files rather than imagined: an elevated snapshot against a
        # restricted one put five entries under "changed" with nothing changed about them, only a
        # descriptor one side was refused. The summary read "5 changed, 0 differences" and
        # --exit-code would have failed a pipeline over a comparison that found nothing.
        Name = 'diff: an entry with nothing changed is not filed as changed'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '(difference.Differences.Count > 0 ? changed : partial).Add(difference);'
        To = 'changed.Add(difference);'
        Test = 'DiffPropertyTests.What_is_filed_as_changed_has_something_changed_and_what_is_not_has_not'
    },
    @{
        # The live side has to read what the file holds. Without it every entry lands under
        # "one side never read this" - and an uncompared field is not a difference, so the
        # comparison still reports nothing changed. The guard had to be strengthened before
        # this entry could catch anything, which is the point of writing the entry.
        Name = 'diff: the live side reads what the file holds'
        File = 'src\Bws.Cli\SnapshotDiffCommand.cs'
        From = '            after = Snapshot.Of(machine.FillForSnapshot(), note: null, new SystemClock());'
        To = '            after = Snapshot.Of(machine.Entries, note: null, new SystemClock());'
        Test = 'DiffContractTests.A_snapshot_taken_now_has_no_configuration_differences_against_the_machine_it_came_from'
    },
    @{
        # Anchor followed ReadDelayedAuto into ScmDetailReader.cs on 2026-08-02, when the size
        # ratchet forced that split. The entry went STALE and said so, which is the tool doing
        # its job - a moved method is exactly the case that leaves an entry proving nothing.
        # Came back BROKEN on 2026-08-03: the mutation named a `startType` parameter that had
        # been removed, because the body never read it. Restoring the old behaviour no longer
        # needs it - asking only about automatic entries is what the start type was there for,
        # and the entry type says the same thing about drivers.
        Name = 'delay flag: read wherever Windows stores one'
        File = 'src\Bws.Core\ScmDetailReader.cs'
        From = 'var applies = !enumerated.IsDriver;'
        To = 'var applies = !enumerated.IsDriver && enumerated.Status == Core.EntryStatus.Running;'
        Test = 'QueryContractTests.The_delayed_flag_is_read_wherever_Windows_stores_one'
    },
    @{
        # The WORDING half, which is the part that stayed in Bws.Cli when the rule moved to the
        # core. It had no test at all until the coverage gate went red and pointed at it - and
        # what the gate found was not new code without a test, but old code that stopped being
        # tested because of a change somewhere else.
        Name = 'start cell: a missing file is said out loud beside the start type'
        File = 'src\Bws.Cli\ListingTable.cs'
        From = 'return qualifies.FileMissing ? Texts.Of("cli.cell.startFileMissing", cell) : cell;'
        To = 'return cell;'
        Test = 'ListingTableTests.The_start_cell_says_delayed_then_trigger_then_a_missing_file'
    },
    @{
        Name = 'start type: a trigger that stops an entry is not one that starts it'
        File = 'src\Bws.Core\StartQualifiers.cs'
        From = 'trigger.Action == TriggerAction.Start'
        To = 'trigger.Action != TriggerAction.Unknown'
        Test = 'CellFaceTests.A_trigger_that_only_stops_the_entry_is_not_reported_as_one_that_starts_it'
    },
    @{
        Name = 'read states: the refusal number is not flattened away'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = 'new UnreadableDocument(reading.ErrorCode'
        To = 'new UnreadableDocument(5'
        Test = 'SnapshotTests.A_service_that_vanished_is_told_apart_from_one_that_was_refused'
    },
    @{
        # MOVED FROM EntryRow.cs ON 2026-08-11 BECAUSE THE CODE DID. Turning a reading into a cell
        # was private to the row until eleven more columns needed it, so it went to CellFaces -
        # where the same line now appears twice, in Say and in StartLabel. The runner replaces
        # every occurrence in a file, so this one entry breaks both and both tests redden, which is
        # more than it proved before rather than less.
        #
        # RE-ANCHORED 2026-10-05: both arms now call one helper choosing between "no access" and
        # "could not be read" (stability R-7), so the helper is what collapses - both words to
        # nothing, with the parameter still read so the mutant compiles.
        Name = 'window: the four read states do not collapse in a cell'
        File = 'src\Bws.Gui\ViewModels\CellFaces.cs'
        From = 'errorCode == AccessDenied.Code ? Texts.Of("gui.cell.noAccess") : Texts.Of("gui.cell.unreadable");'
        To = 'errorCode == AccessDenied.Code ? string.Empty : string.Empty;'
        Test = 'MainViewModelTests.The_four_read_states_do_not_look_alike_in_a_cell'
    },
    @{
        # OUR OWN PAST IS NOT ANOTHER BUILD. The mutation restores the rule exactly as it read until
        # 2026-08-19 - any version but the current one is left alone - which on the day the schema
        # went to 2 would have thrown away the column widths of everybody who had ever dragged one.
        # RE-ANCHORED 2026-12-07 (saved searches): the schema gate moved into the core, which the
        # command line reads this file through as well. The test still goes through the window's reader.
        Name = 'layout: a file from the previous schema is carried forward rather than left behind'
        File = 'src\Bws.Core\PreferencesDocument.cs'
        From = 'if (version > CurrentSchemaVersion || version < OldestSchemaVersionRead)'
        To = 'if (version != CurrentSchemaVersion)'
        Test = 'ColumnLayoutGuards.A_layout_from_the_previous_schema_is_carried_forward_rather_than_left_behind'
    },
    @{
        # An answer read against entries a full reading has since replaced, written into the fresh
        # ones - a signature of a file that may have been swapped, shown as current.
        Name = 'details: an answer for a replaced listing is dropped'
        File = 'src\Bws.Gui\ViewModels\Readings.OneEntry.cs'
        From = 'if (_gone || listing != _listing)'
        To = 'if (_gone || listing < 0)'
        Test = 'PanelReadingTests.An_answer_for_a_listing_that_has_been_replaced_is_thrown_away'
    },
    @{
        # Review of PR #16, case one: the failure followed the panel to the next entry.
        Name = 'details: a failure is said for the entry it happened to'
        File = 'src\Bws.Gui\ViewModels\Readings.OneEntry.cs'
        From = 'return _failures.TryGetValue(row.ServiceName, out var failed) ? failed.Why : string.Empty;'
        To = 'return _failures.Values.Select(failed => failed.Why).FirstOrDefault() ?? string.Empty;'
        Test = 'PanelReadingTests.A_failure_is_said_for_the_entry_that_failed_and_not_for_the_next'
    },
    @{
        # The failure swallowed: lines saying "not read" as though nobody had tried. Rule 8.
        Name = 'details: a failed panel reading is said'
        File = 'src\Bws.Gui\ViewModels\Readings.OneEntry.cs'
        From = '                FailedAt(row, families, failure);'
        To = '                _ = failure;'
        Test = 'PanelReadingTests.A_reading_that_fails_is_said_in_the_panel'
    },
    @{
        # THE MOST IMPORTANT LINE IN THE PANEL, and the one whose absence is invisible. Everything the
        # panel shows is written in the conditional, and a numbered list of steps still reads as a
        # report of something that happened. A preview without this sentence is a false record of a
        # change to somebody's machine - drawn correctly, with every other binding working.
        #
        # RE-ANCHORED 2026-08-19 when the window learned to carry a plan out. The sentence stopped
        # being one line and became three, because the panel now has three states to be in rather
        # than one - and the entry beside it covers the state this one cannot: that a run in progress
        # does not read as a preview.
        Name = 'plan: the panel says that nothing has been done'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        # RE-ANCHORED 2026-09-07: the sentence gained a leading reason for a plan somebody was
        # offered, so the arm it stood on is now two arms. The mutation moves to the branch that
        # still answers for every plan opened from a menu, which is what this guard drives. And again
        # 2026-12-23, when the offered reason became a piece the arms share.
        From = '            ? SheetReason.Before(_because, Texts.Of("gui.plan.notice.notYet"))'
        To = '            ? string.Empty'
        Test = 'PlanViewGuards.What_it_shows_is_the_plan_for_the_picked_rows'
    },
    @{
        # THE SECOND LIST THE PREVIEW CARRIES, and the price of the owner's decision of 2026-08-18: a
        # refusal belongs to its own entry and the rest of the selection carries on. Emptied, a
        # selection of two with one refused looks exactly like a selection of one - which is the silent
        # kind of wrong this project spends most of its rules on.
        Name = 'plan: an entry the plan refuses reaches the screen'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        #
        # Emptied by taking none of them rather than by returning a bare list: both branches of the
        # ternary would then be the same expression, which does not compile here - warnings are
        # errors, and a mutation that does not build proves nothing while looking like it tried.
        # RE-ANCHORED 2026-09-30: the refusals are lines that can carry an offer (W-4).
        From = '        PlanSentence.Of(on.Plan.Problems, offering: on.Offered));'
        To = '        PlanSentence.Of([.. on.Plan.Problems.Take(0)], offering: on.Offered));'
        Test = 'PlanViewGuards.An_entry_with_no_plan_is_named_on_screen'
    },
    @{
        # A RIGHT CLICK ON A ROW OUTSIDE THE SELECTION REPLACES IT. Marking a row selected only ever
        # ADDS, so without this the menu acts on what somebody pointed at PLUS whatever was
        # highlighted earlier - the confidently wrong answer PointAtRowBeforeMenu exists to prevent,
        # arriving by the back door.
        #
        # THE FIRST VERSION OF THIS ENTRY CAME BACK MISSED AND THAT WAS A FINDING ABOUT THE CODE rather
        # than about the guard. It removed an UnselectAll standing before the assignment and nothing
        # broke, because assigning SelectedItem on a grid in Extended mode already clears the rest. The
        # call was redundant and is gone. The anchor is now the line that carries the behaviour, mutated
        # into the mistake somebody would really make: adding to the selection instead of replacing it,
        # which is exactly what marking a row selected does.
        Name = 'selection: a menu on a row nobody picked replaces the selection'
        File = 'src\Bws.Gui\MainWindow.Menu.cs'
        From = 'Entries.SelectedItem = entry;'
        To = 'Entries.SelectedItems.Add(entry);'
        Test = 'SelectionGuards.A_menu_opened_on_a_row_outside_the_selection_acts_on_that_row_alone'
    },
    @{
        # THE OTHER DIRECTION, and without it the selection would be useless: a right click inside it
        # has to keep it, or there is no way to reach the menu for five rows at once.
        #
        # The condition is made unsatisfiable with a comparison rather than with `false`, because a
        # constant condition makes the branch unreachable and warnings are errors here - the mutation
        # would come back BROKEN and prove nothing.
        Name = 'selection: a menu on a row already picked keeps the whole selection'
        File = 'src\Bws.Gui\MainWindow.Menu.cs'
        From = 'if (Entries.SelectedItems.Contains(entry))'
        To = 'if (Entries.SelectedItems.Contains(entry) && Entries.Items.Count < 0)'
        Test = 'SelectionGuards.A_menu_opened_on_a_row_inside_the_selection_keeps_the_whole_selection'
    },
    @{
        # THE FAULT THIS BRIDGE ACTUALLY FOUND, PUT BACK. The command line accepts --dependents on a
        # stop and a restart and REFUSES it on a start - starting is not the mirror of stopping,
        # because the manager brings up whatever an entry needs by itself. Without the second half of
        # this condition the core renders `bws start X --dependents`, which reads exactly like a
        # command and is rejected the moment somebody pastes it.
        #
        # It is not a hypothetical shape: a selection carries ONE such flag for every entry in it, so
        # somebody ticking the cascade and asking for a start would have been handed a bad line for
        # every service they picked. OptionSurface's own comment says the same omission was made one
        # layer down and missed the first time round.
        Name = 'command: a switch is rendered only onto a verb that accepts it'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = '&& action.Kind is ActionKind.Stop or ActionKind.Restart or ActionKind.ForceStop or ActionKind.ForceRestart)'
        To = '&& true)'
        Test = 'EquivalentCommandBridgeGuards.Every_switch_the_core_renders_is_one_this_tool_accepts_on_that_verb'
    },
    @{
        # A verb nobody can type renders a whole command that does not exist, switches and all. The
        # spelling is deliberate rather than derived from the name of the enum value, because
        # lower-casing a name works for exactly as long as every value is one word - and this registry
        # already carries that lesson for text keys elsewhere.
        Name = 'command: the verb is one the tool really has'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'ActionKind.Restart => "restart",'
        To = 'ActionKind.Restart => "restarts",'
        Test = 'EquivalentCommandBridgeGuards.Every_verb_the_core_renders_is_one_this_tool_has'
    },
    @{
        # The order is what makes these lines worth pasting into a runbook. LanmanWorkstation needs
        # MRxSmb20, so a runbook in the order somebody clicked fails on its first line - and the
        # plans are already in the order this tool would use, which is the whole reason the lines are
        # taken from them rather than from what was asked.
        Name = 'command: the lines come out in the order the plans will run'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = '[.. plan.Plans.Where(one => Renders(one.Action)).Select(one => For(one.Action))];'
        To = '[.. plan.Plans.Where(one => Renders(one.Action)).OrderByDescending(one => one.Action.ServiceName, StringComparer.Ordinal).Select(one => For(one.Action))];'
        Test = 'EquivalentCommandTests.A_selection_renders_in_the_order_the_plans_will_run'
    },
    @{
        # THE ONE ANSWER A SINGLE PLAN CANNOT GIVE, so it is the one that has to be proved. The
        # manager refuses to stop an entry while something running needs it, and a selection holding
        # both sides of a dependency has exactly one order that works.
        #
        # The two branches are SWAPPED rather than one being removed, and that is deliberate on two
        # counts. Returning the input in both branches leaves a parameter unused and an analyser
        # ready to call it an error, which would come back BROKEN and prove nothing - the trap this
        # registry's header warns about. And the asymmetry is itself the behaviour: taking things
        # down is ordered because the manager refuses otherwise, starting is not because the manager
        # already starts what a service needs. Swapping reddens both halves of that sentence, which
        # is what the name claims.
        Name = 'bulk: taking a selection down is ordered and starting one is not'
        File = 'src\Bws.Core\Planning\BulkPlanBuilder.cs'
        #
        # RE-ANCHORED 2026-08-26, when setting a start type joined the unordered side and the
        # expression stopped being one line. The swap it makes is unchanged.
        # RE-ANCHORED AGAIN 2026-09-24, when a setting carrying a stop went back to the ordered
        # side and the method started taking the whole ask. The swap it makes is unchanged.
        # RE-ANCHORED 2026-09-29 (S-7): the ordering asks through the build's own DependentsAskedOnce,
        # passed in as `asking`, rather than through the catalogue field. The swap it makes is unchanged.
        From = @'
        action.Kind is ActionKind.Start or ActionKind.SetRecovery or ActionKind.Pause or ActionKind.Resume
            || (action.Kind == ActionKind.SetStartType && !action.AlsoStop)
            || (action.Kind == ActionKind.SetAccount && action.Account is not { Restart: true })
            ? asked
            : DependentsFirst.Order(asking, asked);
'@
        # RE-ANCHORED 2026-11-24, when a recovery write joined the unordered side (backlog 555 part a2),
        # 2026-11-25, when a pause and a resume did (part b), and 2026-11-30, when an account change without
        # a restart did (part c). The swap it makes is unchanged.
        To = @'
        action.Kind is ActionKind.Start or ActionKind.SetRecovery or ActionKind.Pause or ActionKind.Resume
            || (action.Kind == ActionKind.SetStartType && !action.AlsoStop)
            || (action.Kind == ActionKind.SetAccount && action.Account is not { Restart: true })
            ? DependentsFirst.Order(asking, asked)
            : asked;
'@
        Test = 'BulkPlanTests.An_entry_something_else_in_the_selection_needs_is_dealt_with_last'
    },
    @{
        # Owner's decision, 2026-08-18, and the failure mode is the expensive one: one driver caught
        # by a rubber-band selection holding up nineteen services. With `break` the refusal abandons
        # everything after it, which is the second of the three answers the specification's open
        # question 9 offers.
        #
        # The test it names puts the refused entry FIRST for exactly this reason. With it last, the
        # mutation would change nothing and come back MISSED against a guard that is in fact fine -
        # which is how a green registry entry can describe a test that proves nothing.
        Name = 'bulk: an entry the plan refuses does not stop the rest of the selection'
        File = 'src\Bws.Core\Planning\BulkPlanBuilder.cs'
        From = 'continue;'
        To = 'break;'
        Test = 'BulkPlanTests.An_entry_the_plan_refuses_does_not_stop_the_rest_of_the_selection'
    },
    # S-7 of the performance report, 2026-09-29: one answer per name for the whole of one bulk build,
    # and nothing remembered past the build that asked.
    @{
        # A static field is the shape an "optimisation" of this would take - share the memory
        # between presses - and it turns a cascade of a moment ago into the one shown now.
        Name = 'bulk: nothing remembered outlives the build that asked'
        File = 'src\Bws.Core\Planning\DependentsAskedOnce.cs'
        From = '    private readonly Dictionary<string, Reading<IReadOnlyList<string>>> _answers'
        To = '    private static readonly Dictionary<string, Reading<IReadOnlyList<string>>> _answers'
        Test = 'BulkPlanTests.The_next_build_asks_the_manager_again'
    },
    # Backlog 475, 2026-09-29: a selection carrying a heavy warning is refused out loud rather than
    # asked for a name that could change nothing.
    @{
        Name = 'heavy ask: a selection gets no box asking for a name'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = 'public bool NeedsTyping => AsksHeavily && Asked(_plan!) == 1;'
        To = 'public bool NeedsTyping => AsksHeavily;'
        Test = 'PlanConfirmationGuards.A_selection_holding_a_critical_entry_is_refused_rather_than_asked_for_a_name'
    },
    @{
        Name = 'heavy ask: a selection carrying one is refused out loud'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = 'public bool RefusesSelection => AsksHeavily && Asked(_plan!) > 1;'
        To = 'public bool RefusesSelection => AsksHeavily && Asked(_plan!) > 1000;'
        Test = 'PlanConfirmationGuards.A_selection_holding_a_critical_entry_is_refused_rather_than_asked_for_a_name'
    },
    @{
        # The dangerous one. With the box's own clause in place of the refusal's, the first entry's
        # name - the one the box used to ask for - agrees to every entry in the selection.
        Name = 'heavy ask: one name never agrees to a selection'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = @'
        !AsksHeavily
        || (NeedsTyping
'@
        To = @'
        !AsksHeavily
        || (AsksHeavily
'@
        Test = 'PlanConfirmationGuards.A_selection_holding_a_critical_entry_is_refused_rather_than_asked_for_a_name'
    },
    @{
        # Rule 8 applied to a preview. Two selected entries can produce plans that both name the
        # same third one, and tidying the repeat away would make the preview SHORTER than the run -
        # the one thing `ADR-11` exists to prevent, because the runner takes the steps exactly as
        # shown and never works anything out again.
        #
        # Raising the threshold to three leaves the property answering "nothing overlaps" on a
        # selection where three entries do, which is the silent version of the same fault: the
        # preview shows a service twice and says nothing about why.
        Name = 'bulk: an entry named by two plans is said out loud rather than tidied away'
        File = 'src\Bws.Core\Planning\BulkPlan.cs'
        From = '.Where(group => group.Count() > 1)'
        To = '.Where(group => group.Count() > 2)'
        Test = 'BulkPlanTests.An_entry_named_by_two_plans_is_said_out_loud'
    },
    @{
        # `C2`'s own sentence is "stopping these 3 will drag another 7", and the second number is
        # wrong in both directions if the asked-for set is not taken out. Inverted, the property
        # reports the entries somebody selected as though they were consequences nobody asked for -
        # so a selection of two would announce that it drags in two extra services, and a person
        # reading the preview would be told the operation is twice the size it is.
        Name = 'bulk: what comes along excludes what was asked for'
        File = 'src\Bws.Core\Planning\BulkPlan.cs'
        From = '!asked.Contains(name)'
        To = 'asked.Contains(name)'
        Test = 'BulkPlanTests.What_comes_along_is_counted_once_and_excludes_what_was_asked_for'
    },
    @{
        # THE ENTRY WORTH HAVING OUT OF THE FOUR BELOW, because the mutation IS the implementation
        # somebody reaches for: ask each run for its own way back and join the answers. It compiles,
        # it reads better than the real thing, and it hands somebody a first line the manager
        # refuses. A selection is dealt with dependants first, so putting it back has to start with
        # what they depend on - joined run by run, the order comes out exactly backwards.
        Name = 'bulk run: the way back is one answer for the selection, not one per run joined'
        File = 'src\Bws.Core\Planning\BulkRun.cs'
        From = 'public IReadOnlyList<ReversalStep> Reversal => NetEffect.Of(Results);'
        To = 'public IReadOnlyList<ReversalStep> Reversal => [.. Runs.SelectMany(run => run.Reversal)];'
        Test = 'BulkRunTests.The_way_back_is_one_answer_for_the_whole_selection_in_the_reverse_order'
    },
    @{
        # State (T) of rule 10, one level up from where this project already paid for it. Stopping at
        # the first plan after an interruption is cheaper and hands back a report that says nothing
        # at all about the entries after it - which is how somebody ends up not knowing whether the
        # other nineteen services were touched. The runner already writes "cancelled" onto every step
        # it was given, so going through them all is what makes that report exist.
        Name = 'bulk run: every plan gets a run, an interrupted selection included'
        File = 'src\Bws.Core\Planning\BulkRunner.cs'
        From = 'foreach (var one in plan.Plans)'
        To = 'foreach (var one in plan.Plans.Take(1))'
        Test = 'BulkRunTests.An_interrupted_selection_still_reports_what_it_left_alone'
    },
    @{
        # Progress is read against the numbered list the panel showed, and that list is numbered
        # across the whole selection. Dropping the offset restarts at one for every plan, so a person
        # watching a run over four entries sees "step 1" four times and cannot tell how far it has
        # got. The same failure PlanRunner already refuses inside one plan, arriving between them.
        Name = 'bulk run: a step announces its place in the selection, not in its own plan'
        File = 'src\Bws.Core\Planning\BulkRunner.cs'
        From = ': (step, number) => starting(step, offset + number);'
        To = ': (step, number) => starting(step, number);'
        Test = 'BulkRunTests.A_step_announces_its_place_in_the_whole_selection'
    },
    @{
        # Checked for all of them before any of them runs. Weakened to the bulk's own emptiness, a
        # plan with problems is refused by the runner that reaches it - on the fourteenth plan, with
        # thirteen already carried out and an exception where the report should be. A write path that
        # throws after moving a machine has destroyed the only record of what it moved.
        Name = 'bulk run: a plan with problems is refused BEFORE anything runs'
        File = 'src\Bws.Core\Planning\BulkRunner.cs'
        From = 'if (!plan.IsRunnable || plan.Plans.Any(one => !one.IsRunnable))'
        To = 'if (!plan.IsRunnable)'
        Test = 'BulkRunTests.A_selection_holding_a_plan_with_problems_is_never_carried_out'
    },
    @{
        # THE PROMISE OF `ADR-11` ITSELF, AND IT HAD NO ENTRY UNTIL 2026-08-19. The runner takes the
        # steps exactly as the preview showed them and never works anything out again - one level up,
        # that means the PLANS go in the order the preview showed. Reversed, the machine is changed in
        # an order nobody was shown, which is the single thing this whole pattern exists to prevent,
        # and every other assertion in BulkRunTests would still be green.
        #
        # The same anchor as the entry above it, with a different edit. Take(1) proves that every plan
        # gets a run, this proves the ORDER of them, and neither covers the other.
        Name = 'bulk run: the plans go in the order the preview showed'
        File = 'src\Bws.Core\Planning\BulkRunner.cs'
        From = 'foreach (var one in plan.Plans)'
        To = 'foreach (var one in plan.Plans.Reverse())'
        Test = 'BulkRunTests.Every_plan_is_carried_out_in_the_order_the_preview_showed'
    },
    @{
        # THE OWNER'S DECISION OF 2026-08-18: entries in a selection are independent, so one that will
        # not move does not hold up the rest. One driver in a selection does not stop nineteen
        # services.
        #
        # The mutation is the implementation BulkRunner's own comment argues against by name - "
        # breaking out here would be cheaper and would hand back a report that says nothing at all
        # about the entries after the interruption". Written as an added guard rather than a changed
        # one, so nothing is orphaned and the tree still compiles.
        Name = 'bulk run: a plan that fails does not stop the plans after it'
        File = 'src\Bws.Core\Planning\BulkRunner.cs'
        # RE-ANCHORED 2026-11-30 - each run is handed the account password as well (backlog 555 part c).
        From = 'runs.Add(runner.Run(one, timeout, cancellation, abandonment, announce, password));'
        To = 'runs.Add(runner.Run(one, timeout, cancellation, abandonment, announce, password)); if (!runs[^1].Completed) { break; }'
        Test = 'BulkRunTests.A_plan_that_fails_does_not_stop_the_plans_after_it'
    },
    @{
        # The worst bug this panel could have had: a report of what happened to five services sitting
        # under the steps of a plan for five different ones, with nothing on screen saying the two do
        # not belong together. The mutation is one deleted line, which is how it would arrive.
        Name = 'plan panel: a new plan drops the report of the last run'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        # Re-anchored 2026-12-22: one method puts anything on the sheet, and the run goes there.
        From = '        _run = null;
        _typed = string.Empty;'
        To = '        _typed = string.Empty;'
        Test = 'PlanReportGuards.Asking_about_something_else_drops_the_report_of_the_last_run'
    },
    @{
        # Rule 8 of the untouchable rules at the moment it matters most. A run that half worked and
        # reports only a count is the silent partial answer that rule exists against, and the person
        # reading it is holding a machine other people depend on.
        Name = 'plan panel: what did not work reaches the screen'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        From = 'result.Outcome is StepOutcome.Failed or StepOutcome.TimedOut;'
        To = 'result.Outcome is StepOutcome.TimedOut;'
        Test = 'PlanReportGuards.What_did_not_work_reaches_the_screen_with_the_reason'
    },
    @{
        # THE OWNER'S DECISION OF 2026-08-18, WHICH THE FIRST VERSION OF THIS PANEL DID NOT KEEP, and
        # a screenshot is what found it rather than anything in this file. The first look at the panel
        # was on a session without administrator rights - the window said so at the bottom - and the
        # button was live with nothing beside it to explain. Pressing it buys a column of refusals
        # from the manager and somebody working out why, which is what this clause exists against.
        Name = 'plan panel: a session that cannot change anything cannot press the button'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        # RE-ANCHORED 2026-09-07 with the clause above, for the same reason, and again 2026-09-15, 2026-11-24, 2026-11-30 and 2026-12-23.
        From = '        Showing && Elevated && !Busy && _run is null && _plan is { IsRunnable: true, ChangesNothing: false }
        && !HasWaitingProblem && Confirmed && _because is not { JustArrived: true } && _question is not { Outdated: true } && _question?.Form.Withholds(_plan) is null;'
        To = '        Showing && !Busy && _run is null && _plan is { IsRunnable: true, ChangesNothing: false }
        && !HasWaitingProblem && Confirmed && _because is not { JustArrived: true } && _question is not { Outdated: true } && _question?.Form.Withholds(_plan) is null;'
        Test = 'CarryingGuards.A_session_that_cannot_change_anything_says_so_before_anybody_presses'
    },
    @{
        # THE STATE (T) OF RULE 10, WHICH THIS PROJECT HAS ALREADY PAID FOR ONCE - two presses of
        # Ctrl+C in the command line, found by a run on a virtual machine rather than by asking the
        # question beforehand. Without the refusal, WPF ends the process when the last window closes,
        # so a reach for the corner half way through a run leaves a cascade switched off and prints
        # nothing at all.
        #
        # THIS AND THE TWO ENTRIES BELOW WERE IMPOSSIBLE UNTIL 2026-08-19, and that is the whole
        # point of the seam they lean on. Nothing could put this window into a run without starting
        # a real one, so the method was never executed by anything - MainWindow.TakeThisAsARun,
        # added on the owner's decision, takes a task and a token source and nothing that could
        # become a write.
        Name = 'window: a close half way through a run is refused'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = 'e.Cancel = true;'
        To = 'e.Cancel = false;'
        Test = 'CarryingGuards.A_close_during_a_run_is_refused_once_and_taken_again_when_the_run_ends'
    },
    @{
        # A refusal that does not ASK THE RUN TO STOP is a window hanging on a corner nobody can use.
        # The anchor takes both lines because the same call stands in the interrupt handler fifteen
        # screens up, and this registry replaces every occurrence of what it is given.
        Name = 'window: refusing to close also asks the run to stop'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        # Re-anchored 2026-09-30: the close tells the sheet first, through Underway (backlog 497).
        From = '        _model.Planned.Underway.Interrupt(closing: true);
        _stopping?.Cancel();'
        To = '        _model.Planned.Underway.Interrupt(closing: true);'
        Test = 'CarryingGuards.A_close_during_a_run_is_refused_once_and_taken_again_when_the_run_ends'
    },
    @{
        # BACKLOG 298. The flag went up before the first step and came down in one place only, so
        # anything thrown in between left the panel claiming a run was under way for as long as it
        # stayed open - with the button dead and a tooltip explaining that it is dead BECAUSE a run
        # is happening. Mutating the call rather than the method body, because the method is the
        # easy half: what was missing was anybody calling it on the way out.
        Name = 'window: a run that throws stops the panel claiming one is under way'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = '            _model.Planned.NoLongerRunning();'
        To = ''
        Test = 'CarryingGuards.A_run_that_throws_leaves_the_panel_able_to_ask_again'
    },
    @{
        # BACKLOG 308(c). The reader builds one string out of every byte, so a path pointing at
        # something enormous ends the process with an out of memory failure - the one shape the
        # entry point's own catch cannot turn into a sentence worth reading.
        Name = 'snapshot: a file too big to be one is refused before it is read'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        # RE-ANCHORED 2026-10-27 (logic report S02): the open file is asked as well now, and only the
        # question about the path answers for a file somebody else holds - which is what the test holds.
        From = 'if ((File.Exists(path) && new FileInfo(path).Length > Biggest) || !TryReadText(path, out content))'
        To = 'if ((File.Exists(path) && new FileInfo(path).Length > long.MaxValue) || !TryReadText(path, out content))'
        Test = 'SnapshotSizeGuards.A_file_too_big_to_be_a_snapshot_is_turned_back_before_it_is_even_opened'
    },
    @{
        # The same shape on the other file this product reads, and this one is read while the
        # window is being constructed - so the failure is a program that will not start.
        # RE-ANCHORED 2026-11-17 (review of #124): both readers of this file go through
        # KeptChoices.ReadText, which counts the bytes as they arrive instead of asking the size
        # first - a file replaced after that question could get round it. The test still goes
        # through PreferencesFile.Read.
        # RE-ANCHORED 2026-12-07 (saved searches): the reader moved into the core as
        # PreferencesDocument.ReadText, so the command line reads the bytes the same way.
        Name = 'layout: a file too big to be one is never read past its ceiling'
        File = 'src\Bws.Core\PreferencesDocument.cs'
        From = '            if (held.Length > Biggest)'
        To = '            if (held.Length > long.MaxValue)'
        Test = 'PreferencesFileGuards.A_file_too_big_to_be_a_layout_is_refused_rather_than_read_into_memory'
    },
    @{
        # BACKLOG 645, rule 28 (b). The kept language becomes a resource name and a path beside the
        # program (languages\gui.<code>.json), and the settings file it comes from is anybody's to edit.
        # Without the letter test ".." and "..\" are three characters or fewer and go straight into
        # that path - the length check alone does not stop them.
        Name = 'settings: a kept language is letters only, because it becomes a path'
        File = 'src\Bws.Gui\ViewModels\KeptChoices.cs'
        From = '        code is { Length: >= 2 and <= 3 } && code.All(char.IsAsciiLetter) ? code.ToLowerInvariant() : null;'
        To = '        code is { Length: >= 2 and <= 3 } ? code.ToLowerInvariant() : null;'
        Test = 'SettingsGuards.Only_a_code_of_letters_is_kept'
    },
    @{
        # BACKLOG 645, rule 28 (b), decision E3. A window that did not choose a language takes the one
        # on disk at each write. Taking its own instead puts back what it read at its start, which undoes
        # a choice somebody made later in another window - quietly, at the next column drag or close.
        Name = 'settings: a choice made in another window is not undone by this one writing'
        File = 'src\Bws.Gui\KeptColumns.Merging.cs'
        From = '            _languageChosen ? _layouts.Language : choices.Language,'
        To = '            _layouts.Language,'
        Test = 'SettingsGuards.A_choice_made_in_one_window_is_not_undone_by_another'
    },
    @{
        # BACKLOG 645, rule 28 (b), decision E4. Turning remembering off takes the kept searches off
        # the disk in the same write - somebody who switches it off does not want them left there.
        Name = 'settings: remembering off takes the kept searches with it'
        File = 'src\Bws.Gui\ViewModels\ColumnLayout.cs'
        From = '        RecentQueries = choices.RememberRecent ? RecentQueries : []'
        To = '        RecentQueries = RecentQueries'
        Test = 'SettingsGuards.Turning_remembering_off_takes_the_searches_with_it'
    },
    @{
        # BACKLOG 305. The cascade goes into a dictionary keyed by name, and a dictionary meets a
        # repeated key by throwing - so a name EnumDependentServices happened to give twice turned a
        # PREVIEW into a sentence about a failure, with nothing to say the failure was ours.
        Name = 'plan: a dependant named twice is one step rather than a failure'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '            .DistinctBy(entry => entry.ServiceName, StringComparer.OrdinalIgnoreCase)
'
        To = ''
        Test = 'PlanBuilderTests.A_dependant_the_manager_names_twice_is_one_step_rather_than_a_failure'
    },
    @{
        # BACKLOG 307. Walking InnerException is the whole chain for an ordinary exception and one
        # branch of a tree for an AggregateException - and the two readings this tool leans on both
        # fail several times at once. What a person got was "One or more errors occurred."
        Name = 'causes: a wrapper holding several failures gives all of them'
        File = 'src\Bws.Core\Causes.cs'
        From = '            if (level is AggregateException several && several.InnerExceptions.Count > 0)'
        To = '            if (level is AggregateException several && several.InnerExceptions.Count > 0 && false)'
        Test = 'CausesTests.A_wrapper_holding_several_failures_gives_all_of_them_rather_than_its_own_sentence'
    },
    @{
        # The other half, and the one that decides whether a healthy service is given up on: the
        # deadline a step is watched against. A step can be watched for up to a minute, and an hour
        # arriving on the wall clock is what a suspended virtual machine looks like from in here.
        # MISSED ON 2026-09-30 after the limit started counting from the last progress: the test's
        # entry rose at every look, so both ends of the comparison moved together. The test now has
        # two looks without a rise, which is where a wall clock jump breaks a healthy step.
        Name = 'plan: a deadline is measured with a ruler rather than a wall clock'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            var now = clock.Elapsed;'
        To = '            var now = clock.Now.TimeOfDay;'
        Test = 'PlanRunClockTests.A_clock_jumping_forward_does_not_give_up_on_a_service_that_is_still_working'
    },
    @{
        # The race the line above creates, which did not exist while a plan was built in the
        # handler: two asks can now be in flight, and the one that finishes second is not
        # necessarily the one that was asked second.
        Name = 'plan: an overtaken preview does not land on top of a later one'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = 'return ticket == _asks ? plan : null;'
        To = 'return ticket != 0 ? plan : null;'
        Test = 'PlanBuildingGuards.A_preview_overtaken_by_a_later_one_does_not_land_on_top_of_it'
    },
    @{
        # A guard already said the interrupt is on screen exactly while a run is - a statement about
        # VISIBILITY. Whether pressing it reaches anything was held by nothing until 2026-08-19, and
        # a button that looks right and does nothing is the worse of the two failures: somebody
        # presses it, watches the steps carry on, and has no way to tell whether the tool heard them.
        Name = 'window: pressing the interrupt reaches the run'
        File = 'src\Bws.Gui\MainWindow.xaml.cs'
        From = 'PlanPanel.InterruptRequest += (_, _) => AskTheRunToStop();'
        To = 'PlanPanel.InterruptRequest += (_, _) => { };'
        Test = 'CarryingGuards.Pressing_the_interrupt_reaches_the_run_rather_than_only_the_screen'
    },
    @{
        # BACKLOG 202, open since Krok 1 of packet 2: the most critical part of a plan - the order a
        # cascade comes down in - was held by three assertions and nobody had checked they could
        # fail. Cheaper now than it was, because the algorithm moved into DependentsFirst and both
        # the cascade and the selection ask it, so one mutation covers both.
        #
        # The candidate the backlog names. With All, a name is ready only once everything inside the
        # set that depends on it has gone; with Any over an empty set the answer is always false, so
        # nothing is ever ready and every name falls through to the cycle escape below - which hands
        # back the input order. That is precisely the order PlanBuilder writes about as "right by
        # accident and wrong on somebody else's machine at the worst moment".
        Name = 'plan: a cascade comes down dependants first, worked out rather than as it arrived'
        File = 'src\Bws.Core\Planning\DependentsFirst.cs'
        From = 'blockedBy[name].All(other =>'
        To = 'blockedBy[name].Any(other =>'
        Test = 'BulkPlanTests.An_entry_something_else_in_the_selection_needs_is_dealt_with_last'
    },
    @{
        # A term holds what it MATCHES and what it was WRITTEN as, and they answer different
        # questions - the values decide which entries come back, the spellings decide which chip is
        # lit. Folding the values while dropping the spellings gave a query that filtered on three
        # start types and admitted to one, which nothing but a clickable filter could see.
        Name = 'query: a repeated field keeps every spelling, not just the first'
        File = 'src\Bws.Core\Querying\QueryParser.cs'
        From = 'Written = [.. folded[position].Written, .. term.Written]'
        To = 'Written = folded[position].Written'
        Test = 'QueryMemberTests.Every_value_of_a_repeated_field_is_carried_rather_than_the_first'
    },
    @{
        # THE CASE THE SYSTEM REPORTS BY NOT FAILING. The manager resolves a description out of a
        # binary's resources, and when the resource is missing the call SUCCEEDS and hands the
        # indirection back. Flattening that to absent would say "this entry has no description"
        # about eight entries of 809 that have one nobody could read - and would compare clean in a
        # snapshot against a machine where it resolved.
        Name = 'description: an unresolved indirection is a failed read rather than an absent one'
        File = 'src\Bws.Core\ServiceDescription.cs'
        From = "        ['@', ..] => Reading<string>.Denied(ResourceNotFound, ManagerTerms.Describe(ResourceNotFound)),"
        To = "        ['@', ..] => Reading<string>.Absent(),"
        Test = 'ServiceDescriptionTests.An_unresolved_indirection_is_a_failed_read_rather_than_a_description'
    },
    @{
        # A LATENT FAULT THE DESCRIPTION EXPOSED. A wildcard is anchored at both ends and a dot does
        # not cross a newline by default, so *word* against a two-line value silently matched
        # NOTHING. No field could carry a line break until the description arrived, and two entries
        # of 819 on this machine have one.
        Name = 'query: a wildcard reaches past a line break in a value'
        # Re-anchored 2026-08-26: QueryPatterns moved out of QueryValues.cs into its own file
        # when the size ratchet fired on a comment added there.
        File = 'src\Bws.Core\Querying\QueryPatterns.cs'
        From = 'Shared | RegexOptions.NonBacktracking | RegexOptions.Singleline,'
        To = 'Shared | RegexOptions.NonBacktracking,'
        Test = 'QueryOverSpecimensTests.A_wildcard_reaches_past_a_line_break_in_a_value'
    },
    @{
        Name = 'window: a failed reading is reported instead of taking it down'
        File = 'src\Bws.Gui\ViewModels\Readings.cs'
        From = 'Incomplete = true;'
        To = 'Incomplete = false;'
        Test = 'MainViewModelTests.A_manager_that_will_not_open_is_reported_instead_of_taking_the_window_down'
    },
    @{
        # A broad catch appearing somewhere that never argued for one. The list is the
        # deliberate act, and this proves the list is read rather than admired.
        Name = 'broad catch: a new one has to be argued for'
        File = 'src\Bws.Core\SecondPass.cs'
        From = '        var files = Distinct(entries);'
        To = '#pragma warning disable CA1031' + [char]10 + '#pragma warning restore CA1031' + [char]10 + '        var files = Distinct(entries);'
        Test = 'BroadCatchGuards.Every_broad_catch_is_in_a_place_that_argued_for_one'
    },
    @{
        Name = 'plan: a switch on the wrong verb is refused'
        # Followed the belonging table to OptionSurface.cs on 2026-08-02, when adding help and
        # version pushed CommandLine.cs past the size ratchet and the table moved out whole.
        # The registry said STALE rather than passing, which is the verdict that earns this
        # tool its keep: an entry anchored on text that no longer exists proves nothing while
        # looking exactly like an entry that does.
        File = 'src\Bws.Cli\OptionSurface.cs'
        From = '("--note", [CommandKind.SnapshotCreate]),'
        To = '("--note", [CommandKind.SnapshotCreate, CommandKind.List]),'
        Test = 'UsageContractTests'
    },
    @{
        # Nobody looked, versus the machine would not let us. Two states this project spends
        # most of its rules keeping apart, arriving from the query engine as one number.
        # Followed Admissions into Sentences.cs on 2026-08-02, same split, same reason.
        # RE-ANCHORED 2026-09-23: UX-GUI-001 widened the condition to (needs & ~have), and the
        # mutation is still the same one - drop the guard entirely.
        # RE-ANCHORED 2026-10-06 (security report S-6): the counts arrive as one Narrowed and the
        # three reservation sentences moved into Sentences.Unjudged, which takes needs & ~have.
        Name = 'search: an unread family is not reported as a refusal'
        File = 'src\Bws.Gui\ViewModels\Sentences.cs'
        From = 'if (answer.Unreadable > 0 && unread == ExtraRead.None)'
        To = 'if (answer.Unreadable > 0)'
        Test = 'MainViewModelTests.Asking_about_signatures_says_nobody_read_them_rather_than_that_they_were_refused'
    },
    @{
        # UX-GUI-001, 2026-09-23: the guard above held the sentence back for every query needing a
        # second phase family, EVEN AFTER THE PASS HAD RUN - memory:>100MB said "nothing matches"
        # on a window without rights while 103 running services had refused their memory. The
        # mutation puts the old condition back.
        # RE-ANCHORED 2026-10-06: the condition now arrives as Unjudged's argument, so the old one
        # goes back in there - handing it the needs instead of what is still unread.
        Name = 'search: a refusal the pass brought back is admitted'
        File = 'src\Bws.Gui\ViewModels\Sentences.cs'
        From = 'notes.AddRange(Unjudged(answer, unread: needs & ~have));'
        To = 'notes.AddRange(Unjudged(answer, unread: needs));'
        Test = 'AdmissionTests.A_refusal_the_memory_pass_brought_back_is_admitted_beside_the_answer'
    },
    @{
        # The list stays when the query has a mistake - that is a decision a test holds - so the
        # sentence has to say the list is the previous answer, or the window pretends it is current.
        Name = 'answer line: a mistake says the list is the previous answer'
        File = 'src\Bws.Gui\ViewModels\Says.cs'
        From = '            : problem + " " + Texts.Of("gui.query.listIsPrevious");'
        To = '            : problem;'
        Test = 'AnswerLineTests.A_mistake_takes_the_line_under_the_box'
    },
    @{
        # The remainder of UX-GUI-001: with entries nobody could judge, the middle of an empty
        # list says "nothing that could be checked" ("could be read" until the review of PR #11).
        # The mutation keeps only the other count.
        # RE-ANCHORED 2026-10-06 (security report S-6): a third count joined the line.
        Name = 'empty list: nothing that could be checked, when entries could not be read'
        File = 'src\Bws.Gui\ViewModels\Says.cs'
        From = '        _partial = answer.Unreadable > 0 || answer.TooCostly > 0 || answer.Unvouched > 0;'
        To = '        _partial = answer.TooCostly > 0 || answer.Unvouched > 0;'
        Test = 'EmptyStateTests.Nothing_that_could_be_checked_matches_when_some_entries_could_not_be_read'
    },
    @{
        # The review of PR #11: an entry the expression ran out of time on was never checked
        # either, and the middle said "nothing matches". The mutation drops that count again.
        # RE-ANCHORED 2026-10-06 (security report S-6): a third count joined the line.
        Name = 'empty list: nothing that could be checked, when the expression ran out of time'
        File = 'src\Bws.Gui\ViewModels\Says.cs'
        From = '        _partial = answer.Unreadable > 0 || answer.TooCostly > 0 || answer.Unvouched > 0;'
        To = '        _partial = answer.Unreadable > 0 || answer.Unvouched > 0;'
        Test = 'EmptyStateTests.Nothing_that_could_be_checked_matches_when_the_expression_ran_out_of_time'
    },
    @{
        Name = 'search: text between slashes is a pattern and nothing else is'
        File = 'src\Bws.Core\Querying\QueryValueReader.cs'
        From = '        var pattern = value.WithEscapes(1, value.Length - 2);'
        To = '        var pattern = value.WithEscapes(0, value.Length);'
        Test = 'QueryForTheWindowTests.A_bare_word_between_marks_is_an_expression'
    },
    @{
        # Pointed at the parity check on purpose. The unit tests would catch a broken reading too,
        # and the claim being proved is the other one: that one query asked of both interfaces
        # really does compare them.
        #
        # Quoting is the mutation because it is the documented way OUT of the pattern reading -
        # QueryParser says quotes take the special meaning off the slashes. So the window starts
        # searching for the four characters /^w/ while the terminal still reads an expression, and
        # the two interfaces disagree about one query, which is exactly what this test is for.
        Name = 'parity: the window reads the marks the way the terminal does'
        File = 'src\Bws.Gui\ViewModels\MainViewModel.cs'
        # Re-anchored 2026-09-28: Apply takes the parse kept beside the text (G-4).
        From = '        var parsed = AsTyped().Parsed;'
        To = '        var parsed = QueryParser.Parse("\"" + _queryText + "\"", input: QueryInput.BeingTyped);'
        Test = 'QueryParityContractTests.The_window_and_the_terminal_read_the_same_marks_the_same_way'
    },
    @{
        # Followed HideDrivers into Sentences.cs on 2026-08-02, out of it again on 2026-08-11 when
        # the switch stopped editing text by hand and started going through QueryMembers with every
        # other chip, and into Scopes.cs on 2026-08-19 when it stopped being a chip at all.
        #
        # THE MUTATION IS THE SAME AND WHAT IT PROVES IS NOT. While the switch WAS the member there
        # was nothing to check: the window and the terminal were handed the same string. The window
        # composes a query from a scope now, and nobody ever sees that string - so this is the one
        # place a scope quietly meaning kernelDriver would show up. `docs/07` says type:driver covers
        # both kinds deliberately, and half a scope is a window that hides file system drivers from
        # somebody who asked to see drivers.
        Name = 'parity: a scope selects what its written member selects'
        File = 'src\Bws.Gui\ViewModels\Scopes.cs'
        From = 'internal const string DriverValue = "driver";'
        To = 'internal const string DriverValue = "kernelDriver";'
        Test = 'QueryParityContractTests.Each_scope_selects_what_the_written_member_selects'
    },
    @{
        # The file somebody keeps for months, replaced without a word. This was the state of
        # the product until 2026-08-02 - verified by overwriting a file holding the words
        # "this is not a snapshot" and getting exit code 0 for it.
        # RE-ANCHORED 2026-08-03, and the reason is worth more than the entry. It used to remove
        # the early check in Program.cs and came back MISSED the moment a second check went in
        # after the file name is worked out - because the behaviour now has two gates and taking
        # one away changes nothing. MISSED was the honest verdict: the mutation no longer removed
        # the behaviour it names. It now removes the gate that actually decides.
        # TEST MOVED 2026-10-06, security report S-8: the integration test wrote a file that is NOT a
        # snapshot, and since that day such a file is refused before this gate is reached - so the
        # old test would pass with the gate gone. The gate now decides only for a real snapshot, and
        # the unit test hands it one.
        Name = 'snapshot: an existing file is not overwritten without being told'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '        if (!force)'
        To = '        if (!force && false)'
        Test = 'SnapshotTargetTests.A_snapshot_is_not_replaced_without_force'
    },
    @{
        # The rule that costs 21 053 ms and a set of credentials when it is not there. The
        # mutation inverts the policy rather than deleting it, so both halves are exercised:
        # Skip starts following and Follow starts skipping.
        Name = 'network: a path on another machine is not asked about'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        # Re-anchored 2026-10-05 (stability R-3): every place a candidate can mean is asked about on
        # its own now, because a bare name searched along PATH can meet a share among local folders.
        From = 'var offLimits = NetworkPaths == NetworkPaths.Skip && NetworkPath.LeavesThisMachine(place);'
        To = 'var offLimits = NetworkPaths == NetworkPaths.Follow && NetworkPath.LeavesThisMachine(place);'
        Test = 'BinaryPathResolverTests.A_path_on_another_machine_is_not_asked_about_at_all'
    },
    @{
        # THE MUTATION IS THE CODE THAT STOOD HERE UNTIL 2026-09-08, which is why this entry is
        # worth more than a made-up break: it puts the real defect back. ExpandEnvironmentVariables
        # reads the block THIS process started with, and that block carries the signed-in user's
        # variables over the machine's - so one entry could resolve to two different files for two
        # people, and their snapshots would differ with nothing on the machine changed.
        #
        # Verified by hand before this entry was written: with the line below restored, exactly the
        # two cases of the named test fail and the other 35 in the file stay green. The measurement
        # that made the fix safe is in the method's own comment - 270 of 786 entries carry a percent
        # sign here and all 270 expand identically under both rules, so nothing on this machine
        # moved. What moved is the machine where TEMP is the user's rather than the system's.
        Name = 'resolving: a percent name means what the manager would see, not what we would'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        # Re-anchored 2026-10-05: the expansion moved to ManagerEnvironment with the machine's PATH.
        From = '                value = ManagerEnvironment.Expand(value, WindowsDirectory);'
        To = '                value = Environment.ExpandEnvironmentVariables(value);'
        Test = 'BinaryPathResolverTests.The_Windows_directory_a_percent_name_means_is_the_one_handed_in'
    },
    @{
        # BOTH OF THE NEXT TWO MUTATE THE LEAK RATHER THAN THE GUARD, and that is the only way
        # they can prove anything. A guard looking for private data in a repository that has
        # none passes whatever you do to it - break its pattern and it still finds nothing. So
        # the mutation puts the leak in, and the guard has to notice.
        #
        # THE PLANTED PATH IS GLUED FROM TWO PIECES, SINCE 2026-10-16. This file joined version control
        # that day and is swept by the very guard this entry proves - so a path written out whole here
        # was itself a leak in a published file, and the guard said so on the first run. The value the
        # mutation writes is unchanged, byte for byte. Only the text of this file stopped having the
        # shape.
        Name = 'publishing: a home directory written into a published file is refused'
        File = 'src\Bws.Core\CoreAssembly.cs'
        From = '    public const string Name = "Bws.Core";'
        To = '    public const string Name = "Bws.Core"; // built from D:\' + 'Users\someone\src'
        Test = 'PublicSurfaceGuards.No_shape_that_belongs_to_a_person_is_written_into_a_published_file'
    },
    @{
        # The obligation, not the tidiness: the MIT licence grants what it grants on condition
        # that its notice travels with the copies. A package added to a shipped project arrives
        # with no prompt, so this is the thing that asks.
        Name = 'publishing: a shipped package missing from the notices is refused'
        File = 'THIRD-PARTY-NOTICES.md'
        # ASCII only in this anchor, deliberately. The first version reached into the copyright
        # holder's name, which carries accented letters, and came back STALE - Windows PowerShell
        # reads a file with no byte order mark differently from how the text was written, so the
        # two sides stopped being the same string without either being wrong.
        # NO VERSION IN THIS ANCHOR SINCE 2026-11-02, after it went stale twice for the same reason:
        # re-anchored on 2026-10-27 when the analyser moved to 3.0.313, and stale again when it moved
        # to 3.0.317. The rule is at 'dependencies: a package in a shipped project is refused' - an
        # anchor must not contain a number somebody else maintains. The package's name is ours.
        From = '| Meziantou.Analyzer '
        To = '| An analyser '
        Test = 'LicenceNoticeGuards.Every_package_that_ships_is_named_in_the_notices'
    },
    @{
        # --timeout caps the watching, never the manager's own answer, and until 2026-08-04
        # nothing said so when the two came apart: `bws start X --timeout 1` ran 30 450 ms on
        # Windows Server 2025 and looked like a switch doing nothing.
        #
        # The mutation inverts the gate rather than deleting the test, so both halves are
        # exercised at once - a step that failed late stops being named, and a step that gave
        # up at the ceiling starts being named. The entry points at the first, which is the
        # one the sentence exists for.
        Name = 'plan: a step that ran past the ceiling is said out loud'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        [.. Results.Where(result => result.Answered > Ceiling.TotalMilliseconds)];'
        To = '        [.. Results.Where(result => result.Answered < Ceiling.TotalMilliseconds)];'
        Test = 'PlanRunCeilingTests.A_step_that_ran_past_the_ceiling_is_named'
    },
    @{
        # THE ENTRY WORTH HAVING OUT OF THE THREE, because the mutation is the implementation
        # somebody would reach for. Reversing the steps one at a time instead of asking each entry
        # where it started and where it ended tells whoever restarted a service to stop it - the
        # two steps of a restart cancel out. Dangerous advice, on the commonest write this tool
        # performs, printed in the same calm voice as the correct answer.
        Name = 'plan: a restart that ended where it began offers no way back'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '            .Where(move => Before(move.Value.First) != After(move.Value.Last))'
        To = '            .Where(move => true)'
        Test = 'PlanReversalTests.A_restart_that_ended_where_it_began_says_nothing'
    },
    @{
        # A stop cascade takes the dependants down first, so putting it back starts the entry they
        # depend on first. Handed back in the order they happened, the first line is one the
        # manager refuses - a way out that does not work is worse than admitting there is none.
        Name = 'plan: the way back is handed over in the reverse order'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        # RE-ANCHORED 2026-09-24: the sort grew a second key (a setting goes back before its
        # entry's own move) and went over several lines. The swap it makes is unchanged.
        From = '            .OrderByDescending(one => one.When)'
        To = '            .OrderBy(one => one.When)'
        Test = 'PlanReversalTests.A_cascade_hands_the_commands_back_in_the_reverse_order'
    },
    @{
        # A timed out step is not a failed one: the manager took the request and the entry may have
        # arrived after we stopped watching. Dropping it here would go quiet about an entry
        # somebody was left holding, which is the direction of error that costs the most.
        Name = 'plan: a step that timed out still counts as having moved the entry'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '                && result.Outcome != StepOutcome.TimedOut'
        To = '                && true'
        Test = 'PlanReversalTests.A_step_that_timed_out_counts_as_having_moved_the_entry'
    },
    @{
        # CreateProcess appends .exe to a name with no extension, and until 2026-08-04 the
        # resolver did not - so a service written `svchost -k TSLicensing` was reported as
        # having lost its binary while it was running. Found on Windows Server 2025, which has
        # one such entry, on a project written against a machine that has none.
        #
        # The mutation empties the fallback rather than removing the branch. Removing it would
        # leave an `if` whose body is gone, and the lesson from the last batch is to mutate the
        # value, not the shape - this yields the same candidate twice, which is a no-op with
        # nothing for the compiler to object to.
        #
        # Reddens exactly one test. Nothing_is_appended_to_a_name_that_already_carries_an_extension
        # stays green under it, on purpose: that one asserts the absence and the absence is what
        # the mutation produces.
        Name = 'path: a command with no extension resolves to the exe Windows would run'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        # Re-anchored 2026-10-05: one more level of indentation, inside the resolver's Asking.
        From = '                yield return place + ".exe";'
        To = '                yield return place;'
        Test = 'BinaryPathResolverTests.A_command_naming_no_extension_runs_the_exe_Windows_appends_to_it'
    },
    @{
        # The expensive half. This one opens and reads the file rather than asking whether it
        # is there, so losing it turns a listing into a file transfer over somebody's share.
        Name = 'network: the second pass does not open a file on another machine'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = '        networkPaths == NetworkPaths.Skip && NetworkPath.LeavesThisMachine(file);'
        To = '        networkPaths == NetworkPaths.Follow && NetworkPath.LeavesThisMachine(file);'
        Test = 'BinaryPathResolverTests.The_second_pass_does_not_open_a_file_on_another_machine_either'
    },
    @{
        # The defect exactly as it shipped: "could not read" drawn as a whole ring, separated from
        # "stopped" by two points of grey per channel at eight pixels across. The owner found it by
        # asking what the dots meant, which is the only instrument that had ever looked at them.
        Name = 'marks: an unreadable value is not drawn like a value that was read'
        # Moved with the marks into Themes/Cells.xaml on 2026-08-12 (backlog 166), and on again
        # into Themes/Marks.xaml on 2026-08-25 when the markup ratchet asked Cells.xaml for a seam.
        File = 'src\Bws.Gui\Themes\Marks.xaml'
        From = @'
                <Setter Property="StrokeDashArray" Value="{StaticResource ShapeUnreadableOutline}" />
                <Setter Property="ToolTip" Value="{DynamicResource gui.start.mark.unknown}" />
'@
        To = @'
                <Setter Property="ToolTip" Value="{DynamicResource gui.start.mark.unknown}" />
'@
        Test = 'MarkDistinctionGuards.The_mark_for_something_nobody_could_read_is_a_broken_ring'
    },
    @{
        Name = 'silent catch: a new catch that drops what it caught is counted'
        File = 'src\Bws.Core\Clock.cs'
        From = '    public void Wait(TimeSpan duration) => Thread.Sleep(duration);'
        To = '    public void Wait(TimeSpan duration)' + [char]10 + '    {' + [char]10 + '        try { Thread.Sleep(duration); } catch (ThreadInterruptedException) { }' + [char]10 + '    }'
        Test = 'SilentCatchGuards.Every_catch_that_drops_what_it_caught_is_counted_file_by_file'
    },
    @{
        # Found by the property test on the day it was written, not by reading the code.
        #
        # Note what is NOT mutated here: removing the null check itself does not compile, because
        # the nullable analysis then refuses the dereference two lines down. That half of the
        # behaviour is held by the compiler, which is stronger than a test and worth knowing.
        # What a test has to hold is the other half - that a refusal hands back a reason and no
        # snapshot, never both.
        Name = 'snapshot: a damaged file gives back a reason and no snapshot'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        # Re-anchored 2026-08-04: the sentence this used to hang on moved to Snapshot.MissingParts,
        # so the anchor now takes the branch with it. The behaviour is unchanged - what is mutated
        # is still the line that keeps a refused read from handing back a snapshot as well.
        From = @'
        if (snapshot.MissingParts(out failure))
        {
            snapshot = null;
'@
        To = @'
        if (snapshot.MissingParts(out failure))
        {
'@
        Test = 'ParserPropertyTests.Reading_a_snapshot_never_fails_in_a_way_it_did_not_plan_for'
    },
    @{
        Name = 'dependencies: a package in a shipped project is refused'
        File = 'src\Bws.Core\Bws.Core.csproj'
        # A package that really exists, so the restore succeeds and the guard is what fails.
        # The first attempt named an invented one and came back BROKEN - a failed restore is
        # not a caught mutation.
        #
        # THE ANCHOR CARRIED THE VERSION NUMBER UNTIL 2026-09-22 AND WENT STALE THE FIRST TIME A
        # BOT MOVED IT. Dependabot's second pull request took CsWin32 from 0.3.298 to 0.3.333 in
        # this file, and this entry stopped matching anything - so the guard it exercises had no
        # canary at all and nothing said so until stale-check was next run. It is the only entry
        # of the 558 that ever anchored on a version, checked the day it was fixed, and the rule
        # it leaves behind is worth more than the fix: AN ANCHOR MUST NOT CONTAIN A NUMBER
        # SOMEBODY ELSE MAINTAINS. The name of the package is ours to keep, its version is not.
        From = '<PackageReference Include="Microsoft.Windows.CsWin32"'
        To = '<PackageReference Include="CsCheck" Version="4.7.0" />' + [char]10 + '    <PackageReference Include="Microsoft.Windows.CsWin32"'
        Test = 'DeclaredReferenceGuards.A_shipped_project_takes_only_the_packages_it_is_allowed'
    },
    @{
        # Found by tools/user-journey/journey.ps1 on its first run and shrunk to one character
        # by the property test. Nothing else in the project had anything to say about it: the
        # query parsed, nothing threw, and the answer was the whole machine.
        Name = 'query: a member that says nothing is refused rather than dropped'
        File = 'src\Bws.Core\Querying\QueryParser.cs'
        From = 'if (body.Length == 0 || body.Text.All(character => character == ''!''))'
        # Not `if (false)`, which was tried first and came back BROKEN: warnings are errors here
        # and a constant condition makes the block unreachable. A comparison that never holds
        # keeps the compiler quiet and removes the behaviour just as completely.
        To = 'if (body.Length == -1)'
        Test = 'QueryParserTests.A_word_of_nothing_but_exclamation_marks_is_a_mistake'
    },
    @{
        # Ctrl+C copying NOTHING while reporting success is the silence rule 8 forbids, arriving
        # through a shortcut. Until 2026-08-17 nothing checked it, because a sentence in
        # WindowGuards said the clipboard could not be tested from here. It can.
        Name = 'window: Ctrl+C copies the entry rather than quietly copying nothing'
        File = 'src\Bws.Gui\MainWindow.Keyboard.cs'
        #
        # RE-ANCHORED 2026-08-18, packet 2 of `S7`. The handler used to reach into Chosen for the one
        # chosen row. Copying moved out of that class when the grid started taking more than one row,
        # so this moved with it - and stale-check reported the old anchor in seconds, before the
        # mutation run itself would have.
        From = 'return Copy(Copying.Everything);'
        To = 'return Copy(rows => string.Empty);'
        Test = 'CopyingAndPanelGuards.Control_C_copies_the_whole_entry_or_says_it_could_not'
    },
    @{
        # Rule 8 where it is easy to think it does not apply: a copy that quietly did nothing
        # leaves somebody pasting the previous thing into a command that stops a service.
        # Followed Problem into Says.cs on 2026-08-05, when the empty states arrived and
        # everything the window SAYS became one object.
        Name = 'window: an action that could not happen is said out loud'
        File = 'src\Bws.Gui\ViewModels\Says.cs'
        # Re-anchored 2026-08-13 at S6d3, when a third sentence joined this line: what a kept
        # column layout could not give the window. The mutation is unchanged in meaning - the
        # refusal stops being said - and the layout note stays where it is so that this entry
        # keeps proving one thing rather than two.
        #
        # RE-ANCHORED AGAIN 2026-09-23 (UX-GUI-002): the query's mistake left this line for one of
        # its own under the search box, so the refusal and the layout note are all that is left.
        From = @'
    public string Problem => _refusal.Length > 0 ? _refusal : _layout;
'@
        To = @'
    public string Problem => _layout;
'@
        Test = 'RefusalTests.A_refusal_is_shown_rather_than_swallowed'
    },
    # ---- The two directions of a disagreement, backlog 170 and 172, 2026-08-18 ----
    @{
        # Widening this to any start type is the mistake the decision refused: the entry would then
        # be reported as running-while-disabled for every Manual service that happens to be up,
        # which is most of a machine. It is the shape a boolean takes when somebody makes it answer
        # a second question.
        Name = 'mismatch: running while disabled means DISABLED, not any start type'
        File = 'src\Bws.Core\ScmEntry.cs'
        From = 'StartType.Value == Core.StartType.Disabled && Status == EntryStatus.Running'
        To = 'Status == EntryStatus.Running'
        Test = 'ScmEntryTests.A_disabled_entry_that_is_running_anyway_is_its_own_signal'
    },
    @{
        # An entry that agrees with itself has to answer ABSENT, not present-with-no-symbols - and
        # this was the first version's actual fault rather than an invented one. Present makes
        # `mismatch:any` match every entry anybody could judge, including the eight hundred that are
        # fine, because `any` is asked of the OUTCOME rather than of the symbols. A filter that
        # filters nothing looks exactly like one that worked.
        Name = 'mismatch: an entry that agrees with itself is absent, not present with nothing'
        File = 'src\Bws.Core\Querying\QuerySymbols.cs'
        # Re-anchored 2026-08-26: the line it named was rewritten when absent stopped being folded
        # in with not-read - backlog 235. The claim it holds is unchanged, so only the anchor moved.
        From = '        return disagrees ? ReadOutcome.Present : ReadOutcome.Absent;'
        To = '        return ReadOutcome.Present;'
        Test = 'MismatchQueryTests.Any_covers_both_directions_and_none_covers_neither'
    },
    # ---- Rule 1 of the untouchable rules, backlog 34, 2026-08-18 ----
    @{
        # The writer built into a variable of its own instead of straight into the plan. It still
        # compiles, still runs, and is exactly the first step towards a call that skips the plan -
        # which is how this rule is described as eroding: one exception at a time, each reasonable.
        # Re-anchored 2026-10-27: the runner reads the process again before an ending (R05).
        Name = 'plan: the writer is never held loose, only handed to a plan'
        File = 'src\Bws.Cli\Execution.cs'
        From = '            return new PlanRunner(new WindowsScmControl(), new SystemClock(), new WindowsEndingFactsReader()).Run('
        To = '            var loose = new WindowsScmControl();' + [char]13 + [char]10 + '            return new PlanRunner(loose, new SystemClock(), new WindowsEndingFactsReader()).Run('
        Test = 'PlanOnlyGuards.Every_writer_that_is_built_goes_straight_into_a_plan_runner'
    },
    @{
        # INJECTS rather than breaks, the same shape as the privacy guards, and for the same reason:
        # the list of places allowed to build the writer has exactly one entry on a healthy tree, so
        # there is nothing to break. What proves it is a SECOND place appearing.
        #
        # A discard rather than an unused local, because this build treats warnings as errors and a
        # mutation that fails to compile reports itself as uncaught while proving nothing.
        Name = 'plan: a second place building the writer is refused'
        File = 'src\Bws.Cli\SnapshotCreateCommand.cs'
        From = '        var target = SnapshotFiles.Target(options.Path, snapshot.Metadata);'
        To = '        _ = new WindowsScmControl();' + [char]13 + [char]10 + '        var target = SnapshotFiles.Target(options.Path, snapshot.Metadata);'
        Test = 'PlanOnlyGuards.The_writer_is_only_ever_built_where_a_plan_will_carry_it'
    },
    @{
        # The order of the questions is the answer here. Asked after the others, a failed reading
        # comes out as "nothing matched" - the window blaming the person for the machine.
        Name = 'empty state: a failed reading is not blamed on the query'
        File = 'src\Bws.Gui\ViewModels\ListState.cs'
        From = '        if (failed)'
        To = '        if (failed && shown > 0)'
        Test = 'EmptyStateTests.A_reading_that_failed_says_so_rather_than_blaming_the_query'
    },
    @{
        # The sentence this pair was built for. It existed, was translated, shipped, and reached
        # no screen - a window that knew the list was short and said nothing, which is the one
        # thing rule 8 forbids.
        # RE-ANCHORED 2026-09-23 (UX-GUI-009): the sentence is its own piece now rather than the
        # first note in a list, so the condition became the choice of a value. Same meaning - the
        # sentence stops being said while the rights are missing.
        # RE-ANCHORED 2026-10-06 (security report S-2): the sentence moved into Sentences.Rights, which
        # also says what an elevated session carries. Same meaning again - without rights, silence.
        # RE-ANCHORED 2026-10-06 (security report S-9): Rights became statements when it gained the
        # translation left out. Same meaning a third time.
        Name = 'admissions: a session without rights is told the list is short'
        File = 'src\Bws.Gui\ViewModels\Sentences.cs'
        From = '        if (!elevated)'
        To = '        if (!elevated && settings.Count < 0)'
        Test = 'AdmissionTests.A_session_without_administrator_rights_is_told_the_list_is_short'
    },
    @{
        # THE ANCHOR MOVED ON 2026-08-13 and the entry is unchanged in what it claims. This method
        # stopped announcing unconditionally - it now works the two answers out first, compares, and
        # says nothing when neither moved - so the assignment this mutates is to a local.
        Name = 'count line: a narrowed list is marked as narrowed'
        File = 'src\Bws.Gui\ViewModels\Says.cs'
        From = '        var narrowed = shown != everything;'
        To = '        var narrowed = false;'
        Test = 'EmptyStateTests.The_window_knows_when_a_query_is_holding_entries_back'
    },
    # ---- Added 2026-08-03, after an audit that ran the tool rather than reading it ----
    #
    # Three faults, and every one of them was a CRASH rather than a wrong
    # answer - which is why none of the five hundred tests then existing had anything to say
    # about them. A test asserts about a result, and there was no result.
    @{
        # Refusing must be the parser's answer, not an exception. Before 2026-08-03 a wildcard
        # of about a thousand parts ended the process with exit code 0xE0434352 and a stack
        # trace, in the command line tool and - on the same code path, from a binding, on every
        # keystroke - in the window.
        Name = 'query: a wildcard too big for the engine is refused, not thrown over'
        File = 'src\Bws.Core\Querying\QueryPatterns.cs'
        From = @'
            compiled = null;
            failure = refused.Message;

            return false;
'@
        To = @'
            compiled = null;
            failure = refused.Message;

            return true;
'@
        Test = 'QueryParserTests.A_wildcard_too_big_for_the_engine_is_refused_rather_than_thrown_over'
    },
    @{
        # Measured before the check existed: a file with `"entries": [ null, ... ]` ended
        # `bws snapshot diff` with "Object reference not set to an instance of an object."
        Name = 'snapshot: an entry that is empty is refused, not thrown over'
        # Moved out of SnapshotJson.cs on 2026-08-04, when the rule became a question asked of a
        # Snapshot rather than of a file - the comparison engine needed the same answer.
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        # The condition itself cannot be mutated, and the first attempt proved it by coming back
        # BROKEN: weakening `if (entry is null)` leaves the compiler unable to prove the line
        # below is safe, and nullable warnings are errors here. So the verdict is mutated instead
        # of the test - the branch still runs, and stops saying the document is broken.
        From = @'
                failure = $"Entry {index + 1} is empty.";

                return true;
'@
        To = @'
                failure = $"Entry {index + 1} is empty.";

                return false;
'@
        Test = 'SnapshotTests.An_entry_that_is_empty_is_refused_rather_than_thrown_over'
    },
    @{
        # And a file naming one service twice ended it with "An item with the same key has
        # already been added", from inside a dictionary, naming neither of the two files.
        Name = 'snapshot: one service twice is refused, not thrown over'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'if (!seen.Add(entry.ServiceName))'
        To = 'if (!seen.Add(entry.ServiceName) && false)'
        Test = 'SnapshotTests.A_file_holding_one_service_twice_is_refused_rather_than_thrown_over'
    },
    @{
        # Names are folded because Windows folds them, and because the comparison engine matches
        # its two sides that way. An exact comparison here would let through the one file shape
        # the engine cannot handle - owner's decision, 2026-08-03.
        Name = 'snapshot: two names differing only in case are one service'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);'
        To = 'var seen = new HashSet<string>(StringComparer.Ordinal);'
        Test = 'SnapshotTests.Two_names_differing_only_in_case_are_one_service_to_this_reader'
    },
    @{
        # `bws list --query '""'` came back with the whole machine and a code of success, because
        # a member that produced no characters was dropped before anything could object to it.
        Name = 'query: a member that is only quotes is not dropped in silence'
        File = 'src\Bws.Core\Querying\QueryScanner.cs'
        From = 'if (text.Length == 0 && text.Blanks.Count == 0)'
        To = 'if (text.Length == 0)'
        Test = 'QueryParserTests.An_empty_pair_of_quotes_is_finished_and_says_nothing'
    },
    @{
        # And `name:""` the same way, one level down: the value was empty, which looked exactly
        # like a value somebody had not finished typing.
        # POINTED AT THE TYPING CASE SINCE 2026-08-03, and the move is the interesting part. It
        # used to name the test that parses finished text, and came back MISSED once finished
        # text started refusing anything that constrains nothing - the choke point caught the
        # empty quotes before this rule was reached, so removing this rule changed no outcome.
        #
        # The rule still earns its place, in the one situation the choke point deliberately stays
        # out of: a search box. `status:` is a member somebody has not finished. `name:""` is one
        # they closed, and no further keystroke turns it into something.
        Name = 'query: a value written as empty quotes is refused'
        File = 'src\Bws.Core\Querying\QueryScanner.cs'
        From = 'internal bool IsExplicitlyEmpty => Text.Length == 0 && Blanks is { Count: > 0 };'
        To = 'internal bool IsExplicitlyEmpty => Text.Length == 0 && Blanks is { Count: > 99 };'
        Test = 'QueryParserTests.An_empty_pair_of_quotes_is_finished_even_in_the_middle_of_typing'
    },
    @{
        # `ADR-19` broken a second time, and by a separator rather than by anything resembling a
        # network client. Windows parses a forward slash as a separator, so //server/share reaches
        # the same host as \\server\share - and this class is what stops an existence check
        # blocking for twenty one seconds while authenticating as whoever ran the tool.
        Name = 'network: a share written with forward slashes still leaves this machine'
        File = 'src\Bws.Core\NetworkPath.cs'
        From = "var value = path.TrimStart().Replace('/', '\\');"
        To = 'var value = path.TrimStart();'
        Test = 'BinaryPathResolverTests.What_counts_as_leaving_this_machine'
    },
    @{
        # `bws list --query --json` took --json as the text to search for, printed an empty table
        # and ended with code 0 - so a script asking for JSON got a human table and a green light.
        Name = 'cli: a switch is not swallowed as the value of another one'
        File = 'src\Bws.Cli\Arguments.cs'
        From = 'index + 1 >= arguments.Length || OptionSurface.IsOption(arguments[index + 1]);'
        To = 'index + 1 >= arguments.Length;'
        Test = 'UsageContractTests.A_switch_is_never_swallowed_as_the_value_of_another_one'
    },
    # ---- P2 of the same audit ----
    @{
        # Access denied was 5 out of the listing and -2147024891 out of a signature, and the
        # field's own documentation calls it "the system's own number", singular.
        Name = 'reading: one refusal carries one number'
        File = 'src\Bws.Core\Reading.cs'
        From = '((uint)code & 0xFFFF0000u) == 0x80070000u ? (int)((uint)code & 0xFFFFu) : code;'
        To = 'code;'
        Test = 'ReadingTests.One_refusal_carries_one_number_whichever_way_it_arrived'
    },
    @{
        # BACKLOG 235. A per-user template is automatic and never runs, because running is not what
        # it is for - a session copy runs beside it. Judged by the ordinary rule it looks exactly
        # like a service that failed to start, and it wore that accusation in three places at once
        # until 2026-08-26: bws show, the window column, and mismatch:stopped.
        #
        # Pointed at the family rather than deleted, because deleting the branch would also be
        # caught by a compiler warning about an unused field. Swapping which half of the family is
        # exempt is a change that compiles, runs, and is wrong - which is the only kind worth a
        # registry entry.
        Name = 'peruser: a template is not accused of failing to start'
        File = 'src\Bws.Core\ScmEntry.cs'
        From = '        if (PerUserRole == PerUserRole.Template)'
        To = '        if (PerUserRole == PerUserRole.Instance)'
        Test = 'ScmEntryTests.A_per_user_template_has_no_answer_to_whether_it_runs_against_its_start_type'
    },
    @{
        Name = 'mismatch: an absent half is an answer, not a failure to read'
        File = 'src\Bws.Core\Querying\QuerySymbols.cs'
        From = '        if (against.Outcome == ReadOutcome.NotRead || running.Outcome == ReadOutcome.NotRead)'
        To = '        if (against.Outcome != ReadOutcome.Present || running.Outcome != ReadOutcome.Present)'
        Test = 'MismatchQueryTests.A_per_user_template_agrees_with_itself_rather_than_being_unjudgeable'
    },
    @{
        # A text field asked about refused and not about unread, so an entry nobody looked at was
        # dropped from the result and never counted among the ones the answer is unsure about.
        Name = 'query: a field nobody read makes the answer say so'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = 'field.OutcomeOf(entry) is ReadOutcome.Denied or ReadOutcome.NotRead;'
        To = 'field.OutcomeOf(entry) is ReadOutcome.Denied;'
        Test = 'SignatureQueryTests.An_entry_nobody_read_the_signature_of_makes_the_answer_say_so'
    },
    @{
        # ADDED 2026-08-26 WITH THE GUARD IT BELONGS TO, and the reason it exists is that the
        # claim it holds USED TO BE HELD BY A STOPWATCH. Every pattern in
        # the language carried a fifty millisecond match timeout, so a wrong engine choice
        # surfaced as a timeout - which meant the guard went red when the machine was busy
        # rather than when the choice was wrong. Backlog 137 and 174, both of which blamed the
        # query. The timeout came off the linear engine and this holds what it held.
        #
        # This one is the mistake itself: the pattern a person typed sent to the backtracking
        # engine, where any input can make it run away over every entry on every keystroke.
        #
        # THE CEILING GOES BACK ON IN THE SAME BREATH, DELIBERATELY. Flipping the engine while
        # leaving the timeout infinite would hand (a+)+b to a backtracking engine with no net,
        # and the run would hang instead of failing - which is the exact outcome this whole
        # script exists to avoid.
        Name = 'query: a pattern somebody typed goes to the engine that cannot run away'
        File = 'src\Bws.Core\Querying\QueryPatterns.cs'
        From = @'
                Shared | RegexOptions.NonBacktracking,
                Regex.InfiniteMatchTimeout);
'@
        To = @'
                Shared,
                Ceiling);
'@
        Test = 'QueryEngineChoiceTests.A_pattern_the_linear_engine_can_take_is_given_to_it'
    },
    @{
        # And the half that must NOT be taken away. A backreference is a thing somebody meant,
        # so it is served by the ordinary engine - where the time limit is the only net there
        # is. Take it off and a saved query with a backreference stops the window rather than
        # answering it.
        #
        # Safe to run because the named test only compiles the pattern and never matches with
        # it. The test that DOES match one of these is filtered out.
        Name = 'query: the backtracking fallback keeps the only net it has'
        File = 'src\Bws.Core\Querying\QueryPatterns.cs'
        From = '            compiled = new Regex(pattern, Shared, Ceiling);'
        To = '            compiled = new Regex(pattern, Shared, Regex.InfiniteMatchTimeout);'
        Test = 'QueryEngineChoiceTests.A_pattern_the_linear_engine_refuses_falls_back_and_keeps_its_time_limit'
    },
    @{
        # ADR-18 asks for quarantine rather than deletion, and until 2026-08-03 the code that
        # does it had no caller in the product - tested, green, and never run.
        # RE-ANCHORED 2026-10-06, security report S-8, owner's decision: what cannot be read back as a
        # snapshot is no longer moved aside so it can be replaced - it is refused and left where it is,
        # with --force too. Same claim, kept harder: the file survives. The mutant gives --force back
        # its old reach over any file.
        Name = 'snapshot: what cannot be read back is kept rather than replaced'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '        if (WhyNotASnapshot(target) is { } why)'
        To = '        if (!force && WhyNotASnapshot(target) is { } why)'
        Test = 'SnapshotTargetTests.A_file_that_is_not_a_snapshot_is_refused_with_or_without_force_and_left_where_it_is'
    },
    @{
        # The other side. Keeping a copy of every snapshot somebody deliberately replaced would
        # fill their directory with files they never asked for.
        # RE-ANCHORED 2026-10-06 with the rule above: a snapshot this build reads is still replaced
        # with --force, and the mutant takes that away by calling every file not a snapshot.
        Name = 'snapshot: a readable snapshot is replaced rather than kept'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        # RE-ANCHORED 2026-10-27: the text is read through TryReadText since logic report S01.
        From = '            return SnapshotJson.TryRead(content, out _, out var failure)'
        To = '            return SnapshotJson.TryRead(content, out _, out var failure) && false'
        Test = 'SnapshotTargetTests.A_snapshot_is_replaced_with_force'
    },
    @{
        # Security report S-8, 2026-10-06: the question "is this a snapshot" was asked by reading the
        # whole file into one string. Measured with the shipped 0.3.0 - 1.5 GB of zeros with --force
        # ended after 4045 ms with code 1 and "Insufficient memory". Load had the ceiling, this did not.
        Name = 'snapshot: a file at the target too big to be one is not read to find out'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        # RE-ANCHORED 2026-10-27 (logic report S02): asked of the open file, which the target's question
        # shares with every read - so the mutant reads sixty five megabytes and calls them not a snapshot.
        From = '        if (stream.Length > Biggest)'
        To = '        if (stream.Length > long.MaxValue)'
        Test = 'SnapshotTargetTests.A_file_too_big_to_be_a_snapshot_is_refused_by_its_size_before_it_is_read'
    },
    # ---- P3, and the repair that closed a family rather than a shape ----
    @{
        # Three spellings of one fault were repaired by naming them - !!!, then the empty pair of
        # quotes - and each time the next turned up within the hour. This stops naming spellings.
        Name = 'query: text that constrains nothing is refused once nobody is typing it'
        File = 'src\Bws.Core\Querying\QueryParser.cs'
        From = 'if (input is QueryInput.Finished && problems.Count == before)'
        To = 'if (input is QueryInput.BeingTyped && problems.Count == before)'
        Test = 'QueryParserTests.The_same_text_is_a_mistake_once_nobody_is_typing_it_any_more'
    },
    @{
        # The last one used to win in silence, so --query a --query b searched for b.
        #
        # In Refusals.cs since 2026-08-25, where every check about what somebody typed moved when
        # the size ratchet asked Program.cs for a seam a second time.
        Name = 'cli: an option given twice is refused'
        File = 'src\Bws.Cli\Refusals.cs'
        From = 'if (options.Repeated.Count > 0)'
        To = 'if (options.Repeated.Count > 99)'
        Test = 'UsageContractTests.An_option_given_twice_is_refused_rather_than_quietly_halved'
    },
    @{
        # The narrow answer to MA0002, which is switched off with a measurement beside it. A
        # dictionary keyed by a service name and left to the default silently fails to match two
        # spellings of one service - rule 3 of the untouchable list, one layer down.
        Name = 'comparer: a collection over string keys says how the keys compare'
        File = 'src\Bws.Core\SecondPass.cs'
        From = 'var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);'
        To = 'var seen = new HashSet<string>();'
        Test = 'ComparerGuards.Every_collection_over_string_keys_says_how_the_keys_compare'
    },
    @{
        # 297 entries reported as changed by a file compared against itself, because the bytes
        # had been re-encoded and the reader substituted rather than refused.
        Name = 'snapshot: bytes that are not UTF-8 are refused, not guessed at'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = 'new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),'
        To = 'new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false),'
        Test = 'SnapshotContractTests.A_snapshot_that_is_not_utf8_is_refused_rather_than_guessed_at'
    },
    @{
        # The other side: a mark is honoured, so a snapshot something else saved as UTF-16 still
        # reads. Without this, a repair that simply refused anything unusual would pass above.
        Name = 'snapshot: a byte order mark is still honoured'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        # RE-ANCHORED 2026-10-27 (logic report S01): the mark is read by this build now, not by the
        # reader, so the mutant reads a file marked as UTF-16 as UTF-8.
        From = '[0xFF, 0xFE, ..] => (new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true), 2),'
        To = '[0xFF, 0xFE, ..] => (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), 2),'
        Test = 'SnapshotFileTests.A_whole_snapshot_behind_any_mark_a_reader_knows_is_read'
    },
    # The kept column layout, S6d3, 2026-08-13: the first file this product writes for a person rather
    # than for a machine, so a way it can come back wrong while the window looks entirely normal is the
    # shape of fault nobody investigates.
    @{
        # RE-ANCHORED 2026-12-07 (saved searches): the schema gate moved into the core.
        Name = 'layout: a schema this build does not read is refused rather than guessed at'
        File = 'src\Bws.Core\PreferencesDocument.cs'
        From = '        if (version > CurrentSchemaVersion || version < OldestSchemaVersionRead)'
        To = '        if (version > CurrentSchemaVersion + 1000)'
        Test = 'ColumnLayoutGuards.A_layout_from_another_schema_is_refused_by_number_rather_than_by_damage'
    },
    @{
        # Quarantine rather than overwrite - ADR-18. The mutation keeps the refusal and drops the
        # moving aside, which is the half that cannot be seen from inside the window.
        Name = 'layout: a file that will not parse is moved aside rather than left to be overwritten'
        File = 'src\Bws.Gui\PreferencesFile.cs'
        From = 'return reading.Unreadable is null ? reading : reading with { MovedAside = Aside() };'
        To = 'return reading;'
        # Followed the test into PreferencesFileGuards on 2026-08-13, when the size ratchet split
        # the class at the same seam the product has: what a layout means, and where it lives.
        Test = 'PreferencesFileGuards.An_unreadable_file_is_moved_aside_with_its_content_intact'
    },
    @{
        # THE NARROW EXCEPTION PUT BACK TO BEING A WIDE ONE. The owner allowed the window to name a
        # process for one button on 2026-08-25, and for a second on 2026-09-23, on the condition
        # that only the files named in the guard may do it - this puts the name in a third file and
        # expects the source guard to say so. Retargeted 2026-09-23 when the guard was renamed from
        # Only_one_file_in_the_window_may_start_a_process.
        Name = 'elevation: a process is started from the named files and no other'
        File = 'src\Bws.Gui\MainWindow.xaml.cs'
        # Re-anchored 2026-09-23: Restart took the hand-over as its argument (UX-GUI-004 c).
        # Re-anchored 2026-10-05: the hand-over is read before the layout is written (G-7).
        From = 'if (Elevation.Restart(handOver) is { } trouble)'
        To = '_ = typeof(System.Diagnostics.ProcessStartInfo);
        if (Elevation.Restart(handOver) is { } trouble)'
        Test = 'LayeringGuards.Only_the_named_files_may_start_a_process'
    },
    @{
        # THE SECOND WAY TO START SOMETHING, IN A FILE THE GUARD DOES NOT NAME. The Donate button
        # hands its address to the desktop through COM, and that starts a browser without the word
        # Process anywhere - so the guard looks for a shell object being asked to execute too.
        #
        # Re-anchored 2026-09-23 when the press started awaiting the shell off the window's thread
        # after the PR 8 review. The handler lost its sender, so the never-true condition is now
        # one that needs nothing from the handler's signature.
        #
        # Re-anchored 2026-10-14 (backlog 568): the Donate button's own method went, and its press
        # takes OpenPage in MainWindow.Help.cs with the other two pages - the same window, another file.
        Name = 'donate: asking a shell object to execute is refused outside the named files'
        File = 'src\Bws.Gui\MainWindow.Help.cs'
        From = 'if (await PagesOpenedBy(destination).ConfigureAwait(true) is { } trouble)'
        To = 'if (Environment.ProcessorCount < 0) { ExternalLinks.Desktop()?.ShellExecute(default, string.Empty, string.Empty, string.Empty, 1); }
        if (await PagesOpenedBy(destination).ConfigureAwait(true) is { } trouble)'
        Test = 'LayeringGuards.Only_the_named_files_may_start_a_process'
    },
    @{
        # An address chosen outside the links file. The shell runs whatever it is handed, so a
        # caller with its own string is a way of starting anything. Re-anchored 2026-09-23 with
        # the entry above, and again 2026-10-14 with it (backlog 568). The guard reads sources and
        # never runs this line, which is why a mutant that would start a browser is safe here.
        Name = 'donate: nothing outside the links file hands the shell an address'
        File = 'src\Bws.Gui\MainWindow.Help.cs'
        From = 'if (await PagesOpenedBy(destination).ConfigureAwait(true) is { } trouble)'
        To = '_ = ExternalLinks.Start(ExternalLinks.Support);
        if (await PagesOpenedBy(destination).ConfigureAwait(true) is { } trouble)'
        Test = 'ExternalLinksGuards.Nothing_outside_the_links_file_hands_the_shell_an_address'
    },
    @{
        # THE WHOLE SAFETY PROPERTY OF THE DONATE BUTTON. A desktop that refuses, followed by the
        # direct start as a fallback, opens the browser with administrator rights - the outcome
        # ExternalLinks exists to avoid, and one that would look like the button working.
        Name = 'donate: an elevated window never falls back to starting the browser itself'
        File = 'src\Bws.Gui\ExternalLinks.cs'
        From = 'var reason = elevated ? handToDesktop(address) : start(address);'
        To = 'var reason = elevated ? (handToDesktop(address) is null ? null : start(address)) : start(address);'
        Test = 'ExternalLinksGuards.An_elevated_window_goes_to_the_desktop_and_never_starts_the_browser_itself'
    },
    @{
        # A plaintext address, which would be the one insecure step this window could take and
        # nothing on screen would show.
        Name = 'donate: the address is the https one the tooltip promises'
        File = 'src\Bws.Gui\ExternalLinks.cs'
        From = 'internal const string Support = "https://donislawdev.com/support/";'
        To = 'internal const string Support = "http://donislawdev.com/support/";'
        Test = 'ExternalLinksGuards.The_support_address_is_the_one_the_button_promises'
    },
    @{
        # 2026-10-14, the way to the repository from the window. A plaintext address to the repository - the insecure step
        # the support address entry above guards against, on the second constant.
        Name = 'github: the address is the https one the tooltip promises'
        File = 'src\Bws.Gui\ExternalLinks.cs'
        From = 'internal const string RepositoryPage = "https://github.com/donislawdev/BetterWindowsServices";'
        To = 'internal const string RepositoryPage = "http://github.com/donislawdev/BetterWindowsServices";'
        Test = 'TopRowGuards.The_repository_address_is_the_one_the_help_menu_promises'
    },
    @{
        # A value carrying a comma written straight into the file, which splits one field into two
        # and silently says something the window never did.
        Name = 'export: a value that would break the format is quoted'
        File = 'src\Bws.Gui\ViewModels\Exporting.cs'
        # Re-anchored 2026-10-05: the separator is the one Windows names (G-8).
        From = 'if (!value.Contains(separator, StringComparison.Ordinal)'
        To = 'if (true || !value.Contains(separator, StringComparison.Ordinal)'
        Test = 'ExportingGuards.A_value_that_would_break_the_format_is_quoted_and_its_quotes_are_doubled'
    },
    @{
        # The step that stops a service where the plan promised a setting. The preview would say
        # "set X to Disabled" and the run would take X down - the one fault ADR-11 stands against.
        Name = 'start type: the step written is the one the plan promised'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'steps.Add(PlanSteps.Made(target, StepOperation.SetStartType, StepReason.Requested, to));'
        To = 'steps.Add(PlanSteps.Made(target, StepOperation.Stop, StepReason.Requested, to));'
        Test = 'StartTypeTests.A_run_writes_the_setting_and_asks_the_manager_to_move_nothing'
    },
    @{
        # TURNED ROUND ON 2026-08-25, AND THE TURN IS THE POINT. This entry used to break the
        # product by ADDING the fourth kind to the list of asks with a verb, back when the command
        # line had no such verb - the fault being a line that fails the moment somebody pastes it.
        # The command line learned the verb, so the fault is now the other direction: an ask whose
        # verb exists and whose section silently goes away.
        #
        # A registry entry that survived the behaviour reversing without being rewritten would have
        # gone on proving the opposite of what the product does, in green.
        Name = 'start type: the command line offered for this ask is not silently dropped'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'kind is ActionKind.Stop or ActionKind.Start or ActionKind.Restart or ActionKind.SetStartType'
        To = 'kind is ActionKind.Stop or ActionKind.Start or ActionKind.Restart'
        Test = 'StartTypeTests.The_command_line_offered_for_this_ask_carries_the_type'
    },
    @{
        # THE VALUE IS THE HALF THAT MAKES IT A COMMAND. A line reading "bws start-type Spooler" is
        # not a shorter way of asking the same thing - the tool refuses it - so dropping the word
        # renders a line that looks right and fails on paste, which is the one fault this whole
        # class is arranged against.
        #
        # The line that comes out is the one in For(ServiceAction), whose other branch is a throw -
        # so the two arms do not become identical after the substitution, which is the shape that
        # comes back BROKEN and proves nothing. The one-line twin of this in For(ReversalStep) has
        # a plain command on its other arm and would have done exactly that.
        Name = 'start type: the rendered command carries the type as well as the name'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        # RE-ANCHORED 2026-09-24, when the line learned to carry --stop, and again 2026-10-05, when
        # the name learned to be quoted and the line moved into Line (W-12). The word is dropped by a
        # comparison that is never true, so `word` stays read and the mutant compiles.
        # RE-ANCHORED 2026-11-24 - Line takes a list of words since the recovery line (backlog 555 part a2).
        From = 'return Line(Verb(action.Kind), action.ServiceName, [word], action.AlsoStop ? [AlsoStop] : []);'
        To = 'return Line(Verb(action.Kind), action.ServiceName, word.Length < 0 ? [word] : [], action.AlsoStop ? [AlsoStop] : []);'
        Test = 'EquivalentCommandBridgeGuards.The_start_type_the_core_writes_is_one_this_tool_reads_back'
    },
    @{
        # A WAY BACK OFFERED FOR AN ENTRY WHOSE PREVIOUS TYPE NOBODY KNOWS. Two entries reach this:
        # one whose configuration read was refused, and one marked to start late - and the second is
        # the one that would have gone unnoticed, because "automatic" is a word this tool has and
        # "automatic, and late" is not. Measured on a real machine 2026-08-25: this tool writes the
        # start type and leaves the delay flag exactly as it found it, so the word alone does not
        # say which of the two an entry ends up as.
        Name = 'start type: no way back is offered where the type before is not known'
        File = 'src\Bws.Core\Planning\StartSetting.cs'
        #
        # RE-ANCHORED 2026-09-24: the way back reads the entry through StartSettings.Of, the table
        # the writer uses, and this is where "nobody could read the late flag" now lives. Letting a
        # DENIED flag through makes an automatic entry whose flag was refused read as plain
        # automatic - so the way back would put a possibly delayed entry back starting at boot,
        # which is the exact mistake worth a guard. HalfRead in the theory is that entry.
        From = 'entry.DelayedAuto.Outcome is not (ReadOutcome.Present or ReadOutcome.Absent)'
        To = 'entry.DelayedAuto.Outcome is not (ReadOutcome.Present or ReadOutcome.Absent or ReadOutcome.Denied)'
        Test = 'StartTypeTests.No_way_back_is_offered_where_the_type_before_is_not_known'
    },
    @{
        # The value the way back names is the type the entry had BEFORE, and nothing else in this
        # product knows it - a step knows what it set and a result knows what came of it. Reading
        # the type it was SET to instead renders a line that puts the entry where it already is,
        # in the calm voice of an undo.
        Name = 'start type: the way back names the type from before rather than the one written'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '                    Step: new ReversalStep(written.Key, StepOperation.SetStartType, written.Value.From),'
        To = '                    Step: new ReversalStep(written.Key, StepOperation.SetStartType, written.Value.To),'
        Test = 'StartTypeTests.The_way_back_names_the_type_the_entry_had_before'
    },
    @{
        # THE ONE MISTAKE IN THIS FIELD THAT KEEPS EVERY COUNT PLAUSIBLE.
        #
        # An instance carries the template bit as well as its own - measured 0xe0 on a real
        # machine - so asking about the template bit first files every instance as a template.
        # The family stays the same size, nothing goes missing, and half of it is wrong. This
        # mutation is the reordering written out, not a nonsense edit.
        #
        # The test that catches it is on the real machine rather than over specimens, and that
        # is the point: the specimens carry whichever role somebody typed into them, so they
        # cannot disagree with a mapping they never go through.
        Name = 'per-user: the instance bit is asked about before the template bit'
        File = 'src\Bws.Core\ManagerTerms.cs'
        From = @'
        if ((type & PerUserInstance) == PerUserInstance)
        {
            return Core.PerUserRole.Instance;
        }

        return (type & PerUserTemplate) == PerUserTemplate
            ? Core.PerUserRole.Template
            : Core.PerUserRole.None;
'@
        To = @'
        if ((type & PerUserTemplate) == PerUserTemplate)
        {
            return Core.PerUserRole.Template;
        }

        return (type & PerUserInstance) == PerUserInstance
            ? Core.PerUserRole.Instance
            : Core.PerUserRole.None;
'@
        Test = 'ListingContractTests.The_two_sides_of_the_per_user_family_are_not_swapped'
    },
    @{
        # The field has to survive the journey into the document, not just exist on the entry.
        # Writing a constant here is what a hurried refactor looks like, and every count in the
        # listing would still add up to 798.
        Name = 'per-user: the document carries the role the entry has'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = '            PerUserRole = entry.PerUserRole.ToString(),'
        To = '            PerUserRole = Core.PerUserRole.None.ToString(),'
        Test = 'ListingContractTests.The_two_sides_of_the_per_user_family_are_not_swapped'
    },
    @{
        # peruser:yes is a group of the two sides, the same shape as type:driver. Losing one
        # member of the group is the quiet version: the word still answers, with half the family.
        Name = 'per-user: yes covers both sides of the family'
        File = 'src\Bws.Core\Querying\QueryValueNames.cs'
        From = 'new QueryValueName("yes", "template", "instance"),'
        To = 'new QueryValueName("yes", "template"),'
        Test = 'QueryOverSpecimensTests.Yes_is_the_two_sides_together_and_no_is_the_rest_of_the_machine'
    },
    @{
        # RULE 8 SPELLED AS AN OPTION, WHICH IS THE ONE THING --full MUST NOT BE ABLE TO DO.
        #
        # The switch decides whether fields that are genuinely EMPTY are printed. Widening it by
        # one state - so that a field nobody could read is hidden too - reads like a tidier report
        # and is a refusal swallowed. Nothing about the shape of the output would look wrong.
        Name = 'show: the switch about empty fields cannot hide a failed read'
        File = 'src\Bws.Cli\EntryReport.cs'
        From = '.Where(pair => full || pair.Told.Outcome != ReadOutcome.Absent)'
        To = '.Where(pair => full || pair.Told.Outcome == ReadOutcome.Present)'
        Test = 'EntryReportTests.A_field_nobody_could_read_is_printed_without_being_asked_for'
    },
    # `A11` in the window - folding a session's copy under the template it came from. The first is the one
    # worth having: a plan built from a folded row has to name the whole family, or one press stops four
    # services while the preview shows one, which is the single failure `ADR-11` exists to prevent.
    @{
        # THE PREVIEW GOES SHORT AND NOTHING LOOKS WRONG. The row still says "2 instances", the plan
        # still opens, and the steps in it name one entry - the specification's own warning, word
        # for word: "admin kliknie stop na jednym wierszu i zatrzyma cztery uslugi".
        Name = 'folding: a plan over a folded row names every copy under it'
        File = 'src\Bws.Gui\ViewModels\Picking.cs'
        From = '            names.AddRange(row.Instances.Select(instance => instance.ServiceName));'
        To = ''
        Test = 'FoldingGuards.A_plan_over_a_folded_row_names_the_template_and_every_copy_under_it'
    },
    @{
        # THE OTHER HALF OF THE SAME PLAN, AND IT IS THE ONE A READING OF THE GLOSSARY WOULD GET
        # WRONG. Leaving the template out is a change that evaporates at the next logon: the copies
        # that exist are set and the pattern the next one is made from is not.
        Name = 'folding: a plan over a folded row names the template as well as its copies'
        File = 'src\Bws.Gui\ViewModels\Picking.cs'
        From = '            names.Add(row.ServiceName);'
        To = '            if (row.Instances.Count == 0) { names.Add(row.ServiceName); }'
        Test = 'FoldingGuards.A_plan_over_a_folded_row_names_the_template_and_every_copy_under_it'
    },
    @{
        # WITHOUT THIS CLAUSE THE FOLD HIDES EXACTLY WHAT SOMEBODY ASKED FOR. `peruser:instance` is
        # the query that exists to find session copies, and it selects no template at all - so an
        # instance folded without one goes under a row that is not on screen and disappears.
        Name = 'folding: a copy folds only when the template it came from is in the same answer'
        File = 'src\Bws.Gui\ViewModels\Folding.cs'
        From = '                || !templates.Contains(template))'
        To = ')'
        Test = 'FoldingGuards.An_instance_whose_template_is_not_in_the_answer_stays_a_row_of_its_own'
    },
    @{
        # A ROW THAT KEEPS A FAMILY IT NO LONGER STANDS FOR IS A ROW A PLAN IS BUILT FROM WRONGLY.
        # Saying it only to the rows that gained something leaves the badge and the list behind on
        # every row that lost one, and the screen and the plan stop being the same answer.
        Name = 'folding: a row that stops standing for a family is told so'
        File = 'src\Bws.Gui\ViewModels\Folding.cs'
        From = '            row.StandsAlsoFor(under.TryGetValue(row.ServiceName, out var mine) ? mine : []);'
        To = '            if (under.TryGetValue(row.ServiceName, out var mine)) { row.StandsAlsoFor(mine); }'
        Test = 'FoldingGuards.A_row_that_stops_standing_for_a_family_stops_saying_that_it_does'
    },
    @{
        # RULE 8 WHERE A FOLD BREAKS IT. The number over the list counts entries and the list under
        # it is shorter, so the difference is owed a sentence - without one the window has quietly
        # taken rows off the screen and gone on printing the old count over them.
        #
        # `folded < 0` rather than `false`, and the difference is the canary's own lesson: a
        # constant condition makes the block unreachable, warnings are errors here, and the entry
        # comes back BROKEN - which proves nothing about the guard it names.
        # THE ANCHOR MOVED ON 2026-09-01 AND stale-check FOUND IT THE SAME MINUTE. Backlog 263 put
        # a second condition on this line, so the old anchor stopped matching - which is exactly
        # the shape that cost the previous session a full gate run, caught here by running the
        # cheap half before the expensive one, as this file's own header asks.
        Name = 'folding: the window says how many copies it folded away'
        File = 'src\Bws.Gui\ViewModels\Sentences.cs'
        # RE-ANCHORED 2026-09-15: the sentence is cut in three for the link, so the test moved to Folded. And again
        # 2026-12-23, when one copy and several got sentences of their own.
        From = '        folded == 0 || !listOnScreen ? (string.Empty, string.Empty)'
        To = '        folded != 0 || !listOnScreen ? (string.Empty, string.Empty)'
        Test = 'FoldingGuards.The_window_says_how_many_copies_it_folded_away'
    },
    @{
        # A TEMPLATE IS NEVER RUNNING - 0 of 23 measured on a real machine against 8 of its 23
        # copies - so the Status column of a folded row says "Stopped" about a family that is
        # working. The badge is the only thing carrying that, and a badge that forgot it would put
        # the false alarm `peruser:` had just removed from the query into the most visible column
        # in the window.
        Name = 'folding: the count beside a folded name says how many of the family are running'
        File = 'src\Bws.Gui\ViewModels\Folding.cs'
        From = '        var running = instances.Count(row => row.Entry.Status == EntryStatus.Running);'
        To = '        var running = 0;'
        Test = 'FoldingGuards.The_count_beside_the_name_says_how_many_of_the_family_are_running'
    },
    # What this machine looks like before anybody asks it anything. A first screen answering the LITERAL
    # question would say eight where one is true.
    @{
        # THE FALSE ALARMS COME BACK AND THE SCREEN LOOKS FINE. Measured on a real machine: the
        # literal query answers 7 or 8, six or seven of them per-user templates whose session copy is
        # running and entries stopped because nothing has asked for them. A window opening with that
        # number is confidently wrong in the first thing anybody reads.
        Name = 'overview: the headline leaves out what is not actually down'
        File = 'src\Bws.Gui\ViewModels\Overview.cs'
        From = 'Line(Texts.Of("gui.overview.notUp"), $"{NotUp} peruser:no trigger:none", rows, leading: true, counted),'
        To = 'Line(Texts.Of("gui.overview.notUp"), $"{NotUp}", rows, leading: true, counted),'
        Test = 'OverviewGuards.The_headline_leaves_out_the_two_false_alarms_and_names_both_of_them'
    },
    @{
        # AND THE OTHER HALF, because a headline of 1 with nothing under it is a window being
        # quietly incomplete rather than confidently wrong. Both exclusions are on screen with their
        # own counts and their own queries, so the person can click either and see what was taken.
        Name = 'overview: what the headline leaves out is named beside it'
        File = 'src\Bws.Gui\ViewModels\Overview.cs'
        From = 'Line(Texts.Of("gui.overview.notUp.template"), $"{NotUp} peruser:template", rows, leading: false, counted),'
        To = ''
        Test = 'OverviewGuards.The_headline_leaves_out_the_two_false_alarms_and_names_both_of_them'
    },
    @{
        # A NUMBER COUNTED OVER THE WHOLE MACHINE AND A CLICK THAT LANDS ON THE SERVICES LIST is the
        # screen contradicting itself in the one gesture `G` promises.
        Name = 'overview: every number is counted inside the list the click lands on'
        File = 'src\Bws.Gui\ViewModels\Overview.cs'
        From = 'Line(Texts.Of("gui.overview.running"), $"status:running {Services}", rows, leading: true, counted),'
        To = 'Line(Texts.Of("gui.overview.running"), "status:running", rows, leading: true, counted),'
        Test = 'OverviewGuards.No_number_counts_a_driver'
    },
    @{
        # The pointer half of the bound. Without it the walk follows whatever the block claims,
        # and a block claiming nothing at address zero is where the program ends.
        Name = 'blocks: a trigger pointer that lands nowhere is not followed'
        # MOVED 2026-10-27 with the whole trigger walk, into a file of its own (logic report C01).
        # RE-ANCHORED the same day (backlog 626): the pointer and the count are one check now, so the
        # mutation trusts the pointer by aiming at the first record after the header instead - the
        # test's block has a real record there, and only the pointer is wrong.
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = 'if (Within(info.pTriggers, (long)count * sizeof(SERVICE_TRIGGER), start, buffer.Length) is not { } at)'
        To = 'if (Within(start + sizeof(SERVICE_TRIGGER_INFO), (long)count * sizeof(SERVICE_TRIGGER), start, buffer.Length) is not { } at)'
        Test = 'ManagerBlockTests.A_count_with_a_pointer_to_nowhere_is_refused_rather_than_followed'
    },
    @{
        # The count half, and since 2026-10-27 (backlog 626, owner's decision "refuse everywhere") it
        # guards the REFUSAL: the mutation puts back the clamp to what the block holds, which was the
        # rule from 2026-08-26 until that day. A plain removal of the check would walk past the block
        # in the test and pass or fail on whatever memory lies there - this one stays inside it.
        Name = 'blocks: a trigger count larger than the block refuses the field'
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = 'var count = info.cTriggers;'
        To = 'var count = Math.Min(info.cTriggers, (uint)((buffer.Length - sizeof(SERVICE_TRIGGER_INFO)) / sizeof(SERVICE_TRIGGER)));'
        Test = 'ManagerBlockTests.A_count_larger_than_the_block_refuses_the_field_rather_than_keeping_what_fits'
    },
    @{
        # A block too short for its own header said "no triggers" until 2026-10-27 (backlog 626).
        Name = 'blocks: a trigger block too short for its header is refused'
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = @'
        if (buffer.Length < sizeof(SERVICE_TRIGGER_INFO))
        {
            return OutsideTheBlock<IReadOnlyList<ServiceTrigger>>();
        }
'@
        To = @'
        if (buffer.Length < sizeof(SERVICE_TRIGGER_INFO))
        {
            return Reading<IReadOnlyList<ServiceTrigger>>.Absent();
        }
'@
        Test = 'ManagerBlockTests.A_block_too_short_to_hold_its_own_header_is_refused'
    },
    @{
        # Sends the list fields back through the plain text comparison, which is order for order
        # and capital for capital.
        Name = 'diff: a list is compared as a set rather than as its text'
        # Moved with the value comparison to its own file, 2026-10-27 (logic report R06).
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'node is JsonArray items && Unordered.Contains(field, StringComparer.Ordinal)'
        To = 'node is JsonArray items && Unordered.Contains(field, StringComparer.Ordinal) && false'
        Test = 'SnapshotDiffTests.A_privilege_spelled_differently_is_the_same_privilege'
    },
    @{
        # Hands every entry back untouched, so the pass runs, costs its time and fills nothing - and
        # the column, the field and the snapshot all go on saying nobody looked. Re-anchored
        # 2026-09-29 when the loop became Parallel.For, breaking the same behaviour as before.
        Name = 'dependencies: the pass asks the manager about each entry'
        File = 'src\Bws.Core\RequiredByPass.cs'
        From = 'RequiredBy = catalog.ReadDependents(entries[index].ServiceName)'
        To = 'RequiredBy = entries[index].RequiredBy'
        Test = 'RequiredByPassTests.Each_entry_is_asked_about_once_and_keeps_its_own_answer'
    },
    @{
        # Hands the spreadsheet back its formula.
        Name = 'export: a value a spreadsheet would run is made inert'
        File = 'src\Bws.Gui\ViewModels\Exporting.cs'
        From = 'value.Length > 0 && Dangerous.Contains(value[0])'
        To = 'value.Length > 0 && Dangerous.Contains(value[0]) && false'
        Test = 'ExportingGuards.A_value_a_spreadsheet_would_evaluate_is_made_inert'
    },
    @{
        # Points the guard at a verb that never carries a start type, so the shape it exists to
        # refuse gets through. Not "&& false", which would make the throw unreachable and turn a
        # warnings-are-errors build into BROKEN.
        Name = 'plan: setting a start type without one is refused where the plan is built'
        File = 'src\Bws.Core\Planning\PlanBuilder.Shape.cs'
        From = 'if (action.Kind == ActionKind.SetStartType && action.To is null)'
        To = 'if (action.Kind == ActionKind.Restart && action.To is null)'
        Test = 'StartTypeTests.A_start_type_change_with_no_type_is_refused_before_anything_is_planned'
    },
    @{
        # Lets an empty value through as a value, which is the fourth spelling of "a script with a
        # typo gets the whole machine and a green light".
        Name = 'command line: an option given nothing is incomplete rather than empty'
        File = 'src\Bws.Cli\TypedSwitches.cs'
        From = 'if (value is null || (!mayBeEmpty && string.IsNullOrWhiteSpace(value)))'
        To = 'if (value is null)'
        Test = 'ArgumentRefusalTests.An_empty_query_written_as_a_separate_word_is_incomplete'
    },
    @{
        # Sends a configuration change back through the ordering that asks the manager one question
        # per selected entry to decide an order that does not matter.
        Name = 'bulk: setting a start type asks nothing about dependents'
        File = 'src\Bws.Core\Planning\BulkPlanBuilder.cs'
        # RE-ANCHORED 2026-09-24 with the method it lives in. Turning the plain setting to the
        # ordered side is what the test catches: a selection being disabled asks the manager.
        From = '(action.Kind == ActionKind.SetStartType && !action.AlsoStop)'
        To = '(action.Kind == ActionKind.SetStartType && action.AlsoStop)'
        Test = 'BulkPlanTests.Setting_a_start_type_asks_the_manager_nothing_about_dependents'
    },
    @{
        # The decoder that substitutes rather than the one that refuses - the choice this file made
        # by accident until 2026-08-26, while its neighbour had measured the cost of it.
        # RE-ANCHORED 2026-11-17 (review of #124): the decoder moved with the read into
        # KeptChoices.ReadText, the one reader of this file's bytes for both roads.
        # RE-ANCHORED 2026-12-07 (saved searches): and with it into the core, PreferencesDocument.
        Name = 'layout: bytes that are not text are refused rather than guessed at'
        File = 'src\Bws.Core\PreferencesDocument.cs'
        From = 'StrictText = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);'
        To = 'StrictText = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);'
        Test = 'PreferencesFileGuards.Bytes_that_are_not_text_this_build_reads_are_refused_rather_than_guessed_at'
    },
    @{
        # Puts back one of the four values that were written in the other convention, which is the
        # shape this document carried from the day the second one was added until 2026-08-26. It
        # broke nothing here - the query language normalises spelling - so the only reader it could
        # hurt was somebody else's script, silently.
        Name = 'document: an enumerated value is spelled the way its enumeration spells it'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = 'SidType = entry.SidType.IsPresent ? entry.SidType.Value.ToString() : null,'
        To = 'SidType = entry.SidType.IsPresent ? entry.SidType.Value.ToString().ToLowerInvariant() : null,'
        Test = 'DocumentValueGuards.Every_enumerated_value_is_a_member_spelled_the_way_the_enumeration_spells_it'
    },
    @{
        # The number is the only thing that turns "your file is from an older build" into a sentence
        # its owner can act on. Moved without anybody arguing for it, it silently stops older
        # snapshots from being readable - so the pin is a literal in the test rather than a read of
        # this constant, which would agree with whatever it was moved to.
        # Sends the four names Windows itself matches without case back through an exact comparison,
        # which is what reported LocalSystem against localsystem as drift.
        Name = 'diff: a name the system matches without case is not a difference'
        # Moved with the value comparison to its own file, 2026-10-27 (logic report R06).
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'return TheSystemIgnoresCase.Contains(field, StringComparer.Ordinal)'
        To = 'return TheSystemIgnoresCase.Contains(field, StringComparer.Ordinal) && false'
        Test = 'SnapshotDiffTests.A_name_the_system_matches_without_case_is_not_a_difference'
    },
    @{
        # A list dropped from the set, which is what happens by omission when a field is ADDED and
        # nobody comes back here. Order-sensitivity returns for that one field and nothing says so.
        Name = 'diff: every list in the document has been decided about'
        # Moved with the value comparison to its own file, 2026-10-27 (logic report R06).
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        # RE-ANCHORED 2026-09-06: requiredBy joined the set the day it joined the document, and
        # the guard below only saw it once it was asked of the TYPE rather than of a rendered
        # specimen - a list field that is null in the fixture is not an array.
        From = 'internal static readonly string[] Unordered = ["dependsOn", "requiredBy", "requiredPrivileges", "triggers"];'
        To = 'internal static readonly string[] Unordered = ["dependsOn", "requiredBy", "requiredPrivileges"];'
        Test = 'DocumentValueGuards.Every_list_in_the_document_is_either_unordered_or_named_as_ordered'
    },
    @{
        Name = 'snapshot: the schema version is pinned rather than read back'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        # RE-ANCHORED 2026-09-30: schema five, stability report D-5, package E.
        # RE-ANCHORED 2026-10-06: schema six, package SB - the source of fileVersion.
        # RE-ANCHORED 2026-10-27: schema seven, logic report C01 - whole triggers.
        From = 'public const int CurrentSchemaVersion = 8;'
        To = 'public const int CurrentSchemaVersion = 9;'
        Test = 'SnapshotContractTests.The_file_says_what_it_needs_to_be_compared_later'
    },
    @{
        # Marks it handled and says nothing, which is the window still on screen pretending
        # everything worked - the exact silence this handler exists to end.
        Name = 'window: a failure nobody caught is said out loud'
        File = 'src\Bws.Gui\Mishaps.cs'
        # RE-ANCHORED 2026-09-03: the sentence now carries every cause rather than the top one -
        # backlog 307.
        From = 'model.Says.CouldNotDo(string.Join(" ", Bws.Core.Causes.Of(failure)));'
        To = ''
        Test = 'MishapGuards.A_failure_is_said_where_the_window_says_everything_else_it_could_not_do'
    },
    @{
        # BACKLOG 255's FAMILY, MEASURED 2026-09-01. The window writes the layout when it closes,
        # and the sort is applied only after the first reading arrives - so a window closed before
        # that, which is every probe and any impatient person, harvested a grid carrying no order
        # and wrote none. The guard opens a real window on a layout, closes it, and compares the
        # FILE.
        Name = 'window: an order the grid has not been given yet is not erased from the file'
        File = 'src\Bws.Gui\KeptColumns.cs'
        From = @'
        return harvested.Sort is null
            ? harvested with { Sort = _layouts.For(_scope).Sort }
            : harvested;
'@
        To = @'
        return harvested;
'@
        Test = 'KeptOrderGuards.A_window_opened_on_a_layout_and_closed_leaves_that_layout_alone'
    },
    @{
        # Backlog 263. Zero is a claim and this screen made it before it had read anything, for the
        # 749-822 ms the first reading takes. Inverted rather than dropped, because dropping the
        # condition leaves the parameter unused and warnings are errors here - the entry would come
        # back BROKEN and prove nothing.
        Name = 'window: nothing read yet is not drawn as nothing there'
        File = 'src\Bws.Gui\ViewModels\Overview.cs'
        From = '            counted ? count.ToString(CultureInfo.CurrentCulture) : Texts.Of("gui.overview.notCounted"),'
        To = '            !counted ? count.ToString(CultureInfo.CurrentCulture) : Texts.Of("gui.overview.notCounted"),'
        Test = 'ScreenWithNoListGuards.Nothing_read_yet_is_not_the_same_as_nothing_there'
    },
    @{
        # Backlog 309. Two entries on this machine hand back an indirection nobody resolved
        # instead of a label, and the whole suite - 1180 tests - stayed green while the document
        # changed from one to the other. That is the only reason both of these entries exist: the
        # behaviour had no guard at all until the day it was written.
        #
        # THE DOCUMENT SIDE IS THE ONE WORTH GUARDING FIRST, because it is shared. ListingJson
        # builds this same type, so a document that kept the raw value would put a different text
        # in `bws list --json` from the one `bws list` printed - two halves of one command
        # disagreeing, which is the shape of fault this project already paid for once.
        Name = 'label: a document carries what a person is shown, not the indirection'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = 'DisplayName = ServiceDisplayName.Of(entry.DisplayName, entry.ServiceName),'
        To = 'DisplayName = entry.DisplayName,'
        Test = 'SnapshotTests.An_unresolved_indirection_is_written_as_the_label_a_person_is_shown'
    },
    @{
        # Backlog 297. The walk called PWSTR.ToString(), which reads from an address until it meets
        # a null wherever that happens to be - no block, no ceiling. NameInside bounds it.
        #
        # ANCHORED ON THE NULL CASE RATHER THAN ON THE OUT-OF-BLOCK ONE, and that is a choice about
        # what a mutation entry may assert. Reverting this makes a null pointer come back as a null
        # STRING, which the test catches every time, on every machine. The out-of-block case reads
        # whatever happens to sit a page below a pinned array - it would usually fail and sometimes
        # not, and an entry that reports MISSED on a quiet machine is an entry nobody trusts again.
        #
        # WHAT THIS ENTRY DOES NOT PROVE, said here because the package it belongs to is mostly
        # about it: the PINNING. A test for that would have to lose a race with the collector on
        # purpose, so there is no entry for it and none should be written.
        Name = 'blocks: a dependent name is read no further than the block holding it'
        File = 'src\Bws.Core\ManagerBlocks.cs'
        From = 'names.Add(NameInside(records[index].lpServiceName, start, buffer.Length));'
        To = 'names.Add(records[index].lpServiceName.ToString());'
        Test = 'ManagerBlockTests.A_dependent_name_that_is_null_is_not_followed'
    },
    @{
        # Backlog 303, and this entry exists because the rest of that package cannot be tested at
        # all. Whether a sizing call is asked through its return value or through the last error
        # makes NO observable difference on a healthy machine - measured over 799 entries under
        # both tokens on 2026-09-02, the two shapes answer identically for every one of them.
        # So there is nothing behavioural to assert, and the guard is on the SOURCE instead.
        #
        # The mutation restores the old shape and still compiles, which is the whole trick: it
        # drops the answer on the floor and pretends the call worked. NativeCallGuards sees a
        # native call standing as a statement under a name nobody argued for.
        Name = 'interop: a native call does not get to drop its answer unargued'
        File = 'src\Bws.Core\ScmDetailReader.cs'
        From = 'var probed = PInvoke.QueryServiceConfig2W(service, level, null, 0, out needed);'
        To = 'PInvoke.QueryServiceConfig2W(service, level, null, 0, out needed); var probed = true;'
        Test = 'NativeCallGuards.Every_native_call_that_drops_its_answer_has_argued_for_dropping_it'
    },
    @{
        # ---- The first entry in this registry anchored in tests\ rather than in src\, 2026-09-05 ----
        #
        # WHY IT HAD TO BE. PublicSurfaceGuards has three sweeps and every one of them asserts
        # that a set is EMPTY - no private shape, no unexplained alphabet, no stale permission.
        # Widen the list of surfaces it skips until it skips everything and all three stay green,
        # because a sweep over nothing finds nothing. So the ordinary mutation - break the guard,
        # watch a test redden - cannot exist for this class: breaking it reddens nothing.
        #
        # The owner widened that list on 2026-09-05, from four surfaces to six, and docs/06
        # carries the decision. The list is now guarded by a test that asks BOTH directions, and
        # this entry is what proves that test can fail.
        #
        # WHAT IS MUTATED. One name out of the list of things kept out of the sweep. It still
        # compiles, the three sweeps still pass - the artifacts directory holds no .cs and no .md
        # that would trip them - and only the list guard notices. That is exactly the shape the
        # entry is for.
        Name = 'surfaces: the list of things outside git is guarded, not just written down'
        File = 'tests\Bws.Architecture.Tests\PublicSurfaceGuards.cs'
        From = 'string[] outside = ["docs", "tools", "artifacts", ".claude"];'
        To = 'string[] outside = ["docs", "tools", ".claude"];'
        Test = 'PublicSurfaceGuards.The_surfaces_left_out_of_the_sweep_are_the_ones_that_are_outside_git'
    },
    @{
        # THE FAULT THIS PROVES HAD ALREADY SHIPPED, which is why it is worth an entry rather
        # than a note. Both surfaces ended their refusal switch in a discard, so the two kinds a
        # forcing plan can produce came out wearing another kind's words. Measured on the shipped
        # build on 2026-09-07: `bws kill ALG --dry-run` said "ALG is a driver" about a service
        # `sc qc` calls WIN32_OWN_PROCESS, which was simply stopped.
        #
        # WHAT IS MUTATED, AND WHY IT IS THE DISCARD RATHER THAN AN ARM. Putting the wildcard back
        # is the fault itself, exactly as it stood. Deleting one arm instead would prove the guard
        # notices a MISSING sentence, which is what the older warning guard already asks - and it
        # is not the shape that shipped.
        Name = 'refusals: two kinds of refusal cannot share one sentence in the terminal'
        File = 'src\Bws.Cli\PlanText.cs'
        From = @'
        PlanProblemKind.NoProcessToEnd => Texts.Of("cli.plan.problem.noProcessToEnd", problem.ServiceName),
'@
        To = @'
        PlanProblemKind.NoProcessToEnd => Texts.Of("cli.plan.problem.notOperable", problem.ServiceName),
'@
        # THE NAMESPACE IS PART OF THE NAME HERE, AND ON THE ENTRY BELOW, BECAUSE THE CLASS NAME
        # IS SHARED ON PURPOSE - both surfaces have a PlanSentenceGuards asking the same two
        # questions, so the pair is findable from either side. An unqualified name would leave the
        # runner unable to say WHICH of the two proved the mutation.
        Test = 'Bws.Cli.Tests.PlanSentenceGuards.Every_kind_of_refusal_says_its_own_thing'
    },
    @{
        # The same fault on the other surface, one step behind it - this switch fell through to
        # the sentence about an entry that is disabled and cannot come back. It had never reached
        # a screen only because the window could not build a forcing plan yet, which is what this
        # packet changed.
        Name = 'refusals: two kinds of refusal cannot share one sentence in the window'
        File = 'src\Bws.Gui\ViewModels\PlanWords.cs'
        From = @'
        PlanProblemKind.CascadeUnreadable =>
            Texts.Of("gui.plan.problem.cascadeUnreadable", problem.ServiceName),
'@
        To = @'
        PlanProblemKind.CascadeUnreadable =>
            Texts.Of("gui.plan.problem.noProcessToEnd", problem.ServiceName),
'@
        Test = 'Bws.Gui.Tests.PlanSentenceGuards.Every_kind_of_refusal_says_its_own_thing'
    },
    @{
        # THE CONDITION THE ANALYSIS SAID WAS EASIEST TO TRIP OVER, and it is: a step that gave up
        # with no process has nothing to end, so an offer under it opens a sheet the core refuses
        # to build. A button that leads to an apology.
        #
        # The reading is made to answer true rather than the check removed, because removing it
        # leaves the value unused and the mutation comes back BROKEN.
        Name = 'forcing: no way out is offered under a failure with no process to end'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = '|| !result.ProcessId.IsPresent'
        To = '|| (!result.ProcessId.IsPresent && false)'
        Test = 'ForcedStopGuards.A_stop_that_gave_up_with_no_process_offers_nothing'
    },
    @{
        # THE CORRECTION SECTION 15.3 OF THE ANALYSIS BOUGHT BEFORE A LINE WAS WRITTEN. A stop that
        # failed inside a restart has to offer a forced RESTART - an offer ending at killing the
        # process would leave the machine without the service somebody had just asked to bring back.
        Name = 'forcing: a stop that failed inside a restart offers a restart, not a stop'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = 'ActionKind.Restart => ActionKind.ForceRestart,'
        To = 'ActionKind.Restart => ActionKind.ForceStop,'
        Test = 'ForcedStopGuards.A_stop_that_failed_inside_a_restart_offers_a_forced_restart'
    },
    @{
        # THE HEAVIEST CONFIRMATION THIS PROJECT HAS, AND THE ONE THING BETWEEN A PRESS AND A DEAD
        # PROCESS when what dies reaches past the entry somebody named. Mutated so that anything
        # typed counts, which is the shape a confirmation quietly stops being one.
        Name = 'forcing: the name really has to be typed before a process can be ended'
        File = 'src\Bws.Gui\ViewModels\Planned.Forcing.cs'
        From = '&& string.Equals(_typed.Trim(), TypeTheName, StringComparison.OrdinalIgnoreCase));'
        To = '&& _typed.Length >= 0);'
        Test = 'ForcedStopGuards.A_different_name_does_not_turn_the_button_on'
    },
    @{
        # ENTER HAS NO WAY TO END A PROCESS, and this is what holds it. The sheet hands the keyboard
        # to the box when there is one and to the way OUT when there is not - never to the button.
        # Mutated to the button, which is the one arrangement that turns a keystroke into a kill.
        Name = 'forcing: the keyboard is never handed to the button that ends a process'
        File = 'src\Bws.Gui\PlanView.xaml.cs'
        # RE-ANCHORED 2026-11-16: a finished sheet sends the keyboard to the button that closes it.
        From = '        : ConfirmShown ? Footer.Confirm'
        To = '        : ConfirmShown ? Footer.CarryOut'
        Test = 'ForcedStopViewGuards.The_keyboard_is_never_handed_to_the_button_that_ends_a_process'
    },
    @{
        # RUNG FIVE ITSELF. Without this check the plan is built, shown, and carried out until its
        # last step meets error 5 - which is what the tool did until 2026-09-08 and is a true
        # report of a worse experience, because by then the neighbours have already been stopped.
        #
        # The value is discarded rather than the check deleted, because deleting it leaves the
        # pattern variable unused and the mutation comes back BROKEN instead of caught.
        Name = 'ending: a process Windows will not open for ending is refused before any plan exists'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = @'
        if (Unreachable(facts, target, processId) is { } unreachable)
        {
            return (unreachable, null);
        }
'@
        To = @'
        if (Unreachable(facts, target, processId) is { } unreachable)
        {
            _ = unreachable;
        }
'@
        Test = 'EndingRightsTests.A_process_windows_will_not_open_for_ending_is_refused_before_any_plan_exists'
    },
    @{
        # THE TWO REFUSALS COLLAPSED INTO ONE, which is the shape this packet spent a whole
        # measurement learning to keep apart. A process that has GONE is not a process that will
        # not be ended: one is a machine that moved on between the listing and the question, which
        # happens on any live machine, and the other is a permission. Saying the second about the
        # first is a confident sentence about the wrong subject.
        Name = 'ending: a process that went away is not a refusal about permission'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = @'
            // It was there in the listing and it is not there now. The word for that already
            // exists and it is not a word about permissions.
            return Because(PlanProblemKind.NoProcessToEnd, target);
'@
        To = @'
            // It was there in the listing and it is not there now. The word for that already
            // exists and it is not a word about permissions.
            return Because(PlanProblemKind.ProcessCannotBeEnded, target);
'@
        Test = 'EndingRightsTests.A_process_that_went_away_is_nothing_to_end_rather_than_a_refusal_about_permission'
    },
    @{
        # The second half of the identity stops being frozen into the plan. Nothing looks any
        # different - the preview names the same process, the run ends the same process - and the
        # check that stops a recycled number from being ended silently has nothing to check
        # against. Backlog 323.
        # Re-anchored 2026-09-30: the ending is built in Aftermath.Weigh since package B2.
        Name = 'ending: the step that ends a process carries when that process started'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '            facts.Created.IsPresent ? facts.Created.Value : null,'
        To = '            null,'
        Test = 'EndingRightsTests.The_step_that_ends_a_process_carries_when_that_process_started'
    },
    @{
        # The same half, one seam further down: the plan freezes it and the runner drops it on the
        # way. This is the mutation that matters most of the four, because the check itself lives
        # on the other side of a call no test in this project can reach - so the only thing a test
        # CAN prove is that the value gets there.
        # Re-anchored 2026-09-30: the call shares its line with the company check since package B2.
        # And 2026-10-27: the call moved after the last look at Stop (R09), the checks stayed in Unfit.
        Name = 'ending: the identity the plan froze reaches the call that ends the process'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = '            ? control.Terminate(Holding(before).Value, step.ProcessCreatedAt)'
        To = '            ? control.Terminate(Holding(before).Value, null)'
        Test = 'EndingRightsTests.The_ending_is_handed_the_identity_the_plan_froze'
    },
    # THE REAL READER, AGAINST REAL PROCESSES. The entries above mutate the layers that
    # CONSUME the two facts, with a fake reader underneath. These three mutate the reader itself
    # and are held by the integration project, which asks this machine's processes - added
    # 2026-09-16 with the tests, backlog 347, when the reader was the one file in Bws.Core with
    # no line executed by any test.
    @{
        # RULE 8: A REFUSAL SWALLOWED. The handle did not open, the reader says it did, and rung
        # five of C3 - "say straight away that it cannot be done" - has nothing to say. The
        # specimen is the System process, which refuses ending with 5 on every install and from
        # every token this project has measured, including an elevated one with SeDebugPrivilege.
        Name = 'ending: a handle that would not open for ending is not reported as open'
        File = 'src\Bws.Core\WindowsEndingFactsReader.cs'
        From = '        if (!process.IsInvalid)'
        To = '        if (process.IsInvalid || !process.IsInvalid)'
        Test = 'EndingFactsContractTests.The_System_process_refuses_to_be_ended_and_still_says_when_it_started'
    },
    @{
        # The two failed opens collapsed into one, at the reader this time: "no such process"
        # arriving as a refusal about permission. The specimen is PID 0, which OpenProcess
        # documents as failing with ERROR_INVALID_PARAMETER - the one number no install can open.
        Name = 'ending: a number with no process behind it is absent, not denied'
        File = 'src\Bws.Core\WindowsEndingFactsReader.cs'
        From = '        code == (int)WIN32_ERROR.ERROR_INVALID_PARAMETER'
        To = '        code == (int)WIN32_ERROR.ERROR_ACCESS_DENIED'
        Test = 'EndingFactsContractTests.The_idle_process_number_reads_as_no_such_process_and_not_as_a_refusal'
    },
    @{
        # The halves of the file time put back the wrong way round. Always wrong, unlike dropping
        # the uint cast - which is wrong only when the top bit of the low half is set, so an entry
        # planting THAT fault would report MISSED half the time for reasons nobody caused. The
        # comparison is against Get-Process reading the same process, so the swapped number is
        # off by decades and the test says so.
        Name = 'ending: when a process started is the kernel file time, halves in order'
        File = 'src\Bws.Core\WindowsEndingFactsReader.cs'
        From = '        ((long)(uint)time.dwHighDateTime << 32) | (uint)time.dwLowDateTime;'
        To = '        ((long)(uint)time.dwLowDateTime << 32) | (uint)time.dwHighDateTime;'
        Test = 'EndingFactsContractTests.This_process_can_be_ended_and_started_when_PowerShell_says_it_did'
    },
    @{
        # THE ITEM READING THE SELECTION INSTEAD OF THE POINTED ROW. Right click the second of two
        # selected rows and the panel shows the first - the confidently wrong answer the pointed
        # row exists to prevent.
        Name = 'details: the menu item shows the row that was pointed at'
        File = 'src\Bws.Gui\MainWindow.Menu.cs'
        From = '(_pointedAt ?? Entries.SelectedItem as EntryRow) is { } entry && OpenDetailsOf(entry);'
        To = '(Entries.SelectedItem as EntryRow) is { } entry && OpenDetailsOf(entry);'
        Test = 'Bws.Gui.Tests.RowMenuGuards.The_details_item_shows_the_row_that_was_pointed_at'
    },
    # PACKET B OF THE REVIEW OF 2026-09-15, `docs/11` 2.14: the box of seconds says no out loud.
    @{
        # THE RULE ITSELF, in the one place both interfaces read it: at least one second. Zero was
        # the first of the silent refusals the old setter made.
        Name = 'ceiling: zero seconds is not a number of seconds'
        File = 'src\Bws.Core\Planning\StepCeiling.cs'
        From = '        && seconds >= 1'
        To = '        && seconds >= 0'
        Test = 'Bws.Core.Tests.StepCeilingTests.Anything_else_names_no_number_of_seconds'
    },
    @{
        # THE TERMINAL'S HALF OF THE RULE: a value that is not seconds is handed back as the
        # mistake, never swallowed into the default. Held by a run of the real executable.
        Name = 'ceiling: the terminal refuses what is not seconds rather than defaulting'
        File = 'src\Bws.Cli\Arguments.cs'
        From = '        if (StepCeiling.Seconds(value) is not { } seconds)
        {
            return value;
        }'
        To = '        if (StepCeiling.Seconds(value) is not { } seconds)
        {
            return null;
        }'
        Test = 'Bws.Integration.Tests.PlanContractTests.A_timeout_that_is_not_a_number_of_seconds_is_a_mistake_rather_than_a_default'
    },
    @{
        # THE PRESS STOPS AT THE SEAM. A live button over a box reading "abc" would hand a run a
        # number the box does not hold - the screen and the machine disagreeing.
        Name = 'waiting: a wrong box greys the button'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        # RE-ANCHORED 2026-11-30 - the line ends with the form's own hold now (backlog 555 part c).
        From = '        && !HasWaitingProblem && Confirmed && _because is not { JustArrived: true } && _question is not { Outdated: true } && _question?.Form.Withholds(_plan) is null;'
        To = '        && Confirmed && _because is not { JustArrived: true } && _question is not { Outdated: true } && _question?.Form.Withholds(_plan) is null;'
        Test = 'Bws.Gui.Tests.WaitingGuards.A_wrong_box_stops_the_press_before_any_run_is_given_a_number'
    },
    @{
        # A column needing a family without an outcome draws its "not read" as an answer. One of
        # the six loses it; the guard must name it.
        Name = 'details: every second-phase column says how its reading went'
        File = 'src\Bws.Gui\ViewModels\Columns.Files.cs'
        From = '            Reads = entry => CellFaces.Say(entry.FileVersion, value => value),' + [char]10 + '            Outcome = entry => entry.FileVersion.Outcome'
        To = '            Reads = entry => CellFaces.Say(entry.FileVersion, value => value)'
        Test = 'ColumnFamilyGuards.Every_column_fed_by_the_second_phase_says_how_its_reading_went'
    },
    # The forcing verbs in the window, 2026-09-16 - backlog 374, the owner's decision. Force stop and
    # Force restart open the plan `bws kill` builds, for one entry at a time (`docs/ANALIZA-FORCE` 15.6) -
    # and the core repair the verb uncovered, a run verdict that counted steps rather than entries.
    @{
        # The refusal itself, where both doors meet. The greyed button is a courtesy; a menu item
        # has no button to grey, so a Preview that built the plan anyway would open the door the
        # bar shut, one right click away.
        Name = 'forcing verbs: an ask over several entries is refused before a plan exists'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = 'if (names.Count > 1 && WhyNot.OneAtATime(kind) is { } reason)'
        To = 'if (names.Count > 1000 && WhyNot.OneAtATime(kind) is { } reason)'
        Test = 'ForcingVerbGuards.A_forcing_ask_over_two_entries_is_refused_before_a_plan_exists'
    },
    @{
        # A button wearing the forcing word and wired to the ordinary stop opens a plan that will
        # never end the process, under a heading that says it would.
        # An item of the menu More since 2026-12-23, a button of the bar until then.
        Name = 'forcing verbs: the force stop button asks for a forced stop'
        File = 'src\Bws.Gui\ActionBar.xaml.cs'
        From = '"actionForceStop", () => Plan(ActionKind.ForceStop));'
        To = '"actionForceStop", () => Plan(ActionKind.Stop));'
        Test = 'ForcingVerbGuards.Pressing_a_forcing_verb_opens_a_plan_that_ends_the_process_and_nothing_else'
    },
    @{
        # The same fault on the other door. The shape test sees the key and nothing behind it.
        Name = 'row menu: the force stop item asks for a forced stop'
        File = 'src\Bws.Gui\RowMenu.cs'
        From = '() => window.Plans.Preview(ActionKind.ForceStop))'
        To = '() => window.Plans.Preview(ActionKind.Stop))'
        Test = 'RowMenuGuards.The_forcing_items_open_their_own_plan_over_one_row_and_refuse_over_two'
    },
    @{
        # The core repair the verb uncovered. Counted by step, the shape the forcing plan is built
        # for - polite stop timed out, process ended, entry in Stopped - read as incomplete: exit
        # code 3 and "not where you asked", measured on the throwaway machine before the change.
        # Counting every step of the group again is the old verdict in the new clothes.
        Name = 'forced stop: a run whose escalation arrived is a run that worked'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '.All(same => same.Last().Arrived);'
        To = '.All(same => same.All(result => result.Arrived));'
        Test = 'EscalationRunTests.A_run_whose_escalation_arrived_is_a_run_that_worked'
    },
    @{
        # The document takes its verdict from the run rather than working one out of the steps.
        # A document counting steps on its own would say false over the same run the core calls
        # complete, and a script reading it would never learn the entry had arrived.
        Name = 'forced stop: the document says completed when the kill arrived'
        File = 'src\Bws.Cli\PlanJson.cs'
        From = 'Completed = run?.Completed,'
        To = 'Completed = run?.Results.All(result => result.Arrived),'
        Test = 'PlanDocumentGuards.A_forced_stop_whose_kill_arrived_is_written_as_completed'
    },
    # ---- UX-GUI-003, 2026-09-23: a write that cannot work says so before the plan ----
    @{
        # The door the row menu shares with the bar. The mutation asks about nothing, so a right
        # click over a driver opens the plan of nothing the bar no longer offers.
        Name = 'drivers: a plan over drivers alone is refused before it exists'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = '        if (Picking.OnlyDrivers(rows))'
        To = '        if (Picking.OnlyDrivers([]))'
        Test = 'DriverPickGuards.Asking_for_a_plan_over_drivers_alone_opens_none_and_says_why'
    },
    # ---- UX-GUI-004 (c), 2026-09-23: the restart as administrator opens where the old window was ----
    #
    # NOT GUARDED, said here: that Elevation.Restart passes the argument and that the window's Loaded
    # reaches TakeOverAsync through App - a press is a UAC prompt, and the test host is not App.
    @{
        # An undefined number parses and prints as itself, so only IsDefined refuses it.
        Name = 'hand-over: an enum value that is not a member is refused'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '            && Enum.IsDefined(value)'
        To = '            && true'
        Test = 'HandOverTests.A_hand_over_this_program_could_not_have_written_is_refused_whole'
    },
    @{
        # "Services, Drivers" parses to a member on an enum without flags - only the round trip refuses it.
        Name = 'hand-over: an enum value has to be written exactly as its member'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '            && string.Equals(value.ToString(), text, StringComparison.Ordinal);'
        To = '            && true;'
        Test = 'HandOverTests.A_hand_over_this_program_could_not_have_written_is_refused_whole'
    },
    @{
        # The cap before decoding - a hostile argument of any length would otherwise be decoded whole.
        Name = 'hand-over: an argument longer than this program writes is refused unread'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '        if (text.Length is 0 or > LongestArgument || !Base64Url.IsValid(text))'
        To = '        if (text.Length is 0 || !Base64Url.IsValid(text))'
        Test = 'HandOverTests.A_value_longer_than_this_program_writes_is_refused_before_it_is_decoded'
    },
    @{
        # Too many picked to fit: the writer leaves them behind and says so, rather than writing an
        # argument its own reader refuses.
        Name = 'hand-over: a selection too large is left behind rather than overflowing'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        # Re-anchored 2026-10-05 (G-7): every candidate goes through one budget check now.
        From = 'Write(handOver) is { Length: <= LongestArgument } written ? written : null;'
        To = 'Write(handOver);'
        Test = 'HandOverTests.A_selection_too_large_to_carry_is_left_behind_and_says_so'
    },
    @{
        # Picked entries no longer in the list are said, not dropped in silence (rule 8).
        Name = 'hand-over: picked entries that did not come back are said'
        File = 'src\Bws.Gui\MainWindow.HandOver.cs'
        From = '        if (gone > 0)'
        To = '        if (gone > 1000)'
        Test = 'HandOverGuards.The_list_the_search_the_picked_rows_and_the_open_plan_come_back'
    },
    @{
        # A refused hand-over is said - the person restarted expecting their work.
        Name = 'hand-over: a refused hand-over is said'
        File = 'src\Bws.Gui\MainWindow.HandOver.cs'
        From = '            _model.Says.AboutTheHandOver(Texts.Of("gui.handOver.refused"));'
        To = '            _ = Texts.Of("gui.handOver.refused");'
        Test = 'HandOverGuards.A_refused_hand_over_is_said_and_changes_nothing'
    },
    # ---- Outbound: the ways out of this machine that a System.Net check cannot see ----
    #
    # THE FIRST OF THESE IS THE ONE THAT MATTERS, AND IT IS NOT A MADE-UP BREAK - it puts a real
    # HTTP call into the product. Measured 2026-09-22 with exactly this mutation applied: the
    # build succeeds, CsWin32 emits the P/Invoke, Bws.Core binds winhttp.dll, three of the new
    # guards go red - and LayeringGuards.No_shipped_assembly_reaches_for_the_network, which is
    # the guard that held ADR-19 before that day, passes on all three projects. A WinHTTP call
    # carries no managed type reference at all, so the check that reads type references sees an
    # ordinary native call and says nothing. That measurement is the whole reason these guards
    # exist, and this entry is what stops it quietly ceasing to be true.
    @{
        Name = 'outbound: an HTTP call declared in the product reddens the build'
        File = 'src\Bws.Core\NativeMethods.txt'
        From = 'WIN32_ERROR'
        To = 'WIN32_ERROR' + [char]10 + 'WinHttpOpen'
        Test = 'OutboundGuards.No_shipped_assembly_binds_a_networking_module'
    },
    @{
        # The same line, judged by the guard that fires at the DECLARATION rather than at the
        # built module. Registered separately because the two answer for different halves: this
        # one still speaks when somebody writes the inventory entry and has not built yet.
        Name = 'outbound: the win32 inventory refuses an HTTP name'
        File = 'src\Bws.Core\NativeMethods.txt'
        From = 'WIN32_ERROR'
        To = 'WIN32_ERROR' + [char]10 + 'WinHttpOpen'
        Test = 'OutboundGuards.The_win32_inventory_names_nothing_that_reaches_the_network'
    },
    @{
        # The window has one native call and the same rule applies to it. A second inventory file
        # is exactly the place a check reading only the first would stop covering.
        Name = 'outbound: the window is held to the same inventory rule as the core'
        File = 'src\Bws.Gui\NativeMethods.txt'
        From = 'DWMWINDOWATTRIBUTE'
        To = 'DWMWINDOWATTRIBUTE' + [char]10 + 'WSAStartup'
        Test = 'OutboundGuards.The_win32_inventory_names_nothing_that_reaches_the_network'
    },
    @{
        # The reader, not the register. A metadata walk that stopped collecting modules would
        # leave every assertion above passing over an empty set, which is this project's worst
        # shape of failure: a thing that never ran looks exactly like a thing that found nothing.
        Name = 'outbound: the native module reader is reading something'
        File = 'tests\Bws.Architecture.Tests\AssemblyFacts.cs'
        From = 'if (!import.Module.IsNil)'
        To = 'if (import.Module.IsNil && !import.Module.IsNil)'
        Test = 'OutboundGuards.The_module_reader_is_reading_something'
    },
    @{
        # The list every assembly-reading guard in this project walks. A fourth project under src
        # would be read by none of them and would redden nothing at all.
        Name = 'outbound: the list of shipped projects still matches what is under src'
        File = 'tests\Bws.Architecture.Tests\GuardedAssemblies.cs'
        From = '["Bws.Core", "Bws.Cli", "Bws.Gui"]'
        To = '["Bws.Core", "Bws.Cli"]'
        Test = 'OutboundGuards.The_list_of_shipped_projects_still_matches_what_is_under_src'
    },
    @{
        # The half that reads somebody else's libraries. Pointed at a pattern that matches no file,
        # it would find nothing wrong with four libraries it never opened.
        Name = 'outbound: the scan of what ships beside us finds the libraries'
        File = 'tests\Bws.Architecture.Tests\OutboundRegisters.cs'
        From = 'Directory.EnumerateFiles(folder, "*.dll", SearchOption.TopDirectoryOnly)'
        To = 'Directory.EnumerateFiles(folder, "*.absent", SearchOption.TopDirectoryOnly)'
        Test = 'OutboundGuards.The_scan_of_what_ships_beside_us_found_the_libraries_it_is_meant_to_read'
    },
    @{
        # Back to the substring match that reddened the first run of this guard on SC_MANAGER_CONNECT.
        # The canary holds the register to whole-name matching, because "connect" and "socket" are
        # ordinary words and this repository has already paid once for a mechanical match on one.
        Name = 'outbound: the inventory register matches a name, not a fragment of one'
        File = 'tests\Bws.Architecture.Tests\OutboundRegisters.cs'
        From = 'name => declaration.StartsWith(name, StringComparison.OrdinalIgnoreCase));'
        To = 'name => declaration.Contains(name, StringComparison.OrdinalIgnoreCase));'
        Test = 'OutboundGuards.The_win32_inventory_names_nothing_that_reaches_the_network'
    },
    # ---- Signatures without the network ----
    #
    # The quiet mode stops Windows fetching a certificate mid-listing, and the entries
    # below hold the part that makes that safe rather than merely silent. A file that IS
    # properly signed can come back non-zero once the chain engine may not go and look, and
    # nothing may turn that into a sentence about somebody's certificate.
    @{
        Name = 'signature: a verdict about the chain is not stated when we refused to look'
        File = 'src\Bws.Core\WindowsBinaryInspector.Verdicts.cs'
        From = '        unchecked((int)0x800B0101) => true,'
        To = '        unchecked((int)0x800B0101) => true,' + [char]10 + '        unchecked((int)0x800B0109) => true,'
        Test = 'SignatureWithoutTheNetworkTests.A_verdict_about_the_chain_becomes_a_refusal_in_the_quiet_mode'
    },
    @{
        # THE ONE THAT WOULD BE A DISASTER. Refusing to reach the network may cost an answer and
        # may never produce one - a tool calling an unverified binary trusted would be worse
        # than a tool that said nothing at all. The mutation puts a chain failure on the Trusted
        # arm, which is the shape a hurried fix for a red build would take.
        Name = 'signature: nothing but a zero is ever reported as trusted'
        File = 'src\Bws.Core\WindowsBinaryInspector.Verdicts.cs'
        From = '        unchecked((int)0x800B0109) => SignatureStatus.UntrustedRoot,'
        To = '        unchecked((int)0x800B010A) => SignatureStatus.Trusted,' + [char]10 + '        unchecked((int)0x800B0109) => SignatureStatus.UntrustedRoot,'
        Test = 'SignatureWithoutTheNetworkTests.No_result_but_zero_is_ever_reported_as_trusted'
    },
    @{
        # THE DIRECTION THAT FINDS THINGS. A component we chose is in a project file and hard to
        # forget. One that arrives as somebody else's dependency arrives with no prompt at all,
        # ships, and creates the same licence obligation - WPF-UI.Abstractions is in the register
        # because a person noticed. The mutation is that person not noticing.
        Name = 'register: a package that ships and is not in the register is refused'
        File = 'packaging\components.json'
        From = '      "name": "WPF-UI.Abstractions",'
        To = '      "name": "WPF-UI.Abstractions.NotTheOneThatShips",'
        Test = 'ComponentRegisterGuards.Every_package_that_ships_is_in_the_register'
    },
    @{
        # A pin that stops matching is the whole point of having one. One digit, because a
        # mutation that rewrote the whole hash could be mistaken for a deliberate update.
        Name = 'register: a shipped binary that stops hashing to its pin is refused'
        File = 'packaging\components.json'
        From = '"sha256": "966176695819e39752211df271a53cee7df91f55a5e20ef9bf61fc7220fcaa1a"'
        To = '"sha256": "066176695819e39752211df271a53cee7df91f55a5e20ef9bf61fc7220fcaa1a"'
        Test = 'ComponentRegisterGuards.Every_pinned_binary_still_hashes_to_what_the_register_pins'
    },
    @{
        # PACKAGE 5 OF THE UX AUDIT, 2026-09-24 - UX-GUI-006 with backlog 231 and 232, and every
        # entry from here to the line saying so is one of its guards. The design is
        # docs/PROJEKT-TYP-STARTU-20260924.md. The first four hold the table the writer and the way
        # back share: if Written and Of stop being each other's inverse, a way back names a setting
        # that does not put the entry back. Which ORDER the writer makes its two calls in is not
        # here and cannot be - WindowsScmControl calls the system directly - and tools/plan-journey
        # holds that half on the throwaway machine.
        Name = 'start setting: manual writes the late flag false, as sc.exe does'
        File = 'src\Bws.Core\Planning\StartSetting.cs'
        From = '        StartSetting.Manual => (StartType.Manual, false),'
        To = '        StartSetting.Manual => (StartType.Manual, true),'
        Test = 'StartSettingTests.Every_setting_writes_the_late_flag_and_only_one_writes_it_true'
    },
    @{
        Name = 'start setting: automatic clears the late flag rather than keeping it'
        File = 'src\Bws.Core\Planning\StartSetting.cs'
        From = '        StartSetting.Automatic => (StartType.Automatic, false),'
        To = '        StartSetting.Automatic => (StartType.Automatic, true),'
        Test = 'StartSettingTests.Every_setting_reads_back_as_itself_through_the_table_the_writer_uses'
    },
    @{
        Name = 'start setting: the late flag on a manual entry is no setting this tool writes'
        File = 'src\Bws.Core\Planning\StartSetting.cs'
        From = '            (StartType.Manual, false) => StartSetting.Manual,'
        To = '            (StartType.Manual, _) => StartSetting.Manual,'
        Test = 'StartSettingTests.Nothing_is_named_for_a_setting_this_tool_cannot_write'
    },
    @{
        Name = 'start setting: an absent late flag is known, and it is not late'
        File = 'src\Bws.Core\Planning\StartSetting.cs'
        From = '|| entry.DelayedAuto.Outcome is not (ReadOutcome.Present or ReadOutcome.Absent))'
        To = '|| entry.DelayedAuto.Outcome is not ReadOutcome.Present)'
        Test = 'StartSettingTests.Nothing_is_named_for_a_setting_this_tool_cannot_write'
    },
    @{
        Name = 'way back: a delayed automatic entry is put back by name (backlog 232)'
        File = 'src\Bws.Core\Planning\PlanSteps.cs'
        From = 'internal static StartSetting? WayBackTo(ScmEntry entry) => StartSettings.Of(entry);'
        To = 'internal static StartSetting? WayBackTo(ScmEntry entry) => StartSettings.Of(entry) is StartSetting.AutomaticDelayed ? null : StartSettings.Of(entry);'
        Test = 'StartSettingTests.A_delayed_automatic_entry_gets_its_way_back_by_name'
    },
    @{
        # The old answer, restored: comparing the type alone. With a writer that clears the flag,
        # automatic on a delayed entry is a real change, and "already there" would be a lie.
        Name = 'already there: automatic on a delayed entry is a change now'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '            ActionKind.SetStartType => StartSettings.Of(target) == action.To,'
        To = '            ActionKind.SetStartType => target.StartType is { IsPresent: true } kept && kept.Value == StartSettings.Written(action.To!.Value).Type,'
        Test = 'StartSettingTests.Automatic_on_a_delayed_entry_is_a_change_and_the_late_setting_is_not'
    },
    @{
        Name = 'late start: an entry in a load order group is refused before planning'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '        if (action.To == StartSetting.AutomaticDelayed && target.LoadOrderGroup.IsPresent)'
        To = '        if (action.To == StartSetting.AutomaticDelayed && target.LoadOrderGroup.IsPresent && false)'
        Test = 'StartSettingTests.A_late_start_in_a_load_order_group_is_refused_before_anything_is_planned'
    },
    @{
        Name = 'keeps running: a running entry set to disabled is said to keep running'
        File = 'src\Bws.Core\Planning\StartTypeWarnings.cs'
        From = '        if (setting == StartSetting.Disabled
            && target.Status != EntryStatus.Stopped'
        To = '        if (setting == StartSetting.Manual
            && target.Status != EntryStatus.Stopped'
        Test = 'StartSettingTests.Disabling_a_running_entry_says_it_keeps_running'
    },
    @{
        Name = 'starts at next boot: said only of a stopped entry'
        File = 'src\Bws.Core\Planning\StartTypeWarnings.cs'
        From = 'if (StartSettings.StartsAtBoot(setting) && target.Status == EntryStatus.Stopped)'
        To = 'if (StartSettings.StartsAtBoot(setting) && target.Status != EntryStatus.Unknown)'
        Test = 'StartSettingTests.A_stopped_entry_set_to_start_at_boot_is_said_to_start_at_the_next_restart'
    },
    @{
        Name = 'also stop: taking the offer adds the stop step after the setting'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '                if (StopsAlong(action))
                {
                    AddStops(steps, cascade, target);'
        To = '                if (StopsAlong(action) && false)
                {
                    AddStops(steps, cascade, target);'
        Test = 'StartSettingTests.Taking_the_offer_puts_the_stop_after_the_setting_and_drops_the_sentence'
    },
    @{
        # REVERSED 2026-10-27, cause 6 above: until that day this entry proved there was NO stop step for an
        # entry read as stopped. Logic report R03 (the owner's decision "Sprawdzenie przed biegiem"): an entry
        # started between the preview and the press was then set to Disabled and left running under a plan
        # that said "and stop it". The step is always there now, and the runner says "already there" when it
        # is not needed - so this puts the old condition back where the step is added.
        Name = 'also stop: a stop step even for an entry read as stopped'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '                if (StopsAlong(action))
                {
                    AddStops(steps, cascade, target);'
        To = '                if (StopsAlong(action) && target.Status != EntryStatus.Stopped)
                {
                    AddStops(steps, cascade, target);'
        Test = 'StartSettingTests.The_offer_keeps_its_stop_for_an_entry_read_as_stopped'
    },
    @{
        Name = 'also stop: a stop rides only on disabled'
        File = 'src\Bws.Core\Planning\PlanBuilder.Shape.cs'
        From = '        if (action.AlsoStop && action is not { Kind: ActionKind.SetStartType, To: StartSetting.Disabled })'
        To = '        if (action.AlsoStop && action is not { Kind: ActionKind.SetStartType })'
        Test = 'StartSettingTests.A_stop_rides_only_on_disabled'
    },
    @{
        Name = 'also stop: the way back sets the entry back before it starts it'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '            .ThenByDescending(one => one.Setting)'
        To = '            .ThenBy(one => one.Setting)'
        Test = 'StartSettingTests.The_way_back_from_disabling_and_stopping_sets_it_back_before_starting_it'
    },
    @{
        Name = 'also stop: the line to paste carries --stop'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        # RE-ANCHORED 2026-10-05 - the line moved into Line (stability report W-12) - and 2026-11-24, when Line
        # took a list of words (backlog 555 part a2).
        From = 'return Line(Verb(action.Kind), action.ServiceName, [word], action.AlsoStop ? [AlsoStop] : []);'
        To = 'return Line(Verb(action.Kind), action.ServiceName, [word], action.AlsoStop && false ? [AlsoStop] : []);'
        Test = 'StartSettingTests.The_line_for_the_offer_carries_the_stop'
    },
    @{
        Name = 'also stop: a selection carrying the stop is ordered like a stop'
        File = 'src\Bws.Core\Planning\BulkPlanBuilder.cs'
        From = '(action.Kind == ActionKind.SetStartType && !action.AlsoStop)'
        To = '(action.Kind == ActionKind.SetStartType)'
        Test = 'StartSettingTests.A_selection_that_also_stops_is_ordered_like_a_stop'
    },
    @{
        Name = 'also stop: the stop reaches every entry of a selection'
        File = 'src\Bws.Core\Planning\BulkPlanBuilder.cs'
        # RE-ANCHORED 2026-11-24 - the ask carries the recovery change as well (backlog 555 part a2), and
        # 2026-11-30 the line breaks before the account change (part c).
        From = 'action.Kind, name, action.IncludeDependents, action.To, AlsoStop: action.AlsoStop, Recovery: action.Recovery,'
        To = 'action.Kind, name, action.IncludeDependents, action.To, AlsoStop: false, Recovery: action.Recovery,'
        Test = 'AlsoStopGuards.Taking_the_offer_rebuilds_the_sheet_with_the_stop_after_the_setting'
    },
    @{
        Name = 'writer: a setting nobody defined is refused before a handle is opened'
        File = 'src\Bws.Core\WindowsScmControl.cs'
        From = '        if (!Enum.IsDefined(wanted))'
        To = '        if (!Enum.IsDefined(wanted) && false)'
        Test = 'StartTypeTests.A_start_type_the_manager_cannot_be_told_is_refused_before_anything_is_opened'
    },
    @{
        Name = 'start-type: --stop beside a word other than disabled is refused'
        File = 'src\Bws.Cli\Refusals.cs'
        From = '        if (asked.AlsoStop && setting != StartSetting.Disabled)'
        To = '        if (asked.AlsoStop && setting is null)'
        Test = 'StartSettingCommandTests.A_stop_beside_any_word_but_disabled_is_refused_before_anything_is_read'
    },
    @{
        Name = 'start-type: --stop is a switch of that verb and no other'
        File = 'src\Bws.Cli\OptionSurface.cs'
        From = '        ("--stop", [CommandKind.SetStartType]),'
        To = '        ("--stop", [CommandKind.SetStartType, CommandKind.Stop]),'
        Test = 'StartSettingCommandTests.A_stop_switch_on_another_verb_is_an_option_that_verb_does_not_take'
    },
    @{
        Name = 'plan document: a late step carries delayedAuto true beside startType Automatic'
        File = 'src\Bws.Cli\PlanJson.cs'
        From = '        step.To is { } setting ? StartSettings.Written(setting).Delayed : null;'
        To = '        step.To is { } setting ? StartSettings.Written(setting).Delayed && false : null;'
        Test = 'StartSettingCommandTests.The_plan_document_says_a_late_setting_the_way_the_listing_does'
    },
    @{
        Name = 'plan document: a stop riding on a setting says alsoStop'
        File = 'src\Bws.Cli\PlanJson.cs'
        From = '            AlsoStop = plan.Action.AlsoStop,'
        To = '            AlsoStop = false,'
        Test = 'StartSettingCommandTests.A_stop_riding_on_a_setting_is_asked_for_and_its_step_carries_no_setting'
    },
    @{
        Name = 'offer: none under a sheet that has already run'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        # Re-anchored 2026-12-22: both lists that offer something ask one property.
        From = '    private bool StillAQuestion => _run is null && !Busy;'
        To = '    private bool StillAQuestion => !Busy;'
        Test = 'AlsoStopGuards.A_sheet_that_has_run_offers_nothing'
    },
    @{
        Name = 'hand-over: the stop crosses a restart as administrator'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '            AlsoStop = picked.Length > 0 && wire.Stop,'
        To = '            AlsoStop = picked.Length > 0 && wire.Stop && false,'
        Test = 'AlsoStopGuards.The_stop_crosses_a_restart_as_administrator_with_the_setting'
    },
    @{
        Name = 'hand-over: a stop beside anything but disabled is refused whole'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '|| (wire.Stop && setting != StartSetting.Disabled))'
        To = '|| (wire.Stop && setting == StartSetting.Disabled && false))'
        Test = 'HandOverTests.A_hand_over_this_program_could_not_have_written_is_refused_whole'
    },
    @{
        Name = 'offer: the door refuses while the sheet offers nothing'
        File = 'src\Bws.Gui\PlanDoors.cs'
        # Re-anchored 2026-09-30: one door for both offers, TakeTheOffer, asking both lists (W-4).
        # AND ITS TEST MOVED THE SAME DAY, BECAUSE IT WAS MISSED: during a run Preview refuses the
        # press by itself (G-1, 2026-09-29), so the running sheet no longer tests this condition at
        # all. On a sheet that has already run nothing else refuses - the record is where the door's
        # own question is the only thing between a press and a rebuilt plan.
        From = '            || !_model.Planned.Warnings.Concat(_model.Planned.Problems).Any(line => line.HasOffer && line.Offer == offer))'
        To = '            || !_model.Planned.Warnings.Concat(_model.Planned.Problems).Any(line => (line.HasOffer && line.Offer == offer) || true))'
        Test = 'AlsoStopGuards.A_sheet_that_has_run_offers_nothing'
    },
    @{
        # Added 2026-09-24 from the CodeRabbit review of PR #19: the test asked for a startup type
        # plan and never asked WHICH setting, so any one of the four passed.
        Name = 'row menu: the setting chosen is the setting planned'
        File = 'src\Bws.Gui\RowMenu.cs'
        From = 'window.Plans.Preview(ActionKind.SetStartType, setting))'
        To = 'window.Plans.Preview(ActionKind.SetStartType, StartSetting.AutomaticDelayed))'
        Test = 'RowMenuGuards.The_start_type_item_holds_the_bar_s_four_settings_and_one_opens_its_plan'
    },
    @{
        # G-7. The commands are rendered when a plan is shown - the risk of keeping them is a new
        # plan still showing the old plan's commands.
        Name = 'plan sheet: a new plan renders its own commands'
        # Re-anchored 2026-12-22: every list of the sheet is kept by Once, so this is one plan's lines under
        # another plan's steps, whichever list it is.
        File = 'src\Bws.Gui\ViewModels\Once.cs'
        From = 'if (_kept is not { } kept || !EqualityComparer<TAbout>.Default.Equals(kept.About, about))'
        To = 'if (_kept is not { } kept)'
        Test = 'PlanSheetListsTests.The_commands_and_the_warnings_are_the_same_lists_however_often_they_are_read'
    },
    # W3 / S-6, 2026-09-29: the pauses between looks at a plan step grow, and these hold what the speed
    # must not cost.
    @{
        # PACKAGE C OF THE STABILITY REPORT, 2026-09-30 (W-1, owner's decision of 2026-09-29): the
        # limit counts from the LAST PROGRESS. Without the reset a service stopping honestly past the
        # limit is given up on at the limit - and a restart of it used to leave it stopped.
        Name = 'plan limit: the limit counts from the last progress'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '                movedAt = now;'
        To = '                _ = now;'
        Test = 'PlanRunProgressTests.A_stop_that_keeps_making_progress_past_the_limit_is_watched_to_its_end'
    },
    @{
        # W-7: a stop to an entry already stopping is refused by the manager, so it is waited for.
        Name = 'plan wait: an entry already on its way is waited for rather than asked'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        # RE-ANCHORED 2026-11-25: the directions are asked by kind of step since pausing arrived (555 part b),
        # and the watch is told whether the pending state was already seen (review of PR #135).
        From = '                ? WaitFor(step, target, timeout, started, Unasked, asked: false, begun: status == Pending(step.Operation))'
        To = '                ? null'
        Test = 'PlanRunProgressTests.A_stop_that_meets_an_entry_already_stopping_asks_nothing_and_waits_for_it'
    },
    @{
        # W-1 itself: the start that puts a service back waits for it to finish stopping.
        Name = 'plan wait: a start waits for the entry to finish stopping before it asks'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        # RE-ANCHORED 2026-11-25: watched until it heads nowhere the step waits for (review of PR #135).
        From = '        var watched = Watch(step.ServiceName, now => !HeadingAway(step.Operation, now), timeout, Unasked);'
        To = '        var watched = Watch(step.ServiceName, now => true, timeout, Unasked);'
        Test = 'PlanRunProgressTests.A_restart_whose_stop_ran_out_starts_the_entry_once_it_has_finished_stopping'
    },
    @{
        # Nothing sent, so a failure in our own words - never a request the manager refuses.
        Name = 'plan wait: an entry that never leaves the other way is never asked'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        # RE-ANCHORED 2026-11-25: the sentence is asked by kind of step since pausing arrived (555 part b),
        # about the state last seen rather than the first (review of PR #135).
        From = '            _ => Refused(step, ControlAnswer.Refused(0, NeverAsked(step.Operation, Where(seen))), Where(seen), Holding(seen), started)'
        To = '            Settled.GaveUp => null, _ => Refused(step, ControlAnswer.Refused(0, NeverAsked(step.Operation, Where(seen))), Where(seen), Holding(seen), started)'
        Test = 'PlanRunProgressTests.An_entry_that_never_leaves_the_other_way_is_never_asked'
    },
    @{
        # W-7: a start the service did not survive is over at once, not a minute later.
        Name = 'plan wait: a start that falls back to stopped fails at once'
        # RE-ANCHORED 2026-11-25: FellBack moved to PlanRunner.Directions and is asked by kind of step (555 b).
        File = 'src\Bws.Core\Planning\PlanRunner.Directions.cs'
        From = '        StepOperation.Start => status == EntryStatus.Stopped,'
        To = '        StepOperation.Start => status == EntryStatus.Unknown,'
        Test = 'StartFellOverTests.A_start_that_falls_back_to_stopped_fails_at_once_with_the_service_exit_code'
    },
    @{
        # The mirror is deliberately not a failure - Running just after a stop is ordinary.
        Name = 'plan wait: a stop that reads running after the request is not a failure'
        # RE-ANCHORED 2026-11-25: FellBack moved to PlanRunner.Directions and is asked by kind of step (555 b) -
        # its last arm answers for a stop, and the mutant makes Running after a stop a fall.
        File = 'src\Bws.Core\Planning\PlanRunner.Directions.cs'
        From = '        _ => false'
        To = '        _ => status == EntryStatus.Running'
        Test = 'StartFellOverTests.A_stop_that_still_reads_running_just_after_the_request_is_watched_rather_than_failed'
    },
    @{
        # The owner's decision of 2026-09-30: the exit code travels as errorCode.
        Name = 'plan wait: the number of a start that fell back is its exit code'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            ErrorCode = code,'
        To = '            ErrorCode = 0,'
        Test = 'StartFellOverTests.A_start_that_falls_back_to_stopped_fails_at_once_with_the_service_exit_code'
    },
    @{
        # And the service's own code in the words only, never where a Windows number is expected.
        Name = 'plan wait: a service specific code travels in the words'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '                ? string.Create(CultureInfo.InvariantCulture, $"{words} ({progress.ServiceExitCode})")'
        To = '                ? string.Create(CultureInfo.InvariantCulture, $"{words}")'
        Test = 'StartFellOverTests.A_service_specific_code_travels_in_the_words_and_never_as_the_number'
    },
    @{
        # W-11: the second Ctrl+C ends the watching instead of waiting out a step in flight.
        Name = 'plan halt: abandonment ends a watch after the request'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '        internal bool Asked => Abandonment.IsCancellationRequested;'
        To = '        internal bool Asked => false;'
        Test = 'PlanRunHaltTests.Abandoning_during_the_watch_ends_it_rather_than_waiting_out_the_limit'
    },
    @{
        # A step not yet asked stops on an interruption exactly as one not yet reached.
        Name = 'plan halt: an interruption reaches a forward step still waiting to be asked'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            Interruption.IsCancellationRequested,'
        To = '            false,'
        Test = 'PlanRunHaltTests.An_interruption_skips_a_step_going_forward_that_is_still_waiting_to_be_asked'
    },
    @{
        # A halted watch that asked nothing is a step never attempted, which the way back skips.
        Name = 'plan halt: a halted watch before any request is a step never attempted'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            Settled.Halted when !asked =>'
        To = '            Settled.Halted when asked =>'
        Test = 'PlanRunHaltTests.Abandoning_while_an_entry_already_on_its_way_is_watched_reports_a_step_never_attempted'
    },
    @{
        # An ending exists for the entry stuck in StopPending, so it is never waited for as on its way.
        Name = 'plan: an ending is never waited for as though it were already on its way'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = '        if (step.Operation != StepOperation.Terminate'
        To = '        if (true'
        Test = 'EscalationRunTests.The_process_is_ended_when_the_stop_before_it_ran_out_of_time'
    },
    @{
        # The old measure, read off the whole step, would name a stop that kept making progress.
        Name = 'plan: a step that kept making progress past the ceiling is not named'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        [.. Results.Where(result => result.Answered > Ceiling.TotalMilliseconds)];'
        To = '        [.. Results.Where(result => result.Milliseconds > Ceiling.TotalMilliseconds)];'
        Test = 'PlanRunCeilingTests.A_step_that_kept_making_progress_past_the_ceiling_is_not_named'
    },
    @{
        # W-8, owner's decision of 2026-09-30: a warning, not a refusal.
        Name = 'plan: starting a disabled stopped entry is warned about'
        File = 'src\Bws.Core\Planning\RefusedStartWarnings.cs'
        From = '            && target.Status is EntryStatus.Stopped or EntryStatus.StopPending)'
        To = '            && target.Status is EntryStatus.Running)'
        Test = 'RefusedStartWarningTests.Starting_a_disabled_entry_that_is_stopped_says_Windows_will_refuse_it'
    },
    @{
        Name = 'plan: starting a paused entry is warned about'
        File = 'src\Bws.Core\Planning\RefusedStartWarnings.cs'
        From = '        if (target.Status is EntryStatus.Paused or EntryStatus.PausePending)'
        To = '        if (target.Status is EntryStatus.PausePending)'
        Test = 'RefusedStartWarningTests.Starting_a_paused_entry_says_a_start_does_not_resume_it'
    },
    @{
        # A paused service takes a stop, so only a start meets the refusal.
        Name = 'plan: only a start meets the refused start warnings'
        File = 'src\Bws.Core\Planning\RefusedStartWarnings.cs'
        From = '        if (action.Kind != ActionKind.Start)'
        To = '        if (action.Kind == ActionKind.SetStartType)'
        Test = 'RefusedStartWarningTests.Stopping_a_paused_entry_is_not_warned_about'
    },
    @{
        # Nothing refused a start the service did not survive, so the terminal does not say refused.
        Name = 'command line: a start that fell over is not called refused'
        File = 'src\Bws.Cli\PlanText.cs'
        From = '        StepOutcome.Failed => result.StoppedWhileStarting'
        To = '        StepOutcome.Failed => false'
        Test = 'StartFellOverSentenceTests.A_service_that_stopped_while_starting_is_not_called_refused'
    },
    # W3 / S-5, 2026-09-29: RequiredByPass asks several entries at once, each call with its own
    # manager handle. What a parallel loop gets wrong without a sound is held here.
    @{
        # Every entry is asked about and every answer lands - in somebody else's entry.
        Name = 'required by: each answer lands in its own entry'
        File = 'src\Bws.Core\RequiredByPass.cs'
        From = 'RequiredBy = catalog.ReadDependents(entries[index].ServiceName)'
        To = 'RequiredBy = catalog.ReadDependents(entries[entries.Count - 1 - index].ServiceName)'
        Test = 'RequiredByPassParallelTests.Asked_several_at_once_every_entry_keeps_its_own_answer_and_the_order_it_came_in'
    },
    # W4 / S-1, 2026-09-29, the owner's decision in ADR-13: a full reading after a plan, after a
    # change to what is installed and for a new family in the question KEEPS what the window knows
    # about files, and F5 verifies everything. Plus 468: every pass asks through a fresh inspector.
    @{
        # The other half: whatever went stale since the last F5 goes away at the next one.
        Name = 'kept files: F5 keeps nothing'
        File = 'src\Bws.Gui\ViewModels\MainViewModel.cs'
        From = 'Task.WhenAll(ReadMachineAsync(Relisting.Afresh),'
        To = 'Task.WhenAll(ReadMachineAsync(Relisting.Keeping),'
        Test = 'KeptFileAnswersTests.F5_verifies_every_file_again'
    },
    @{
        # Keyed by the FILE: a moved binary is a different key and has to be verified.
        Name = 'kept files: a changed path is not kept'
        File = 'src\Bws.Core\SecondPass.cs'
        From = 'kept.Add(entry.BinaryFile.Outcome == ReadOutcome.Present && known.TryGetValue(entry.BinaryFile.Value!, out var answer)'
        To = 'kept.Add(entry.BinaryFile.Outcome == ReadOutcome.Present && known.TryGetValue(known.Keys.First(), out var answer)'
        Test = 'SecondPassKeepTests.A_new_path_and_a_changed_path_are_verified_and_nothing_else_is'
    },
    @{
        # Gathered, the process warnings would pin every entry's processes on the first one.
        Name = 'plan sheet: a process that takes others with it is not gathered'
        File = 'src\Bws.Gui\ViewModels\PlanWords.cs'
        From = '            if (kind.Key is PlanWarningKind.CriticalService or PlanWarningKind.CriticalStartType)'
        To = '            if (kind.Key is PlanWarningKind.CriticalService or PlanWarningKind.CriticalStartType or PlanWarningKind.TerminationTakesWithIt)'
        Test = 'CriticalEntryWindowGuards.A_process_that_takes_others_with_it_keeps_a_sentence_of_its_own'
    },
    # PACKAGE A OF THE EXTERNAL STABILITY REPORT, 2026-09-29 (docs/ANALIZA-RAPORTU-STABILNOSCI-20260929.md,
    # backlog 486). A run that is going keeps its sheet, its report and the window's hold on it - G-1 and
    # G-2 - and readings that were lost or left stale come back - G-5, G-6, X-1. NOT HERE, AND SAID: the
    # refresh after a run moved out of the catch meant for a refused plan (G-2) has no entry, because
    # nothing in the test host can make that refresh throw an InvalidOperationException now that X-1
    # keeps a name to one row. The move is one statement and the comment beside it says why.
    @{
        Name = 'run holds the sheet: the sheet will not be put away mid-run'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        From = 'if (!Showing || Busy)'
        To = 'if (!Showing)'
        Test = 'RunHoldsTheSheetGuards.Nothing_else_takes_the_sheet_or_starts_a_second_run_while_one_is_going'
    },
    @{
        Name = 'run holds the sheet: no new plan is put over a running one'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        From = 'if (Busy || (!plan.IsRunnable && plan.Problems.Count == 0))'
        To = 'if (!plan.IsRunnable && plan.Problems.Count == 0)'
        Test = 'RunHoldsTheSheetGuards.Nothing_else_takes_the_sheet_or_starts_a_second_run_while_one_is_going'
    },
    @{
        Name = 'run holds the sheet: the window asks the run it holds, not only the sheet'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = 'if (_running is { IsCompleted: false } || !_model.Planned.CanCarryOut'
        To = 'if (!_model.Planned.CanCarryOut'
        Test = 'RunHoldsTheSheetGuards.A_press_while_the_window_holds_a_run_starts_nothing'
    },
    @{
        Name = 'run holds the sheet: a run of nothing does not say done'
        # RE-ANCHORED 2026-11-16: the sentence moved to FinishedRun when the result got a block.
        File = 'src\Bws.Gui\ViewModels\FinishedRun.cs'
        From = '        if (run.Runs.Count == 0)'
        To = '        if (run.Runs.Count == -1)'
        Test = 'RunHoldsTheSheetGuards.A_run_that_carried_nothing_out_does_not_say_done'
    },
    # Package B2 of the stability report, 2026-09-30 (W-3, W-6): what ending a process sets off, read
    # when the plan is built, and who lives in the process read again just before it is ended.
    @{
        # Re-anchored 2026-09-30 (backlog 501): the restart warning is built with its delays in
        # AddWarnings rather than through Warn.
        Name = 'aftermath: a restart in the recovery list is said'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '        if (restarts.Count > 0)'
        To = '        if (restarts.Count > 99)'
        Test = 'AftermathTests.A_restart_in_the_recovery_list_is_said_before_anything_is_ended'
    },
    @{
        Name = 'aftermath: a program in the recovery list is said'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '        Warn(warnings, target, Having(recovery, RecoveryAction.RunProgram), PlanWarningKind.RecoveryRunsProgram);'
        To = ''
        Test = 'AftermathTests.A_neighbour_that_sets_a_program_off_is_named_and_the_entry_is_asked_first'
    },
    @{
        Name = 'aftermath: an item with no name is said rather than dropped'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '        Warn(warnings, target, Having(recovery, RecoveryAction.Unnamed), PlanWarningKind.RecoveryUnnamed);'
        To = ''
        Test = 'AftermathTests.An_item_this_tool_has_no_name_for_is_said_rather_than_guessed_at'
    },
    @{
        Name = 'aftermath: a computer restart is a refusal'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '        if (restarting.Count > 0)'
        To = '        if (restarting.Count > 99)'
        Test = 'AftermathTests.A_computer_restart_anywhere_in_a_neighbours_list_is_a_refusal'
    },
    @{
        # First only: the third item of a list is the one this refusal exists for, because nobody can
        # read which failure the manager is on.
        # Re-anchored 2026-09-30 (backlog 501): the list holds items with a delay, not bare kinds.
        # Re-anchored 2026-10-07 (backlog 541): the reading carries the reset period beside the items.
        Name = 'aftermath: an item counts anywhere in the list, not only first'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'one.Actions.Value!.Items.Any(item => item.Action == action)'
        To = 'one.Actions.Value!.Items.FirstOrDefault().Action == action'
        Test = 'AftermathTests.A_computer_restart_anywhere_in_a_neighbours_list_is_a_refusal'
    },
    @{
        Name = 'aftermath: a recovery list the manager will not show is a refusal'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '.Where(one => one.Actions.Outcome == ReadOutcome.Denied)'
        To = '.Where(one => one.Actions.Outcome == ReadOutcome.NotRead)'
        Test = 'AftermathTests.A_recovery_list_the_manager_will_not_show_is_a_refusal'
    },
    @{
        Name = 'aftermath: a critical process is a refusal'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'ReadOutcome.Present when facts.Critical.Value => new PlanProblem(PlanProblemKind.ProcessIsCritical'
        To = 'ReadOutcome.Present when !facts.Critical.Value && facts.Critical.ErrorCode == -1 => new PlanProblem(PlanProblemKind.ProcessIsCritical'
        Test = 'AftermathTests.A_critical_process_is_refused_before_anything_else_is_asked'
    },
    @{
        Name = 'aftermath: not knowing whether the process is critical is a refusal'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '        ReadOutcome.Denied => new PlanProblem(PlanProblemKind.AftermathUnreadable, target.ServiceName, []),'
        To = '        ReadOutcome.Denied => null,'
        Test = 'AftermathTests.Not_knowing_whether_the_process_is_critical_is_a_refusal'
    },
    @{
        # The wiring rather than the predicate: the question asked, and asked where the right to end
        # the process is asked - before the road is worked out.
        Name = 'aftermath: the critical question is asked beside the right to end'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = '            return Aftermath.Critical(facts, target);'
        To = '            return null;'
        Test = 'AftermathTests.A_critical_process_is_refused_before_anything_else_is_asked'
    },
    @{
        # The cascade gets a polite stop, and one that fails holds the ending - so nothing in it dies
        # with the process, and asking about it would warn about restarts that never come.
        Name = 'aftermath: the cascade is never asked'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = '        return Aftermath.Weigh(processes, facts, target, InOrder(asked, sharing), action, processId);'
        To = '        return Aftermath.Weigh(processes, facts, target, [.. cascade, .. InOrder(asked, sharing)], action, processId);'
        Test = 'AftermathTests.The_cascade_is_never_asked_because_nothing_in_it_dies_with_the_process'
    },
    @{
        Name = 'ending: a service that moved into the process holds the ending'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = '        return newcomers.Count > 0'
        To = '        return newcomers.Count > 99'
        Test = 'EndingCompanyRunTests.A_service_that_moved_into_the_process_after_the_preview_holds_the_ending'
    },
    @{
        Name = 'ending: a neighbour the plan named is not a stranger'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'var named = new HashSet<string>(step.TakesWithIt ?? [], StringComparer.OrdinalIgnoreCase) { step.ServiceName };'
        To = 'var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { step.ServiceName };'
        Test = 'EndingCompanyRunTests.A_neighbour_the_plan_named_is_not_a_stranger'
    },
    @{
        Name = 'ending: a running dependant outside the process holds the ending'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'running.Contains(dependent) && !inside.Contains(dependent)'
        To = 'running.Contains(dependent) && inside.Contains(dependent)'
        Test = 'EndingCompanyRunTests.A_dependant_that_started_outside_the_process_after_the_preview_holds_the_ending'
    },
    @{
        Name = 'ending: a stopped dependant needs nothing from the process'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'running.Contains(dependent) && !inside.Contains(dependent)'
        To = '!inside.Contains(dependent)'
        Test = 'EndingCompanyRunTests.A_stopped_dependant_and_one_inside_the_process_hold_nothing_back'
    },
    @{
        Name = 'ending: a dependant inside the process dies with it rather than holding it'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'running.Contains(dependent) && !inside.Contains(dependent)'
        To = 'running.Contains(dependent)'
        Test = 'EndingCompanyRunTests.A_stopped_dependant_and_one_inside_the_process_hold_nothing_back'
    },
    @{
        Name = 'ending: a company that cannot be listed ends nothing'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = '        if (!statuses.IsPresent)'
        To = '        if (!statuses.IsPresent && statuses.ErrorCode == -1)'
        Test = 'EndingCompanyRunTests.A_process_whose_company_cannot_be_read_is_not_ended'
    },
    @{
        Name = 'ending: dependants that cannot be read end nothing'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = '            if (dependents.Outcome == ReadOutcome.Denied)'
        To = '            if (dependents.Outcome == ReadOutcome.NotRead)'
        Test = 'EndingCompanyRunTests.A_process_whose_company_cannot_be_read_is_not_ended'
    },
    @{
        # Watching for Stopped alone is how a step waited the whole limit over a service running again.
        Name = 'ending: an entry back in another process ends the watch'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            ended: step.Operation == StepOperation.Terminate ? step.ProcessId : null);'
        To = '            ended: null);'
        Test = 'EndingCompanyRunTests.An_entry_back_in_a_new_process_is_said_at_once_rather_than_after_the_limit'
    },
    @{
        # Measured: the manager marks a restarting entry start pending with no process for 31-45 ms.
        Name = 'ending: no process yet is not the entry back'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = 'ended is { } gone && progress.ProcessId != 0 && progress.ProcessId != (uint)gone;'
        To = 'ended is { } gone && progress.ProcessId != (uint)gone;'
        Test = 'EndingCompanyRunTests.An_entry_being_started_with_no_process_yet_is_watched_on'
    },
    @{
        Name = 'ending: an entry back says it came back rather than that it fell over'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = '            Settled.Over when step.Operation == StepOperation.Terminate =>'
        To = '            Settled.Over when step.Operation == StepOperation.SetStartType =>'
        Test = 'EndingCompanyRunTests.An_entry_back_in_a_new_process_is_said_at_once_rather_than_after_the_limit'
    },
    @{
        Name = 'aftermath words: the terminal reaches the recovery warnings'
        File = 'src\Bws.Cli\PlanText.Starting.cs'
        From = '        _ => Aftermath(warning)'
        To = '        _ => throw new ArgumentOutOfRangeException(nameof(warning))'
        Test = 'AftermathSentenceTests.Each_warning_has_its_own_sentence_in_both_numbers'
    },
    @{
        Name = 'aftermath words: the terminal does not call an ending undone at once refused'
        File = 'src\Bws.Cli\PlanText.cs'
        From = '        StepOutcome.Failed when result.StartedAgain => Texts.Of('
        To = '        StepOutcome.Failed when result.StartedAgain && result.ErrorCode == -1 => Texts.Of('
        Test = 'AftermathSentenceTests.An_ending_the_manager_undid_at_once_is_not_called_refused'
    },
    @{
        Name = 'aftermath words: the window reaches the recovery warnings'
        File = 'src\Bws.Gui\ViewModels\PlanWords.Starting.cs'
        From = '        _ => Aftermath(warning)'
        To = '        _ => throw new ArgumentOutOfRangeException(nameof(warning))'
        Test = 'AftermathWordsGuards.Each_warning_has_its_own_sentence_in_both_numbers'
    },
    @{
        # Package D, W-5 (2026-09-30): a step putting something back gives back only what the run took.
        Name = 'put back: nothing is given back that the run never took down'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'StepReason.Restore when !NetEffect.TookDown(results, step.ServiceName) => SkipReason.NothingToPutBack,'
        To = 'StepReason.Restore when NetEffect.TookDown(results, step.ServiceName) => SkipReason.NothingToPutBack,'
        Test = 'PutBackTests.Stop_pressed_before_a_restart_gives_nothing_back'
    },
    @{
        Name = 'put back: a dependant somebody else stopped is left stopped'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'StepReason.Restore when !NetEffect.TookDown(results, step.ServiceName) => SkipReason.NothingToPutBack,'
        To = 'StepReason.Restore when !NetEffect.TookDown(results, step.ServiceName) && step.ServiceName.Length < 0 => SkipReason.NothingToPutBack,'
        Test = 'PutBackTests.A_dependant_somebody_else_stopped_before_the_run_is_left_stopped'
    },
    @{
        Name = 'put back: an interrupted restart of a selection starts nothing it did not stop'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'StepReason.Restore when !NetEffect.TookDown(results, step.ServiceName) => SkipReason.NothingToPutBack,'
        To = 'StepReason.Restore when step.ServiceName.Length < 0 => SkipReason.NothingToPutBack,'
        Test = 'PutBackTests.An_interrupted_restart_of_a_selection_starts_nothing_it_did_not_stop'
    },
    @{
        Name = 'put back: an ending counts as taking down what it ended'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '&& moved.Last is StepOperation.Stop or StepOperation.Terminate;'
        To = '&& moved.Last is StepOperation.Stop;'
        Test = 'PutBackTests.An_entry_its_ending_took_down_is_given_back_although_its_own_stop_was_refused'
    },
    @{
        Name = 'put back: an ending Windows undid at once still took the entry down'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '                && !(endingCounts && result.StartedAgain))'
        To = '                && true)'
        Test = 'PutBackTests.An_ending_Windows_answered_by_starting_the_entry_again_still_took_it_down'
    },
    @{
        Name = 'put back: a neighbour found stopped was not in the process the ending took'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = 'if (!moves.ContainsKey(name) && !foundStopped.Contains(name))'
        To = 'if (!moves.ContainsKey(name))'
        Test = 'PutBackTests.A_neighbour_found_stopped_is_not_started_after_the_process_ends'
    },
    @{
        Name = 'restart: a stopped entry is planned as its start'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'action.Kind == ActionKind.Restart && target.Status == EntryStatus.Stopped'
        To = 'action.Kind == ActionKind.Restart && target.Status == EntryStatus.Running'
        Test = 'RestartOfStoppedTests.A_restart_of_a_stopped_entry_is_one_start_asked_for'
    },
    @{
        Name = 'restart: a running entry is still a stop and a start put back'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'action.Kind == ActionKind.Restart && target.Status == EntryStatus.Stopped'
        To = 'action.Kind == ActionKind.Restart'
        Test = 'RestartOfStoppedTests.A_restart_of_a_running_entry_is_still_a_stop_and_a_start_put_back'
    },
    @{
        Name = 'restart: the plan says a restart of a stopped entry only starts it'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'if (asked != action)'
        To = 'if (asked == action)'
        Test = 'RestartOfStoppedTests.A_restart_of_a_stopped_entry_is_one_start_asked_for'
    },
    @{
        Name = 'restart: a stopped entry takes no dependant down'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'var blocking = asked.Kind is ActionKind.Start'
        To = 'var blocking = action.Kind is ActionKind.Start'
        Test = 'RestartOfStoppedTests.A_restart_of_a_stopped_entry_takes_no_dependant_down'
    },
    @{
        Name = 'restart: a stopped disabled entry is warned about rather than refused'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'if (StuckDown(asked.Kind, target,'
        To = 'if (StuckDown(action.Kind, target,'
        Test = 'RestartOfStoppedTests.A_restart_of_a_stopped_disabled_entry_warns_the_way_its_start_does'
    },
    @{
        Name = 'start words: the terminal reaches the sentences about the start in a plan'
        File = 'src\Bws.Cli\PlanText.Warnings.cs'
        From = '        _ => Starting(warning)'
        To = '        _ => Aftermath(warning)'
        Test = 'PlanSentenceGuards.Every_kind_of_warning_has_words_of_its_own'
    },
    @{
        Name = 'start words: the window reaches the sentences about the start in a plan'
        File = 'src\Bws.Gui\ViewModels\PlanWords.Warnings.cs'
        From = '        _ => Starting(warning)'
        To = '        _ => Aftermath(warning)'
        Test = 'PlanSentenceGuards.Every_kind_of_warning_has_words_of_its_own'
    },
    @{
        # PACKAGE GUI OF THE STABILITY REPORT, 2026-09-30 - backlog 497 (the second way of stopping a
        # run in the window) and W-4 / backlog 496 (the offer to stop dependants in the way). The
        # design is docs/PROJEKT-PRZERWANIE-I-ZALEZNI-20260930.md. Every entry from here to the end is
        # one of its guards. What has no entry, said rather than left out: that the wait is measured on
        # the monotonic clock (a mutant would have to change a type - UnderwayTests holds it with a
        # clock whose wall time jumps), and that the offer's count names each dependant once (no guard
        # builds two targets sharing one).
        #
        # The door refuses the second level before the first and before the wait.
        Name = 'abandon: the door refuses before the first level and the wait'
        File = 'src\Bws.Gui\ViewModels\Underway.cs'
        From = '        if (!CanAbandon)'
        To = '        if (!_running)'
        Test = 'AbandonGuards.A_double_press_on_Interrupt_never_reaches_the_second_level'
    },
    @{
        Name = 'abandon: the second level waits three seconds and not none'
        File = 'src\Bws.Gui\ViewModels\Underway.cs'
        From = '_clock().Elapsed - _interruptedAt >= ArmsAfter'
        To = '_clock().Elapsed - _interruptedAt >= TimeSpan.Zero'
        Test = 'UnderwayTests.The_second_level_is_offered_only_after_an_interrupt_and_the_wait'
    },
    @{
        # A double click on Interrupt must not start the wait again from the second press.
        Name = 'abandon: a second interrupt keeps the first one''s time'
        File = 'src\Bws.Gui\ViewModels\Underway.cs'
        From = '        if (!_interrupted)
        {
            _interrupted = true;
            _interruptedAt = _clock().Elapsed;
        }'
        To = '        _interrupted = true;
        _interruptedAt = _clock().Elapsed;'
        Test = 'UnderwayTests.A_second_interrupt_keeps_the_first_one_s_time'
    },
    @{
        # The window cancels the second token only when the sheet agrees - the mutant cancels it on
        # every press, which a press arriving before the offer then reaches.
        Name = 'abandon: the window cancels the second token only when the sheet agrees'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = '            if (_model.Planned.Underway.Abandon())
            {
                _abandoning?.Cancel();
            }'
        To = '            _model.Planned.Underway.Abandon();
            _abandoning?.Cancel();'
        Test = 'AbandonGuards.A_double_press_on_Interrupt_never_reaches_the_second_level'
    },
    @{
        Name = 'abandon: the window hands the run its second token'
        File = 'src\Bws.Gui\MainWindow.Carrying.cs'
        From = '                abandoning.Token,'
        To = '                CancellationToken.None,'
        Test = 'AbandonGuards.The_second_level_appears_to_the_left_and_reaches_the_run'
    },
    @{
        Name = 'report: a run held back says it was interrupted'
        # RE-ANCHORED 2026-11-16: the sentence moved to FinishedRun when the result got a block.
        File = 'src\Bws.Gui\ViewModels\FinishedRun.cs'
        From = '        if (Underway.Afterwards(run, arrived, asked) is { Length: > 0 } stopped)'
        To = '        if (Underway.Afterwards(run, arrived, asked) is { Length: > 100000 } stopped)'
        Test = 'UnderwayTests.A_finished_run_that_was_held_back_says_so_on_the_sheet'
    },
    @{
        # A startup setting carrying a stop warns about dependants too, and the command line refuses
        # --dependents on start-type.
        Name = 'in the way: offered on a stop and a restart, never on a startup setting'
        File = 'src\Bws.Gui\ViewModels\PlanSentence.cs'
        From = '        var inTheWay = kind is ActionKind.Stop or ActionKind.Restart'
        To = '        var inTheWay = kind is ActionKind.Stop or ActionKind.Restart or ActionKind.SetStartType'
        Test = 'InTheWayGuards.A_startup_setting_that_stops_offers_nothing_for_them'
    },
    @{
        # The plan on the sheet, not the picked rows - a forcing sheet opened from a failure is about
        # the entry that failed. The mutant asks over the picked rows.
        Name = 'in the way: asked over the plan on the sheet, not over the picked rows'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = 'asked with { Action = shown.Action with { IncludeDependents = true } }'
        To = 'asked with { Action = shown.Action with { IncludeDependents = true, ServiceNames = Picking.Names(_picked()) } }'
        Test = 'InTheWayGuards.The_offer_asks_over_the_plan_on_the_sheet_not_over_the_picked_rows'
    },
    @{
        Name = 'in the way: the plan is asked again with the dependants'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = 'asked with { Action = shown.Action with { IncludeDependents = true } }'
        To = 'asked with { Action = shown.Action with { IncludeDependents = false } }'
        Test = 'InTheWayGuards.A_stop_offers_to_stop_them_first_and_rebuilds_the_same_sheet'
    },
    @{
        Name = 'hand-over: the window hands the dependants over'
        File = 'src\Bws.Gui\MainWindow.HandOver.cs'
        # Re-anchored 2026-10-05: HandOverNow became a block that commits the box first (G-9).
        From = '            Dependents = open?.Action.IncludeDependents == true'
        To = '            Dependents = false'
        Test = 'InTheWayGuards.A_stop_offers_to_stop_them_first_and_rebuilds_the_same_sheet'
    },
    @{
        Name = 'hand-over: the dependants cross a restart as administrator'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '            Dependents = picked.Length > 0 && wire.Deps,'
        To = '            Dependents = picked.Length > 0 && wire.Deps && false,'
        Test = 'InTheWayGuards.Taking_it_crosses_a_restart_as_administrator'
    },
    @{
        Name = 'hand-over: the dependants only beside a kind that takes them'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '                && (!wire.Deps || kind is ActionKind.Stop or ActionKind.Restart or ActionKind.ForceStop or ActionKind.ForceRestart);'
        To = '                && (!wire.Deps || kind is not ActionKind.SetStartType);'
        Test = 'HandOverTests.A_hand_over_this_program_could_not_have_written_is_refused_whole'
    },
    # Backlog 501, 2026-09-30: when the recovery list restarts what was ended - the delays read, said
    # beside every name, and the line after a run naming who comes back.
    @{
        # Integration: the only test holding the delay against the real manager, through sc.exe.
        Name = 'recovery: the delay of every item is read'
        File = 'src\Bws.Core\ScmDetailReader.Recovery.cs'
        From = 'new RecoveryItem(Kind(item.Type), TimeSpan.FromMilliseconds(item.Delay))'
        To = 'new RecoveryItem(Kind(item.Type), TimeSpan.Zero)'
        Test = 'RecoveryContractTests.The_recovery_list_of_RpcSs_reads_as_sc_exe_prints_it'
    },
    @{
        # Backlog 555, 2026-11-24: the listing asks for the flag with a call of its own, and this integration
        # test is the only one holding it against the real manager. The entries it compares are chosen from
        # the registry as well, so a reader that loses the flag still meets an entry that has it.
        Name = 'recovery: the flag for a stop with an error is read'
        File = 'src\Bws.Core\ScmDetailReader.Recovery.cs'
        # RE-ANCHORED 2026-11-24 - the flag is read by WithFlag, shared with the whole reading a recovery write takes.
        From = 'return Reading<RecoverySettings>.Present(new RecoverySettings(list, flag != 0));'
        To = 'return Reading<RecoverySettings>.Present(new RecoverySettings(list, false));'
        Test = 'RecoveryListingContractTests.Recovery_in_the_listing_reads_as_sc_exe_prints_it'
    },
    @{
        # Backlog 555, 2026-11-24: the program a failure runs - the half a person persisting on a machine
        # would write - against sc.exe on the real manager.
        Name = 'recovery: the program of the list is kept'
        File = 'src\Bws.Core\ScmDetailReader.Recovery.cs'
        From = 'Command = command.Length == 0 ? null : command,'
        To = 'Command = null,'
        Test = 'RecoveryListingContractTests.Recovery_in_the_listing_reads_as_sc_exe_prints_it'
    },
    @{
        # Re-anchored 2026-10-07 (backlog 541): the delays come from the items a failure can reach.
        Name = 'aftermath: a restart anywhere in the list gives its delay'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'reached.Where(item => item.Action == RecoveryAction.RestartService)'
        To = 'reached.Take(1).Where(item => item.Action == RecoveryAction.RestartService)'
        Test = 'AftermathTests.The_restart_warning_carries_every_delay_once_in_the_order_of_the_list'
    },
    @{
        Name = 'aftermath: failures are counted from 1'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '(item.Action, Number: index + 1)'
        To = '(item.Action, Number: index)'
        Test = 'SomeFailuresTests.Spoolers_list_restarts_it_on_its_first_two_failures_only'
    },
    @{
        # The last item repeats past the end of the list (SERVICE_FAILURE_ACTIONSW) - variant E on the
        # throwaway machine: nothing, then a restart on every later ending.
        Name = 'aftermath: a last item that restarts restarts every later failure'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '            items[^1].Action == RecoveryAction.RestartService,'
        To = '            false,'
        Test = 'SomeFailuresTests.Nothing_then_a_restart_restarts_it_from_the_second_failure_on'
    },
    @{
        # Variant D on the throwaway machine, 2026-10-07: a reset period of zero made every failure the first.
        Name = 'aftermath: a reset period of zero reaches the first item only'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'list.ResetPeriod == TimeSpan.Zero ? [.. list.Items.Take(1)] : list.Items;'
        To = 'list.Items;'
        Test = 'SomeFailuresTests.With_a_reset_period_of_zero_every_failure_is_the_first'
    },
    @{
        # The refusal is the side to err on: it asks the whole list whatever the reset period.
        Name = 'aftermath: the refusal over a computer restart asks the whole list'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'one.Actions.Value!.Items.Any(item => item.Action == action)'
        To = 'Reached(one.Actions.Value!).Any(item => item.Action == action)'
        Test = 'SomeFailuresTests.The_refusal_over_a_computer_restart_still_asks_the_whole_list'
    },
    @{
        # Read and dropped until 2026-10-07 - the integration test holds it against sc.exe qfailure RpcSs.
        Name = 'recovery: the reset period is read'
        File = 'src\Bws.Core\ScmDetailReader.Recovery.cs'
        From = '        var reset = Reset(header->dwResetPeriod);'
        To = '        var reset = Reset(header->dwResetPeriod + 1);'
        Test = 'RecoveryContractTests.The_reset_period_of_RpcSs_reads_as_sc_exe_prints_it'
    },
    @{
        Name = 'recovery words: a restart from some failure on says or later'
        File = 'src\Bws.Core\Sentences\ComingBackPhrases.cs'
        From = '{ AndLater: true } only => Say("plan.recovery.laterOrLater"'
        To = '{ AndLater: true } only => Say("plan.recovery.laterOnly"'
        Test = 'ComingBackTextTests.Or_later_a_count_that_never_starts_again_and_two_names_sharing_a_period_have_their_words'
    },
    @{
        Name = 'coming back: the terminal names the failures after a run'
        File = 'src\Bws.Cli\PlanText.Aftermath.cs'
        From = '        var counted = Phrases.ComingBack.Counted(back) is { } clauses'
        To = '        var counted = Phrases.ComingBack.Counted([]) is { } clauses'
        Test = 'ComingBackTextTests.A_run_that_ended_the_process_names_the_failures_of_who_may_come_back'
    },
    @{
        Name = 'coming back: the notice names the failures after a run'
        File = 'src\Bws.Gui\ViewModels\PlanWords.Aftermath.cs'
        From = '        return (back.Count == 1, Phrases.ComingBack.Counted(back)) switch'
        To = '        return (back.Count == 1, Phrases.ComingBack.Counted([])) switch'
        Test = 'ComingBackWordsGuards.The_notice_after_a_run_names_the_failures_of_who_may_come_back'
    },
    @{
        # Backlog 539 as the window saw it: "not where you asked" over an empty list of what went wrong.
        Name = 'completed: the sheet after a forced restart whose polite stop worked reads done'
        File = 'src\Bws.Core\Planning\PlanRun.cs'
        From = '        SkipReason.NothingToPutBack => Stayed(result.Step.ServiceName),'
        To = '        SkipReason.NothingToPutBack => false,'
        Test = 'ForcedRestartNoticeGuards.A_forced_restart_whose_polite_stop_worked_reads_done'
    },
    @{
        Name = 'coming back: the delays come from the warning the plan made'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = 'warning.Kind == PlanWarningKind.RecoveryRestarts)?.Restarts'
        To = 'warning.Kind == PlanWarningKind.RecoveryRunsProgram)?.Restarts'
        Test = 'ComingBackTests.A_forced_stop_names_everybody_who_died_with_the_process_and_when'
    },
    @{
        # A failed ending counts as one - caught in the terminal, where the report of a refused ending is.
        # Re-anchored 2026-10-27: an ending lost from sight after it was sent counts as ended (R02).
        Name = 'coming back: nothing unless the process was ended'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '(result.Outcome is StepOutcome.Succeeded or StepOutcome.TimedOut || result.StartedAgain || result.LostSight)'
        To = '(result.Outcome is not StepOutcome.Skipped || result.StartedAgain || result.LostSight)'
        Test = 'ComingBackTextTests.A_run_that_never_ended_the_process_says_nothing_about_coming_back'
    },
    @{
        Name = 'coming back: an entry Windows started again at once is left to its own line'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '            ? !ending.StartedAgain'
        To = '            ? true'
        Test = 'ComingBackTests.An_entry_Windows_started_again_at_once_is_left_to_its_own_line'
    },
    @{
        Name = 'coming back: a neighbour whose own stop arrived sets nothing off'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '(result.Outcome == StepOutcome.Succeeded || result.SkippedBecause == SkipReason.AlreadyThere)'
        To = '(result.SkippedBecause == SkipReason.AlreadyThere)'
        Test = 'ComingBackTests.A_neighbour_whose_own_stop_arrived_sets_nothing_off'
    },
    @{
        # NetEffect's count, which gives a timed out stop the credit - the documented rule says otherwise.
        Name = 'coming back: a neighbour whose stop timed out dies with the process'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '(result.Outcome == StepOutcome.Succeeded || result.SkippedBecause == SkipReason.AlreadyThere)'
        To = '(result.Outcome is StepOutcome.Succeeded or StepOutcome.TimedOut || result.SkippedBecause == SkipReason.AlreadyThere)'
        Test = 'ComingBackTests.A_neighbour_whose_own_stop_timed_out_dies_with_the_process'
    },
    @{
        Name = 'coming back: an entry this run started again is not announced'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '            && result.Step.Operation == StepOperation.Start'
        To = '            && result.Step.Operation == StepOperation.Terminate'
        Test = 'ComingBackTests.A_forced_restart_that_put_everything_back_announces_nothing'
    },
    @{
        Name = 'coming back: a start that was refused leaves the entry to its list'
        File = 'src\Bws.Core\Planning\Aftermath.cs'
        From = '(result.Outcome is StepOutcome.Succeeded or StepOutcome.TimedOut
                || result.SkippedBecause'
        To = '(result.Outcome is not StepOutcome.Skipped
                || result.SkippedBecause'
        Test = 'ComingBackTests.An_entry_whose_start_back_was_refused_is_left_to_its_recovery_list'
    },
    @{
        Name = 'coming back: the terminal says who comes back'
        File = 'src\Bws.Cli\PlanText.Aftermath.cs'
        From = '        if (run?.ComingBack is not { Count: > 0 } back)'
        To = '        if (run?.ComingBack is not { Count: > 99 } back)'
        Test = 'ComingBackTextTests.A_run_that_ended_the_process_says_who_comes_back_before_the_warnings'
    },
    @{
        Name = 'coming back: the sheet asks for the second sentence'
        File = 'src\Bws.Gui\ViewModels\Planned.cs'
        From = '            : PlanWords.ThenComingBack(FinishedRun.Read(run, Named(run.Plan)).Sentence, run);'
        To = '            : FinishedRun.Read(run, Named(run.Plan)).Sentence;'
        Test = 'ComingBackWordsGuards.The_notice_after_a_run_that_ended_the_process_says_who_comes_back'
    },
    @{
        # Package E of the stability report, 2026-09-30 - every entry below is new that day.
        # D-3: a null among the names of fields nobody read ended `snapshot diff` with a null
        # dereference and code 1. The mutation is the check never firing.
        Name = 'snapshot: a null among the fields nobody read is refused, not thrown over'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'if (entry.NotRead?.Any(field => field is null) == true)'
        To = 'if (entry.NotRead?.Any(field => field is null) == null)'
        Test = 'DamagedListTests.The_reader_refuses_the_file_and_names_the_entry'
    },
    @{
        # D-1: per-user session copies left out by the role the type bits give.
        Name = 'diff: a session copy is left out of the comparison'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Copies.cs'
        From = 'entries.Where(entry => !IsCopy(entry)).ToList();'
        To = 'entries.Where(entry => entry.PerUserRole is not null).ToList();'
        Test = 'ComparisonScopeTests.Session_copies_are_left_out_on_both_sides_and_counted'
    },
    @{
        Name = 'diff: the session copies left out are counted'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Copies.cs'
        From = 'leftOut = entries.Count - kept.Count;'
        To = 'leftOut = 0;'
        Test = 'ComparisonScopeTests.Session_copies_are_left_out_on_both_sides_and_counted'
    },
    @{
        # D-2: drift is configuration. The mutation is the meaning before 2026-09-30, when an entry
        # that only stopped by itself made --exit-code end with 5.
        Name = 'diff: running state alone is not drift'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '|| Changed.Any(entry => entry.Differences.Any(difference => difference.Group == DifferenceGroup.Configuration));'
        To = '|| Changed.Count > 0;'
        Test = 'ComparisonScopeTests.An_entry_that_differs_only_in_running_state_is_reported_and_is_not_drift'
    },
    @{
        # The reader of the old Any that had a second question in it - asking Drifted here would
        # print "No differences." over an entry that differs only in state.
        Name = 'diff text: no differences is said only when there is nothing to show'
        File = 'src\Bws.Cli\DiffText.cs'
        From = 'if (!diff.Reported)'
        To = 'if (!diff.Drifted)'
        Test = 'DiffOutputTests.An_entry_that_differs_only_in_running_state_is_printed_and_does_not_make_the_document_differ'
    },
    @{
        Name = 'diff json: differs answers drift'
        File = 'src\Bws.Cli\DiffJson.cs'
        From = '                diff.Drifted,'
        To = '                diff.Reported,'
        Test = 'DiffOutputTests.An_entry_that_differs_only_in_running_state_is_printed_and_does_not_make_the_document_differ'
    },
    @{
        # Nothing in the suite ran exit code 5 before this package, so the change of its meaning
        # had nothing to redden. The integration test edits one field of a real snapshot.
        Name = 'diff: exit code 5 answers drift'
        File = 'src\Bws.Cli\SnapshotDiffCommand.cs'
        From = 'options.ExitCodeAsked && difference.Drifted ? ExitCode.Differences : ExitCode.Ok'
        To = 'options.ExitCodeAsked && difference.Reported ? ExitCode.Differences : ExitCode.Ok'
        Test = 'DiffContractTests.The_exit_code_answers_about_configuration_and_never_about_running_state_alone'
    },
    @{
        # D-5: two languages leave display names and descriptions out of every entry.
        Name = 'diff: two languages leave the names out of every entry'
        # RE-ANCHORED 2026-10-06, package SB: the fields a caveat takes out moved to ComparisonCaveats.
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '.. LanguageDiffers ? Translated : [],'
        To = '.. LanguageDiffers ? Translated[..0] : [],'
        Test = 'ComparisonCaveatTests.Two_languages_leave_the_names_out_of_every_entry'
    },
    @{
        Name = 'caveats: the monthly update counts when both files know it'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '|| Disagree(before.OperatingSystemVersion, after.OperatingSystemVersion, StringComparison.Ordinal),'
        To = '|| false,'
        Test = 'ComparisonCaveatTests.Two_updates_of_one_build_are_different_windows'
    },
    @{
        Name = 'caveats: not known is not a disagreement'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = 'before is not null && after is not null && !string.Equals(before, after, comparison);'
        To = '!string.Equals(before, after, comparison);'
        Test = 'ComparisonCaveatTests.An_update_nobody_recorded_is_not_known_rather_than_different'
    },
    @{
        Name = 'caveats: an update one side does not record is named'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = 'if (before.OperatingSystemVersion is null || after.OperatingSystemVersion is null)'
        To = 'if (before.OperatingSystemVersion is null && after.OperatingSystemVersion is null)'
        Test = 'ComparisonCaveatTests.An_update_nobody_recorded_is_not_known_rather_than_different'
    },
    @{
        Name = 'caveats: a language one side does not record is named'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = 'if (before.NamesLanguage is null || after.NamesLanguage is null)'
        To = 'if (before.NamesLanguage is null && after.NamesLanguage is null)'
        Test = 'ComparisonCaveatTests.A_language_nobody_recorded_still_compares_the_names_and_says_it_could_not_check'
    },
    @{
        Name = 'caveats: an account in other capitals is the same account'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '!string.Equals(before.TakenBy, after.TakenBy, StringComparison.OrdinalIgnoreCase),'
        To = '!string.Equals(before.TakenBy, after.TakenBy, StringComparison.Ordinal),'
        Test = 'ComparisonCaveatTests.A_different_account_is_said_and_different_capitals_are_not_one'
    },
    @{
        # Schema five is the first bump that keeps reading the version before it.
        Name = 'snapshot: a version four file is still read'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'if (snapshot.Metadata.SchemaVersion is < Snapshot.OldestSchemaVersionRead or > Snapshot.CurrentSchemaVersion)'
        To = 'if (snapshot.Metadata.SchemaVersion != Snapshot.CurrentSchemaVersion)'
        Test = 'SnapshotGoldenTests.A_version_four_file_is_read_and_says_what_it_does_not_know'
    },
    @{
        # The ".0" Environment.OSVersion writes where the update belongs - the fault D-5 is about.
        Name = 'system facts: the update number is read, never assumed'
        File = 'src\Bws.Core\Snapshots\SystemFacts.cs'
        From = '$"{version.Major}.{version.Minor}.{version.Build}.{update.Value}");'
        To = '$"{version.Major}.{version.Minor}.{version.Build}.0");'
        Test = 'ComparisonCaveatTests.This_machine_says_its_update_and_the_language_its_manager_names_things_in'
    },
    @{
        # D-6: a folder named as the target is refused before the expensive work.
        Name = 'snapshot: a folder is not a file to write'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = 'if (Directory.Exists(target))'
        To = 'if (Directory.Exists(target + ":never"))'
        Test = 'SnapshotTargetTests.A_folder_is_refused_in_words_about_the_folder_with_or_without_force'
    },
    @{
        # Round 2 point 8, rule 5 of docs/03: the mutation is the helper this document used until
        # 2026-09-30, lowering the first letter.
        Name = 'plan json: values are spelled as their enumeration spells them'
        File = 'src\Bws.Cli\PlanJson.cs'
        From = '                    result.Outcome.ToString(),'
        To = '                    char.ToLowerInvariant(result.Outcome.ToString()[0]) + result.Outcome.ToString()[1..],'
        Test = 'MachineDocumentValueGuards.Every_enumerated_value_in_a_plan_is_a_member_spelled_as_its_enumeration_spells_it'
    },
    @{
        Name = 'diff json: the group is spelled as its enumeration spells it'
        File = 'src\Bws.Cli\DiffJson.cs'
        From = 'Converters = { new JsonStringEnumConverter() },'
        To = 'Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },'
        Test = 'MachineDocumentValueGuards.The_group_of_every_difference_is_a_member_spelled_as_its_enumeration_spells_it'
    },
    @{
        # Package F of the stability report, 2026-10-05 - Q-1. The scanner forgets which characters
        # came through a backslash, which is how name:/a\?/ used to match all 800 entries.
        Name = 'pattern: an escape inside a pattern reaches the pattern'
        File = 'src\Bws.Core\Querying\QueryScanner.cs'
        From = '                text.Append(query[index + 1], literal: true, escaped: true, at: index + 1);'
        To = '                text.Append(query[index + 1], literal: true, escaped: false, at: index + 1);'
        Test = 'QueryPatternTests.An_escape_inside_a_pattern_reaches_the_pattern'
    },
    @{
        # Q-6. The mutation is the rule before 2026-10-05: only a value with a slash at each end is
        # a pattern, so name:/abc falls through to a search for the text, slash included.
        Name = 'pattern: one that never closes is a mistake, not text'
        File = 'src\Bws.Core\Querying\QueryValueReader.cs'
        From = '        if (value.StartsWithSpecial(''/''))'
        To = '        if (value.Length >= 2 && value.IsSpecial(0, ''/'') && value.IsSpecial(value.Length - 1, ''/''))'
        Test = 'QueryPatternTests.A_pattern_that_never_closes_is_a_mistake_once_nobody_is_typing'
    },
    @{
        # Q-6. A pasted path was a mistake about a field called C.
        Name = 'query: a pasted path is a word, not a field'
        File = 'src\Bws.Core\Querying\QueryParser.cs'
        From = '        if (colon <= 0 || IsDrivePath(body, colon))'
        To = '        if (colon <= 0)'
        Test = 'DrivePathQueryTests.A_pasted_path_is_a_search_rather_than_a_field'
    },
    @{
        # Q-3. The mutation is the fold as it stood: pid:>1000 pid:<2000 answered with 121, not 11.
        Name = 'query: two bounds on one number narrow'
        File = 'src\Bws.Core\Querying\QueryParser.cs'
        From = '            if (term.Field is null || term.Negated || term.Values.All(value => value.IsOpenComparison))'
        To = '            if (term.Field is null || term.Negated)'
        Test = 'BoundQueryTests.Two_bounds_written_as_two_members_narrow'
    },
    @{
        # An exact value picks out a value of its own, so two of them are still either.
        Name = 'query: an exact value is not a bound'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = '        operation is NumberOperator.Greater'
        To = '        operation is NumberOperator.Equal or NumberOperator.Greater'
        Test = 'BoundQueryTests.Exact_values_written_as_two_members_are_still_either'
    },
    @{
        # The size field answers the question for itself - the number field's answer is a
        # different line, so it needs the class around it to be found.
        Name = 'query: a bound on a size narrows like one on a number'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = @'
internal sealed class SizeValue(NumberOperator operation, long low, long high) : IQueryValue
{
    public bool IsOpenComparison => NumberOperators.IsOpen(operation);
'@
        To = @'
internal sealed class SizeValue(NumberOperator operation, long low, long high) : IQueryValue
{
    public bool IsOpenComparison => false;
'@
        Test = 'BoundQueryTests.Bounds_on_a_size_narrow_the_same_way'
    },
    @{
        # Q-4. The mutation is ? as it stood: refused only, so an entry nobody read could not be
        # asked for at all.
        Name = 'query: ? finds a field nobody read'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = '        Verdict.Of(QueryValue.Unanswerable(field, entry));'
        To = '        Verdict.Of(field.OutcomeOf(entry) == ReadOutcome.Denied);'
        Test = 'TriggerQueryTests.Nobody_having_looked_is_asked_for_with_the_question_mark'
    },
    @{
        # Q-4. none and any said a confident no about a field nobody could read.
        Name = 'query: none and any do not answer for a field nobody read'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = '            ? Verdict.CouldNotRead'
        To = '            ? Verdict.NoMatch'
        Test = 'TriggerQueryTests.None_and_any_do_not_answer_for_a_field_nobody_read'
    },
    # Package G of the stability report, 2026-10-05: reading does not mistake a file or a network
    # path. Four entries above were re-anchored, not duplicated - the refused stop bit, the network
    # rule and the percent expansion in the resolver, and the appended .exe. THE SHA-1 CATALOGUE
    # QUESTION (R-6) HAS NO ENTRY ON PURPOSE: no test can hand the inspector a file that only a SHA-1
    # catalogue lists, and the owner's machine has none (tools/signature-probe/catalogue-algorithms.ps1),
    # so a mutant removing it would survive and say nothing about the rule.
    @{
        # R-2, owner's decision: the device namespace is local only before a drive or a volume. The
        # mutant is the rule that stood until that day - local unless \\?\UNC\ - so \\.\UNC\ and
        # GLOBALROOT walk through to a share again.
        Name = 'network: the device namespace is local only before a drive or a volume'
        File = 'src\Bws.Core\NetworkPath.cs'
        From = 'return !deviceNamespace || !NamesALocalVolume(value.AsSpan(4));'
        To = 'return !deviceNamespace || (value.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) && !NamesALocalVolume(value.AsSpan(4)));'
        Test = 'BinaryPathResolverTests.What_counts_as_leaving_this_machine'
    },
    @{
        # R-3. Puts back the command line rules for a driver, which is what let a planted
        # C:\Program.exe stand in for a driver under C:\Program Files.
        Name = 'path: a driver path is one file name, not a command line'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = 'return isDriver ? asking.Settle(trimmed) : asking.Walk(trimmed);'
        To = 'return asking.Walk(trimmed);'
        Test = 'LaunchPathReadingTests.A_driver_path_with_a_space_is_one_file_name_and_a_planted_program_is_not_it'
    },
    @{
        Name = 'path: a driver gets no exe appended'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = 'if (!IsDriver && Path.GetExtension(place).Length == 0)'
        To = 'if (Path.GetExtension(place).Length == 0)'
        Test = 'LaunchPathReadingTests.A_driver_gets_no_exe_appended_to_a_name_without_an_extension'
    },
    @{
        # R-3: \Device\... for a driver went to C:\Device\... until that day.
        Name = 'path: a driver in the kernel namespace is not looked for on drive C'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = '? Win32GlobalRoot + value'
        To = '? Path.Combine(Path.GetPathRoot(WindowsDirectory) ?? @"C:\", value[1..])'
        Test = 'LaunchPathReadingTests.A_driver_named_in_the_kernel_namespace_is_not_looked_for_on_drive_c'
    },
    @{
        # R-2: \??\UNC\ became a relative UNC\... joined to the Windows directory.
        Name = 'path: the kernel prefix keeps a share a share'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = 'return @"\\" + rest[ObjectShare.Length..];'
        To = 'return rest;'
        Test = 'LaunchPathReadingTests.The_kernel_prefix_keeps_a_share_a_share'
    },
    @{
        # R-3: a bare service name joined to the Windows directory, which is CreateProcess's fifth
        # place to look rather than its first.
        Name = 'path: a bare name is searched for where CreateProcess looks'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = ': SearchedFor(value);'
        To = ': [Path.Combine(WindowsDirectory, value)];'
        Test = 'LaunchPathReadingTests.A_bare_name_is_found_where_CreateProcess_looks_first'
    },
    @{
        # R-1 in the walk: a refusal is an answer, and walking past it names a file Windows does
        # not run.
        Name = 'path: a refused candidate ends the walk'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = 'if (answer.Outcome != ReadOutcome.Present || answer.Value)'
        To = 'if (answer.Outcome == ReadOutcome.Present && answer.Value)'
        Test = 'LaunchPathReadingTests.A_refused_shorter_name_ends_the_walk_before_a_longer_one_that_is_there'
    },
    @{
        # R-1 at the source: a refusal read as "not there", which is what File.Exists did.
        Name = 'disk: a refusal is not a missing file'
        File = 'src\Bws.Core\FileOnDisk.cs'
        From = 'return code is NotFound or PathNotFound or NoSuchDrive or BadName or BadPathName'
        To = 'return code is NotFound or PathNotFound or NoSuchDrive or BadName or BadPathName or 5'
        Test = 'LaunchPathReadingTests.Every_other_code_is_a_refusal_carrying_its_number'
    },
    @{
        # R-1 in the inspector: the signature, version and hash of a refused file said "absent".
        Name = 'signatures: a refused file is refused, not absent'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = '        if (onDisk.Outcome == ReadOutcome.Denied)'
        To = '        if (onDisk.Outcome == ReadOutcome.NotRead)'
        Test = 'LaunchPathReadingTests.The_inspector_answers_a_refused_file_with_a_refusal_and_a_missing_one_with_absence'
    },
    @{
        # R-4: a configuration field pointing outside the block. Mutated where the answer is
        # chosen rather than by putting the unbounded read back - that would read a page below a
        # pinned array, which fails usually and not always (see the dependent name entry above).
        Name = 'blocks: a configuration field outside the block is refused'
        File = 'src\Bws.Core\ManagerBlocks.cs'
        From = '            return OutsideTheBlock<string>();'
        To = '            return Reading<string>.Absent();'
        Test = 'ManagerBlockTests.A_configuration_field_pointing_outside_the_block_is_refused_and_its_neighbours_are_read'
    },
    @{
        # R-5, the half rule 8 is about: a stalled first turn ended the listing empty.
        Name = 'listing: a turn without progress is asked again before the listing can end'
        File = 'src\Bws.Core\WindowsScmCatalog.Enumerating.cs'
        From = '        if (stalled > 0)'
        To = '        if (stalled > 99)'
        Test = 'ListingTurnTests.A_first_turn_that_hands_over_nothing_is_asked_again_rather_than_ending_the_listing_empty'
    },
    @{
        # R-5, the half backlog 304 is about: the ceiling on asking again.
        Name = 'listing: the fourth turn without progress gives up'
        File = 'src\Bws.Core\WindowsScmCatalog.Enumerating.cs'
        From = '        if (stalled > StalledTurnsAskedAgain)'
        To = '        if (stalled > StalledTurnsAskedAgain + 1)'
        Test = 'ListingTurnTests.Three_turns_without_progress_are_asked_again_and_the_fourth_gives_up'
    },
    @{
        # R-7: a recognizer driver read as Unknown and therefore as no driver at all.
        Name = 'recognizer: the reading counts a recognizer as a driver'
        File = 'src\Bws.Core\ScmBuffers.cs'
        From = 'EntryType is Core.EntryType.KernelDriver or Core.EntryType.FileSystemDriver || RecognizerDriver;'
        To = 'EntryType is Core.EntryType.KernelDriver or Core.EntryType.FileSystemDriver;'
        Test = 'LaunchPathReadingTests.A_recognizer_driver_naming_no_file_runs_the_one_assumed_for_a_driver'
    },
    @{
        Name = 'recognizer: the entry counts a recognizer as a driver'
        File = 'src\Bws.Core\ScmEntry.cs'
        From = 'public bool IsDriver => EntryType is EntryType.KernelDriver or EntryType.FileSystemDriver || RecognizerDriver;'
        To = 'public bool IsDriver => EntryType is EntryType.KernelDriver or EntryType.FileSystemDriver;'
        Test = 'ScmEntryTests.Drivers_are_recognised_as_drivers'
    },
    @{
        Name = 'words: the listing says no access only for access'
        File = 'src\Bws.Cli\ListingTable.cs'
        From = 'ReadOutcome.Denied => reading.ErrorCode == AccessDenied.Code'
        To = 'ReadOutcome.Denied => reading.ErrorCode != 0'
        Test = 'EntryReportTests.Only_a_refusal_of_access_is_called_no_access'
    },
    @{
        Name = 'words: the window says no access only for access'
        File = 'src\Bws.Gui\ViewModels\CellFaces.cs'
        From = 'errorCode == AccessDenied.Code ? Texts.Of("gui.cell.noAccess")'
        To = 'errorCode != 0 ? Texts.Of("gui.cell.noAccess")'
        Test = 'SystemAccountTests.A_reading_that_failed_for_any_reason_but_access_does_not_say_no_access'
    },
    @{
        # Package H of the stability report, 2026-10-05: the command line in front of a console, a
        # pipe and a shell. C-1 every --json is ASCII, C-4 nothing from the machine moves the terminal,
        # `--` and the verb after "snapshot", the second pass timed on its own, W-12 the name quoted for
        # a shell, C-3 the admissions after an early refusal. Every entry from here to the end is one of
        # its guards. WHAT HAS NO ENTRY, said rather than left out: W-11 - a closed window interrupting
        # the run (WindowClose) - because no test can close the console it runs in. Its proof is
        # tools/close-probe/sweep.ps1 against a real service, the build before beside the build after
        # (10 of 13 left stopped against 0 of 13), and its self-test can fail (close.ps1 -SelfTest).
        Name = 'ascii json: a letter outside ASCII leaves as an escape'
        File = 'src\Bws.Cli\AsciiJson.cs'
        From = 'var first = document.AsSpan().IndexOfAnyExceptInRange(''\0'', Last);'
        To = 'var first = document.Length < 0 ? 0 : -1;'
        Test = 'AsciiDocumentTests.A_listing_is_ascii_and_says_the_name_the_machine_gave'
    },
    @{
        Name = 'ascii json: every renderer serialises through the one door'
        File = 'src\Bws.Cli\ListingJson.cs'
        # Re-anchored 2026-12-01: the listing serialises each entry with its tags and note beside it (backlog 556 a).
        From = 'AsciiJson.Serialize(entries.Select(Listed).ToList(), Options);'
        To = 'JsonSerializer.Serialize(entries.Select(Listed).ToList(), Options);'
        Test = 'OutputChannelGuards.Every_json_document_of_the_command_line_is_serialised_in_one_place'
    },
    @{
        Name = 'printable: a character from the set is written out'
        File = 'src\Bws.Core\Printable.cs'
        From = 'var first = value.AsSpan().IndexOfAny(Unprintable);'
        To = 'var first = value.Length < 0 ? 0 : -1;'
        Test = 'TerminalTextTests.A_character_is_written_out_exactly_when_it_is_in_the_set'
    },
    @{
        Name = 'printable: the right to left override is in the set'
        File = 'src\Bws.Core\Printable.cs'
        From = '.. Range(0x202A, 0x202E),'
        To = '.. Range(0x202A, 0x202D),'
        Test = 'TerminalTextTests.A_character_is_written_out_exactly_when_it_is_in_the_set'
    },
    @{
        Name = 'printable: a value put into a sentence is written out'
        File = 'src\Bws.Cli\Texts.cs'
        From = 'value is string text ? Printable.Of(text) : value;'
        To = 'value;'
        Test = 'TerminalTextTests.The_report_of_one_entry_moves_nothing'
    },
    @{
        Name = 'printable: a listing cell is written out'
        File = 'src\Bws.Cli\ListingTable.cs'
        From = '.Select(extra => extra!)).Select(Printable.Of)];'
        To = '.Select(extra => extra!))];'
        Test = 'TerminalTextTests.A_listing_row_stays_one_row_and_moves_nothing'
    },
    @{
        Name = 'typed: a name with a space is quoted'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'if (serviceName.Length > 0 && serviceName.All(character => char.IsLetterOrDigit(character) || character is ''.'' or ''_'' or ''-''))'
        To = 'if (serviceName.Length > 0 && serviceName.All(character => character != ''"''))'
        Test = 'EquivalentCommandBridgeGuards.A_name_that_needs_quoting_reaches_this_tool_as_itself'
    },
    @{
        # The bridge cannot catch this one and the entry names the test that can: the bridge models
        # how PowerShell cuts a line into words, not what it does with a dollar inside double quotes.
        Name = 'typed: a dollar sends the name to single quotes'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'if (serviceName.AsSpan().IndexOfAny(ReadInsideDoubleQuotes) < 0)'
        To = 'if (serviceName.AsSpan().IndexOfAny(ReadInsideDoubleQuotes) < 99)'
        Test = 'EquivalentCommandTests.A_name_is_quoted_only_as_much_as_a_shell_needs'
    },
    @{
        Name = 'typed: a quote mark inside single quotes is doubled'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'if (SingleQuoteMarks.Contains(character))'
        To = 'if (SingleQuoteMarks.Contains(character) && character == ''\0'')'
        Test = 'EquivalentCommandTests.A_name_is_quoted_only_as_much_as_a_shell_needs'
    },
    @{
        Name = 'line: a name that begins with a dash comes after the end of the switches'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'string[] parts = serviceName.StartsWith(''-'')'
        To = 'string[] parts = serviceName.StartsWith(''\0'')'
        Test = 'EquivalentCommandBridgeGuards.A_name_that_needs_quoting_reaches_this_tool_as_itself'
    },
    @{
        Name = 'end of switches: every word after it is a name'
        File = 'src\Bws.Cli\CommandLine.Reading.cs'
        From = 'if (namesOnly || !argument.StartsWith(''-''))'
        To = 'if (!argument.StartsWith(''-''))'
        Test = 'ArgumentRefusalTests.After_the_end_of_the_switches_a_word_that_begins_with_a_dash_is_a_name'
    },
    @{
        Name = 'refusal: no such entry still says what the reading admits'
        File = 'src\Bws.Cli\ShowCommand.cs'
        From = @'
            Console.Error.WriteLine(Texts.Of("cli.show.noSuchEntry", options.ServiceName));
            machine.Report();
'@
        To = @'
            Console.Error.WriteLine(Texts.Of("cli.show.noSuchEntry", options.ServiceName));
'@
        Test = 'PlanContractTests.A_refusal_after_the_reading_still_says_what_the_reading_has_to_admit'
    },
    @{
        Name = 'refusal: a refused plan still says what the reading admits'
        File = 'src\Bws.Cli\PlanCommand.cs'
        From = @'
                Console.Error.WriteLine(PlanText.Describe(problem));
            }

            machine.Report();
'@
        To = @'
                Console.Error.WriteLine(PlanText.Describe(problem));
            }
'@
        Test = 'PlanContractTests.A_refusal_after_the_reading_still_says_what_the_reading_has_to_admit'
    },
    # ---- Package I of the external stability report, 2026-10-05 (G-3, G-4, G-7, G-8, G-9, 504) ----
    @{
        Name = 'layout: a file left alone is not written over'
        File = 'src\Bws.Gui\KeptColumns.cs'
        From = '        if (_reading.LeftAlone || _left)'
        To = '        if (_left)'
        Test = 'LeftAloneGuards.A_file_from_another_schema_is_not_written_over_by_anything_the_window_does'
    },
    @{
        Name = 'layout: a file nobody could open is left alone'
        File = 'src\Bws.Gui\ViewModels\ColumnLayout.cs'
        From = '        || Unopened is not null'
        To = '        || false'
        Test = 'LeftAloneGuards.A_file_nobody_could_open_is_not_written_over_once_it_frees_up'
    },
    @{
        Name = 'layout: a damaged file that could not be moved is left alone'
        File = 'src\Bws.Gui\ViewModels\ColumnLayout.cs'
        From = '        || (Unreadable is not null && MovedAside is null);'
        To = '        || false;'
        Test = 'LeftAloneGuards.A_damaged_file_that_could_not_be_moved_is_not_written_over_later'
    },
    @{
        Name = 'layout: a window that handed itself over writes nothing more'
        File = 'src\Bws.Gui\KeptColumns.cs'
        From = 'internal void Leave() => _left = true;'
        To = 'internal void Leave() => _left = false;'
        Test = 'LeftAloneGuards.A_window_that_has_handed_itself_over_writes_nothing_more'
    },
    @{
        Name = 'hand-over: a query longer than the reading side takes stays behind'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = 'var carried = Query.Length <= LongestQuery ? this : this with { Query = string.Empty, QueryLeftBehind = true };'
        To = 'var carried = this;'
        Test = 'HandOverTests.A_query_longer_than_the_reading_side_takes_stays_behind_and_the_rest_crosses'
    },
    @{
        Name = 'hand-over: a query both carried and left behind is refused'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = @'
            || (wire.QLeft && query.Length > 0)

'@
        To = @'

'@
        Test = 'HandOverTests.A_query_both_carried_and_left_behind_is_refused'
    },
    @{
        Name = 'hand-over: the take-over does not wait for the pointer'
        File = 'src\Bws.Gui\MainWindow.HandOver.cs'
        From = @'
        _model.Interacting = false;

        _model.OverviewScreen.Showing = false;
'@
        To = @'
        _model.OverviewScreen.Showing = false;
'@
        Test = 'HandOverGuards.The_hand_over_lands_even_with_the_pointer_resting_on_the_list'
    },
    @{
        Name = 'hand-over: a sheet from a failure hands over the entry it is about'
        File = 'src\Bws.Gui\PlanDoors.cs'
        # Re-anchored 2026-10-20: the dependants ride along since a quick fix's card came through the same door.
        From = 'IncludeDependents: offer.Dependents), ByName: true,'
        To = 'IncludeDependents: offer.Dependents), ByName: false,'
        Test = 'HandOverGuards.A_sheet_opened_from_a_failure_hands_over_the_entry_it_is_about'
    },
    @{
        Name = 'mishaps: with nobody to tell the last word is said'
        File = 'src\Bws.Gui\Mishaps.cs'
        From = @'
        last(failure);

        return false;
'@
        To = @'
        return false;
'@
        Test = 'MishapGuards.With_nobody_to_tell_the_failure_goes_to_the_last_word_and_only_then'
    },
    @{
        Name = 'overview: counts only once a reading has arrived'
        File = 'src\Bws.Gui\ViewModels\MainViewModel.cs'
        From = 'new OverviewScreen(() => _index.Ordered, () => _readings.EverRead)'
        To = 'new OverviewScreen(() => _index.Ordered, () => !_readings.FirstLook)'
        Test = 'OverviewEdgeGuards.A_first_reading_that_failed_counts_nothing_rather_than_zero'
    },
    @{
        # SECURITY REPORT S-2, 2026-10-06. Turning the property back on must redden the guard that
        # asks the RUNTIME, which is the whole point of asking it rather than reading the line.
        Name = 'startup hooks: every process this repository builds is told they are not supported'
        File = 'Directory.Build.props'
        From = '<StartupHookSupport>false</StartupHookSupport>'
        To = '<StartupHookSupport>true</StartupHookSupport>'
        Test = 'StartupHookGuards.The_runtime_is_told_startup_hooks_are_not_supported'
    },
    @{
        # SECURITY REPORT S-3, 2026-10-06, and the next five with it: nothing a launch command names
        # may follow the environment of the process reading it.
        Name = 'environment: a folder the system injects is not read from this process'
        File = 'src\Bws.Core\ManagerEnvironment.cs'
        From = '            ["ProgramFiles"] = _ => Folders.Value.ProgramFiles,'
        To = '            ["ProgramFiles"] = _ => Environment.GetEnvironmentVariable("ProgramFiles"),'
        Test = 'ManagerEnvironmentTests.A_folder_the_system_injects_does_not_follow_this_process'
    },
    @{
        Name = 'environment: ProgramData comes from the profile list rather than this process'
        File = 'src\Bws.Core\ManagerEnvironment.cs'
        From = '            ["ProgramData"] = windows => Profiles("ProgramData", windows),'
        To = '            ["ProgramData"] = _ => Environment.GetEnvironmentVariable("ProgramData"),'
        Test = 'ManagerEnvironmentTests.ProgramData_does_not_follow_this_process_either'
    },
    @{
        # The fallback that stood here until 2026-10-06, put back.
        Name = 'environment: a name only this process has is not borrowed from it'
        File = 'src\Bws.Core\ManagerEnvironment.cs'
        From = '            ? Expand(written, windowsDirectory, depth - 1)'
        To = '            ? Expand(written, windowsDirectory, depth - 1) : Environment.GetEnvironmentVariable(name) is { } borrowed ? borrowed'
        Test = 'ManagerEnvironmentTests.A_variable_only_this_process_has_stays_as_written'
    },
    @{
        # The framework's own reading expands with THIS process's variables - measured 2026-10-06.
        # Caught only in a process where the block is first read with SystemRoot replaced, which is
        # what a filtered run of the one named test is.
        Name = 'environment: the machine block is read as written'
        File = 'src\Bws.Core\ManagerEnvironment.cs'
        From = 'RegistryValueOptions.DoNotExpandEnvironmentNames'
        To = 'RegistryValueOptions.None'
        Test = 'ManagerEnvironmentTests.A_machine_variable_naming_another_is_expanded_without_this_process'
    },
    @{
        Name = 'path: nothing found under an unknown variable is not read rather than missing'
        File = 'src\Bws.Core\BinaryPathResolver.cs'
        From = '                && ManagerEnvironment.Unresolved(written, WindowsDirectory);'
        To = '                && ManagerEnvironment.Unresolved(written, WindowsDirectory) && written.Length < 0;'
        Test = 'ManagerEnvironmentTests.Nothing_found_under_an_unknown_name_is_not_read_rather_than_missing'
    },
    @{
        Name = 'runtime settings: a profiler switched on is named'
        File = 'src\Bws.Core\Session.cs'
        From = '        "CORECLR_ENABLE_PROFILING",'
        To = ''
        Test = 'RuntimeSettingsTests.A_setting_that_is_on_is_named'
    },
    @{
        Name = 'runtime settings: a setting that is 0 is not named'
        File = 'src\Bws.Core\Session.cs'
        From = '!string.IsNullOrWhiteSpace(value) && value.Trim() != "0";'
        To = '!string.IsNullOrWhiteSpace(value);'
        Test = 'RuntimeSettingsTests.A_setting_that_is_off_or_empty_is_not_named'
    },
    @{
        Name = 'runtime settings: the terminal names them only with administrator rights'
        File = 'src\Bws.Cli\Execution.cs'
        From = '        elevated && set.Count > 0'
        To = '        set.Count > 0'
        Test = 'ElevationNoticeGuards.Nothing_is_said_without_rights_or_without_settings'
    },
    @{
        Name = 'runtime settings: an elevated window names what it carries'
        File = 'src\Bws.Gui\ViewModels\Sentences.cs'
        From = '        if (settings.Count > 0)'
        To = '        if (settings.Count > 99)'
        Test = 'RuntimeSettingsNoticeTests.An_elevated_window_names_the_settings_it_carries'
    },
    # SECURITY REPORT S-6, 2026-10-06 (package SC): a publisher name the signature does not vouch
    # for. Three classes share the test class name across three projects, so these name the tests
    # in full - the runner filters the whole solution with ~.
    @{
        # The one rule. Letting every signed verdict vouch puts the changed Microsoft file back
        # among the Microsoft ones.
        Name = 'vouching: only a trusted verdict vouches for the publisher'
        File = 'src\Bws.Core\BinarySignature.cs'
        From = 'public bool VouchesForPublisher => Status == SignatureStatus.Trusted;'
        To = 'public bool VouchesForPublisher => Status != SignatureStatus.NotSigned;'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.Only_a_trusted_verdict_vouches_for_the_name'
    },
    @{
        # Disconnecting the question from the field is the shape this would rot into.
        Name = 'publisher query: the field asks whether the name is vouched for'
        File = 'src\Bws.Core\Querying\QueryFields.cs'
        From = '            Unvouched = QuerySymbols.PublisherUnvouched'
        To = '            Unvouched = _ => false'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.Leaving_microsoft_out_keeps_the_microsoft_file_somebody_changed_and_says_so'
    },
    @{
        # The second case the rule was tried against: without the name check every unsigned file
        # turns unsure.
        Name = 'publisher query: an unsigned file is a certain no'
        File = 'src\Bws.Core\Querying\QuerySymbols.cs'
        From = '        && entry.Signature.Value!.Publisher is not null'
        To = '        && (entry.Signature.Value!.Publisher is not null || true)'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.A_file_nobody_signed_is_certainly_not_from_microsoft'
    },
    @{
        Name = 'publisher query: alternatives keep the reservation'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = '        Unvouched || other.Unvouched);'
        To = '        Unvouched && other.Unvouched);'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.Alternatives_inside_one_member_keep_the_reservation'
    },
    @{
        Name = 'publisher query: a member that doubts reaches the answer'
        File = 'src\Bws.Core\Querying\Query.cs'
        From = '            unvouched |= verdict.Unvouched;'
        To = '            unvouched |= verdict.Unreadable;'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.Asking_for_microsoft_leaves_the_changed_file_out_and_says_so'
    },
    @{
        Name = 'publisher query: the answer counts what it doubted'
        File = 'src\Bws.Core\Querying\Query.cs'
        From = '            if (match.Unvouched)'
        To = '            if (match.Unreadable)'
        Test = 'Bws.Core.Tests.UnvouchedPublisherTests.Leaving_microsoft_out_keeps_the_microsoft_file_somebody_changed_and_says_so'
    },
    @{
        Name = 'publisher window: the list counts what it doubted'
        File = 'src\Bws.Gui\ViewModels\Narrowing.cs'
        From = '            if (match.Unvouched)'
        To = '            if (match.Unreadable)'
        Test = 'Bws.Gui.Tests.UnvouchedPublisherTests.Asking_for_microsoft_leaves_a_changed_file_out_and_the_window_says_why'
    },
    @{
        Name = 'publisher window: the cell marks a name nobody vouches for'
        File = 'src\Bws.Gui\ViewModels\CellFaces.cs'
        From = '            : Say(reading, signature => signature.VouchesForPublisher'
        To = '            : Say(reading, signature => !signature.VouchesForPublisher'
        Test = 'Bws.Gui.Tests.UnvouchedPublisherTests.The_publisher_cell_marks_a_name_nobody_vouches_for'
    },
    @{
        Name = 'publisher terminal: show marks a name nobody vouches for'
        File = 'src\Bws.Cli\EntryReport.cs'
        From = '        return signature.Value.VouchesForPublisher'
        To = '        return !signature.Value.VouchesForPublisher'
        Test = 'Bws.Cli.Tests.UnvouchedPublisherTests.Show_marks_a_publisher_nobody_vouches_for'
    },
    @{
        Name = 'publisher terminal: the listing cell marks it inside the brackets'
        File = 'src\Bws.Cli\ListingTable.cs'
        From = '            : signature.VouchesForPublisher ? Texts.Of("cli.cell.signedBy", status, signature.Publisher)'
        To = '            : !signature.VouchesForPublisher ? Texts.Of("cli.cell.signedBy", status, signature.Publisher)'
        Test = 'Bws.Cli.Tests.UnvouchedPublisherTests.The_listing_cell_says_it_inside_the_brackets'
    },
    @{
        Name = 'publisher terminal: a query says how many entries rest on a doubted name'
        File = 'src\Bws.Cli\Execution.cs'
        From = '        if (result.Unvouched > 0)'
        To = '        if (result.Unvouched > 3)'
        Test = 'Bws.Cli.Tests.UnvouchedPublisherTests.A_query_says_how_many_entries_rest_on_a_publisher_nobody_vouches_for'
    },
    @{
        # BACKLOG 531, found while building S-6: with WTD_SAFER_FLAG a changed file reads as having no
        # signature, so Tampered never arrived for a file with its own. The mutation puts it back.
        Name = 'signatures: a file changed after signing is tampered, not unsigned'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = '            : WINTRUST_DATA_PROVIDER_FLAGS.WTD_CACHE_ONLY_URL_RETRIEVAL'
        To = '            : WINTRUST_DATA_PROVIDER_FLAGS.WTD_SAFER_FLAG | WINTRUST_DATA_PROVIDER_FLAGS.WTD_CACHE_ONLY_URL_RETRIEVAL'
        Test = 'Bws.Integration.Tests.TamperedSignatureTests.A_file_changed_after_it_was_signed_is_tampered_and_nobody_vouches_for_its_publisher'
    },
    @{
        # PACKAGE SB, 2026-10-06, security report S-5: one handle for the whole inspection, opened
        # without write or delete sharing. With write sharing the file could change under it.
        Name = 'one opening: the file is opened without write sharing'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = 'handle = File.OpenHandle(file, FileMode.Open, FileAccess.Read, FileShare.Read);'
        To = 'handle = File.OpenHandle(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);'
        Test = 'Bws.Core.Tests.OneOpeningTests.A_file_somebody_holds_open_for_writing_is_refused_in_all_three_fields_alike'
    },
    @{
        # MISSED on its first run, 2026-10-06, and rightly: through Inspect the path beside the handle is
        # the handle's own final path, so WinTrust read the same file either way. The guard moved to the
        # signature alone, asked with another file's path.
        Name = 'one opening: WinTrust verifies the handle, not the path beside it'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = '                hFile = raw'
        To = '                hFile = default'
        Test = 'Bws.Core.Tests.OneOpeningTests.The_signature_is_the_one_on_the_handle_even_beside_another_file_s_path'
    },
    @{
        Name = 'one opening: the version is asked through the final path of the handle'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = '            Version(where),'
        To = '            Version(Reading<string>.Present(file)),'
        Test = 'Bws.Core.Tests.OneOpeningTests.Every_field_is_about_the_file_the_handle_holds_and_none_about_the_path_beside_it'
    },
    @{
        # Reads the first chunk and stops: the offset jumps past the end after one read.
        Name = 'one opening: the hash covers the whole file, not its first chunk'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = 'for (long offset = 0; (read = RandomAccess.Read(handle, buffer, offset)) > 0; offset += read)'
        To = 'for (long offset = 0; (read = RandomAccess.Read(handle, buffer, offset)) > 0; offset = long.MaxValue)'
        Test = 'Bws.Core.Tests.OneOpeningTests.Every_field_is_about_the_file_the_handle_holds_and_none_about_the_path_beside_it'
    },
    @{
        # The publisher read only when there is no state to read it from - so never. Keeps the local
        # used, which a mutant leaving it unused would not compile.
        Name = 'one opening: the publisher comes out of the verification that ran'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = 'return Settle(result, networkPaths, () => Signer(state));'
        To = 'return Settle(result, networkPaths, () => state == default ? Signer(state) : null);'
        Test = 'Bws.Core.Tests.OneOpeningTests.Every_field_is_about_the_file_the_handle_holds_and_none_about_the_path_beside_it'
    },
    @{
        # Rest of security report S-4: the shape decides before anything is opened.
        Name = 'file shape: a pipe is not opened even when the network may be followed'
        File = 'src\Bws.Core\WindowsBinaryInspector.cs'
        From = 'if (OffLimits(file) || !FileShape.NamesAFile(file))'
        To = 'if (OffLimits(file))'
        Test = 'Bws.Core.Tests.OneOpeningTests.A_pipe_is_not_opened_even_when_the_network_may_be_followed'
    },
    @{
        Name = 'file shape: the pipe namespace of a server is not a share'
        File = 'src\Bws.Core\FileShape.cs'
        From = '            && !share.Equals("pipe", StringComparison.OrdinalIgnoreCase)'
        To = '            && !share.Equals("pipes", StringComparison.OrdinalIgnoreCase)'
        Test = 'FileShapeTests.A_pipe_a_mailslot_a_device_and_an_object_name_do_not'
    },
    @{
        Name = 'file shape: only the question-mark spelling of UNC names a share'
        File = 'src\Bws.Core\FileShape.cs'
        From = '(value[2] == ''?'' && name.StartsWith'
        To = '(value[2] is ''?'' or ''.'' && name.StartsWith'
        Test = 'FileShapeTests.A_pipe_a_mailslot_a_device_and_an_object_name_do_not'
    },
    @{
        # The owner's decision of 2026-10-06: the version in the file's own resource. The mutant asks
        # the way System.Diagnostics.FileVersionInfo asks. Until 2026-10-16 the test asked svchost.exe in
        # System32 and was caught only where a language file disagrees with the binary (the owner's
        # machine, 8737 against 8875) - MISSED twice on GitHub. Since then the test copies the binary
        # and its language files with their version moved, so the disagreement exists on any machine.
        Name = 'version: the file''s own resource, not a language file'
        File = 'src\Bws.Core\WindowsBinaryInspector.Version.cs'
        From = 'private const GET_FILE_VERSION_INFO_FLAGS FromTheFileItself = default;'
        To = 'private const GET_FILE_VERSION_INFO_FLAGS FromTheFileItself = GET_FILE_VERSION_INFO_FLAGS.FILE_VER_GET_LOCALISED;'
        Test = 'OwnVersionTests.The_version_of_a_system_binary_is_the_one_in_its_own_resource'
    },
    @{
        # Schema six, 2026-10-06: a five against a six does not compare file versions.
        Name = 'diff: file versions are not compared across schema six'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '(before.SchemaVersion >= OwnFileVersionSince) != (after.SchemaVersion >= OwnFileVersionSince),'
        To = 'false,'
        Test = 'SnapshotGoldenTests.A_version_five_file_is_read_and_its_file_versions_are_not_compared'
    },
    @{
        Name = 'diff: the file version caveat takes the field out of every entry'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '.. FileVersionSourceDiffers ? VersionedDifferently : []'
        To = '.. FileVersionSourceDiffers ? VersionedDifferently[..0] : []'
        Test = 'SnapshotGoldenTests.A_version_five_file_is_read_and_its_file_versions_are_not_compared'
    },
    @{
        Name = 'diff: the file version caveat is said in the terminal'
        File = 'src\Bws.Cli\DiffCaveatText.cs'
        From = '(caveats.FileVersionSourceDiffers, () => Texts.Of("cli.diff.caveat.fileVersion")),'
        To = '(false, () => Texts.Of("cli.diff.caveat.fileVersion")),'
        Test = 'Bws.Cli.Tests.DiffOutputTests.The_caveat_of_schema_six_is_said_and_written_last'
    },
    # PACKAGE SD OF THE SECURITY REPORT, 2026-10-06 - S-9, owner's decision that day.
    # docs/PROJEKT-PACZKA-SD-20261006.md carries the measurements it stands on.
    @{
        # S-9: a session with administrator rights reads no language file beside the program.
        Name = 'language: an administrator session does not read the file beside the program'
        File = 'src\Bws.Gui\Texts.cs'
        From = '        if (elevated)'
        To = '        if (!elevated)'
        Test = 'BesideLanguageGuards.An_administrator_session_does_not_read_the_file_beside_the_program'
    },
    @{
        # S-1, 2026-10-06: the elevated window's native libraries come only from a folder only
        # administrators can change. The rule is pure (Unpacking), the folder is examined on disk
        # (AdministratorsFolder), and Main plus the restart in Elevation.cs are not run by any test.
        Name = 'unpacking: a window without rights or outside a bundle stays and asks nothing of the disk'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '        if (!facts.Elevated || !facts.Bundled)'
        To = '        if (!facts.Elevated && !facts.Bundled)'
        Test = 'Bws.Core.Tests.UnpackingTests.Without_rights_or_outside_a_bundle_nothing_is_asked_of_the_disk'
    },
    @{
        Name = 'unpacking: a bundle whose runtime names no folder refuses'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '        if (facts.SearchDirectories is null || !Path.IsPathFullyQualified(facts.Home))'
        To = '        if (facts.SearchDirectories is null && !Path.IsPathFullyQualified(facts.Home))'
        Test = 'Bws.Core.Tests.UnpackingTests.A_bundle_whose_runtime_names_no_folder_refuses'
    },
    @{
        # The loop guard: told where and still outside, a third start would only be a third start.
        Name = 'unpacking: libraries still outside after the variable was set refuse'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '            return Same(facts.BaseVariable, facts.Home)'
        To = '            return Same(facts.BaseVariable, facts.Home) && facts.Home.Length < 0'
        Test = 'Bws.Core.Tests.UnpackingTests.Libraries_still_outside_after_the_variable_was_set_refuse_rather_than_start_again'
    },
    @{
        Name = 'unpacking: a folder inside that fails its examination refuses'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '            .FirstOrDefault(check => check.Fault is not null) is { } failed'
        To = '            .FirstOrDefault(check => check.Fault is null) is { } failed'
        Test = 'Bws.Core.Tests.UnpackingTests.A_folder_inside_that_fails_its_examination_refuses_with_that_folder'
    },
    @{
        Name = 'unpacking: libraries beside the program are trusted as the program is'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '                .Where(folder => !string.Equals(folder, program, StringComparison.OrdinalIgnoreCase))'
        To = '                .Where(folder => !string.Equals(folder, program + "x", StringComparison.OrdinalIgnoreCase))'
        Test = 'Bws.Core.Tests.UnpackingTests.Libraries_beside_the_program_are_trusted_as_the_program_is'
    },
    @{
        Name = 'unpacking: inside means under a separator, not a name that begins the same'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '            || whole.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);'
        To = '            || whole.StartsWith(root, StringComparison.OrdinalIgnoreCase);'
        Test = 'Bws.Core.Tests.UnpackingTests.Inside_means_the_folder_or_under_it_judged_by_where_the_path_leads'
    },
    @{
        Name = 'unpacking: a path is judged by where it leads, not by how it starts'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '            : Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));'
        To = '            : Path.TrimEndingDirectorySeparator(path);'
        Test = 'Bws.Core.Tests.UnpackingTests.Inside_means_the_folder_or_under_it_judged_by_where_the_path_leads'
    },
    @{
        Name = 'unpacking: an administrators folder that is not ready refuses instead of moving'
        File = 'src\Bws.Core\Unpacking.cs'
        From = '        return new(prepared.Fault is null ? UnpackingVerdict.Elsewhere : UnpackingVerdict.Refused, prepared);'
        To = '        return new(UnpackingVerdict.Elsewhere, prepared);'
        Test = 'Bws.Core.Tests.UnpackingTests.An_administrators_folder_that_cannot_be_made_ready_refuses_instead_of_moving'
    },
    @{
        Name = 'admins folder: no list at all means everybody may do everything'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '            return false;'
        To = '            return true;'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.No_list_at_all_means_everybody_may_do_everything'
    },
    @{
        Name = 'admins folder: an owner outside the three must be held back by owner rights'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        return (ownerTrusted || ownerHeldBack) && list.Cast<GenericAce>().All(entry => Harmless(entry, ownerTrusted));'
        To = '        return list.Cast<GenericAce>().All(entry => Harmless(entry, ownerTrusted));'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.An_owner_outside_the_three_passes_only_when_owner_rights_hold_it_back'
    },
    @{
        Name = 'admins folder: owner rights hold the owner back only when they apply to the object'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '            entry.SecurityIdentifier == OwnerRights && !entry.AceFlags.HasFlag(AceFlags.InheritOnly));'
        To = '            entry.SecurityIdentifier == OwnerRights);'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.An_owner_outside_the_three_passes_only_when_owner_rights_hold_it_back'
    },
    @{
        Name = 'admins folder: generic write given to others is a right to change'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        | 0x40000000 // GENERIC_WRITE'
        To = '        | 0x00000000 // GENERIC_WRITE'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.Every_right_that_changes_something_given_to_others_fails'
    },
    @{
        Name = 'admins folder: an entry of a kind the rule does not read is not harmless'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        _ => false'
        To = '        _ => true'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.Write_for_everybody_for_a_future_creator_for_one_account_or_an_entry_of_another_kind_fails'
    },
    @{
        Name = 'admins folder: the folder is made with a list nothing above it hands down to'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);'
        To = '        security.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.The_list_the_folder_is_made_with_passes_its_own_rule'
    },
    @{
        # Somebody may make the folder first, and Create then passes without giving it the list.
        Name = 'admins folder: what is there after making it is examined, made by us or not'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        # Re-anchored 2026-12-02: the check is kept, so a folder that passed can be healed (D7).
        From = '        var check = Inspect(home, top: true);'
        To = '        var check = FolderCheck.Passed(home);'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.A_folder_somebody_made_first_is_judged_as_it_is_and_not_given_the_list'
    },
    @{
        Name = 'admins folder: the folder above is never made'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '            if (folder.Parent is not { Exists: true })'
        To = '            if (folder.Parent is null)'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.A_folder_whose_parent_is_missing_is_not_made_and_its_parent_is_not_made_either'
    },
    @{
        Name = 'admins folder: a link is refused as a link'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '            if (attributes.HasFlag(FileAttributes.ReparsePoint))'
        To = '            if (attributes.HasFlag(FileAttributes.Offline))'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.A_link_is_refused_as_a_link_and_never_followed'
    },
    @{
        Name = 'admins folder: every level from the administrators folder down is examined'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        # Re-anchored 2026-12-01: the first level is inspected as the top (D5).
        From = '            if (Inspect(level, top) is { Fault: not null } failed)'
        To = '            if (Inspect(level, top) is { Fault: not null } failed && level.Length < 0)'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.A_level_between_the_administrators_folder_and_the_libraries_that_others_can_change_fails'
    },
    @{
        # 2026-12-01, owner's decision D5, rule 28 (b) - permissions. A standard user made, filled and locked a
        # folder in ProgramData on the throwaway machine so that it passed the rule for what lies inside.
        Name = 'admins folder: the folder itself must be owned by one of the three'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        var ownerHeldBack = ownerMayBeHeldBack && list.OfType<CommonAce>().Any(entry =>'
        To = '        var ownerHeldBack = list.OfType<CommonAce>().Any(entry =>'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.The_administrators_folder_itself_must_be_owned_by_one_of_the_three'
    },
    @{
        # 2026-12-01, backlog 556 a, rule 28 (b) - tags steer what a write command picks, so a file somebody
        # other than an administrator could have written must not be read as tags.
        Name = 'notes: a file in a folder others can change is not trusted'
        File = 'src\Bws.Core\Notes\NotesFile.cs'
        # Re-anchored 2026-12-02: the folder is judged before the file is opened (D7).
        From = '        if (AdministratorsFolder.Inspect(home, top: true) is { Fault: not null } folder)'
        To = '        if (AdministratorsFolder.Inspect(home, top: true) is { Fault: not null } folder && home.Length < 0)'
        Test = 'Bws.Core.Tests.NotesTests.A_file_in_a_folder_somebody_else_can_change_is_not_trusted'
    },
    @{
        # 2026-12-09, rule 28 (b) - a change refused because somebody was reading the file at that moment
        # told the person nothing was changed (3 of 20 rounds of two bws tag at once). The retry is what
        # makes it land, so without it the change has to end before the reader lets go.
        Name = 'notes: a change waits for a reader holding the file'
        File = 'src\Bws.Core\Notes\NotesFile.Turn.cs'
        From = '            if (refused is null || !HeldOpen(refused) || left <= TimeSpan.Zero)'
        To = '            if (refused is null || refused is not null || left <= TimeSpan.Zero)'
        Test = 'Bws.Core.Tests.NotesTests.A_change_waits_for_a_reader_holding_the_file_and_lands_once_it_lets_go'
    },
    @{
        # The same wait has an end: a reader that never lets go is answered as Windows put it once the
        # patience is spent, rather than holding the change - and its turn - for ever.
        Name = 'notes: the wait for a reader ends with the patience'
        File = 'src\Bws.Core\Notes\NotesFile.Turn.cs'
        From = '            if (refused is null || !HeldOpen(refused) || left <= TimeSpan.Zero)'
        To = '            if (refused is null || !HeldOpen(refused))'
        Test = 'Bws.Core.Tests.NotesTests.A_reader_that_never_lets_go_ends_the_wait_with_what_Windows_said_and_nothing_written'
    },
    @{
        Name = 'admins folder: everything inside the libraries is examined'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '        return Contents(folder);'
        To = '        return FolderCheck.Passed(folder);'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.Everything_under_the_libraries_is_examined_and_one_file_others_can_change_fails'
    },
    @{
        Name = 'admins folder: folders inside the libraries are walked too'
        File = 'src\Bws.Core\AdministratorsFolder.cs'
        From = '                waiting.Enqueue(inner);'
        To = '                _ = inner;'
        Test = 'Bws.Core.Tests.AdministratorsFolderTests.Everything_under_the_libraries_is_examined_and_one_file_others_can_change_fails'
    },
    # Backlog 545, 2026-10-13: the progress line goes out before the step reads the entry, so an
    # ending behind a stop is announced as conditional. Each mutant puts back the bare announcement
    # for the step behind a stop (Cascade never reaches an ending, so the condition is false there).
    @{
        Name = 'progress: the terminal announces an ending behind a stop as conditional'
        File = 'src\Bws.Cli\PlanText.cs'
        From = 'internal static string Progress(PlanStep step, int number, int count) => step.Reason == StepReason.Escalation'
        To = 'internal static string Progress(PlanStep step, int number, int count) => step.Reason == StepReason.Cascade'
        Test = 'ProgressLineTests.An_ending_behind_a_stop_is_announced_as_only_if_the_stop_did_not_work'
    },
    @{
        Name = 'progress: the window announces an ending behind a stop as conditional'
        File = 'src\Bws.Gui\ViewModels\Underway.cs'
        From = '_step = step.Reason == StepReason.Escalation'
        To = '_step = step.Reason == StepReason.Cascade'
        Test = 'UnderwayProgressTests.An_ending_behind_a_stop_is_announced_as_only_if_the_stop_did_not_work'
    },
    # SNAPSHOTS IN THE WINDOW AND BACKLOG 559, 2026-10-14 - W1 of docs/PROJEKT-DRUGA-POLOWA-AUDYTU-20261014.md.
    @{
        Name = 'diff: a field refused to both sides is said once, not against the entry'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '            if (refusedByBoth.Contains(field))'
        To = '            if (refusedByBoth.Contains(field) && false)'
        Test = 'SnapshotDiffTests.The_same_refusal_in_two_languages_is_not_a_difference'
    },
    @{
        Name = 'diff: a field refused on one side only stays against its entry'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '        var refusedByBoth = Refused(before).Intersect(Refused(after), StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);'
        To = '        var refusedByBoth = Refused(before).Union(Refused(after), StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);'
        Test = 'SnapshotDiffTests.A_field_refused_on_one_side_only_stays_against_its_entry_beside_one_refused_on_both'
    },
    @{
        Name = 'diff text: a field refused to both sides is one line among the caveats'
        File = 'src\Bws.Cli\DiffCaveatText.cs'
        From = '            .. diff.RefusedInAll.Select(Refused)'
        To = '            .. diff.RefusedInAll.Take(0).Select(Refused)'
        Test = 'DiffOutputTests.A_field_refused_to_both_snapshots_is_one_line_naming_the_entries_and_nothing_else_differs'
    },
    @{
        Name = 'diff json: a field refused to both sides is written with its entries'
        File = 'src\Bws.Cli\DiffJson.cs'
        # RE-ANCHORED 2026-10-27: "unlisted" follows it at the end of the document (backlog 623).
        From = '                [.. diff.RefusedByBoth.Select(field => new RefusedDocument(field.Field, field.Entries))],'
        To = '                [.. diff.RefusedByBoth.Take(0).Select(field => new RefusedDocument(field.Field, field.Entries))],'
        Test = 'DiffOutputTests.A_field_refused_to_both_snapshots_is_written_last_with_its_entries'
    },
    @{
        # PR #61 review, 2026-10-14: a field neither side read is named by the files, and two files decide it.
        Name = 'window diff: a field name two files wrote cannot reorder the text around it'
        File = 'src\Bws.Gui\ViewModels\DiffLines.cs'
        From = '        Columns.Of(field) is { } column ? Texts.Of(column.LabelKey) : Printable.Of(field);'
        To = '        Columns.Of(field) is { } column ? Texts.Of(column.LabelKey) : field;'
        Test = 'DiffSheetTests.A_field_name_two_files_wrote_cannot_reorder_the_text_around_it_either'
    },
    @{
        # Re-anchored 2026-10-15 (W2): the row now carries its kind for the filter.
        Name = 'window diff: a value from a foreign file cannot reorder the text around it'
        File = 'src\Bws.Gui\ViewModels\DiffLines.cs'
        From = '        new(Printable.Of(entry.ServiceName), Printable.Of(entry.DisplayName), what, before, after) { Kind = kind };'
        To = '        new(Printable.Of(entry.ServiceName), entry.DisplayName, what, before, after) { Kind = kind };'
        Test = 'DiffSheetTests.A_character_in_a_foreign_file_cannot_reorder_the_text_around_it'
    },
    @{
        Name = 'window diff: a field refused to both sides is a caveat above the table'
        File = 'src\Bws.Gui\ViewModels\DiffCaveats.cs'
        From = '        return [.. lines.Where(line => line.Says).Select(line => line.Line()), .. diff.RefusedInAll.Select(Refused)];'
        To = '        return [.. lines.Where(line => line.Says).Select(line => line.Line()), .. diff.RefusedInAll.Take(0).Select(Refused)];'
        Test = 'DiffSheetTests.A_field_refused_to_both_sides_is_one_sentence_above_the_table_and_no_row'
    },
    @{
        # RE-AIMED 2026-11-03 (backlog 633). Its mutation took away the ask BEFORE the reading - the
        # courtesy the entry 'a target that will be refused costs no reading of the machine' already
        # holds - and since logic report R11 (2026-10-27) the write asks again, so the file stayed and
        # the full registry in CI said MISSED. Two gates for one rule, as SnapshotOnDisk.WhyNotWritten
        # says, and no mutation of either gate can prove the rule. The rule itself can be proved - S-8,
        # the one line both asks reach - and this test proves the WINDOW reaches it. The command line's
        # own entry for the same line is 'snapshot: what cannot be read back is kept rather than replaced'.
        Name = 'window snapshot: a file that is not a snapshot is never written over'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '        if (WhyNotASnapshot(target) is { } why)'
        To = '        if (!force && WhyNotASnapshot(target) is { } why)'
        Test = 'SnapshottingTests.A_file_that_is_not_a_snapshot_is_never_written_over_and_is_left_as_it_was'
    },
    @{
        Name = 'window snapshot: what the window writes is a snapshot the command line reads'
        File = 'src\Bws.Gui\ViewModels\Snapshotting.cs'
        # RE-ANCHORED 2026-10-27: the window writes through SnapshotOnDisk.Write since logic report R11.
        From = 'SnapshotOnDisk.Write(path, SnapshotJson.Render(read), force: true)'
        To = 'SnapshotOnDisk.Write(path, SnapshotJson.Render(read) + "x", force: true)'
        Test = 'SnapshottingTests.A_snapshot_taken_in_the_window_is_one_the_command_line_reads'
    },
    @{
        # PR #61 review, 2026-10-14: and again right before the write, which is the ask S-8 stands on.
        Name = 'window snapshot: a file that appears while the machine is read is never written over'
        # RE-ANCHORED 2026-10-27 (logic report R11): the ask right before the write belongs to the write
        # itself now, in the core, for the window and the command line alike.
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '        if (WhyNotWritten(target, force) is { } refusal)'
        To = '        if (WhyNotWritten(target + ".elsewhere", force) is { } refusal)'
        Test = 'SnapshottingTests.A_file_that_appears_while_the_machine_is_read_is_still_never_written_over'
    },
    @{
        # PR #61 review, 2026-10-14: the reason quotes the path, so it is escaped like the path.
        Name = 'window snapshot words: an unreadable file''s reason cannot reorder the line'
        File = 'src\Bws.Gui\ViewModels\SnapshotWords.cs'
        From = '            _ => Texts.Of("gui.snapshot.fault.unreadable", path, Printable.Of(refusal.Detail))'
        To = '            _ => Texts.Of("gui.snapshot.fault.unreadable", path, refusal.Detail)'
        Test = 'SnapshottingTests.A_reason_a_file_could_not_be_read_cannot_reorder_the_line_either'
    },
    # ---- W2, 2026-10-15: two snapshots, "Show", the comparison's export, the form with a note ----
    @{
        # W2-a: chosen the other way round, the same pair would turn every addition into a removal.
        Name = 'window two snapshots: the one taken first is the earlier side'
        File = 'src\Bws.Gui\ViewModels\Snapshotting.Files.cs'
        From = '        if (two.Metadata.TakenAt < one.Metadata.TakenAt)'
        To = '        if (two.Metadata.TakenAt > one.Metadata.TakenAt)'
        Test = 'TwoSnapshotsTests.The_one_taken_first_is_the_earlier_side_whichever_was_chosen_first'
    },
    @{
        # Rule 8: a narrowed table that does not say so reads as the whole comparison.
        Name = 'window diff filter: the line says how many rows are hidden'
        File = 'src\Bws.Gui\ViewModels\DiffFilter.cs'
        # Re-anchored 2026-10-20: a search that finds nothing is asked about first now.
        From = '        : Rows.Count == Total ? string.Empty'
        To = '        : Rows.Count != -1 ? string.Empty'
        Test = 'DiffFilterTests.A_choice_narrows_the_rows_in_place_and_says_how_many_are_hidden'
    },
    @{
        # W2-c, rule 8 in a file: the caveats travel with the rows or the file claims more than it knows.
        Name = 'window diff export: the sentences go in before the table'
        File = 'src\Bws.Gui\ViewModels\Exporting.cs'
        From = '            Line(text, [sentence], separator);'
        To = '            _ = sentence;'
        Test = 'DiffExportingTests.The_file_says_everything_said_above_the_table_before_the_table'
    },
    @{
        Name = 'window diff export: a narrowed table is said in the file'
        File = 'src\Bws.Gui\ViewModels\DiffExporting.cs'
        From = '        if (shown < sheet.Filter.Total)'
        To = '        if (shown < 0)'
        Test = 'DiffExportingTests.A_narrowed_table_is_said_in_the_file_and_only_its_rows_go_in'
    },
    @{
        # The same code the list export uses, and this entry names the comparison's own test.
        Name = 'window diff export: a value a spreadsheet would run is made inert'
        File = 'src\Bws.Gui\ViewModels\Exporting.cs'
        From = 'value.Length > 0 && Dangerous.Contains(value[0])'
        To = 'value.Length > 0 && Dangerous.Contains(value[0]) && false'
        Test = 'DiffExportingTests.A_value_from_a_snapshot_that_a_spreadsheet_would_run_arrives_inert'
    },
    @{
        # W2-d, backlog 561.
        Name = 'window snapshot form: the note typed goes into the snapshot'
        File = 'src\Bws.Gui\ViewModels\Snapshotting.cs'
        From = '            var note = Form?.Note;'
        To = '            var note = (string?)null;'
        Test = 'SnapshotFormTests.The_note_typed_in_the_form_is_kept_inside_the_snapshot_and_the_form_goes'
    },
    # THE WINDOWS INSTALLER, 2026-10-14 (docs/PROJEKT-MSI-20261014.md). Every line below changed would
    # still build a working installer, so each one needs a guard that can fail - these are that proof.
    # The installer's shape is asked of what build-msi.ps1 RENDERS, so the template mutants reach the
    # guards through the script and no WiX is needed.
    @{
        # A new UpgradeCode leaves every old install beside the new one, on every machine, for good.
        Name = 'installer: the upgrade code is the product for good'
        File = 'packaging\build-msi.ps1'
        From = "`$UpgradeCode = 'FD038501-7A2F-49C9-A587-E8DF3EFB9718'"
        To = "`$UpgradeCode = 'FD038501-7A2F-49C9-A587-E8DF3EFB9719'"
        Test = 'InstallerGuards.The_installer_is_the_product_for_good_and_ends_nothing_that_runs'
    },
    @{
        # With the Restart Manager on, an upgrade ends the window in the middle of a plan.
        Name = 'installer: nothing that runs is closed'
        File = 'packaging\msi\BetterWindowsServices.wxs'
        From = '<Property Id="MSIRESTARTMANAGERCONTROL" Value="Disable" />'
        To = '<Property Id="MSIRESTARTMANAGERCONTROL" Value="DisableShutdown" />'
        Test = 'InstallerGuards.The_installer_is_the_product_for_good_and_ends_nothing_that_runs'
    },
    @{
        Name = 'installer: it installs for the machine'
        File = 'packaging\msi\BetterWindowsServices.wxs'
        From = 'Scope="perMachine">'
        To = 'Scope="perUser">'
        Test = 'InstallerGuards.The_installer_is_the_product_for_good_and_ends_nothing_that_runs'
    },
    @{
        # SetProperty is a custom action under another name - the shape a template grows without anybody
        # writing the word CustomAction.
        Name = 'installer: it runs no action of its own'
        File = 'packaging\msi\BetterWindowsServices.wxs'
        From = '<MediaTemplate EmbedCab="yes" />'
        To = '<MediaTemplate EmbedCab="yes" /><SetProperty Id="BWSPROBE" Value="1" After="CostFinalize" Sequence="execute" />'
        Test = 'InstallerGuards.The_installer_carries_nothing_but_windows_installer_tables'
    },
    @{
        Name = 'installer: the PATH entry comes off at uninstall'
        File = 'packaging\msi\BetterWindowsServices.wxs'
        From = 'Part="last" Action="set" System="yes" Permanent="no" />'
        To = 'Part="last" Action="set" System="yes" Permanent="yes" />'
        Test = 'InstallerGuards.The_installer_puts_one_folder_on_the_path_and_the_window_in_every_start_menu'
    },
    @{
        # A candidate's installer takes the release's own three numbers and blocks the release.
        Name = 'installer: a release candidate gets none'
        File = 'packaging\build-msi.ps1'
        From = "    if (`$releaseTag.Contains('-')) {"
        To = "    if (`$false) {"
        Test = 'InstallerGuards.A_tag_the_installer_cannot_carry_is_refused_rather_than_cut'
    },
    @{
        Name = 'installer: a version it cannot hold is refused rather than cut'
        File = 'packaging\build-msi.ps1'
        From = "if (`$major -gt 255 -or `$minor -gt 255 -or `$patch -gt 65535) {"
        To = "if (`$major -gt 255 -or `$minor -gt 255) {"
        Test = 'InstallerGuards.A_tag_the_installer_cannot_carry_is_refused_rather_than_cut'
    },
    @{
        Name = 'installer signing: the installer is held to the pin'
        File = 'packaging\sign-release.ps1'
        From = 'Assert-SignedByPin $installerPath $INSTALLER $pin.certificate_sha256'
        To = 'Write-Host $installerPath'
        Test = 'InstallerGuards.The_signing_asks_first_builds_from_the_signed_packages_and_holds_the_installer_to_the_pin'
    },
    @{
        Name = 'installer signing: one rule for which release gets an installer'
        File = 'packaging\sign-release.ps1'
        From = "return [bool]`$INSTALLER -and -not `$releaseTag.Contains('-')"
        To = "return [bool]`$INSTALLER"
        Test = 'InstallerGuards.Every_phase_asks_the_same_question_of_a_candidate_and_of_an_older_tree'
    },
    @{
        Name = 'signing: the draft check alone is decided before anything is cleared or signed'
        File = 'packaging\sign-release.ps1'
        From = 'if ($CheckDraft) {'
        To = 'if ($false) {'
        Test = 'SigningRitualGuards.The_draft_check_alone_comes_before_the_work_folder_is_cleared_and_the_card_is_reached'
    },
    @{
        Name = 'signing: a published release is refused before anything on it is changed'
        File = 'packaging\sign-release.ps1'
        From = 'if (-not $draft.isDraft) {'
        To = 'if ($false) {'
        Test = 'SigningRitualGuards.A_published_release_is_refused_before_anything_on_it_is_changed'
    },
    @{
        Name = 'signing: every attested file has its own bundle, by name'
        File = 'packaging\sign-release.ps1'
        From = 'if (-not $missing -and -not $missingBundles) { break }'
        To = 'if (-not $missing) { break }'
        Test = 'SigningRitualGuards.A_bundle_nobody_expects_does_not_stand_in_for_a_missing_one'
    },
    @{
        Name = 'signing: each signed digest stands on the line of its own file'
        File = 'packaging\sign-release.ps1'
        From = 'if (-not $sums.ContainsKey($name) -or $sums[$name] -ne $signedDigests[$name]) {'
        To = 'if ($published -notmatch [regex]::Escape($signedDigests[$name])) {'
        Test = 'SigningRitualGuards.A_digest_under_another_name_in_the_checksums_is_refused'
    },
    @{
        Name = 'signing: the files on the release are the ones signed'
        File = 'packaging\sign-release.ps1'
        From = 'if ($digest -ne $signedDigests[$name]) {'
        To = 'if ($false) {'
        Test = 'SigningRitualGuards.An_asset_replaced_after_phase_C_is_refused_by_its_own_digest'
    },
    @{
        Name = 'signing: an asset with no digest is downloaded and hashed'
        File = 'packaging\sign-release.ps1'
        From = 'if (-not $digest) {'
        To = 'if ($false) {'
        Test = 'SigningRitualGuards.An_asset_without_a_digest_is_downloaded_and_hashed'
    },
    @{
        Name = 'feeds: WinGet finds the installed installer by its ProductCode'
        File = 'packaging\winget\installer.window.yaml.in'
        From = "  ProductCode: '{{MSI_PRODUCT_CODE}}'"
        To = "  Tags: '{{MSI_PRODUCT_CODE}}'"
        Test = 'FeedGuards.The_window_installs_the_installer_first_and_the_archive_second'
    },
    @{
        Name = 'feeds: the chocolatey window finds the installer by its UpgradeCode'
        File = 'packaging\chocolatey\tools\chocolateyuninstall.window.ps1.in'
        From = '$installer.RelatedProducts($upgradeCode)'
        To = '$installer.RelatedProducts(''{00000000-0000-0000-0000-000000000000}'')'
        Test = 'FeedGuards.The_chocolatey_window_runs_the_installer_and_finds_it_again_by_its_upgrade_code'
    },
    @{
        Name = 'feeds: the command line package is the published one'
        File = 'packaging\build-feeds.ps1'
        From = 'WingetId   = ''DonislawDev.BetterWindowsServices.CLI'''
        To = 'WingetId   = ''DonislawDev.BetterWindowsServices.Cli'''
        Test = 'FeedGuards.The_package_names_are_the_published_ones'
    },
    @{
        Name = 'feeds: a release candidate gets no packages'
        File = 'packaging\build-feeds.ps1'
        From = 'if ($releaseTag.Contains(''-'')) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_tag_that_is_no_release_gets_no_packages'
    },
    @{
        Name = 'feeds: every file is hashed against its line in the sums'
        File = 'packaging\build-feeds.ps1'
        From = 'if ($hash -ne $sums[$name]) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_folder_that_is_not_a_published_release_is_refused_and_leaves_nothing'
    },
    @{
        Name = 'feeds: a name the sums list twice is refused'
        File = 'packaging\build-feeds.ps1'
        From = 'if ($sums.ContainsKey($name)) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_folder_that_is_not_a_published_release_is_refused_and_leaves_nothing'
    },
    @{
        Name = 'feeds: every program is at the version of the tag'
        File = 'packaging\build-feeds.ps1'
        From = 'if (($found -split ''\+'', 2)[0] -ne $version) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_folder_that_is_not_a_published_release_is_refused_and_leaves_nothing'
    },
    @{
        Name = 'feeds: the installer is held to the pinned certificate'
        File = 'packaging\build-feeds.ps1'
        From = '$fault = Get-SignatureFault $msiPath $pin'
        To = '$fault = '''''
        Test = 'FeedGuards.A_release_that_gets_past_every_other_check_stops_at_the_signatures_and_names_every_file'
    },
    @{
        Name = 'feeds: an archive that declares a program past the cap is refused before a byte is copied'
        File = 'packaging\build-feeds.ps1'
        From = 'if ($entry.Length -gt $ProgramCap) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_folder_that_is_not_a_published_release_is_refused_and_leaves_nothing'
    },
    @{
        Name = 'feeds: an archive that declares less than it holds is refused before a byte is copied'
        File = 'packaging\build-feeds.ps1'
        From = 'if ($entry.CompressedLength -gt $bound) {'
        To = 'if ($false) {'
        Test = 'FeedGuards.A_folder_that_is_not_a_published_release_is_refused_and_leaves_nothing'
    },
    @{
        Name = 'installer phase D: the published page is asked for the installer'
        File = '.github\workflows\verify-release.yml'
        From = '$expected += @($installer, "$installer.spdx.json", "$installer.sigstore.json")'
        To = '$expected += @()'
        Test = 'InstallerGuards.Every_phase_asks_the_same_question_of_a_candidate_and_of_an_older_tree'
    },
    @{
        Name = 'installer names: the README checks the installer against the sums'
        File = 'README.md'
        From = "(Get-FileHash BetterWindowsServices-win-x64.msi -Algorithm SHA256)"
        To = "(Get-FileHash BetterWindowsServices-win-x64.zip -Algorithm SHA256)"
        Test = 'InstallerGuards.Every_place_a_release_names_the_installer_names_it_the_same_way'
    },
    @{
        # Review of #68: a second literal of the name would attest a renamed installer under the old one.
        Name = 'installer phase C: the installer is attested under the one registered name'
        File = '.github\workflows\attest-signed.yml'
        From = 'subject-path: assets/${{ env.INSTALLER }}'
        To = 'subject-path: assets/BetterWindowsServices-win-x64.msi'
        Test = 'InstallerGuards.Every_place_a_release_names_the_installer_names_it_the_same_way'
    },
    @{
        # J1, 2026-10-15. Event 104 is written into System for clearing ANY channel - five on the owner's
        # machine in one afternoon - so only the one naming this log may say it was emptied.
        Name = 'history: clearing another log is not clearing this one'
        File = 'src\Bws.Core\History\ChangeEvents.cs'
        From = '&& string.Equals(rendered.ClearedChannel, channel, StringComparison.OrdinalIgnoreCase)'
        To = '&& rendered.ClearedChannel is not null'
        Test = 'ChangeEventsTests.Clearing_the_log_being_read_is_a_clearing_and_clearing_another_one_is_not'
    },
    @{
        # J1-b: the field 7045 calls ServiceName holds the display name, measured on the throwaway machine.
        Name = 'history: an installation carries no service name'
        File = 'src\Bws.Core\History\ChangeEvents.cs'
        From = 'ServiceName = null,'
        To = 'ServiceName = rendered.Data("ServiceName"),'
        Test = 'ChangeEventsTests.An_installation_carries_the_display_name_and_never_a_service_name'
    },
    @{
        # J1-b: one entry's history is by identity, never by display name - rule 3.
        Name = 'history: one entry never gets an installation by its display name'
        File = 'src\Bws.Core\History\ChangeHistory.cs'
        From = 'string.Equals(change.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase)'
        To = 'string.Equals(change.ServiceName ?? change.DisplayName, serviceName, StringComparison.OrdinalIgnoreCase)'
        Test = 'ChangeHistoryTests.An_installation_is_never_given_to_an_entry_even_under_its_own_display_name'
    },
    @{
        # F25: the last chunk that does not fit is the limit - the overwriting Security log was header plus limit.
        Name = 'history: a log with less than a chunk of room is at its limit'
        File = 'src\Bws.Core\History\ChangeHistory.cs'
        From = 'FileSize + Chunk > MaximumSize'
        To = 'FileSize > MaximumSize'
        Test = 'ChangeHistoryTests.A_log_with_less_than_one_chunk_of_room_is_already_at_its_limit'
    },
    @{
        Name = 'history: a full log is not called overwritten'
        File = 'src\Bws.Core\History\ChangeHistory.cs'
        From = 'Overwritten = facts.Mode == LogMode.Circular && facts.AtSizeLimit,'
        To = 'Overwritten = facts.AtSizeLimit,'
        Test = 'ChangeHistoryTests.A_full_log_is_not_called_overwritten'
    },
    @{
        # J1-c: naming an account of another domain would make Windows ask a domain controller.
        Name = 'history: an account of another domain gets no name'
        File = 'src\Bws.Core\History\AccountNames.cs'
        From = 'return domain is null || (localDomain is not null && domain == localDomain);'
        To = 'return domain is null || localDomain is not null;'
        Test = 'ChangeHistoryTests.Only_accounts_this_machine_can_name_on_its_own_are_named'
    },
    @{
        # J1-c: outside the NT authority sit the accounts of Microsoft Entra ID (S-1-12).
        Name = 'history: only the NT authority is named'
        File = 'src\Bws.Core\History\AccountNames.cs'
        From = 'if (!sid.Value.StartsWith("S-1-5-", StringComparison.Ordinal))'
        To = 'if (sid.Value.Length < 0)'
        Test = 'ChangeHistoryTests.Only_accounts_this_machine_can_name_on_its_own_are_named'
    },
    @{
        Name = 'history: a SID not shaped like one never reaches the constructor'
        File = 'src\Bws.Core\History\AccountNames.cs'
        From = '.Where(text => text is not null && SidShape().IsMatch(text))'
        To = '.Where(text => text is not null)'
        Test = 'ChangeHistoryTests.A_sid_that_is_not_shaped_like_one_gets_no_name_and_throws_nothing'
    },
    @{
        # Caught only on a machine whose time zone is not UTC - the owner's is +02:00. In UTC moving a
        # time into the machine's zone changes nothing, and the first two runs on GitHub came back MISSED
        # for that reason, so since 2026-10-16 mutation.yml sets each part's machine to the owner's zone
        # (a test cannot choose its own zone on Windows, measured that day). Run by hand in UTC, this
        # entry is MISSED and says nothing about the test. The first version of this entry took
        # AdjustToUniversal away and came back MISSED: the trailing Z already keeps the offset at zero,
        # so it removed nothing - the comment it stood on was wrong, and is corrected.
        Name = 'history: the time is never moved to this machine zone'
        File = 'src\Bws.Core\History\RenderedEvent.cs'
        From = '? at'
        To = '? at.ToLocalTime()'
        Test = 'ChangeEventsTests.The_time_is_the_instant_windows_wrote_in_utc_to_the_full_precision'
    },
    @{
        # H02, 2026-10-27: the promise "has lost nothing since" went, and an archived log says where its past is.
        Name = 'history text: an archived log says older events may be in archive files'
        File = 'src\Bws.Cli\HistoryText.cs'
        From = 'if (history.Log.Mode == LogMode.AutoBackup)'
        To = 'if (history.Log.Mode == LogMode.Retain)'
        Test = 'HistoryOutputTests.An_archived_log_says_older_events_may_be_in_files_bws_does_not_read'
    },
    @{
        # A misspelt name must not read as "nobody touched it".
        Name = 'history: a name nothing answers to is code 2'
        File = 'src\Bws.Cli\HistoryCommand.cs'
        From = 'if (name is not null && known.Count == 0'
        To = 'if (name is not null && known.Count < 0'
        Test = 'HistoryOutputTests.A_name_nothing_answers_to_is_a_mistake_and_the_manager_is_asked_only_then'
    },
    @{
        # J1-d: the words Windows wrote never stand where a value of this tool would be compared.
        Name = 'history json: the words Windows wrote stay under windowsWords'
        File = 'src\Bws.Cli\HistoryJson.cs'
        From = 'WordsDocument WindowsWords);'
        To = 'WordsDocument StartType);'
        Test = 'HistoryOutputTests.The_words_windows_wrote_are_never_written_where_a_value_of_this_tool_would_be'
    },
    @{
        # Review of #70: what is parsed has a bound, one record in a 64 KB chunk. Zero means no limit.
        Name = 'history: an event bigger than one event can be is refused'
        File = 'src\Bws.Core\History\RenderedEvent.cs'
        From = 'MaxCharactersInDocument = LargestRendering / sizeof(char)'
        To = 'MaxCharactersInDocument = 0'
        Test = 'ChangeEventsTests.An_event_bigger_than_one_event_can_be_is_refused_rather_than_read'
    },
    @{
        # A size the reader cannot read has to come back as a reason. Parsing it instead throws on
        # 1.5MB, and the random properties before the shaped generator never reached this file
        # (0 per cent of it on 2026-10-16), so only the shaped one can be the guard here.
        Name = 'search: a size that does not read is refused rather than thrown'
        File = 'src\Bws.Core\Querying\QuerySizes.cs'
        From = 'if (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity))'
        To = 'var quantity = long.Parse(number, NumberStyles.None, CultureInfo.InvariantCulture);' + [char]10 + '            if (quantity < 0)'
        Test = 'QueryShapePropertyTests.Shaped_text_is_read_or_refused_in_both_readings_and_never_both'
    },
    @{
        # A stopped entry has no process and so no memory. A comparison that reads the missing
        # value instead of saying "no match" throws on the first stopped entry it judges, and only
        # a query that reads - memory:>5MB, which the old alphabet never spelled - gets that far.
        Name = 'search: an entry with no memory is judged rather than thrown over'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = 'var value = field.SizeOf!(entry);'
        To = 'var value = (long?)field.SizeOf!(entry)!.Value;'
        Test = 'QueryShapePropertyTests.Shaped_text_that_reads_judges_every_entry_without_failing'
    },
    @{
        # PowerShell reads a single quote mark inside single quotes as the end of the word unless it is
        # doubled. A name holding one and a dollar - the only names that go in single quotes - would
        # reach this tool cut short, and the plan would hand out a line that names another entry.
        Name = 'search: a quote mark in a name is doubled inside single quotes'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = 'if (SingleQuoteMarks.Contains(character))'
        To = 'if (SingleQuoteMarks.Contains(character) && false)'
        Test = 'EquivalentCommandPropertyTests.Any_name_typed_the_way_the_plan_writes_it_reaches_this_tool_through_PowerShell_as_the_same_ask'
    },
    @{
        # Program.cs builds the plan on the promise that a start type is never missing where the verb
        # needs one, because a refusal turned it back. Without the refusal a word that names no start
        # type walks through in silence.
        Name = 'search: a start type nobody has is refused before anything runs'
        File = 'src\Bws.Cli\Refusals.cs'
        From = 'if (setting is null)'
        To = 'if (setting is null && false)'
        Test = 'CommandLinePropertyTests.Any_words_end_in_an_answer_that_says_something_or_a_command_whole_enough_to_run'
    },
    @{
        # Everything before the first character outside ASCII is copied as it is, so moving that
        # boundary past the Latin letters prints them as themselves - the bytes a console on another
        # code page turns into a file no UTF-8 reader accepts.
        Name = 'search: every document leaves as ASCII'
        File = 'src\Bws.Cli\AsciiJson.cs'
        From = "var first = document.AsSpan().IndexOfAnyExceptInRange('\0', Last);"
        To = "var first = document.AsSpan().IndexOfAnyExceptInRange('\0', (char)0x017F);"
        Test = 'AsciiJsonPropertyTests.Any_text_an_entry_carries_leaves_as_ascii_and_reads_back_as_the_machine_said_it'
    },
    @{
        # Review of #75: a pipe left bare is syntax to both shells, and the models used to read it as
        # part of a word. A name of letters and one pipe would go out bare, and the line would hand
        # the rest of the name to another command.
        Name = 'search: a shell operator in a name never goes bare'
        File = 'src\Bws.Core\Planning\EquivalentCommand.cs'
        From = "character is '.' or '_' or '-')"
        To = "character is '.' or '_' or '-' or '|')"
        Test = 'EquivalentCommandPropertyTests.Any_name_typed_the_way_the_plan_writes_it_reaches_this_tool_through_PowerShell_as_the_same_ask'
    },
    @{
        # Backlog 591, step 3b of the fuzzing project: a layout file naming a key twice threw
        # ArgumentException out of the reader and kept the window from opening. Duplicates allowed
        # again is the fault back, and the property damaging a real file found it by a piece written twice.
        # RE-ANCHORED 2026-12-24: the parse is StrictJson, shared with the messages of bws mcp.
        Name = 'search: a layout file naming a key twice is refused while reading'
        File = 'src\Bws.Core\StrictJson.cs'
        From = 'new() { AllowDuplicateProperties = false, MaxDepth = Deepest };'
        To = 'new() { AllowDuplicateProperties = true, MaxDepth = Deepest };'
        Test = 'LayoutFilePropertyTests.A_damaged_layout_file_is_read_or_named_and_what_is_read_is_whole'
    },
    @{
        # The same fault as a person meets it, and the entry that measures what the changelog says of it:
        # a real window over such a file. With the repeat allowed again the constructor throws, and the
        # file is never moved aside, so every start after that one fails the same way.
        # RE-ANCHORED 2026-12-24: the parse is StrictJson, shared with the messages of bws mcp.
        Name = 'layout: a window whose file names a key twice still opens'
        File = 'src\Bws.Core\StrictJson.cs'
        From = 'new() { AllowDuplicateProperties = false, MaxDepth = Deepest };'
        To = 'new() { AllowDuplicateProperties = true, MaxDepth = Deepest };'
        Test = 'LayoutFilePropertyTests.A_window_whose_layout_file_names_a_key_twice_opens_and_moves_the_file_aside'
    },
    @{
        # The history refuses an event as XML and in no other way. A number read with Parse throws a
        # FormatException on a damaged event identifier, and nothing in bws history plans for that.
        Name = 'search: a damaged event is refused only as xml'
        File = 'src\Bws.Core\History\RenderedEvent.cs'
        From = 'int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;'
        To = 'int.Parse(text!, NumberStyles.None, CultureInfo.InvariantCulture);'
        Test = 'ChangeEventPropertyTests.A_damaged_event_is_read_or_refused_as_xml_and_never_otherwise'
    },
    @{
        # An empty field is no value, so a driver installed with no account says none rather than
        # an empty string beside a null - and the events written from any values draw empty ones often.
        Name = 'search: an empty field in an event is no value'
        File = 'src\Bws.Core\History\RenderedEvent.cs'
        From = 'Values.TryGetValue(name, out var value) && value.Length > 0 ? value : null;'
        To = 'Values.TryGetValue(name, out var value) ? value : null;'
        Test = 'ChangeEventPropertyTests.An_event_written_from_any_values_gives_those_values_back'
    },
    @{
        # A damaged argument is refused whole and quietly. Decoded without asking whether it is base64
        # first, it throws out of the reader in a process with administrator rights.
        Name = 'search: a damaged hand-over is refused rather than thrown over'
        File = 'src\Bws.Gui\ViewModels\HandOver.cs'
        From = '        if (text.Length is 0 or > LongestArgument || !Base64Url.IsValid(text))'
        To = '        if (text.Length is 0 or > LongestArgument)'
        Test = 'HandOverPropertyTests.A_damaged_hand_over_is_taken_or_refused_whole_and_taken_only_in_a_shape_the_window_writes'
    },
    @{
        # Fuzzing finding M1, 2026-10-17: over a cycle through the target the manager's answer reaches
        # back round to it, and the target was a member of its own cascade - stopped twice, and named
        # in the cascade warning among the things that come down with it.
        Name = 'search: a target the manager names among its own dependants is not in its cascade'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '                && !target.ServiceName.Equals(entry.ServiceName, StringComparison.OrdinalIgnoreCase))'
        To = '                && true)'
        Test = 'PlanGraphPropertyTests.A_plan_over_any_dependency_graph_does_each_thing_once_and_nothing_before_what_needs_it'
    },
    @{
        # The same mutant against the example written out from what the search found.
        Name = 'plan: a target the manager names among its own dependants is stopped once'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = '                && !target.ServiceName.Equals(entry.ServiceName, StringComparison.OrdinalIgnoreCase))'
        To = '                && true)'
        Test = 'DependencyCycleTests.A_target_the_manager_names_among_its_own_dependants_is_stopped_once_and_started_once'
    },
    @{
        # Fuzzing finding C: every member of a cycle names itself in an answer that reaches past the
        # first hop, so waited on, no member was ever ready and the fallback took an entry the cycle
        # still needed - which the manager refuses to stop while the cycle runs.
        Name = 'search: a block both ways is a cycle and is not waited on'
        File = 'src\Bws.Core\Planning\DependentsFirst.cs'
        From = 'blockedBy[name].All(other => done.Contains(other) || blockedBy[other].Contains(name)));'
        To = 'blockedBy[name].All(other => done.Contains(other)));'
        Test = 'PlanGraphPropertyTests.A_plan_over_any_dependency_graph_does_each_thing_once_and_nothing_before_what_needs_it'
    },
    @{
        Name = 'plan: a cycle among the dependants is stopped before the entry it needs'
        File = 'src\Bws.Core\Planning\DependentsFirst.cs'
        From = 'blockedBy[name].All(other => done.Contains(other) || blockedBy[other].Contains(name)));'
        To = 'blockedBy[name].All(other => done.Contains(other)));'
        Test = 'DependencyCycleTests.A_cycle_among_the_dependants_is_stopped_before_the_entry_it_needs'
    },
    @{
        # The cycle test asks the answers about a name as the listing spells it, and the manager may
        # spell it otherwise - kept with case, the sets would miss the cycle.
        Name = 'plan: a cycle the manager spells in another case is still a cycle'
        File = 'src\Bws.Core\Planning\DependentsFirst.cs'
        From = '? new HashSet<string>(theirs.Value!.Where(inside.Contains), StringComparer.OrdinalIgnoreCase)'
        To = '? new HashSet<string>(theirs.Value!.Where(inside.Contains), StringComparer.Ordinal)'
        Test = 'DependencyCycleTests.A_cycle_the_manager_spells_in_another_case_is_still_a_cycle'
    },
    @{
        # Fuzzing finding B: housemates stood in the order of the listing, so one needed by another was
        # asked to stop first, refused (1051), and died with the process instead. A real shape: mpssvc
        # needs bfe in one process on the machine this was built on.
        Name = 'search: housemates go down with what needs them first'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'return Aftermath.Weigh(processes, facts, target, InOrder(asked, sharing), action, processId);'
        To = 'return Aftermath.Weigh(processes, facts, target, sharing, action, processId);'
        Test = 'PlanGraphPropertyTests.A_plan_over_any_dependency_graph_does_each_thing_once_and_nothing_before_what_needs_it'
    },
    @{
        Name = 'forced stop: housemates go down in the order the manager lets them'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'return Aftermath.Weigh(processes, facts, target, InOrder(asked, sharing), action, processId);'
        To = 'return Aftermath.Weigh(processes, facts, target, sharing, action, processId);'
        Test = 'ForcedStopTests.Housemates_go_down_in_the_order_the_manager_lets_them_rather_than_the_order_listed'
    },
    @{
        # Rule 5 as a property: once a step going forward has failed, nothing later going forward is
        # asked. Without the hold, a refused stop of a dependant was followed by the stop it protected.
        Name = 'search: a run asks nothing forward past a step that failed'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'return (forwardFailed && !putsBack && !behind) || (cascadeFailed && behind)'
        To = 'return (false && !putsBack && !behind) || (cascadeFailed && behind)'
        Test = 'PlanRunPropertyTests.A_run_asks_only_what_the_preview_showed_and_puts_back_what_it_took_down'
    },
    @{
        # Stop goes no further forward and still puts back what the run took down - the Ctrl+C on a
        # virtual machine in 2026-08 that left a restarted service stopped.
        Name = 'search: a run stopped still puts back what it took down'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'if (abandoned || (cancelled && !putsBack))'
        To = 'if (abandoned || cancelled)'
        Test = 'PlanRunPropertyTests.A_run_asks_only_what_the_preview_showed_and_puts_back_what_it_took_down'
    },
    @{
        Name = 'search: a run abandoned asks nothing more'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'if (abandoned || (cancelled && !putsBack))'
        To = 'if (cancelled && !putsBack)'
        Test = 'PlanRunPropertyTests.A_run_asks_only_what_the_preview_showed_and_puts_back_what_it_took_down'
    },
    @{
        # What was never taken down is not given back (stability report W-5): a restart pressed Stop on
        # before its first step started a service that had been stopped all along.
        Name = 'search: a run puts back only what it took down'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'StepReason.Restore when !NetEffect.TookDown(results, step.ServiceName) => SkipReason.NothingToPutBack,'
        To = 'StepReason.Restore when false => SkipReason.NothingToPutBack,'
        Test = 'PlanRunPropertyTests.A_run_asks_only_what_the_preview_showed_and_puts_back_what_it_took_down'
    },
    @{
        # The number in the preview can belong to a process nobody has heard of by the time the step
        # runs, and ending it would be a step the preview never showed.
        # Re-filed 2026-10-27: the check moved to PlanRunner.Ending.cs with the size ratchet.
        Name = 'search: a run ends only the process the preview named'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'return holding.IsPresent && holding.Value == step.ProcessId'
        To = 'return holding.IsPresent'
        Test = 'PlanRunPropertyTests.A_run_asks_only_what_the_preview_showed_and_puts_back_what_it_took_down'
    },
    @{
        # Fuzzing finding D, 2026-10-17: the measurement was taken out of "notRead" and left in
        # "unreadable", so a refused one came through as a refusal of a field the file never claims.
        Name = 'search: a refused measurement is not in the snapshot file'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'if (entry["unreadable"] is JsonObject unreadable && unreadable.Remove(property) && unreadable.Count == 0)'
        To = 'if (entry["unreadable"] is JsonObject unreadable && false)'
        Test = 'SnapshotRoundTripPropertyTests.A_machine_written_to_a_snapshot_and_read_back_is_the_same_machine_with_nothing_unread_lost'
    },
    @{
        Name = 'snapshot: a measurement the machine refused is not in the file either'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'if (entry["unreadable"] is JsonObject unreadable && unreadable.Remove(property) && unreadable.Count == 0)'
        To = 'if (entry["unreadable"] is JsonObject unreadable && false)'
        Test = 'SnapshotTests.A_measurement_the_machine_refused_is_not_in_the_file_either'
    },
    @{
        # The review of #77: the example held only the absence, so a writer dropping every refusal of an
        # entry once the measurement was among them kept it green. The refusal of the start type in the
        # same entries is its positive control.
        Name = 'snapshot: a refused measurement takes no other refusal with it'
        File = 'src\Bws.Core\Snapshots\SnapshotJson.cs'
        From = 'unreadable.Remove(property) && unreadable.Count == 0)'
        To = 'unreadable.Remove(property) && unreadable.Count >= 0)'
        Test = 'SnapshotTests.A_measurement_the_machine_refused_is_not_in_the_file_either'
    },
    @{
        # Rule 8 across a file: a refusal written as "never asked" is a snapshot claiming the machine was
        # merely not asked, when it said no. The oracle counts the fields from the entry's own readings,
        # so this is caught although both sides of the comparison pass through the mutated line.
        Name = 'search: a refused field stays refused across a snapshot file'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = 'unreadable[Camel(field)] = new UnreadableDocument(reading.ErrorCode, reading.Reason!);'
        To = 'notRead.Add(Camel(field));'
        Test = 'SnapshotRoundTripPropertyTests.A_machine_written_to_a_snapshot_and_read_back_is_the_same_machine_with_nothing_unread_lost'
    },
    @{
        Name = 'search: a field never asked stays never asked across a snapshot file'
        File = 'src\Bws.Core\Snapshots\EntryDocument.cs'
        From = 'notRead.Add(Camel(field));'
        To = '_ = field;'
        Test = 'SnapshotRoundTripPropertyTests.A_machine_written_to_a_snapshot_and_read_back_is_the_same_machine_with_nothing_unread_lost'
    },
    @{
        # The manager refusing to say who depends on an entry is a refusal in the entry, never an
        # entry nobody depends on - the second would reach the snapshot as a fact.
        Name = 'search: a refused answer about dependants reaches the entry as a refusal'
        File = 'src\Bws.Core\RequiredByPass.cs'
        From = 'RequiredBy = catalog.ReadDependents(entries[index].ServiceName)'
        To = 'RequiredBy = catalog.ReadDependents(entries[index].ServiceName) is { Outcome: ReadOutcome.Denied } ? Reading<IReadOnlyList<string>>.Absent() : catalog.ReadDependents(entries[index].ServiceName)'
        Test = 'SnapshotRoundTripPropertyTests.A_machine_written_to_a_snapshot_and_read_back_is_the_same_machine_with_nothing_unread_lost'
    },
    @{
        # Fuzzing finding E, 2026-10-17: a watch that ran out before anything was asked came back as
        # TimedOut, which the way back counts as a move of this run - so a restart started a housemate
        # somebody else was stopping, though this tool never asked it to stop.
        Name = 'plan run: a watch that runs out before anything is asked puts nothing back'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        # RE-ANCHORED 2026-11-25: the sentence is asked by kind of step since pausing arrived (555 part b).
        From = '_ when !asked => Refused(step, ControlAnswer.Refused(0, NeverArrived(step.Operation)), Where(seen), Holding(seen), started),'
        To = '_ when false => Refused(step, ControlAnswer.Refused(0, NeverArrived(step.Operation)), Where(seen), Holding(seen), started),'
        Test = 'PlanRunProgressTests.A_restart_that_only_watched_an_entry_stopping_and_ran_out_puts_nothing_back'
    },
    @{
        Name = 'history groups: the account is its SID, not its name'
        File = 'src\Bws.Core\History\ChangeGroup.cs'
        From = '            change.By?.Sid,'
        To = '            change.By?.Name,'
        Test = 'ChangeGroupTests.The_account_is_its_sid_and_its_name_does_not_split_a_group'
    },
    @{
        # Rule 8: rows from an earlier reading under a new failure would read as the answer.
        Name = 'window history: a failure leaves nothing of the reading before it'
        File = 'src\Bws.Gui\ViewModels\HistoryReading.cs'
        From = '        _latest = null;'
        To = '        _ = _latest;'
        Test = 'HistoryTests.A_failure_after_a_good_reading_leaves_nothing_of_the_good_one_on_screen'
    },
    # THE SEARCH, THE FIRST SORT AND THE EXPORT IN THE VIEWS OF THE AUDIT - owner's decisions AS-a to AS-d
    # of 2026-10-20 (docs/PROJEKT-DRUGA-POLOWA-AUDYTU-20261014.md section 11).
    @{
        # AS-c and rule 3: the account in the file is its SID beside its name.
        Name = 'window history export: the account goes in by sid'
        File = 'src\Bws.Gui\ViewModels\HistoryExporting.cs'
        From = '                row.Group.Latest.By?.Sid ?? string.Empty'
        To = '                string.Empty'
        Test = 'HistoryExportingTests.A_line_carries_its_count_as_a_number_and_the_account_by_sid'
    },
    @{
        # docs/PROJEKT-TOOLS-20261020.md: a fix IS a restart with dependants - without them the manager
        # refuses the stop on exactly the machines that have the problem.
        Name = 'tools core: a fix asks for its dependants'
        File = 'src\Bws.Core\Tools\QuickFixes.cs'
        From = '    public ServiceAction Ask => new(ActionKind.Restart, ServiceName, IncludeDependents: true);'
        To = '    public ServiceAction Ask => new(ActionKind.Restart, ServiceName);'
        Test = 'QuickFixTests.Every_fix_asks_for_a_restart_of_its_service_with_what_depends_on_it'
    },
    @{
        # The reader turns a fix into restart --dependents at once, so the rest of the run cannot differ.
        Name = 'tools cli: a fix is read with its dependants'
        File = 'src\Bws.Cli\TypedWords.cs'
        From = '        WithDependents = true;'
        To = '        WithDependents = false;'
        Test = 'ToolCommandTests.Every_fix_reads_as_a_restart_of_its_service_with_its_dependants'
    },
    @{
        # A card opens a restart WITH dependants, through the door a failure's offer uses.
        Name = 'window tools: a card opens the plan with its dependants'
        File = 'src\Bws.Gui\PlanDoors.cs'
        From = 'new BulkAction(offer.Kind, [offer.ServiceName], IncludeDependents: offer.Dependents)'
        To = 'new BulkAction(offer.Kind, [offer.ServiceName])'
        Test = 'ToolsTabGuards.Pressing_a_card_opens_the_restart_with_its_dependants_and_says_where_it_came_from'
    },
    # ---- Logic report, package L1 (running a plan), 2026-10-27 - docs/ANALIZA-RAPORTU-LOGIKI-20261026.md ----
    @{
        # R01: an entry that came back from the other way and stopped by itself was nobody's move here.
        Name = 'run: an arrival after the entry turned round is not this run''s move'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = 'Elapsed(started)) with { ArrivedUnasked = true },'
        To = 'Elapsed(started)) with { ArrivedUnasked = false },'
        Test = 'PlanRunProgressTests.A_stop_that_meets_an_entry_starting_which_falls_back_to_stopped_puts_nothing_back'
    },
    @{
        # R01: an entry already on its way, only watched arrive, was nobody's move here either.
        Name = 'run: an arrival before any request is not this run''s move'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = 'with { ArrivedUnasked = !asked },'
        To = 'with { ArrivedUnasked = false },'
        Test = 'PlanRunProgressTests.A_restart_that_only_watched_an_entry_stop_by_itself_does_not_start_it'
    },
    @{
        # R01, the way back: an arrival nobody asked for never begins a move, so nothing puts it back.
        Name = 'way back: an arrival nobody asked for never begins a move'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '        else if (!unasked)'
        To = '        else if (at >= 0)'
        Test = 'PlanRunProgressTests.A_restart_that_only_watched_an_entry_stop_by_itself_does_not_start_it'
    },
    @{
        # R01, the way back: it still ends a move this run made, so a restart whose start only watched leaves no line.
        Name = 'way back: an arrival nobody asked for ends a move this run made'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = 'moves[name] = (seen.First, operation, at);'
        To = 'moves[name] = unasked ? seen : (seen.First, operation, at);'
        Test = 'PlanRunProgressTests.A_start_putting_back_an_entry_somebody_else_was_already_starting_leaves_no_way_back'
    },
    @{
        # R01: a neighbour watched stopping by itself was not in the process when it ended.
        Name = 'way back: a neighbour watched stopping by itself is not handed back'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '(result.SkippedBecause == SkipReason.AlreadyThere || result.ArrivedUnasked))'
        To = '(result.SkippedBecause == SkipReason.AlreadyThere || result.StartedAgain))'
        Test = 'ForcedRunTests.A_neighbour_watched_stopping_by_itself_before_the_ending_is_not_handed_back'
    },
    @{
        Name = 'terminal: an arrival nobody asked for is not called done'
        File = 'src\Bws.Cli\PlanText.cs'
        From = '        StepOutcome.Succeeded => result.ArrivedUnasked'
        To = '        StepOutcome.Succeeded => result.StartedAgain'
        Test = 'WatchedStepSentenceTests.An_arrival_nothing_asked_for_says_so_rather_than_done'
    },
    @{
        # R02: a request the manager took and then lost from sight is marked as such.
        Name = 'run: a request lost from sight after the manager took it is marked'
        File = 'src\Bws.Core\Planning\PlanRunner.Waiting.cs'
        From = 'with { LostSight = asked },'
        To = 'with { LostSight = false },'
        Test = 'PlanRunProgressTests.A_stop_the_manager_took_and_then_lost_from_sight_is_still_this_run_s_move'
    },
    @{
        # R02, the way back: it counts as a move, the way a request that ran out of time does.
        Name = 'way back: a request lost from sight is this run''s move'
        File = 'src\Bws.Core\Planning\NetEffect.cs'
        From = '                && !result.LostSight'
        To = '                && !result.ArrivedUnasked'
        Test = 'PlanRunProgressTests.A_stop_the_manager_took_and_then_lost_from_sight_is_still_this_run_s_move'
    },
    @{
        # Not a constant: the earlier arms already take StartedAgain and StoppedWhileStarting, so either would not compile.
        Name = 'terminal: a request lost from sight is not called refused'
        File = 'src\Bws.Cli\PlanText.cs'
        From = '        StepOutcome.Failed when result.LostSight => Texts.Of('
        To = '        StepOutcome.Failed when result.LostSight && result.ErrorCode == 0 => Texts.Of('
        Test = 'WatchedStepSentenceTests.A_request_taken_and_then_lost_from_sight_is_not_called_refused'
    },
    @{
        Name = 'window: a request lost from sight is not called refused'
        File = 'src\Bws.Gui\ViewModels\PlanWords.cs'
        From = '        { LostSight: true } => Texts.Of('
        To = '        { LostSight: true, ErrorCode: 0 } => Texts.Of('
        Test = 'WatchedStepWordsGuards.A_request_taken_and_then_lost_from_sight_is_not_called_refused'
    },
    @{
        # R09: the last look at Stop comes after the readings a step makes, immediately before the request.
        Name = 'run: Stop pressed while a step gets ready sends nothing'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'if (refusal is null && halt.Unasked(step.Reason))'
        To = 'if (refusal is not null && halt.Unasked(step.Reason))'
        Test = 'PlanRunHaltTests.Stop_pressed_while_a_step_gets_ready_sends_nothing_and_a_restart_then_puts_nothing_back'
    },
    @{
        Name = 'run: Stop pressed while an ending reads the process ends nothing'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'if (refusal is null && halt.Unasked(step.Reason))'
        To = 'if (refusal is not null && halt.Unasked(step.Reason))'
        Test = 'PlanRunHaltTests.Stop_pressed_while_an_ending_reads_the_process_ends_nothing'
    },
    @{
        Name = 'run: Stop pressed just before a setting is written writes nothing'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = '            return halt.Unasked(step.Reason)'
        To = '            return !halt.Unasked(step.Reason)'
        Test = 'PlanRunHaltTests.Stop_pressed_just_before_a_setting_is_written_writes_nothing'
    },
    @{
        # R05: the run asks again just before it ends a process, and a critical one is not ended.
        Name = 'ending: a process that became critical after the preview is not ended'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'if (critical is { IsPresent: true, Value: true })'
        To = 'if (critical is { IsPresent: true, Value: false })'
        Test = 'SecondLookTests.A_process_that_became_critical_after_the_preview_is_not_ended'
    },
    @{
        Name = 'ending: criticality unreadable just before is a refusal'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'if (critical.Outcome == ReadOutcome.Denied)'
        To = 'if (critical.Outcome == ReadOutcome.Absent)'
        Test = 'SecondLookTests.A_process_whose_criticality_cannot_be_read_just_before_is_not_ended'
    },
    @{
        Name = 'ending: a recovery list changed since the preview holds the ending'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'if (!RecoveryList.Same(frozen.Actions, now))'
        To = 'if (RecoveryList.Same(frozen.Actions, now))'
        Test = 'SecondLookTests.An_ending_whose_recovery_list_changed_after_the_preview_ends_nothing'
    },
    @{
        # The review of #94: a refused read is said as unread, with the manager's number - not as a changed list.
        Name = 'ending: a recovery list refused just before is said unread with its number'
        File = 'src\Bws.Core\Planning\PlanRunner.Ending.cs'
        From = 'if (now.Outcome == ReadOutcome.Denied)'
        To = 'if (now.Outcome == ReadOutcome.Absent)'
        Test = 'SecondLookTests.A_recovery_list_the_manager_refuses_just_before_is_said_unread_with_its_number'
    },
    @{
        # Two readings of one unchanged list are two lists - by reference every ending on a real machine is refused.
        Name = 'ending: recovery lists are compared by value'
        File = 'src\Bws.Core\EndingFacts.cs'
        From = '&& first.Items.SequenceEqual(second.Items)'
        To = '&& ReferenceEquals(first.Items, second.Items)'
        Test = 'SecondLookTests.An_ending_whose_recovery_list_is_what_the_preview_read_goes_ahead'
    },
    @{
        Name = 'ending: the step carries the recovery lists the preview read'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'Recovery: ending.Recovery));'
        To = 'Recovery: null));'
        Test = 'SecondLookTests.The_builder_freezes_what_it_read_and_the_same_machine_lets_the_run_through'
    },
    @{
        # R03: before the first step the run reads the start type of everything it would take down and put back.
        Name = 'run: an entry set to Disabled since the preview holds the restart'
        File = 'src\Bws.Core\Planning\PlanRunner.ComingBack.cs'
        From = 'is { IsPresent: true, Value: StartType.Disabled })'
        To = 'is { IsPresent: true, Value: StartType.Manual })'
        Test = 'SecondLookTests.A_restart_of_an_entry_set_to_Disabled_after_the_preview_stops_nothing'
    },
    @{
        # R03, found by the second analysis of the design: the steps behind (neighbours, the ending) are held too.
        Name = 'run: a refused second look holds the steps behind as well'
        File = 'src\Bws.Core\Planning\PlanRunner.cs'
        From = 'cascadeFailed |= step.Reason == StepReason.Cascade || wholePlan;'
        To = 'cascadeFailed |= step.Reason == StepReason.Cascade || (wholePlan && step.Reason == StepReason.Cascade);'
        Test = 'SecondLookTests.A_forced_restart_refused_for_a_disabled_neighbour_ends_no_process'
    },
    @{
        # R08: a startup setting never takes dependants down, whatever the ask carries.
        Name = 'plan: a setting that stops takes no dependants down'
        File = 'src\Bws.Core\Planning\PlanBuilder.cs'
        From = 'asked.IncludeDependents && asked.Kind != ActionKind.SetStartType ? blocking : []'
        To = 'asked.IncludeDependents ? blocking : []'
        Test = 'StartSettingTests.A_setting_that_stops_takes_no_dependants_down_whatever_it_carries'
    },
    @{
        # R04: an entry the manager did not list to this account could live in the process.
        Name = 'forced stop: an entry the manager did not list holds the ending'
        File = 'src\Bws.Core\Planning\ProcessNeighbours.cs'
        From = 'ReadOutcome.Present when unlisted.Value!.Count > 0 =>'
        To = 'ReadOutcome.Present when unlisted.Value!.Count > 1 =>'
        Test = 'UnlistedNeighbourTests.An_entry_the_manager_did_not_list_is_named_and_nothing_is_ended'
    },
    @{
        Name = 'forced stop: a list of names nobody could read holds the ending'
        File = 'src\Bws.Core\Planning\ProcessNeighbours.cs'
        From = 'ReadOutcome.Denied => new PlanProblem(PlanProblemKind.NeighboursUnreadable, target.ServiceName, []),'
        To = 'ReadOutcome.Absent => new PlanProblem(PlanProblemKind.NeighboursUnreadable, target.ServiceName, []),'
        Test = 'UnlistedNeighbourTests.A_list_of_names_nobody_could_read_is_a_refusal_naming_nobody'
    },
    @{
        Name = 'forced stop: only a shared process is asked who the manager left out'
        File = 'src\Bws.Core\Planning\ProcessNeighbours.cs'
        From = 'if (target.EntryType != EntryType.SharedProcess)'
        To = 'if (target.EntryType == EntryType.Unknown)'
        Test = 'UnlistedNeighbourTests.An_entry_with_a_process_of_its_own_has_no_neighbours_to_leave_out_and_is_not_asked'
    },
    @{
        Name = 'forced stop: the question carries the whole listing'
        File = 'src\Bws.Core\Planning\ProcessNeighbours.cs'
        From = 'processes.ReadUnlisted(entries.Select(entry => entry.ServiceName))'
        To = 'processes.ReadUnlisted(entries.Skip(1).Select(entry => entry.ServiceName))'
        Test = 'UnlistedNeighbourTests.The_question_carries_every_name_of_the_listing_the_plan_was_built_from'
    },
    @{
        # The review of #94: the two decisions of the real reader, on their values.
        Name = 'unlisted: only the shared bit lets a type live beside another'
        File = 'src\Bws.Core\WindowsEndingFactsReader.Unlisted.cs'
        From = 'int bits => (bits & SharesAProcess) != 0,'
        To = 'int bits => bits != 0,'
        Test = 'UnlistedNeighbourTests.Only_a_type_with_the_shared_bit_can_live_beside_another'
    },
    @{
        Name = 'unlisted: a key with no type is no entry'
        File = 'src\Bws.Core\WindowsEndingFactsReader.Unlisted.cs'
        From = '        null => false,'
        To = '        null => true,'
        Test = 'UnlistedNeighbourTests.A_key_with_no_type_is_no_entry_and_a_type_of_another_shape_is_asked_about'
    },
    @{
        Name = 'unlisted: a name the manager does not hold is not withheld'
        File = 'src\Bws.Core\WindowsEndingFactsReader.Unlisted.cs'
        From = 'code is not ((int)WIN32_ERROR.ERROR_SERVICE_DOES_NOT_EXIST or (int)WIN32_ERROR.ERROR_INVALID_NAME);'
        To = 'code is not (int)WIN32_ERROR.ERROR_INVALID_NAME;'
        Test = 'UnlistedNeighbourTests.Only_a_name_the_manager_holds_and_refuses_is_withheld'
    },
    @{
        Name = 'forced stop: the plan asks the reader it was given'
        File = 'src\Bws.Core\Planning\ForcedStop.cs'
        From = 'if (ProcessNeighbours.Unlisted(processes, entries, target) is { } unlisted)'
        To = 'if (ProcessNeighbours.Unlisted(NobodyToAsk.Instance, entries, target) is { } unlisted)'
        Test = 'UnlistedNeighbourTests.An_entry_the_manager_did_not_list_is_named_and_nothing_is_ended'
    },
    @{
        # R05: a runner given no reader asks nothing, so the terminal's would end a process on the preview alone.
        Name = 'plan: the terminal''s runner reads the process again before an ending'
        File = 'src\Bws.Cli\Execution.cs'
        From = 'new SystemClock(), new WindowsEndingFactsReader()).Run('
        To = 'new SystemClock()).Run('
        Test = 'PlanOnlyGuards.Every_runner_on_the_real_machine_reads_the_process_again_before_ending_it'
    },
    @{
        Name = 'plan: the window''s runner reads the process again before an ending'
        File = 'src\Bws.Gui\Carrying.cs'
        From = 'new SystemClock(), new WindowsEndingFactsReader()));'
        To = 'new SystemClock()));'
        Test = 'PlanOnlyGuards.Every_runner_on_the_real_machine_reads_the_process_again_before_ending_it'
    },
    # ---- Logic report, package L2 (snapshots and comparison), 2026-10-27 - docs/ANALIZA-RAPORTU-LOGIKI-20261026.md ----
    @{
        # R11: the move itself refuses to replace, so a file arriving after the question stays.
        Name = 'atomic file: a new file never replaces what got there first'
        File = 'src\Bws.Core\Snapshots\AtomicFile.cs'
        From = 'File.Move(beside, full, overwrite: replace);'
        To = 'File.Move(beside, full, overwrite: true);'
        Test = 'AtomicFileTests.A_new_file_leaves_whatever_got_there_first_and_nothing_beside_it'
    },
    @{
        # R11: "already there" is the answer for a file standing there - the number Windows gives for it.
        Name = 'atomic file: a file standing there is a refusal and not a failure'
        File = 'src\Bws.Core\Snapshots\AtomicFile.cs'
        From = 'if (refused.HResult is AlreadyExists or FileExists)'
        To = 'if (refused.HResult is FileExists)'
        Test = 'AtomicFileTests.A_new_file_leaves_whatever_got_there_first_and_nothing_beside_it'
    },
    @{
        # R11: without --force the snapshot goes through the move that may not replace.
        Name = 'snapshot write: without force nothing that arrived meanwhile is replaced'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '        if (force)
        {
            AtomicFile.Write(target, text);'
        To = '        if (force || text.Length >= 0)
        {
            AtomicFile.Write(target, text);'
        Test = 'SnapshotFileTests.Without_force_a_snapshot_arriving_before_the_move_stays'
    },
    @{
        # R11: what arrived is named by asking again - another program's file is not "a snapshot".
        Name = 'snapshot write: what arrived meanwhile is named for what it is'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = ': WhyNotWritten(target, force: false) ?? new DiskRefusal(DiskFault.AlreadyThere, target, string.Empty);'
        To = ': new DiskRefusal(DiskFault.AlreadyThere, target, string.Empty);'
        Test = 'SnapshotFileTests.Without_force_another_program_s_file_arriving_before_the_move_stays_and_is_named'
    },
    @{
        # S02: the ceiling the reader keeps counts bytes, and so must the writer.
        Name = 'snapshot write: the ceiling counts bytes and not characters'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = 'if (Encoding.UTF8.GetByteCount(text) > ceiling)'
        To = 'if (text.Length > ceiling)'
        Test = 'SnapshotFileTests.The_ceiling_counts_the_bytes_written_and_not_the_characters'
    },
    @{
        # S02: the reader refuses only what is larger, so the writer may not refuse what is equal.
        Name = 'snapshot write: a snapshot at the ceiling is written'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = 'if (Encoding.UTF8.GetByteCount(text) > ceiling)'
        To = 'if (Encoding.UTF8.GetByteCount(text) >= ceiling)'
        Test = 'SnapshotFileTests.A_snapshot_exactly_at_the_ceiling_is_written'
    },
    @{
        # S02: a device has no length, and is refused rather than asked for one.
        Name = 'snapshot read: a path with no length is refused'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = 'if (!stream.CanSeek)'
        To = 'if (!stream.CanSeek && stream.CanWrite)'
        Test = 'SnapshotFileTests.A_path_with_no_length_is_refused_rather_than_read'
    },
    @{
        # S01: behind a UTF-8 mark the decoder still refuses a broken byte.
        Name = 'snapshot read: a broken byte behind a utf8 mark is refused'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '[0xEF, 0xBB, 0xBF, ..] => (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true), 3),'
        To = '[0xEF, 0xBB, 0xBF, ..] => (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false), 3),'
        Test = 'SnapshotFileTests.A_broken_byte_behind_a_utf8_mark_is_refused_rather_than_replaced'
    },
    @{
        # S01: behind a UTF-16 mark too.
        Name = 'snapshot read: a lone surrogate behind a utf16 mark is refused'
        File = 'src\Bws.Core\Snapshots\SnapshotOnDisk.cs'
        From = '[0xFF, 0xFE, ..] => (new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true), 2),'
        To = '[0xFF, 0xFE, ..] => (new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: false), 2),'
        Test = 'SnapshotFileTests.A_lone_surrogate_behind_a_utf16_mark_is_refused_rather_than_replaced'
    },
    @{
        # S06: an empty name describes no entry.
        Name = 'snapshot read: an empty service name is refused'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'if (entry.ServiceName.Length == 0)'
        To = 'if (entry.ServiceName.Length < 0)'
        Test = 'SnapshotContradictionTests.An_empty_service_name_is_refused'
    },
    @{
        # S06: a field both refused and never asked about.
        Name = 'snapshot read: a field in both lists is refused'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'if (notRead.FirstOrDefault(refused.Contains) is { } both)'
        To = 'if (notRead.FirstOrDefault(name => refused.Contains(name + "?")) is { } both)'
        Test = 'SnapshotContradictionTests.A_field_both_refused_and_never_asked_about_is_refused'
    },
    @{
        # S06: a value beside "never asked about".
        Name = 'snapshot read: a value beside never asked about is refused'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'return notRead.Concat(refused).FirstOrDefault(field => document[field] is not null) is { } held'
        To = 'return refused.FirstOrDefault(field => document[field] is not null) is { } held'
        Test = 'SnapshotContradictionTests.A_value_beside_never_asked_about_is_refused_and_named'
    },
    @{
        # S06: a value beside a refusal.
        Name = 'snapshot read: a value beside a refusal is refused'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'return notRead.Concat(refused).FirstOrDefault(field => document[field] is not null) is { } held'
        To = 'return notRead.FirstOrDefault(field => document[field] is not null) is { } held'
        Test = 'SnapshotContradictionTests.A_value_beside_a_refusal_is_refused'
    },
    @{
        # S06: a list name is read the way the comparison reads it.
        Name = 'snapshot read: a list name with a capital is the same field'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'var notRead = (entry.NotRead ?? []).Select(EntryDocument.Camel).ToList();'
        To = 'var notRead = (entry.NotRead ?? []).ToList();'
        Test = 'SnapshotContradictionTests.A_list_name_spelled_with_a_capital_is_the_same_field'
    },
    @{
        # R06: the launch command has its own form, and is no longer one of the names without case.
        Name = 'diff: a launch command is compared in its own form'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'if (field == Command)'
        To = 'if (field == Identity)'
        Test = 'LaunchCommandComparisonTests.A_path_whose_case_changed_is_not_drift'
    },
    @{
        # R06: the arguments keep their case.
        Name = 'diff: the arguments of a launch command keep their case'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'return command[..end].ToLowerInvariant() + command[end..];'
        To = 'return command.ToLowerInvariant();'
        Test = 'LaunchCommandComparisonTests.An_argument_whose_case_changed_is_drift'
    },
    @{
        # R06: with no prefix ending in a name Windows runs, the file ends at the first space.
        Name = 'diff: a command with no extension ends its file at the first space'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'firstSpace ??= space;'
        To = 'firstSpace ??= command.Length;'
        Test = 'LaunchCommandComparisonTests.The_file_ends_where_the_text_alone_says'
    },
    @{
        # S03: an entry the manager still holds is unlisted, not removed.
        Name = 'live diff: an entry the manager holds is not removed'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Unseen.cs'
        From = 'var into = stillHeld.Contains(entry.ServiceName) ? unlisted'
        To = 'var into = stillHeld.Contains(entry.DisplayName) ? unlisted'
        Test = 'LiveComparisonTests.An_entry_the_manager_still_holds_is_unlisted_and_not_removed'
    },
    @{
        # S03: once the manager answered, elevation no longer makes a missing entry "cannot tell".
        Name = 'live diff: the manager settles what elevation could not'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Unseen.cs'
        From = ': held is null && mayBeUnseen ? uncertain'
        To = ': mayBeUnseen ? uncertain'
        Test = 'LiveComparisonTests.Asked_by_name_a_reading_without_elevation_can_tell_removed_from_unseen'
    },
    @{
        # S03: a comparison with this machine asks it.
        Name = 'live diff: the machine is asked'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = 'return TryBetween(before, now, machine.ReadHeld, out diff, out failure);'
        To = 'return TryBetween(before, now, held: null, out diff, out failure);'
        Test = 'LiveComparisonTests.An_entry_the_manager_still_holds_is_unlisted_and_not_removed'
    },
    @{
        # S03: an entry still held is put in front of a person.
        Name = 'live diff: an entry still held is reported'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.cs'
        From = '|| Unlisted.Count > 0;'
        To = '|| Unlisted.Count < 0;'
        Test = 'LiveComparisonTests.An_entry_the_manager_still_holds_is_unlisted_and_not_removed'
    },
    @{
        # S03: a name cut short by a NUL is not answered for the name before it.
        Name = 'live diff: a name holding a NUL is not asked'
        File = 'src\Bws.Core\WindowsScmCatalog.Held.cs'
        From = '        if (name.Contains('
        To = '        if (name.Length > 256 && name.Contains('
        Test = 'HeldContractTests.A_name_cut_short_by_a_nul_is_not_answered_for_the_name_before_it'
    },
    @{
        # S03: the window compares with the machine by asking it.
        Name = 'window live diff: the machine is asked'
        File = 'src\Bws.Gui\ViewModels\Snapshotting.cs'
        From = 'SnapshotDiff.TryAgainstMachine(earlier, now, _catalog, out var diff, out var failure)'
        To = 'SnapshotDiff.TryBetween(earlier, now, out var diff, out var failure)'
        Test = 'SnapshottingTests.An_entry_the_machine_still_holds_and_no_longer_lists_is_not_a_removal'
    },
    @{
        # S03 and backlog 623: a script finds them under their own key.
        Name = 'live diff json: entries still held have their own key'
        File = 'src\Bws.Cli\DiffJson.cs'
        From = '                [.. diff.Unlisted.Select(Presence)]),'
        To = '                [.. diff.Uncertain.Select(Presence)]),'
        Test = 'DiffOutputTests.A_script_finds_entries_the_manager_still_holds_under_their_own_key_at_the_end'
    },
    @{
        # S03: and the summary counts them as seen by one side.
        Name = 'live diff text: entries still held are counted as seen by one side'
        File = 'src\Bws.Cli\DiffText.cs'
        From = 'var seenByOne = diff.Uncertain.Count + diff.Unlisted.Count;'
        To = 'var seenByOne = diff.Uncertain.Count;'
        Test = 'DiffOutputTests.An_entry_the_manager_still_holds_has_its_own_heading_and_is_seen_by_one_side'
    },
    # ---- Logic report, package L3 (window, queries, history), 2026-10-27 - docs/ANALIZA-RAPORTU-LOGIKI-20261026.md ----
    @{
        # H04: the file names one moment, offset included.
        Name = 'window history export: times carry their offset'
        File = 'src\Bws.Gui\ViewModels\HistoryWords.cs'
        From = '"yyyy-MM-dd HH:mm:ss zzz"'
        To = '"yyyy-MM-dd HH:mm:ss"'
        Test = 'HistoryExportingTests.A_line_carries_its_count_as_a_number_and_the_account_by_sid'
    },
    @{
        # C03: a catalogue not found, or no way to ask, is not signed as before.
        Name = 'signature: the SHA-1 rescue refuses only when a catalogue was found'
        File = 'src\Bws.Core\WindowsBinaryInspector.Catalogue.cs'
        From = 'listed && answer is { } found'
        To = 'answer is { } found'
        Test = 'CatalogueRescueTests.A_machine_that_will_not_ask_with_sha1_is_not_signed_as_before'
    },
    @{
        # C03, review of PR #96: what the SHA-1 question found reaches the rule, not only the rule itself.
        Name = 'signature: the SHA-1 question tells the rescue whether a catalogue was found'
        File = 'src\Bws.Core\WindowsBinaryInspector.Catalogue.cs'
        From = 'return AfterSha1(bySha1.Signature, bySha1.Listed);'
        To = 'return AfterSha1(bySha1.Signature, listed: false);'
        Test = 'CatalogueRescueTests.A_file_only_an_sha1_catalogue_lists_that_then_refuses_is_a_refusal_with_its_number'
    },
    @{
        # H02: only a circular log overwrites.
        Name = 'history: an archived log at its limit is not overwriting'
        File = 'src\Bws.Core\History\ChangeHistory.cs'
        From = 'Overwritten = facts.Mode == LogMode.Circular && facts.AtSizeLimit,'
        To = 'Overwritten = !facts.Full && facts.AtSizeLimit,'
        Test = 'ChangeHistoryTests.An_archived_log_at_its_limit_is_not_called_overwritten'
    },
    @{
        # H02: the window says where an archived log keeps its past.
        Name = 'window history: an archived log says older events may be in archive files'
        File = 'src\Bws.Gui\ViewModels\HistoryWords.cs'
        From = 'if (history.Log.Mode == LogMode.AutoBackup)'
        To = 'if (history.Log.Mode == LogMode.Retain)'
        Test = 'HistoryClaimsTests.No_log_is_promised_to_have_lost_nothing_and_an_archived_one_says_where_its_past_is'
    },
    @{
        # R07: another process's memory is not read yet.
        Name = 'window row: memory does not pass to another process'
        File = 'src\Bws.Gui\ViewModels\EntryRow.cs'
        From = 'memory.Outcome == ReadOutcome.NotRead ? memory'
        To = 'memory.Outcome != ReadOutcome.NotRead ? memory'
        Test = 'RowMemoryTests.Another_process_has_memory_nobody_has_read'
    },
    @{
        # R10: a spent budget tries nothing more.
        Name = 'query budget: a spent walk tries no more costly matches'
        File = 'src\Bws.Core\Querying\QueryBudget.cs'
        From = 'if (_spent >= _whole)'
        To = 'if (_spent > _whole)'
        Test = 'QueryBudgetTests.Once_the_walk_has_spent_its_budget_a_costly_pattern_is_not_tried_and_says_it_ran_out'
    },
    @{
        # R10: a costly pattern pays out of the walk.
        Name = 'query budget: the backtracking engine is charged'
        File = 'src\Bws.Core\Querying\QueryValues.cs'
        From = 'return _costly ? budget.Match(pattern!, value) : Verdict.Of(pattern!.IsMatch(value));'
        To = 'return _costly ? Verdict.Of(pattern!.IsMatch(value)) : budget.Match(pattern!, value);'
        Test = 'QueryBudgetTests.Once_the_walk_has_spent_its_budget_a_costly_pattern_is_not_tried_and_says_it_ran_out'
    },
    @{
        # R10: the terminal's filter is one walk with one budget.
        Name = 'query budget: a listing filtered at once shares one budget'
        File = 'src\Bws.Core\Querying\Query.cs'
        From = '        var pass = Pass();'
        To = '        var pass = new QueryPass(this, new QueryBudget(() => TimeSpan.Zero, QueryBudget.Whole));'
        Test = 'QueryBudgetTests.A_listing_filtered_at_once_shares_one_budget_rather_than_one_per_entry'
    },
    @{
        # C01: a data item is read only when every byte of it is inside the block. The mutant checks
        # where it starts and not how long it is, and reads six bytes past a pinned test array.
        Name = 'triggers: a data item running past the block refuses the field'
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = 'return offset >= 0 && offset <= length && size <= length - offset ? offset : null;'
        To = 'return offset >= 0 && offset <= length ? offset : null;'
        Test = 'TriggerBlockTests.A_data_item_running_past_the_end_of_the_block_refuses_the_field'
    },
    @{
        # C01: the nulls closing a run of strings are not values.
        Name = 'triggers: the nulls that close a run of strings are taken off'
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = 'while (kept > 1 && values[kept - 1].Length == 0)'
        To = 'while (kept > values.Length)'
        Test = 'TriggerBlockTests.A_trigger_is_read_whole_with_its_subtype_and_every_type_of_data'
    },
    @{
        # C01: a keyword is eight bytes exactly - nine is a block that does not describe itself.
        Name = 'triggers: a keyword of any size but eight refuses the field'
        File = 'src\Bws.Core\ManagerBlocks.Triggers.cs'
        From = 'bytes.Length == sizeof(ulong)'
        To = 'bytes.Length >= sizeof(ulong)'
        Test = 'TriggerBlockTests.A_data_item_of_a_size_its_type_does_not_allow_refuses_the_field'
    },
    @{
        # C01, owner's decision "yes, exactly": trigger data is compared with its case.
        Name = 'diff: trigger data is compared with its case'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'private static readonly string[] ItemsIgnoreCase = ["dependsOn", "requiredBy", "requiredPrivileges"];'
        To = 'private static readonly string[] ItemsIgnoreCase = ["dependsOn", "requiredBy", "requiredPrivileges", "triggers"];'
        Test = 'SnapshotGoldenTests.A_change_of_case_in_trigger_data_is_a_difference_between_two_sevens_only'
    },
    @{
        # C01: beside an older file both sides are narrowed to kind and action.
        Name = 'diff: a seven beside an older file compares triggers by kind and action'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'if (kindsOnly)'
        To = 'if (kindsOnly && false)'
        Test = 'SnapshotGoldenTests.A_version_six_file_is_read_and_its_triggers_are_compared_by_kind_and_action'
    },
    @{
        # C01: the caveat comes from the two schema numbers, which every file carries.
        Name = 'diff: the trigger caveat is decided by the schema numbers'
        File = 'src\Bws.Core\Snapshots\ComparisonCaveats.cs'
        From = '(before.SchemaVersion >= WholeTriggersSince) != (after.SchemaVersion >= WholeTriggersSince),'
        To = 'false,'
        Test = 'SnapshotGoldenTests.A_version_six_file_is_read_and_its_triggers_are_compared_by_kind_and_action'
    },
    @{
        # C01, review of PR #97: a seven whose trigger has no data list is refused when read.
        Name = 'snapshot: a seven whose trigger is not whole is refused'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = '?? TriggerGap(entry, Metadata.SchemaVersion)'
        To = '?? RecoveryGap(entry, Metadata.SchemaVersion)'
        Test = 'SnapshotGoldenTests.A_version_seven_trigger_without_its_data_list_is_refused_and_a_six_is_not'
    },
    @{
        # C01, review of PR #97: the rule is one of schema seven - a six never wrote the data.
        Name = 'snapshot: the rule on whole triggers is a rule of seven'
        File = 'src\Bws.Core\Snapshots\Snapshot.cs'
        From = 'if (schema < ComparisonCaveats.WholeTriggersSince || entry.Triggers is null)'
        To = 'if (schema < 0 || entry.Triggers is null)'
        Test = 'SnapshotGoldenTests.A_version_seven_trigger_without_its_data_list_is_refused_and_a_six_is_not'
    },
    @{
        # C01, review of PR #97: a trigger is a value - equal by its data, not by the list object.
        Name = 'triggers: a trigger is equal by its data items'
        File = 'src\Bws.Core\ServiceTrigger.cs'
        From = '&& Data.SequenceEqual(other.Data);'
        To = '&& ReferenceEquals(Data, other.Data);'
        Test = 'ServiceTriggerTests.Two_triggers_built_apart_from_the_same_reading_are_equal_and_hash_alike'
    },
    @{
        # C01, review of PR #97: case is part of a data item's value.
        Name = 'triggers: a data item is equal by its values with their case'
        File = 'src\Bws.Core\ServiceTrigger.cs'
        From = 'Values.SequenceEqual(other.Values, StringComparer.Ordinal)'
        To = 'Values.SequenceEqual(other.Values, StringComparer.OrdinalIgnoreCase)'
        Test = 'ServiceTriggerTests.A_trigger_whose_data_differs_only_in_case_is_a_different_trigger'
    },
    @{
        # Backlog 625: the documentation names each GUID for one kind, so the kind is part of the key.
        Name = 'triggers: a documented subtype is named only under its own kind'
        File = 'src\Bws.Core\Snapshots\TriggerParts.cs'
        From = '&& Documented.TryGetValue((trigger.Kind, subtype), out var name)'
        To = '&& Documented.TryGetValue(Documented.Keys.FirstOrDefault(key => key.Subtype == subtype), out var name)'
        Test = 'TriggerPartsTests.A_subtype_is_named_only_where_the_documentation_names_it'
    },
    @{
        # Backlog 625: bytes read the way sc qtriggerinfo prints them.
        Name = 'triggers: bytes are read in pairs'
        File = 'src\Bws.Core\Snapshots\TriggerParts.cs'
        From = "private static string Pairs(string hex) => string.Join(' ', hex.Chunk(2).Select(pair => new string(pair)));"
        To = 'private static string Pairs(string hex) => hex;'
        Test = 'TriggerPartsTests.Bytes_are_read_in_pairs'
    },
    @{
        # Backlog 625: a multiset - a set would report a difference with no line under it. Re-anchored in
        # the review of PR #98, when the search became a count: a set is "any copy matches".
        Name = 'diff: the triggers on one side only are counted as a multiset'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'if (matched.GetValueOrDefault(key) < copies.GetValueOrDefault(key))'
        To = 'if (copies.ContainsKey(key))'
        Test = 'TriggerChangeTests.A_trigger_held_twice_on_one_side_and_once_on_the_other_leaves_one'
    },
    @{
        # Backlog 625, and the half that matters: only the triggers - lines of this tool's own making -
        # are split. A value from outside split at its line breaks can print a line that looks like a
        # field (stability report C-4). The first version of the layout did exactly this.
        Name = 'show: a line break inside a value from outside is never a line of the report'
        File = 'src\Bws.Cli\EntryReport.cs'
        From = "var parts = lines ? value.Split('\n') : [value];"
        To = "var parts = value.Split('\n');"
        Test = 'EntryReportTests.A_line_break_inside_a_value_stays_written_out_and_only_the_triggers_are_several_lines'
    },
    @{
        # Review of PR #98: a trigger held as nothing came out as a line reading "/".
        Name = 'diff: a trigger held as nothing gives no lines'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'if (earlier.Concat(later).Any(item => item.Trigger is not { } trigger || !Sayable(trigger)))'
        To = 'if (earlier.Concat(later).Any(item => item.Trigger is { } trigger && !Sayable(trigger)))'
        Test = 'TriggerChangeTests.A_trigger_held_as_nothing_gives_no_lines_and_the_whole_lists_stay'
    },
    @{
        # Review of PR #98: a data item without its type or values, in a file older than seven, ended the
        # comparison with an exception and code 1. Weakened to "present", which is the half-check.
        Name = 'diff: a data item that is not whole gives no lines'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = 'private static bool Sayable(TriggerDocument trigger) => trigger.Data?.All(TriggerDataDocument.IsWhole) ?? true;'
        To = 'private static bool Sayable(TriggerDocument trigger) => trigger.Data?.All(item => item is not null) ?? true;'
        Test = 'TriggerChangeTests.An_older_file_whose_data_item_is_not_whole_gives_no_lines'
    },
    @{
        # Review of PR #98: narrowing to kind and action turned a trigger held as nothing into one of no
        # kind, which the comparison then said as a line. The mutation is that old behaviour.
        Name = 'diff: narrowing keeps a trigger held as nothing'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = '? null'
        To = '? new JsonObject { ["kind"] = null, ["action"] = null }'
        Test = 'TriggerChangeTests.A_trigger_held_as_nothing_gives_no_lines_and_the_whole_lists_stay'
    },
    @{
        # Review of PR #98: a value holding a comma read like two values, and one holding the bar like two items.
        Name = 'triggers: a value holding a separator is quoted'
        File = 'src\Bws.Core\Snapshots\TriggerParts.cs'
        From = '|| value.AsSpan().ContainsAny(Mistakable)'
        To = '|| value.AsSpan().ContainsAny(Mistakable) && false'
        Test = 'TriggerPartsTests.A_value_that_could_be_read_as_something_else_is_quoted'
    },
    @{
        # Review of PR #98: pairs only where there are bytes - so no pair is cut out of a comma.
        Name = 'triggers: a binary value that is not bytes is text'
        File = 'src\Bws.Core\Snapshots\TriggerParts.cs'
        From = 'bytes && IsHex(value) ? Pairs(value) : Shown(value)'
        To = 'bytes ? Pairs(value) : Shown(value)'
        Test = 'TriggerPartsTests.A_binary_value_that_is_not_bytes_is_shown_as_text'
    },
    @{
        # Review of PR #98: the bar joins the items of one trigger, in one place for both interfaces.
        Name = 'triggers: the items of one trigger are joined by a bar'
        File = 'src\Bws.Core\Snapshots\TriggerParts.cs'
        From = 'private const string ItemSeparator = " | ";'
        To = 'private const string ItemSeparator = " / ";'
        Test = 'TriggerPartsTests.The_items_of_one_trigger_are_joined_by_a_bar'
    },
    @{
        # Backlog 627: kind thirty is read as Aggregate, the name winsvc.h gives it.
        Name = 'triggers: kind thirty is read as aggregate'
        File = 'src\Bws.Core\ManagerTerms.cs'
        From = '(SERVICE_TRIGGER_TYPE)30 => TriggerKind.Aggregate,'
        To = '(SERVICE_TRIGGER_TYPE)30 => TriggerKind.Unknown,'
        Test = 'TriggerKindTests.A_kind_the_metadata_does_not_name_is_read_by_its_number'
    },
    @{
        # Backlog 627: seven had no test of its own until the day thirty got one beside it.
        Name = 'triggers: kind seven is read as a system state change'
        File = 'src\Bws.Core\ManagerTerms.cs'
        From = '(SERVICE_TRIGGER_TYPE)7 => TriggerKind.CustomSystemStateChange,'
        To = '(SERVICE_TRIGGER_TYPE)7 => TriggerKind.Unknown,'
        Test = 'TriggerKindTests.A_kind_the_metadata_does_not_name_is_read_by_its_number'
    },
    @{
        # Backlog 627: against a file older than seven, Aggregate is folded back to the Unknown that file holds.
        Name = 'diff: aggregate is folded to unknown against a file older than seven'
        File = 'src\Bws.Core\Snapshots\SnapshotDiff.Values.cs'
        From = '? JsonValue.Create(nameof(TriggerKind.Unknown))'
        To = '? JsonValue.Create(nameof(TriggerKind.Aggregate))'
        Test = 'TriggerChangeTests.Against_an_older_file_an_aggregate_trigger_held_there_as_unknown_is_the_same_trigger'
    },
    @{
        # Backlog 627: trigger:aggregate is a word the query language accepts.
        Name = 'query: trigger accepts aggregate'
        File = 'src\Bws.Core\Querying\QueryValueNames.cs'
        From = 'new QueryValueName("aggregate", "aggregate"),'
        To = ''
        Test = 'TriggerQueryTests.An_aggregate_trigger_is_asked_for_by_its_own_word'
    },
    @{
        # 2026-11-24, backlog 555 part (a2), the recovery write. Rule 28 (b): a write over the person's own
        # configuration, and the line the product tells them puts it back. Three entries, the limit for one
        # piece of work - the round trip through the shell is a test of its own and needs no mutation.
        Name = 'recovery write: a list changed after the preview is not written over'
        File = 'src\Bws.Core\Planning\PlanRunner.Recovery.cs'
        From = '? write.Change.Agrees(from, now.Value!) ? null : ControlAnswer.Refused(0, RecoveryChangedSince)'
        To = '? null'
        Test = 'RecoveryPlanTests.A_list_somebody_changed_after_the_preview_is_not_written_over'
    },
    @{
        Name = 'recovery write: the way back puts back what the entry had'
        File = 'src\Bws.Core\Planning\RecoveryChange.cs'
        From = 'return Agrees(before, To) ? null : this with { To = before };'
        To = 'return Agrees(before, To) ? null : this;'
        Test = 'RecoveryPlanTests.A_list_alone_keeps_the_period_the_entry_has_and_puts_both_back_afterwards'
    },
    @{
        Name = 'recovery write: the half of the list nobody named is read off the entry'
        File = 'src\Bws.Core\Planning\RecoveryPlan.cs'
        From = ': from!.List.ResetPeriod;'
        To = ': asked.To.List.ResetPeriod;'
        Test = 'RecoveryPlanTests.A_list_alone_keeps_the_period_the_entry_has_and_puts_both_back_afterwards'
    },
    @{
        # 2026-11-30, backlog 555 part (c), the account change. Rule 28 (b): who may log on as a service on the
        # person's machine, and their password. Three entries, the limit for one piece of work - the plan's own
        # check of who uses an account, the wrong password holding every step and the restart riding on the write
        # each had a one-off mutation caught by these tests and are not registered.
        Name = 'account change: the right is kept when a service was set to the account since the preview'
        File = 'src\Bws.Core\Planning\PlanRunner.Account.cs'
        From = 'if (users.Value!.Count > 0)'
        To = 'if (users.Value!.Count > 1000)'
        Test = 'AccountRunTests.The_run_asks_again_and_keeps_the_right_when_a_service_was_set_to_the_account_since'
    },
    @{
        Name = 'account change: the way back takes the right back only when this run granted it'
        File = 'src\Bws.Core\Planning\NetEffect.Accounts.cs'
        From = 'one.result.Step.Operation == StepOperation.GrantLogonRight && one.result.Outcome == StepOutcome.Succeeded'
        To = 'one.result.Step.Operation == StepOperation.GrantLogonRight'
        Test = 'AccountRunTests.A_right_already_held_is_said_found_and_left_out_of_the_way_back'
    },
    @{
        Name = 'account change: a password is wiped when it is let go'
        File = 'src\Bws.Core\AccountPassword.cs'
        From = '        Array.Clear(_characters);'
        To = ''
        Test = 'AccountRunTests.A_password_is_wiped_when_it_is_let_go'
    },
    @{
        # A person's named searches, written by two windows at once - decision D14. Without the merge the window
        # that writes last puts its own stale list back, and a search deleted or saved elsewhere is undone.
        Name = 'saved searches: a write takes in what another window saved and deleted'
        File = 'src\Bws.Gui\KeptColumns.Merging.cs'
        From = 'SavedQueries = Replayed(Bws.Core.Querying.SavedQueries.From(onDisk[Bws.Core.Querying.SavedQueries.Key])),'
        To = 'SavedQueries = _layouts.SavedQueries,'
        Test = 'SavedSearchFileGuards.Two_windows_keep_each_others_saved_searches'
    },
    @{
        # What the driver check tells a person about their machine, and what a script reads as allClear and code 7: a
        # file nobody could look into, and an answer with no file in it, are never the good answer.
        Name = 'driver check: a file that could not be checked is not a clean one'
        File = 'src\Bws.Core\Tools\MemoryIntegrityReport.cs'
        From = 'driver.Finding is DriverFinding.NoProblemFound or DriverFinding.NoFile)'
        To = 'driver.Finding is DriverFinding.NoProblemFound or DriverFinding.NoFile or DriverFinding.NotChecked)'
        Test = 'MemoryIntegrityCheckTests.All_clear_is_said_only_when_nothing_was_found_and_nothing_left_unasked'
    },
    @{
        Name = 'driver check: nothing checked is not a clean answer'
        File = 'src\Bws.Core\Tools\MemoryIntegrityReport.cs'
        From = 'Checked > 0'
        To = 'Checked >= 0'
        Test = 'MemoryIntegrityCheckTests.An_answer_with_no_file_judged_is_never_the_clean_one'
    }
)

$mutations
