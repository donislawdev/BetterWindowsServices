// Explicit for the same reason SourceTree.cs says so at the top of itself: these guards read
// files off disk, and the implicit using set is not something to depend on across projects.
using System.Text.RegularExpressions;

namespace Bws.Architecture.Tests;

/// <summary>
/// Every action a workflow runs is named by a commit, not by a tag, and no workflow hands a permission
/// to write to every job it has. And the one job a merge waits for says no when any part of it did.
///
/// <b>What the difference is, because it does not look like much in a diff.</b>
/// <c>uses: actions/checkout@v4</c> and <c>uses: actions/checkout@11d5960...</c> read almost the
/// same and are not the same promise. A tag is a label somebody else can move. A commit is the
/// bytes. So a tag means "run whatever that project calls v4 at the moment our job starts", and
/// the moment that project's release process is taken over, every repository pinned to the tag
/// runs the new bytes with its own token, on its next push, without anybody changing a line.
/// That has happened to widely used actions more than once, which is why
/// <c>.github/dependabot.yml</c> holds a new release back for a week before proposing it - and
/// a cooldown on versions is worth nothing if the reference does not name a version at all.
///
/// <b>Why it needed a guard rather than care.</b> Every action here was already pinned when this
/// was written, by hand, and nothing said so. Replacing one SHA with <c>@v4</c> passed the build,
/// the tests, the scanner and the licence gate - the whole pipeline - because none of them reads
/// workflow files for this. The one place the difference shows up is a dialog nobody opens.
///
/// <b>It also pays for a skip made somewhere else, and that is the sharper reason it exists.</b>
/// <c>.github/scripts/dependency_gate.py</c> passes over the <c>actions</c> ecosystem when it
/// checks licences, on the grounds that an action is CI machinery that never reaches a user.
/// That is true, and it leaves actions checked by nothing at all unless something else asks a
/// stricter question of them. This is that question.
///
/// <b>What this does NOT check.</b> That the SHA belongs to the version in the comment beside
/// it - a comment is prose and nothing here verifies prose. That the action is trustworthy, or
/// that its code has been read. That a SHA still exists in the upstream repository. And nothing
/// about a workflow's behaviour: this reads text, so a workflow that pins everything perfectly
/// and does something foolish passes here exactly like a good one.
/// </summary>
public sealed class WorkflowGuards
{
    /// <summary>
    /// A SHA-1 commit identifier written in full. Git accepts shorter prefixes and this does
    /// not: an abbreviation is still a commit rather than a label, but it is one that can turn
    /// ambiguous as the upstream repository grows, and there is no reason to accept it here.
    /// </summary>
    private static readonly Regex PinnedToACommit =
        new("^[0-9a-f]{40}$", RegexOptions.None, Sources.Ceiling);

    /// <summary>
    /// The two ways to name an action that lives in THIS repository, which is already exactly
    /// as pinned as the commit being built and therefore has nothing to pin.
    ///
    /// <b><c>$/</c> was missing until a review pointed at it, and the first reaction here was
    /// that it had been invented.</b> It has not: the workflow syntax reference calls it the
    /// self repository reference and presents it as the RECOMMENDED form - "Using an action in
    /// the same repository as the workflow at the running commit (recommended)", written
    /// <c>$/path/to/action</c>. Read there on 2026-09-22 rather than recalled, after nearly
    /// dismissing it. There are no local actions in this repository today, so this branch was
    /// about to be wrong in a way nothing would have caught until the first one was added - and
    /// then it would have looked like the guard working.
    /// </summary>
    private static readonly string[] InThisRepository = ["./", "$/"];

    /// <summary>
    /// A reference into this repository, and a WELL FORMED one.
    ///
    /// <b>The prefix alone was not enough, which a second review pointed out.</b> Matching on
    /// the first two characters accepted a bare <c>$/</c> with no path after it, and accepted
    /// <c>$/.github/actions/x@v1</c> - a self reference carrying a ref, which is meaningless
    /// because the self reference IS the commit being built. Both are nonsense, and both were
    /// skipped before the pinning check ever looked at them, so the guard was quietly admitting
    /// exactly the shapes it should have been the one to complain about.
    /// </summary>
    private static bool ClaimsToBeLocal(string action) =>
        InThisRepository.Any(prefix => action.StartsWith(prefix, StringComparison.Ordinal));

    private static bool IsLocal(string action) =>
        InThisRepository.Any(prefix =>
            action.StartsWith(prefix, StringComparison.Ordinal)
            && action.Length > prefix.Length
            && !action.Contains('@', StringComparison.Ordinal));

