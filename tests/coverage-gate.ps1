# The coverage ratchet ADR-10 promised and nobody built.
#
# IN THE REPOSITORY RATHER THAN IN tools/, AND THAT IS THE ONE STRUCTURAL DECISION HERE.
# Everything else this project uses to check itself - the mutation registry, the document bridge
# - lives outside version control and therefore cannot run in CI. A coverage floor kept there
# would have needed a second copy of this comparison written into the workflow, and two copies of
# one rule is the failure this project keeps paying for. So the gate ships with the tests, CI
# runs it directly, and tools/check.ps1 calls the same file. One implementation, two callers.
#
# WHY IT LOOKS LIKE THIS. ADR-10 fixed the policy years before the number: a threshold will
# exist, its value comes from the FIRST REAL MEASUREMENT rather than from a figure somebody
# liked, it rises with coverage, and it is never lowered to turn a red build green. Lowering is
# the owner's decision, not tidying. That is the size ratchet's shape, applied to a different
# measurement, and this script is deliberately built the same way.
#
# WHAT THE FIRST MEASUREMENT ACTUALLY SAID, on 2026-08-04, and none of it was guessable:
#
#   1. The first number to come out was 56%, and it was wrong. Four coverage reports anchor
#      their paths on two different roots - three on src\ and one on src\Bws.Core\ - so the same
#      source file was counted as two files and its coverage split between them.
#   2. 532 sequence points belong to generated P/Invoke code under obj\. Nobody wrote it and
#      nobody should be measured on it.
#   3. Bws.Cli did not appear at all. Every test for it ran the built executable as a separate
#      process, so nothing instrumented it - 3135 lines, about a quarter of the shipped code,
#      invisible to any gate. A test project was created the same day and the real figure turned
#      out to be 9.2%. Turning "invisible" into "measured and ratcheted" is the whole point.
#
# TWO SCOPES, AND THEY ARE TWO DIFFERENT MEASUREMENTS RATHER THAN ONE NUMBER IN TWO PLACES:
#
#   everything  every test project that runs the program, including the one that reads this
#               machine's service control manager. The figure that means something.
#   anywhere    only the projects a runner can run. CI can carry this one, and it is lower by
#               nineteen points on Bws.Core because the integration tests do that much of the
#               work.
#
# Both floors live in ONE file in the repository - tests\coverage-floor.json - because CI has no
# access to tools/ and a threshold kept in two places is a threshold that will disagree with
# itself. The file is the contract, this script and the workflow are two readers of it.
#
# MEASURED BEFORE TRUSTING IT: three consecutive runs of Bws.Core.Tests gave 2934 points and
# 2103 covered, identically. The property tests draw random seeds, so this was worth checking -
# a gate that wobbles teaches everybody to ignore it.
#
# THE anywhere FLOORS SIT HALF A POINT UNDER WHAT CI MEASURES, set by hand on 2026-11-02 rather
# than with -Mark, which writes the measurement itself. Until that day they were the August
# figures, 5.8 to 71.1 points under seven CI runs (Bws.Cli at 80.5% over a floor of 9.5), so a
# test project could lose most of its coverage without a word. And the paragraph above stopped
# being the whole truth: Bws.Cli measured 80.5% and 80.6% on the same tree in two CI runs, while
# Bws.Core (90.1%) and Bws.Gui (92%) held still in all seven. A floor equal to a figure that moves
# by a tenth fails a build that changed nothing, and half a point is five times that movement. To
# raise them again, read the step "coverage against its floor" in CI and take half a point off the
# lowest figure there.
#
# WHAT THIS DOES NOT TELL YOU, and it is the reason backlog 62 exists: coverage says what was
# EXECUTED, never what was CHECKED. A test with no assertions covers everything it touches. The
# answer to "was it checked" is the mutation registry, and this does not replace it.