    /// <summary>
    /// A `uses:` line, split into what is used and what follows the reference.
    ///
    /// The trailing group is deliberate. A bare SHA says nothing to a person reading the file -
    /// forty hex characters are not a version - so the convention in this repository is a
    /// comment naming the release, and the second test below holds it. Dependabot writes and
    /// updates that comment when it moves the pin, so it is not something anybody maintains by
    /// hand after the first time.
    /// </summary>
    private static readonly Regex UsesLine =
        new(@"^\s*-?\s*uses:\s*(?<action>[^\s#]+)\s*(?<rest>.*)$", RegexOptions.None, Sources.Ceiling);

    [Fact]
    public void Every_action_a_workflow_runs_is_named_by_a_commit_rather_than_a_tag()
    {
        var loose = new List<string>();
        var pinned = 0;

        foreach (var (file, line, action, _) in Uses())
        {
            // A local action is a path into this repository, so it is already exactly as pinned
            // as the commit being built. There are none today - the branch is here so that adding
            // one is not blocked by a guard about somebody else's releases.
            if (IsLocal(action))
            {
                continue;
            }

            // A MALFORMED LOCAL REFERENCE IS REPORTED RATHER THAN MEASURED AGAINST THE WRONG
            // RULE, and the previous shape of this file got that wrong in a way that is worth
            // leaving written down. Tightening IsLocal in the last round made
            // "$/.github/actions/x@<40 hex>" fall THROUGH to the pin check - where the SHA
            // matched, and the guard reported success on a reference GitHub will not accept at
            // all. A fix that moves a bad input into a check that happens to like it is not a
            // fix. Reported here, in its own words.
            if (ClaimsToBeLocal(action))
            {
                loose.Add($"  {file}:{line}  {action}  (a reference into this repository cannot carry a ref, "
                    + "and cannot be the prefix on its own)");
                continue;
            }

            var at = action.LastIndexOf('@');
            var reference = at < 0 ? string.Empty : action[(at + 1)..];

            if (!PinnedToACommit.IsMatch(reference))
            {
                loose.Add($"  {file}:{line}  {action}");
            }
            else
            {
                pinned++;
            }
        }

        // A sweep that read nothing finds nothing, and reports it in the same green as a sweep
        // that read everything. The floor is a floor rather than a count, so it survives
        // workflows being added and split - what it refuses is the day the file pattern, the
        // directory or the `uses:` pattern stops matching and this guard quietly becomes a test
        // over an empty list. The same argument PublicSurfaceGuards makes about its own reach.
        Assert.True(
            pinned >= 5,
            $"This guard found only {pinned} pinned action(s), and this repository has more than "
            + "that. It is reading the wrong files or the wrong lines, so its green result means "
            + "nothing. Check .github/workflows and the patterns in this class.");

        Assert.True(
            loose.Count == 0,
            "These actions are named by something a stranger can move. A tag or a branch means "
            + "the job runs whatever that project publishes under that name at the moment it "
            + "starts, with this repository's token - which is exactly the shape the cooldown in "
            + ".github/dependabot.yml exists to slow down, and a cooldown on versions buys "
            + "nothing when the reference names no version. Use the full 40 character commit and "
            + "put the release in a comment beside it:"
            + Environment.NewLine + string.Join(Environment.NewLine, loose));
    }

    [Fact]
    public void A_pinned_action_says_which_release_it_is()
    {
        // Forty hex characters tell a reader nothing. Every pin in this repository carries the
        // version beside it, which is what makes a diff from Dependabot readable as "v4.4.0 to
        // v4.5.0" rather than as two rows of noise - and what lets somebody decide whether a
        // bump is routine without leaving the file.
        var silent = Uses()
            // ClaimsToBeLocal rather than IsLocal, so a malformed "$/..." is not asked for a
            // version comment as well. The test above already reports it, once, in the words
            // that describe what is actually wrong with it.
            .Where(u => !ClaimsToBeLocal(u.Action))
            .Where(u => u.Trailing.TrimStart().StartsWith('#') is false)
            .Select(u => $"  {u.File}:{u.Line}  {u.Action}")
            .ToList();

        Assert.True(
            silent.Count == 0,
            "These pins carry no comment saying which release they are. The commit is what runs "
            + "and the comment is what a person reads, so a pin without one is a line nobody can "
            + "review. Dependabot writes and maintains this comment once it is there:"
            + Environment.NewLine + string.Join(Environment.NewLine, silent));
    }

    /// <summary>
    /// What a workflow gives all its jobs is reading. A job that has to write asks for it itself, so the
    /// jobs beside it - the ones that restore packages and run code that is not ours - never hold it.
    /// </summary>
    [Fact]
    public void No_workflow_gives_every_job_it_has_a_permission_to_write()
    {
        // Canaries: each way of giving too much is seen, and a job's own permission is left alone.
        Assert.Equal(["pages: write"], GivenToEveryJob(["permissions:", "  contents: read", "", "  pages: write # why", "jobs:"]));
        Assert.Equal(["permissions: write-all"], GivenToEveryJob(["permissions: write-all", "jobs:"]));
        Assert.Equal([Unstated], GivenToEveryJob(["on: push", "jobs:", "  one:", "    permissions:", "      contents: read"]));
        Assert.Empty(GivenToEveryJob(["permissions:", "  contents: read # never write", "jobs:", "  one:", "    permissions:", "      pages: write"]));

        Assert.All(["a.yml", "a.yaml"], name => Assert.True(IsWorkflow(name), name));

        var read = Workflows().ToList();
        var loose = read
            .SelectMany(file => GivenToEveryJob(File.ReadAllLines(file)).Select(given => $"  {Path.GetFileName(file)}  {given}"))
            .ToList();

        Assert.True(read.Count >= 5, $"This guard read only {read.Count} workflow(s), and this repository has more than that.");
        Assert.True(
            loose.Count == 0,
            "These workflows give every job more than reading. State `permissions: contents: read` at the top "
            + "and put a permission to write under the one job that needs it:"
            + Environment.NewLine + string.Join(Environment.NewLine, loose));
    }

    /// <summary>
    /// The default branch waits for one job of build.yml by name, and that job answers for the parts beside it.
    ///
    /// GitHub skips a job whose <c>needs</c> failed and counts a skipped check as a passed one, so without
    /// <c>if: always()</c> and a question about each part a red suite could be merged with every light green.
    /// </summary>
    [Fact]
    public void The_job_a_merge_waits_for_always_runs_and_asks_every_part_how_it_ended()
    {
        // Canaries: a job that keeps the promise, and each way of breaking it.
        const string Needs = "    needs: [one, two]";
        const string Always = "    if: always()";
        string[] parts = ["jobs:", "  one:", "    name: a", "  two:", "    name: b", "  build:"];
        string[] one = ["      A: ${{ needs.one.result }}", "          test \"$A\" = success"];
        string[] two = ["      B: ${{ needs.two.result }}", "          test \"$B\" = success"];

        Assert.Empty(Unasked([.. parts, Needs, Always, .. one, .. two]));
        Assert.Equal(["if: always()"], Unasked([.. parts, Needs, .. one, .. two]));
        Assert.Equal(["needs.two.result"], Unasked([.. parts, Needs, Always, .. one]));
        Assert.Equal(["needs: two"], Unasked([.. parts, "    needs: [one]", Always, .. one, .. two]));
        Assert.Equal(["a step that fails on needs.two.result"], Unasked([.. parts, Needs, Always, .. one, two[0]]));
        Assert.Equal(["a step that fails on needs.two.result"], Unasked([.. parts, Needs, Always, .. one, two[0], two[1] + " || true"]));
        Assert.Equal(["no continue-on-error"], Unasked([.. parts, Needs, Always, .. one, .. two, "        continue-on-error: true"]));
        Assert.Equal(["no continue-on-error"], Unasked([.. parts, "    continue-on-error: true", Needs, Always, .. one, .. two]));

        var lines = File.ReadAllLines(Path.Combine(SourceTree.Root(), ".github", "workflows", "build.yml"));

        Assert.Contains("    name: build and the tests that do not need this machine", JobOf(lines, "build"));
        Assert.True(JobsOf(lines).Count >= 3, "This guard found fewer than three jobs in build.yml, so it is reading it wrong.");
        Assert.True(
            Unasked(lines).Count == 0,
            "The job named `build` in build.yml is the one a merge waits for, and it lets a red part through without: "
            + string.Join(", ", Unasked(lines)));
    }

    /// <summary>
    /// A step of build.yml that names a part nobody listed never runs, and nothing is red for it: the suite it
    /// holds is simply not run any more. So the parts the steps name are exactly the parts of the list.
    /// </summary>
    [Fact]
    public void Every_step_of_the_build_belongs_to_a_part_there_is_and_every_part_has_one()
    {
        // Canaries: the two lists the same, a step misspelt, and a part with nothing to do.
        Assert.Empty(PartsApart(["        part: [one, two]", "if: ${{ matrix.part == 'one' }}", "if: ${{ matrix.part == 'two' }}"]));
        Assert.Equal(["one", "onee"], PartsApart(["        part: [one]", "if: ${{ matrix.part == 'onee' }}"]));
        Assert.Equal(["two"], PartsApart(["        part: [one, two]", "if: ${{ matrix.part == 'one' }}"]));

        var lines = File.ReadAllLines(Path.Combine(SourceTree.Root(), ".github", "workflows", "build.yml"));

        Assert.True(lines.Count(line => line.Contains("matrix.part == '", StringComparison.Ordinal)) >= 5, "No step of build.yml names its part.");
        Assert.Empty(PartsApart(lines));
    }