[CmdletBinding()]
param(
    [ValidateSet('everything', 'anywhere')]
    [string]$Scope = 'everything',

    # Write the floors from what was just measured. Raises only - lowering is refused and says
    # so, because ADR-10 makes that the owner's decision rather than a repair.
    [switch]$Mark,

    # The one way to lower a floor, and it has to be typed out. ADR-10: never lowered to turn a
    # red build green.
    [switch]$Lower,

    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$floorFile = Join-Path $PSScriptRoot 'coverage-floor.json'

# THE ARCHITECTURE TESTS ARE NOT HERE since 2026-12-23. They read the source as text and load none
# of the program, so their report holds no classes at all, and a minute of every pull request went
# on writing it. They run in a job of their own.
#
# The longest one first, because two of them run at a time.
$projects = @{
    everything = @('tests\Bws.Gui.Tests', 'tests\Bws.Core.Tests', 'tests\Bws.Cli.Tests', 'tests\Bws.Integration.Tests')

    # The integration project is the only one left out, and for the reason the workflow already
    # gives: it reads this machine's manager, compares against this machine's sc.exe and holds
    # budgets measured on this machine's processors.
    anywhere = @('tests\Bws.Gui.Tests', 'tests\Bws.Core.Tests', 'tests\Bws.Cli.Tests')
}

# Never beside another one, because of those budgets.
$alone = 'tests\Bws.Integration.Tests'

# ---------------------------------------------------------------------------------------

# WHAT THE SUITE SAID, KEPT INSTEAD OF DISCARDED - RULE 15 IN THE ONE TOOL THAT MADE IT
# IMPOSSIBLE TO FOLLOW.
#
# This exists because of a loss that was measured, not because reporting is nice to have. Until
# 2026-09-01 the run below read `2>&1 | Out-Null` and the failure read "did not pass" and nothing
# else. On a red suite this gate destroyed the evidence in the same breath as it reported the
# failure, and the name of the failing test had to be recovered by running the whole suite again
# - which is the exact sequence tools/check.ps1 exists to end, standing inside the gate itself.
#
# It cost this project twice on 2026-09-01 alone: two red tests from a full run were never
# written down and did not repeat, and the third red step of the day had to be re-run to find
# out it was a clipboard test - backlog 206.
#
# AND THIS IS THE ONLY PLACE THE SUITE RUNS UNDER Debug. check.ps1 runs it twice under Release
# with --no-build. A test that reddens only in Debug, or only under coverage instrumentation -
# which changes timing, and three tests here decide their verdict on retries against a clock -
# surfaces HERE and nowhere else. The one run nothing else reproduces was the one throwing its
# output away.
#
# THE DISTILLER ITSELF LIVES IN A FILE OF ITS OWN, AND THAT IS NOT TIDINESS. From 2026-09-01
# tools\coverage-probe\uncovered.ps1 needs the same answer to the same question, and the header of
# this very file argues that one rule kept in two places is the failure this project keeps paying
# for - it is the reason the floors live in one json read by two callers rather than in the gate
# and the workflow.
#
# tests\failed-test-names.ps1 carries the function, the measurement behind the [FAIL] marker being
# the one untranslated token in that output, and the reason both files stay in pure ASCII. The
# self test below proves it, and proves it can fail.
. (Join-Path $PSScriptRoot 'failed-test-names.ps1')

# THE RAW TEXT IS PRINTED IN FULL AND THE NAMES ARE A SIGNPOST, NEVER A REPLACEMENT, and that
# ordering is the lesson rather than a preference. Filtering is how the assertion message was
# lost the first time this project went red without a trace, so a marker that ever stops
# matching has to cost a convenience and not the evidence.
function Show-RedSuite([string] $Project, [object[]] $Said) {
    $lines = @($Said | ForEach-Object { if ($null -eq $_) { '' } else { $_.ToString() } })

    # THE FILE FIRST, BEFORE ANYTHING IS PRINTED OR REPEATED. A console gets trimmed, and this
    # script is run by hand - docs/04 point 13 names it as a command - as often as it is run by
    # the gate. TestResults\ because .gitignore already covers [Tt]est[Rr]esult*/, so the raw
    # output of a red run cannot wander into a commit.
    $kept = Join-Path $root 'TestResults'
    $null = New-Item -ItemType Directory -Force -Path $kept
    $slug = ($Project -replace '[^A-Za-z0-9]+', '-').Trim('-')
    $file = Join-Path $kept ('coverage-gate-{0}-{1}.log' -f $slug, (Get-Date -Format 'yyyyMMdd-HHmmss'))
    $lines | Out-File -LiteralPath $file -Encoding utf8

    $named = Get-FailedTestNames $lines

    Write-Host ''
    Write-Host ("RED SUITE            {0}" -f $Project) -ForegroundColor Red

    if ($named.Count -gt 0) {
        Write-Host ("tests that failed    {0}" -f $named.Count) -ForegroundColor Red
        foreach ($one in $named) { Write-Host ("  {0}" -f $one) -ForegroundColor Red }
    }
    else {
        Write-Host 'tests that failed    no [FAIL] marker in this output' -ForegroundColor Yellow
        Write-Host '                     the runner said something else - read it below in full' -ForegroundColor Yellow
    }

    Write-Host ''
    Write-Host 'what the runner said, in full:' -ForegroundColor Red
    Write-Host ''
    foreach ($line in $lines) { Write-Host $line }

    Write-Host ''
    Write-Host ("kept in              {0}" -f $file) -ForegroundColor Red
    Write-Host ''
}

# The longest job of a pull request, so where its minutes go is said on every run.
function Show-Seconds([double] $Seconds, [string] $What) {
    Write-Host ("{0,5:N0} s  {1}" -f $Seconds, $What)
}

# Runs the suites under coverage and leaves their reports in $Results.
function Invoke-Suites([string[]] $Projects, [string] $Results) {
    $clock = [Diagnostics.Stopwatch]::StartNew()

    # ALWAYS Debug, INCLUDING ON A RUNNER THAT JUST BUILT Release, and the extra build is the
    # price of the floor meaning the same thing everywhere. Optimisation changes which
    # sequence points exist, so a floor measured in one configuration and checked in the other
    # would drift for a reason that has nothing to do with the tests.
    #
    # BUILT FIRST AND ONE AFTER ANOTHER, because the suites below run side by side, and two builds
    # of Bws.Core at once write the same files.
    foreach ($project in $Projects) {
        $said = & dotnet build (Join-Path $root $project) -c Debug --nologo 2>&1

        if ($LASTEXITCODE -ne 0) {
            Show-RedSuite -Project $project -Said $said
            throw "$project did not build. What it said is above."
        }
    }

    Show-Seconds $clock.Elapsed.TotalSeconds 'building'

    # Two batches at most, and Group-Object hands out the one that is not alone first.
    $runs = foreach ($batch in @($Projects | Group-Object { $_ -eq $alone })) {
        $batch.Group | ForEach-Object -ThrottleLimit 2 -Parallel {
            $clock = [Diagnostics.Stopwatch]::StartNew()

            # KEPT IN A VARIABLE RATHER THAN PIPED INTO Out-Null, and that one word is the whole of
            # backlog 267. The redirection is unchanged - only where the text lands is - so the exit
            # code still arrives the same way it did before.
            $said = & dotnet test (Join-Path $using:root $_) -c Debug --no-build --nologo `
                --collect:"XPlat Code Coverage" --results-directory $using:Results 2>&1

            [pscustomobject]@{ Project = $_; Code = $LASTEXITCODE; Said = $said; Seconds = $clock.Elapsed.TotalSeconds }
        }
    }

    foreach ($run in $runs) { Show-Seconds $run.Seconds $run.Project }

    $red = @($runs | Where-Object { $_.Code -ne 0 })
    foreach ($run in $red) { Show-RedSuite -Project $run.Project -Said $run.Said }

    if ($red.Count -gt 0) {
        throw "$($red.Project -join ', ') did not pass. Coverage of a red suite says nothing. What it said is above."
    }
}

# Adds what one report says about each line to $Hits.
function Add-Hits([hashtable] $Hits, [string] $Report) {
    [xml]$xml = Get-Content $Report
    $source = @($xml.coverage.sources.source)[0]

    # A report with no source root carries no classes either. Skipping it is not silence: an
    # assembly the floor names and no report holds is GONE below.
    if (-not $source) { return }

    foreach ($class in $xml.SelectNodes('/coverage/packages/package/classes/class')) {
        # THE PATHS ARE MADE ABSOLUTE BEFORE THEY ARE COMPARED. Without this, the same
        # file arrives under two names from two reports and its coverage is split
        # between them - which is how the first measurement came out at 56% instead of
        # 90%.
        $relative = ([IO.Path]::GetFullPath((Join-Path $source $class.filename))).Replace("$root\", '')

        # Generated interop. Not ours to be measured on.
        if ($relative -match '\\obj\\') { continue }

        foreach ($line in $class.SelectNodes('lines/line')) {
            $Hits["$relative|$($line.number)"] += [int]$line.hits
        }
    }
}

function Measure-Coverage([string[]] $Projects) {
    $results = Join-Path ([IO.Path]::GetTempPath()) ("bws-coverage-" + [guid]::NewGuid().ToString('N'))
    Invoke-Suites $Projects $results

    $clock = [Diagnostics.Stopwatch]::StartNew()
    $hits = @{}

    foreach ($report in Get-ChildItem $results -Recurse -Filter 'coverage.cobertura.xml') {
        Add-Hits $hits $report.FullName
    }

    Remove-Item $results -Recurse -Force -ErrorAction SilentlyContinue

    $measured = @{}

    foreach ($group in ($hits.Keys | Group-Object { ($_ -split '\|')[0].Split('\')[1] })) {
        $covered = @($group.Group | Where-Object { $hits[$_] -gt 0 }).Count

        $measured[$group.Name] = [pscustomobject]@{
            Points = $group.Count
            Covered = $covered
            Percent = [math]::Floor(1000 * $covered / $group.Count) / 10
        }
    }

    Show-Seconds $clock.Elapsed.TotalSeconds 'reading the reports'

    # A floor, like every other sweep in this directory: an empty measurement would clear every
    # threshold at once and read exactly like a pass.
    if ($measured.Count -lt 2) {
        throw "Coverage came back for $($measured.Count) assemblies. That is the measurement failing, not the product shrinking."
    }

    return $measured
}

function Read-Floors {
    if (-not (Test-Path $floorFile)) { return @{} }

    $floors = @{}

    foreach ($scope in (Get-Content $floorFile -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties) {
        $inner = @{}
        foreach ($assembly in $scope.Value.PSObject.Properties) { $inner[$assembly.Name] = [double]$assembly.Value }
        $floors[$scope.Name] = $inner
    }

    return $floors
}

# One verdict per assembly, over percentages alone, so the self test asks the same comparison the
# gate makes. AN ASSEMBLY WITHOUT A FLOOR IS REFUSED since 2026-12-30: until then it was a yellow line
# under a green verdict, and Bws.Screens arrived that day to take a hundred files out from under the
# floor of the window.
function Compare-Floors([hashtable] $Floor, [hashtable] $Percents) {
    foreach ($assembly in (@($Floor.Keys) + @($Percents.Keys) | Sort-Object -Unique)) {
        $verdict =
            if (-not $Percents.ContainsKey($assembly)) { 'GONE' }
            elseif (-not $Floor.ContainsKey($assembly)) { 'NEW' }
            elseif ($Percents[$assembly] -lt $Floor[$assembly]) { 'BELOW' }
            else { 'ok' }

        [pscustomobject]@{ Assembly = $assembly; Verdict = $verdict }
    }
}

# ---------------------------------------------------------------------------------------

if ($SelfTest) {
    # The comparison, not the measurement. Running the suite twice to prove an inequality would
    # cost four minutes to check arithmetic - what has to be proved is that a drop is REFUSED and
    # a rise is not, and that is decided here.
    $floors = @{ 'Bws.Core' = 90.0; 'Bws.Gui' = 80.0 }

    $cases = @(
        @{ Name = 'a drop of one tenth is refused'; Measured = @{ 'Bws.Core' = 89.9; 'Bws.Gui' = 80.0 }; Expect = 1 },
        @{ Name = 'standing still is allowed'; Measured = @{ 'Bws.Core' = 90.0; 'Bws.Gui' = 80.0 }; Expect = 0 },
        @{ Name = 'a rise is allowed'; Measured = @{ 'Bws.Core' = 95.0; 'Bws.Gui' = 80.0 }; Expect = 0 },
        @{ Name = 'an assembly that vanished is refused'; Measured = @{ 'Bws.Core' = 95.0 }; Expect = 1 },
        @{ Name = 'an assembly without a floor is refused'; Measured = @{ 'Bws.Core' = 95.0; 'Bws.Gui' = 80.0; 'Bws.New' = 99.0 }; Expect = 1 }
    )

    $wrong = 0

    Write-Host "Self test - the comparison a floor is:"
    Write-Host ""

    foreach ($case in $cases) {
        $refused = @(Compare-Floors $floors $case.Measured | Where-Object Verdict -ne 'ok')
        $got = if ($refused.Count -gt 0) { 1 } else { 0 }

        # NOT $mark, and that cost ten minutes. Variable names ignore case in PowerShell, so
        # $mark IS the -Mark parameter of this script - typed [switch] - and assigning a string
        # to it fails at the assignment with a message about SwitchParameter that names no line.
        # The block ran perfectly when lifted into a file with no param() block, which is what
        # made it worth writing down.
        $verdict = if ($got -eq $case.Expect) { 'ok    ' } else { 'WRONG ' }
        if ($got -ne $case.Expect) { $wrong++ }

        Write-Host ("  {0} {1}" -f $verdict, $case.Name)
    }

    # -----------------------------------------------------------------------------------
    # AND THE SECOND HALF, ADDED 2026-09-01: THE REPORTING RATHER THAN THE COMPARISON.
    #
    # The arithmetic above was the only thing this self test ever proved, and the thing that
    # actually cost this project a day was the gate saying "did not pass" with no name attached.
    # So the distiller gets a guard of its own - it is the half that fails in silence, because a
    # marker that stops matching reports nothing and reads exactly like a suite with nothing to
    # say. That is the same family as backlog 243 and 238: a guard that stops firing looks like a
    # guard that had nothing to report.
    #
    # THE SPECIMEN IS REAL OUTPUT, lifted from tools\check-logs\20260826-205804, with the
    # localised runner lines around it kept in. That is the whole point of it and not decoration:
    # it proves the names survive on a machine whose runner does not answer in English, and the
    # line that would fool a label-keyed distiller - "Niepowodzenie <name> [10 s]" - is sitting
    # right there in the input, one line under the one that must match.
    $reportCases = @(
        @{
            Name = 'a red suite names every test that failed'
            Lines = @(
                '[xUnit.net 00:00:59.14]     Bws.Gui.Tests.CopyingAndPanelGuards.Control_C_over_two_chosen_rows_copies_both_of_them [FAIL]',
                '  Niepowodzenie Bws.Gui.Tests.CopyingAndPanelGuards.Control_C_over_two_chosen_rows_copies_both_of_them [10 s]',
                '  Komunikat o bledzie:',
                '   Ctrl+C over two rows: the clipboard belonged to another process on 5 tries running.',
                '[xUnit.net 00:01:10.03]     Bws.Gui.Tests.CopyingAndPanelGuards.The_context_menu_copies_what_each_item_promises [FAIL]',
                '  Niepowodzenie Bws.Gui.Tests.CopyingAndPanelGuards.The_context_menu_copies_what_each_item_promises [10 s]',
                '',
                'Niepowodzenie! - niepowodzenie:     2, powodzenie:   393, lacznie:   395 - Bws.Gui.Tests.dll')
            Expect = @(
                'Bws.Gui.Tests.CopyingAndPanelGuards.Control_C_over_two_chosen_rows_copies_both_of_them',
                'Bws.Gui.Tests.CopyingAndPanelGuards.The_context_menu_copies_what_each_item_promises')
        },
        @{
            Name = 'a run with nothing red names nothing'
            Lines = @(
                'Powodzenie!    - niepowodzenie:     0, powodzenie:    38, lacznie:    38 - Bws.Cli.Tests.dll')
            Expect = @()
        },
        @{
            # The runner reports a retried test more than once. Two lines about one test is one
            # name, or the count printed above the list stops meaning what it says.
            Name = 'the same test reported twice is named once'
            Lines = @(
                '[xUnit.net 00:00:01.00]     Bws.Core.Tests.Something.Happens [FAIL]',
                '[xUnit.net 00:00:02.00]     Bws.Core.Tests.Something.Happens [FAIL]')
            Expect = @('Bws.Core.Tests.Something.Happens')
        }
    )

    Write-Host ""
    Write-Host "Self test - the names a red suite gives up:"
    Write-Host ""

    foreach ($report in $reportCases) {
        $names = Get-FailedTestNames $report.Lines
        $same = ((@($names) -join '|') -ceq (@($report.Expect) -join '|'))

        if (-not $same) { $wrong++ }

        Write-Host ("  {0} {1}" -f $(if ($same) { 'ok    ' } else { 'WRONG ' }), $report.Name)

        if (-not $same) {
            Write-Host ("         wanted {0}" -f (@($report.Expect) -join ', ')) -ForegroundColor Red
            Write-Host ("         got    {0}" -f (@($names) -join ', ')) -ForegroundColor Red
        }
    }

    $decisions = $cases.Count + $reportCases.Count

    Write-Host ""
    Write-Host ("Self test: {0} of {1} decisions correct." -f ($decisions - $wrong), $decisions)

    exit $(if ($wrong -eq 0) { 0 } else { 1 })
}

# ---------------------------------------------------------------------------------------

Write-Host ("scope                {0}" -f $Scope)
Write-Host ("projects             {0}" -f ($projects[$Scope].Count))
Write-Host ""

$measured = Measure-Coverage $projects[$Scope]
Write-Host ""
$floors = Read-Floors

if ($Mark) {
    $existing = if ($floors.ContainsKey($Scope)) { $floors[$Scope] } else { @{} }
    $lowered = @()
    $next = @{}

    foreach ($assembly in ($measured.Keys | Sort-Object)) {
        $now = $measured[$assembly].Percent

        if ($existing.ContainsKey($assembly) -and $now -lt $existing[$assembly]) {
            $lowered += "{0}: {1}% -> {2}%" -f $assembly, $existing[$assembly], $now
        }

        $next[$assembly] = $now
    }

    if ($lowered.Count -gt 0 -and -not $Lower) {
        Write-Host "REFUSING TO WRITE. These would go down:" -ForegroundColor Red
        foreach ($line in $lowered) { Write-Host ("  {0}" -f $line) -ForegroundColor Red }
        Write-Host ""
        Write-Host "ADR-10: a floor is never lowered to turn a red build green. Lowering one is" -ForegroundColor Red
        Write-Host "the owner's decision, and -Lower is how it is said out loud." -ForegroundColor Red
        exit 1
    }

    $floors[$Scope] = $next
    $floors | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath $floorFile -Encoding UTF8

    Write-Host ("floors written       {0} for scope '{1}'" -f $next.Count, $Scope)
    foreach ($assembly in ($next.Keys | Sort-Object)) { Write-Host ("  {0,-10} {1}%" -f $assembly, $next[$assembly]) }
    exit 0
}

if (-not $floors.ContainsKey($Scope)) {
    Write-Host "No floor for this scope yet." -ForegroundColor Yellow
    foreach ($assembly in ($measured.Keys | Sort-Object)) {
        Write-Host ("  {0,-10} {1,5} points {2,6}%" -f $assembly, $measured[$assembly].Points, $measured[$assembly].Percent)
    }
    Write-Host ""
    Write-Host ("  pwsh -File tests\coverage-gate.ps1 -Scope {0} -Mark" -f $Scope)
    exit 2
}

$floor = $floors[$Scope]
$percents = @{}
foreach ($assembly in $measured.Keys) { $percents[$assembly] = $measured[$assembly].Percent }
$verdicts = @(Compare-Floors $floor $percents)

foreach ($one in $verdicts) {
    $now = $measured[$one.Assembly]
    $line = switch ($one.Verdict) {
        'GONE' { "  GONE       {0} - the floor names it and the measurement does not" -f $one.Assembly }
        'NEW' { "  NEW        {0} at {1}% - it has no floor yet, and without one its tests could go away unseen" -f $one.Assembly, $now.Percent }
        default {
            "  {0,-6} {1,-11} {2,5} points  {3,6}%  floor {4}%" -f $one.Verdict, $one.Assembly, $now.Points, $now.Percent, $floor[$one.Assembly]
        }
    }

    Write-Host $line -ForegroundColor $(if ($one.Verdict -eq 'ok') { 'Green' } else { 'Red' })
}

$below = @($verdicts | Where-Object Verdict -in 'BELOW', 'GONE').Count
$new = @($verdicts | Where-Object Verdict -eq 'NEW').Count

Write-Host ""

if ($below -gt 0) {
    Write-Host ("below the floor      {0}" -f $below) -ForegroundColor Red
    Write-Host ""
    Write-Host "A floor only ever goes up. If the drop is deliberate, say so with -Mark -Lower," -ForegroundColor Red
    Write-Host "which is the owner's decision rather than a repair." -ForegroundColor Red
    exit 1
}

if ($new -gt 0) {
    Write-Host ("without a floor      {0}" -f $new) -ForegroundColor Red
    Write-Host ""
    Write-Host "Write it into tests\coverage-floor.json: what CI measured, less half a point." -ForegroundColor Red
    exit 1
}

Write-Host "below the floor      0" -ForegroundColor Green
Write-Host ""
Write-Host "Coverage says what was EXECUTED, never what was CHECKED - a test with no assertions"
Write-Host "covers everything it touches. That question belongs to the mutation registry."
exit 0