    /// <summary>The parts only the list has, or only a step has.</summary>
    private static List<string> PartsApart(string[] lines)
    {
        const string List = "        part: [";
        const string Step = "matrix.part == '";

        var listed = lines
            .Where(line => line.StartsWith(List, StringComparison.Ordinal))
            .SelectMany(line => line[List.Length..].TrimEnd(']').Split(", "))
            .ToHashSet(StringComparer.Ordinal);

        listed.SymmetricExceptWith(lines
            .Where(line => line.Contains(Step, StringComparison.Ordinal))
            .Select(line => line.Split(Step)[1].Split('\'')[0]));

        return listed.Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// What the job named build leaves out: running always, waiting for a part, asking how it ended, or failing on the
    /// answer. An answer that is only read, or printed, lets a red part through, and so does a step or a job anywhere in
    /// the file that is allowed to fail: a red one counts as a success to whatever waits for it.
    /// </summary>
    private static List<string> Unasked(string[] lines)
    {
        var job = JobOf(lines, "build");
        var needs = (job.Find(line => line.StartsWith("    needs:", StringComparison.Ordinal)) ?? string.Empty)
            .Split([' ', ',', '[', ']'], StringSplitOptions.RemoveEmptyEntries);
        var left = new List<string>();

        if (!job.Contains("    if: always()"))
        {
            left.Add("if: always()");
        }

        if (Array.Exists(lines, line => line.TrimStart(' ', '-').StartsWith("continue-on-error:", StringComparison.Ordinal)))
        {
            left.Add("no continue-on-error");
        }

        foreach (var part in JobsOf(lines).Where(name => name != "build"))
        {
            if (!needs.Contains(part, StringComparer.Ordinal))
            {
                left.Add("needs: " + part);
            }

            var answer = "needs." + part + ".result";
            var asked = job.Find(line => line.Contains("${{ " + answer + " }}", StringComparison.Ordinal));

            if (asked is null)
            {
                left.Add(answer);
            }
            else if (!job.Exists(line => line.Trim() == "test \"$" + asked.Split(':')[0].Trim() + "\" = success"))
            {
                left.Add("a step that fails on " + answer);
            }
        }

        return left;
    }

    /// <summary>The names of the jobs, which stand two spaces in under <c>jobs:</c>.</summary>
    private static List<string> JobsOf(string[] lines) => lines
        .SkipWhile(line => line != "jobs:")
        .Where(line => line.Length > 3 && line.StartsWith("  ", StringComparison.Ordinal) && line[2] is not (' ' or '#') && line.EndsWith(':'))
        .Select(line => line.Trim(' ', ':'))
        .ToList();

    private static List<string> JobOf(string[] lines, string name) => lines
        .SkipWhile(line => line != "jobs:")
        .SkipWhile(line => line != "  " + name + ":")
        .Skip(1)
        .TakeWhile(line => line.Length < 3 || line[2] is ' ')
        .ToList();

    private const string Unstated = "no permissions stated, so its jobs get whatever the repository's setting gives";

    /// <summary>The permissions to write in the block every job inherits - or that there is no such block.</summary>
    private static List<string> GivenToEveryJob(string[] lines)
    {
        var block = Array.FindIndex(lines, line => line.StartsWith("permissions:", StringComparison.Ordinal));

        return block < 0
            ? [Unstated]
            : lines
                .Skip(block + 1)
                .TakeWhile(line => line.Length == 0 || line[0] is ' ' or '#')
                .Prepend(lines[block])
                .Select(line => line.Split('#')[0].Trim())
                .Where(line => line.Contains("write", StringComparison.Ordinal))
                .ToList();
    }

    private static IEnumerable<string> Workflows() =>
        Directory.EnumerateFiles(Path.Combine(SourceTree.Root(), ".github", "workflows")).Where(IsWorkflow).Order(StringComparer.Ordinal);

    /// <summary>GitHub runs a workflow under either spelling, so a guard that knew one would miss the other.</summary>
    private static bool IsWorkflow(string path) => Path.GetExtension(path) is ".yml" or ".yaml";

    /// <summary>Every `uses:` line in every workflow, with where it was found.</summary>
    private static IEnumerable<(string File, int Line, string Action, string Trailing)> Uses()
    {
        foreach (var file in Workflows())
        {
            var lines = File.ReadAllLines(file);

            for (var index = 0; index < lines.Length; index++)
            {
                var match = UsesLine.Match(lines[index]);

                if (match.Success)
                {
                    yield return (
                        Path.GetFileName(file),
                        index + 1,
                        match.Groups["action"].Value,
                        match.Groups["rest"].Value);
                }
            }
        }
    }
}
