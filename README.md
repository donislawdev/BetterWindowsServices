# Better Windows Services - a services.msc replacement with search, dry runs, and a diff of what changed since yesterday + MCP
<p align="center">
  <b>Follow me:</b>
  &nbsp
  <a href="https://discord.gg/bDTu8HX"><img src="https://cdn.simpleicons.org/discord/5865F2" alt="Discord" height="26" align="absmiddle"></a>
  &nbsp
  <a href="https://facebook.com/donislawdev"><img src="https://cdn.simpleicons.org/facebook/0866FF" alt="Facebook" height="26" align="absmiddle"></a>
  &nbsp
  <a href="https://x.com/donislawdev"><picture><source media="(prefers-color-scheme: dark)" srcset="https://cdn.simpleicons.org/x/FFFFFF"><img src="https://cdn.simpleicons.org/x/000000" alt="X (Twitter)" height="26" align="absmiddle"></picture></a>
  &nbsp
  <a href="https://bsky.app/profile/donislawdev.bsky.social"><img src="https://cdn.simpleicons.org/bluesky/0285FF" alt="Bluesky" height="26" align="absmiddle"></a>
  &nbsp
 <a href="https://store.steampowered.com/developer/DonislawDev"><picture><source media="(prefers-color-scheme: dark)" srcset="https://cdn.simpleicons.org/steam/FFFFFF"><img src="https://cdn.simpleicons.org/steam/000000" alt="Steam" height="26" align="absmiddle"></picture></a>
</p>

[![CI](https://github.com/donislawdev/BetterWindowsServices/actions/workflows/build.yml/badge.svg)](https://github.com/donislawdev/BetterWindowsServices/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/donislawdev/BetterWindowsServices?sort=semver)](https://github.com/donislawdev/BetterWindowsServices/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/donislawdev/BetterWindowsServices/total)](https://github.com/donislawdev/BetterWindowsServices/releases)
[![License: GPLv3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D6)
[![Website](https://img.shields.io/badge/website-betterwindowsservices.donislawdev.com-e4573f)](https://betterwindowsservices.donislawdev.com/)

**Better Windows Services** is `services.msc` rebuilt for people who administer Windows machines -
a window and a command line over one engine. Ask the machine a question instead of scrolling eight
hundred rows. See what a change will do **before you press anything**. And the part `services.msc`
never had: **freeze every service into a file, and a week later ask what changed.**

⭐ **If it found the service that was not supposed to be running, leave a star.** That is how the
next administrator finds out it exists.

**What it can do**

- **Preview every change** - [the plan](#nothing-happens-without-a-plan) names each step and every
  service that goes down with it. What you see is what runs, and the report ends with the commands
  that put things back.
- **Search by any field** - `start:auto !status:running` is what starts automatically and is not
  running. [Fields are suggested](#ask-the-machine-a-question---the-query-language) as you type, and a
  search can be saved under a name.
- **See the state of the machine first** - the window opens on numbers: what runs, what should and
  does not, what points at a file that is gone.
- **Snapshots** - save every service and driver to a file, and a week later
  [see what changed](#what-changed-since-yesterday---snapshots-and-drift).
- **Who changed it** - startup types and installed services, with the account and the time,
  [from the System log](#and-who-changed-it).
- **Change what `services.msc` changes** - start, stop, restart, pause, startup type, recovery and
  account.
- **Many services at once** - pick the rows, and start, stop or restart them with one plan.
- **Stop a service that will not stop** - it is asked first, and its process is ended only if that fails.
- **See what `services.msc` hides** - drivers, who signed the file, triggers, privileges, the
  security descriptor, the process and its memory.
- **Quick fixes** - [ready-made answers](#tools---ready-made-answers-to-common-problems) to a stuck
  printer queue, missing sound, a search that finds nothing and three more.
- **Is everything as it should be?** - one answer, yes or no, and the name of every service that is not.
- **Memory integrity** - which drivers Windows would block, before you turn it on.
- **AI assistants** - Claude, ChatGPT, VS Code and others can look at the services
  [through MCP](#ai-assistants-look-you-decide) and ask for a change. Off until you allow it, and you
  press the button.
- **Command line** - [`bws`](#commands) does the same work with `--dry-run`, `--json` and exit codes for
  scripts and monitoring.
- **Tags and notes** - your own words on a service, found again with `tag:prod`.
- **CSV export** - the list, a comparison, the change history and the driver check.
- **It says what it could not read** - never an empty field that looks like an answer.
- **One signed file** - unzip and run, no .NET to install, or use the installer. Looking needs no
  administrator rights. The window speaks English and Polish.
- **Offline** - no telemetry, no update check, no sign-in. Free and open source, GPL-3.0.

Step by step on the website: [a printer queue that is stuck](https://betterwindowsservices.donislawdev.com/printer-queue-stuck/),
[audio services that do not respond](https://betterwindowsservices.donislawdev.com/audio-services-not-responding/),
[Windows Search that does not work](https://betterwindowsservices.donislawdev.com/windows-search-not-working/),
[a service that should restart after it fails](https://betterwindowsservices.donislawdev.com/windows-service-recovery-options/),
[who changed a service](https://betterwindowsservices.donislawdev.com/who-changed-a-windows-service/) and
[drivers without a signature](https://betterwindowsservices.donislawdev.com/find-unsigned-drivers/).

![A real session in the Better Windows Services window: four entries picked and, from the row menu, the plan for starting them shown before anything runs, a force restart of the Local Session Manager whose plan warns that the machine does not work without it and asks for its name to be typed before the button works, the questions to start from under the empty search box, and the Print Spooler found by typing part of its name and started from its row menu.](site/assets/bws-in-action.gif)

*A real session, on a Windows installed in Polish - the display names come from Windows, so they
are in its language. Every plan is shown before anything happens, and the command line in it asks
for exactly the same thing.*

![Clicking the Star button at the top of the Better Windows Services repository page: the counter goes from Star 0 to Starred 1.](.github/star-the-repo.gif)

---

## Download and run

Grab the latest build from the
**[Releases page](https://github.com/donislawdev/BetterWindowsServices/releases/latest)**:

| File | What it is |
|---|---|
| `BetterWindowsServices-win-x64.msi` | The window and the command line, installed for every account on the machine |
| `BetterWindowsServices-win-x64.zip` | The window, one self-contained executable - no .NET to install |
| `bws-cli-win-x64.zip` | The command line, one self-contained executable, for scripts and CI |

Windows 10 1809 or Windows Server 2019 and later, 64-bit. Each archive unzips to a folder holding
the executable, the licence and the notices for the borrowed code - run
`BetterWindowsServices.exe`, or `bws.exe` from a terminal. The archives need no installer, write
nothing to the registry, and need no administrator rights to look. Changing anything needs an
elevated session, and both halves say so instead of failing quietly - the window offers *Restart as
admin*, and with *Ask for administrator rights when the window opens* ticked under *Settings* it asks
Windows for them every time it opens.

The `.msi` is the other way in, and it installs exactly what the two archives hold. It puts both
programs into `Program Files\Better Windows Services` for every account on the machine, a Start menu
entry for the window, and that folder on the machine's PATH, so `bws` answers in a new terminal and
in a scheduled task. Installing needs administrator rights, and it can run silently -
`msiexec /i BetterWindowsServices-win-x64.msi /qn`. Besides the programs it adds the Start menu
entry, the PATH entry, an entry in Settings, Apps, and the key
`HKLM\SOFTWARE\DonislawDev\Better Windows Services`. Uninstalling removes all of that. It leaves the
window's own file in `%APPDATA%\BetterWindowsServices` alone, and the folder
`ProgramData\BetterWindowsServices` on the Windows drive, where the window unpacks its native
libraries when it runs as administrator - delete that one by hand if you want it gone. A newer
version installs over an older one, and an older one is refused. The installer closes nothing that
is running, so **close the window and any `bws` that is running before you upgrade**. The new version
is in place at once, but each program reads parts of itself from its own file as it needs them, and
a copy left running can stop with an error the next time it reaches for one.

The executables carry an Authenticode signature with a timestamp, so Windows names the publisher
rather than an unknown one. SmartScreen can still warn on a brand new build until enough people
have run it - that reputation is earned over downloads and is not something a signature buys
outright.

### Check what you downloaded

Every release publishes, beside each archive and beside the installer: a bill of materials naming
everything inside it that somebody else wrote, a signed attestation of that document, and one file
of SHA-256 sums.
Run these in the folder you downloaded into. The first three need nothing at all. The last three
need the [GitHub CLI](https://cli.github.com/), and because the `.sigstore.json` beside each file is
passed to `--bundle`, they check it against what GitHub signed rather than by asking GitHub.

The first three match a whole line - the digest **and** the file name it is written against - rather
than looking for the digest anywhere in the file. A sums file that lists your digest under somebody
else's name would otherwise pass.

<!-- verify-commands -->
```powershell
if (-not ((Get-Content SHA256SUMS) -match ('^' + (Get-FileHash BetterWindowsServices-win-x64.zip -Algorithm SHA256).Hash.ToLower() + '\s+\*?BetterWindowsServices-win-x64\.zip$'))) { throw 'BetterWindowsServices-win-x64.zip does not match SHA256SUMS' }
if (-not ((Get-Content SHA256SUMS) -match ('^' + (Get-FileHash bws-cli-win-x64.zip -Algorithm SHA256).Hash.ToLower() + '\s+\*?bws-cli-win-x64\.zip$'))) { throw 'bws-cli-win-x64.zip does not match SHA256SUMS' }
if (-not ((Get-Content SHA256SUMS) -match ('^' + (Get-FileHash BetterWindowsServices-win-x64.msi -Algorithm SHA256).Hash.ToLower() + '\s+\*?BetterWindowsServices-win-x64\.msi$'))) { throw 'BetterWindowsServices-win-x64.msi does not match SHA256SUMS' }
gh attestation verify BetterWindowsServices-win-x64.zip --repo donislawdev/BetterWindowsServices --predicate-type https://spdx.dev/Document/v2.3 --bundle BetterWindowsServices-win-x64.zip.sigstore.json
gh attestation verify bws-cli-win-x64.zip --repo donislawdev/BetterWindowsServices --predicate-type https://spdx.dev/Document/v2.3 --bundle bws-cli-win-x64.zip.sigstore.json
gh attestation verify BetterWindowsServices-win-x64.msi --repo donislawdev/BetterWindowsServices --predicate-type https://spdx.dev/Document/v2.3 --bundle BetterWindowsServices-win-x64.msi.sigstore.json
```
<!-- /verify-commands -->

**`--predicate-type` is not optional and leaving it out looks like a broken release.** The tools
ask for build provenance by default, and a signed archive deliberately has none: a person signed
those bytes on their own machine with a card in a reader, and an attestation saying a workflow
produced them would be a lie. What is attested is what is inside the archive. Without the flag one
spelling answers "no attestation found" and another returns 404.

These six commands are not decoration: a workflow runs them, out of this file and unchanged, every
time a release is published. If the command you are about to type has stopped working, that
workflow is what turns red.

`bws license --components` answers the same question from inside the program, with no internet and
nothing to download - what it carries, which version, under which licence.

> **Early release.** Both halves do everything on this page, and an automated suite runs on every
> commit. What is not there yet is under [Honest limits](#honest-limits) - most of it is the second
> half of the audit story: a stock Windows baseline and restoring from a snapshot.

**One promise to hold it to:** nothing changes without showing the plan first, and the preview is
what runs. A preview that differs from what then happened is the worst bug this tool can have -
report it.

---

## Two minutes with it

**In the window:** start `BetterWindowsServices.exe`. It opens on a few numbers about this
machine - what is running, what should have started and did not, what points at a file that is
gone. Click one and its question lands in the search box as a query you can edit. Right-click a
row, choose *Stop...*, and the plan appears: the steps, what comes down with them,
a warning if one of them is something the machine needs, and the `bws` line that asks for the same
thing. The button under it is named after what it will do - *Stop Winmgmt* - and runs exactly that
plan, and afterwards the panel says what did not work and how to get back.

![The opening screen of Better Windows Services: three cards of numbers about this machine - services running, services set to start automatically that did not come up, and services set to start automatically whose file is gone - with smaller counts under two of them, and a Show the list button.](site/assets/window-overview.png)

![The list of services with five rows picked, and over it the plan for starting them: five steps in order, a note that two of the five are already in that state so nothing would change for them, a bws start line for each entry with a Copy button and a Copy all button, a box for how many seconds to wait for each step, and a Start 5 entries button.](site/assets/window-plan.png)

**From the command line:**

```
bws list --query "start:auto !status:running"     what should be up and is not
bws list --query "file:missing"                   services whose binary is gone
bws list --query "signed:no peruser:no"           unsigned, without the per-session copies
bws show Spooler                                  everything known about one entry
bws check Spooler --expect status:running         0 if it is running, 6 if not
bws stop Winmgmt --dry-run --dependents           what stopping it would take down
bws kill Spooler --dry-run                        what ending its process would take with it
bws start-type Spooler manual --dry-run           what taking it off automatic would do
bws snapshot create before.json                   freeze the machine before a change
bws snapshot diff before.json --live --exit-code  what has changed since, 5 if the setup has
bws history Spooler                               who changed its start type, and when
bws tag Spooler prod "do not touch"               words to find it by, kept on this computer
bws tool fix printer --dry-run                    what the quick fix for a stuck printer would do
bws tool memory-integrity                         which drivers Memory integrity would block
```

A preview is the plan, printed:

```
$ bws stop Winmgmt --dry-run --dependents
Plan: stop Winmgmt  (2 steps)
  1. stop  vmms      (would break otherwise)
  2. stop  Winmgmt   (asked for)

Warnings:
  - Stopping Winmgmt also stops one other entry: vmms
  - Winmgmt starts automatically, so it will be back after the next restart.
```

Run it without `--dry-run` and those are the steps, in that order, with the same reasons beside
them. Every command that reads or changes a service takes `--json` as well, and every ending has an
exit code your script can branch on - the full list is in the [reference](#reference) below.

<details>
<summary><strong>Table of contents</strong></summary>

- [Why this exists](#why-this-exists)
- [What changed since yesterday - snapshots and drift](#what-changed-since-yesterday---snapshots-and-drift)
- [Tools - ready-made answers to common problems](#tools---ready-made-answers-to-common-problems)
- [Nothing happens without a plan](#nothing-happens-without-a-plan)
- [Ask the machine a question - the query language](#ask-the-machine-a-question---the-query-language)
- [AI assistants look, you decide](#ai-assistants-look-you-decide)
- [Honest limits](#honest-limits)
- [Antivirus and EDR](#antivirus-and-edr)
- [Requirements](#requirements)
- [Building from source](#building-from-source)
- [Reference](#reference)
- [Questions](#questions)
- [Where this is](#where-this-is)
- [Contributing](#contributing)
- [Licence](#licence)

</details>

---

## Why this exists

`services.msc` is a snap-in that has barely changed since Windows 2000, and administrators spend
hours a week in it hitting the same walls:

- **No search.** The only navigation is jumping to the first letter of a display name.
- **No filtering.** There is no way to ask *show me what is set to start automatically and is not
  running*.
- **One row at a time.** Restarting twelve services is twelve right-clicks and twelve waits.
- **"Stopping..." forever**, with no way out except Task Manager and guessing the process.
- **No history.** Nobody knows who set that start type to Disabled, or when.
- **Hidden data.** The process, the triggers, the privileges, the security descriptor, who signed
  the binary - all of it needs `sc.exe` from memory, or the registry.
- **No command line parity.** `sc.exe` has a syntax from the nineties (`sc config X start= auto`,
  and the space after the equals sign is mandatory), and the `Get-Service` that comes with Windows,
  in Windows PowerShell 5.1, does not show the account a service runs as, let alone its
  description. PowerShell 7 shows both, and it is installed separately.

The other tools each fix part of it. Process Hacker and System Informer show a rich list and can
force a kill, and have no audit and no command line. `sc.exe` and `PsService` can do everything and
tell you nothing. PowerShell's `*-Service` cmdlets are scriptable and shallow. Nobody combines a
searchable list, a preview before every change, and a record of what changed over time - and the
record is the reason to keep this on a machine after the first afternoon.

---

## What changed since yesterday - snapshots and drift

**This is the part `services.msc` has never done.**

A snapshot is the whole machine at one moment: every service and driver, with its start type,
account, launch path and arguments, the hash and the signer of the file it runs, its dependencies
and what depends on it, its triggers, its required privileges, its SID type and its security
descriptor, plus the name of the machine and of the account that took it, and whether that account
was an administrator. It is JSON with one field per line, so it goes into a repository and
`git diff` reads it.

```
bws snapshot create before.json --note "before the patch"
```

Then change something, wait a week, or apply the patch. Ask what is different:

```
$ bws snapshot diff before.json --live --exit-code
Settings changed (1):
  Spooler  Print Spooler
    startType: Automatic -> Manual
      last recorded 2026-12-22 10:13:13 by HOST\admin: auto start -> demand start

Running or stopped (1):
  Stopped -> Running (1): wlidsvc

Added 0, removed 0. Entries with settings changed: 1, with only the program replaced: 0, with a different running state: 1.
```

Two things about that output are the point. **Settings, replaced programs and running state are
reported apart**, because two snapshots taken a day apart differ in what happens to be running, a
Windows update replaces hundreds of files at once, and almost none of it is drift - the start type
that changed is the line to read. `--full` prints every field of every entry instead. And **what
could not be compared is listed, not hidden**: a field one of the two snapshots never read,
because that session had no rights to it, comes out as *not compared* under its entry, and the
summary counts those entries, so a diff that says *nothing changed* means nothing changed in what
both sides could see.

`--exit-code` ends with `5` when the configuration differs - an entry added or removed, or one set
up differently - so a scheduled task can take a snapshot at deployment and page somebody the first
night the machine drifts. A service that only stopped or started by itself is reported and does
not count, and neither do the per-user copies Windows makes for each signed-in session: those are
left out of the comparison and counted in a line of their own. An entry Windows hid from one of the
two snapshots, which happens without administrator rights, is listed and does not count either.
Compare two files instead of a file and the machine to answer *what did the Tuesday patch do*, or
*why does staging differ from production* - take one on each and diff them anywhere.

A snapshot describes the whole machine, down to every launch path and security descriptor, so file
it accordingly. It is written with whatever permissions its directory already has, and the tool
narrows nothing.

In the window, *Audit* does the same. *Take snapshot...* writes the same file, with a note if you
type one, and *Compare with this machine...* or *Compare two snapshots...* shows what changed in
place of the list, one row per field, with everything that makes the comparison less than exact
said above the table. *Show* narrows it to the differences or to one field, and *Export...* writes
it to a CSV file.

### And who changed it

A snapshot says *what* changed. The System log says *who*, for two kinds of change, and
`bws history` reads them: a start type changed, and a service installed.

```
$ bws history Spooler
The System log reaches back to 2026-10-11 16:58:05, when HOST\admin cleared it.
Installations are not listed for one name, because Windows records them without the service name. bws history lists them all.
Start types and entry types are in the words Windows wrote at the time, in the language this machine had then.
WHEN                 BY          ENTRY    CHANGE
2026-10-15 10:26:57  HOST\admin  Spooler  start type demand start -> auto start
2026-10-15 10:26:57  HOST\admin  Spooler  start type auto start -> demand start
```

**The first line is the one to read first.** The log keeps only so much, and it can be cleared, so
the history reaches back exactly as far as it says and no further - a week with no changes in it
and a log that starts this morning look the same without that line. A start type change is tied
to its service by the service name Windows wrote into the event. An installation is not: Windows
records it under the display name only, so `bws history` with no name lists installations with the
display name in quotes, and the history of one service leaves them out rather than guess. Who did
it is the account Windows recorded, named where this machine can name it on its own and shown as
its SID otherwise - naming an account of a domain would mean asking a domain controller, and this
tool does not go on the network. Start types come in the words Windows used, in the language of
the machine.

In the window, *Audit* and then *Change history* shows the same history in place of the list.
Changes that are identical apart from their time share one line, which says how many times and
since when - Windows switching a service back and forth by itself is two lines rather than over a
hundred, and nothing is left out. *Show* above the table puts each change on a line of its own,
or narrows it to what SYSTEM did not do, to installations, or to startup type changes, and says how
much of the history is on screen. The search box beside it keeps the lines with every word you type
in them - a date such as 2026-10-16 keeps that day - and *Export...* writes what is on screen to a
CSV file, the sentences above the table first and each account's SID beside its name. The table
opens newest first, and a click on a heading sorts by that column. The panel about one entry ends
with that entry's history.

---

## Tools - ready-made answers to common problems

A *Tools* tab beside the three lists, and `bws tool` in a terminal - the same tools in both.

**Quick fixes** restart one Windows service together with what depends on it, for a problem you can
name. Each one was chosen because Microsoft's own troubleshooting pages suggest it.

```
$ bws tool fix
  printer     Spooler                The printer does not print, or jobs are stuck in the queue
  sound       AudioEndpointBuilder   No sound, and Windows says the audio services are not responding
  indexing    WSearch                Search does not find files, because indexing is paused
  search      FontCache              The search box does not respond
  downloads   BITS                   Downloads in the background stand still
  smartcard   SCardSvr               Windows does not see your smart card
```

A fix is not a new kind of operation. `bws tool fix printer` is exactly `bws restart Spooler
--dependents` - the same plan, the same output, the same exit codes - and in the window a card opens
the same plan sheet the Restart button does, saying which fix it came from. Nothing changes until the
button at its foot is pressed, and `--dry-run` shows the plan from a terminal. A restart helps when a
service got stuck. It does not repair a driver or a setting, and the cards say so.

**Which drivers would Memory integrity block?** Memory integrity is a setting in Windows Security,
under *Device security*, *Core isolation details*. With it on, Windows refuses to load a driver that
breaks its rules, and the device behind that driver may stop working. The tool reads the file of
every installed driver, the ones no service runs included, and names the ones that break a rule. It
changes nothing.

```
$ bws tool memory-integrity
Memory integrity is off.
Driver files checked: 398. With Memory integrity on, Windows blocks 1 of them.

Blocked when Memory integrity is on:
  E1G60 (Intel(R) PRO/1000 NDIS 6 Adapter Driver)
    C:\WINDOWS\System32\drivers\E1G6032E.sys
    Trusted, Microsoft Windows, version 8.4.13.0 built by: WinDDK
    The parts of the file are not aligned to memory pages, so Windows cannot protect them separately.
```

In the window the same answer is a table with a search, a filter and an export, and *Show in the
list* leads from a driver to its entry. It also shows what Windows has already written about a
driver in its Code Integrity log. **No problem found is not a promise:** three problems show in a
driver's file, and those are the ones the tool looks for. It cannot see what a driver does while it
runs, or the list of known bad drivers Windows keeps. In a script, `--exit-code` ends with 7 when
something was found or could not be checked.

---

## Nothing happens without a plan

Every operation that writes builds a plan first, and the same plan serves five purposes: the
preview, the cascade of dependent services, the refusal before you press anything, the command
line that asks for the same thing, and the way back afterwards.

- **The preview is the execution.** `--dry-run` prints the steps in order, each with its reason -
  *asked for*, or *would break otherwise*. Without `--dry-run` those same steps run in that same
  order. There is no second code path for the real thing.
- **What comes down with it is in the plan.** The services that would break are steps of their own
  when you ask for them - `--dependents` on the command line, and in the window a button under the
  plan's sentence naming them - and a plan that would take down something the machine needs says so
  in its warnings.
- **A refusal comes before the button.** A driver, a service the manager will not accept a stop for,
  a process the system protects - refused when the plan is built, with the reason, not after a wait.
  The window greys the button and says why beside it.
- **Force stop is two steps, and the second is conditional.** `bws kill` asks the service to stop and
  ends its process only if that does not work. The preview names the process and every other service
  living in it, because ending a process takes all of them - and those are asked to stop only when the
  service itself did not, so a polite stop that works leaves them running. `--restart` brings them
  back, `--force` skips the polite step - and the preview shows one step instead of two, so the
  difference is visible before anything happens.
- **Force stop never pulls a process out from under a running service.** While services that depend
  on it, or on anything sharing its process, are running outside the plan, `bws kill` refuses and
  names them. `--dependents` stops the first kind as part of the plan, and a dependant that will not
  stop holds the process ending back. `--force` does not go with `--dependents`, because skipping the
  polite step would skip theirs too.
- **Force stop says what Windows does once the process is gone.** A process Windows marks critical,
  or a service whose recovery actions restart the computer, is refused - ending it takes the whole
  machine down. A service Windows starts again by itself, or one whose recovery runs a program, is
  named in the preview, because the stop may not last. Just before the process is ended the tool
  looks at it once more, and ends nothing if a service moved into it or started depending on it
  since the preview.
- **Afterwards, the way back.** A report ends with what did not work and the commands that put things
  back - and the window offers *Copy all* over them.
- **A start type change moves nothing on its own.** It changes what happens at the next boot, leaves
  the service as it was, and the report says so. The one exception is a stop you ask for in the same
  plan - `--stop` beside `disabled`, or *Also stop it* in the window.

The window and the command line are two clients of one engine. The plan the window shows is the
plan `bws` would print, and the window prints the `bws` line beside it so you can take it to a
script.

---

## Ask the machine a question - the query language

One language, in the search box and in `bws list --query`. A bare word searches the name, the
display name, the account and the launch path. A field narrows it:

| Field | Asks about | Values |
|---|---|---|
| `status` | running state | `running`, `stopped`, `paused`, `pending` |
| `start` | start type | `automatic` (`auto`), `delayed`, `manual`, `disabled`, `boot`, `system` |
| `type` | kind of entry | `driver`, `ownProcess`, `sharedProcess` |
| `account` | the account it runs as, as the manager spells it | text, e.g. `localsystem` |
| `file` | whether the file it runs is on disk | `present`, `missing` |
| `signed` | what Windows thinks of the file's signature, without checking revocation | `yes`, `no`, `trusted`, `notSigned`, `expired`, `revoked`, `tampered` |
| `publisher` | who signed the file - proven only by a `trusted` signature | text |
| `mismatch` | configuration and state that disagree | `stopped` (should run, does not), `running` (disabled, runs anyway) |
| `trigger` | starts on a condition | `network`, `device`, `ip`, `domain`, `firewall`, `policy`, and the actions `start`, `stop` |
| `recovery` | what Windows does when it fails | `restart`, `program`, `reboot`, `unknown` - and `recovery:none` finds the ones with nothing set |
| `peruser` | per-user service family | `yes`, `no`, `template`, `instance` |
| `requiredby` | what breaks if this stops | a service name |
| `dependson` | what this needs | a service name |
| `privilege` | a privilege the entry asks for | e.g. `SeDebugPrivilege` |
| `sidtype`, `sddl`, `pid`, `memory`, `path`, `name`, `display`, `description` | the rest | every field and value is on the [query language page](https://betterwindowsservices.donislawdev.com/query-language/), and a mistyped field name makes `bws` list them all |

Text fields match *contains* by default, `name:=spooler` is exact, `name:spool*` takes wildcards,
and `name:/^Sql.*/` is a regular expression. `!` negates a term, where many
search boxes use a minus (`-status:running` is refused). A comma is *or* inside a field, and
quotes protect anything with spaces or colons: `account:"NT SERVICE\McmSvc"`. The same field
written twice means either, the way two ticked filters do - except two bounds on a number, which
narrow: `pid:>1000 pid:<2000`. Every field accepts `none`, `any` and `?` - the last one finds the
entries where the tool could not read that field, or has not read it, which is a question
`services.msc` cannot even ask.

A publisher is only proven by a trusted signature. Beside any other verdict the name is what the
certificate claims - a Microsoft file changed after it was signed still carries a Microsoft
certificate - so the window and `bws` show it as *(not verified)*, and `publisher:` counts such an
entry as unsure rather than matching it or leaving it out: `!publisher:microsoft` keeps the changed
file and says so.

A mistyped value is an error with the nearest valid value suggested, never an empty result that
looks like an answer. And a query that would narrow nothing is refused on the command line, so a
script does not silently operate on the whole machine because of a typo.

**Ask whether they are all as they should be.** *Audit* and then *Check this list...* checks every
entry the list shows against what you say it should be, `status:running` for example, and answers yes
or no with the ones that did not pass. An entry that could not be read does not count as passed. Under
the answer stands the same question as a `bws check` command for a script.

**Keep a question you ask often.** The bookmark at the end of the search box, or Ctrl+S, saves the
search in the box under a name. Saved searches stand first in the list under the empty box, Delete
removes one, and `bws list --saved NAME` or `bws check --saved NAME` asks the same question from a
script. They are kept in your profile, so they belong to your account: a script running as another
account, SYSTEM for example, does not see them.

---

## AI assistants look, you decide

Apps with an AI assistant, such as Claude Desktop, VS Code or ChatGPT, can use this program through MCP,
the protocol those apps share. You can then ask in your own words - *which services should be running and
are not*, *what changed since Monday's snapshot*, *what would stop together with SQL Server* - and the
assistant looks at this computer instead of guessing.

**It is off until you turn it on.** You choose how far an assistant may go, in the window under
*Settings*, *AI assistants*, or in a terminal:

| In the window | In a terminal | What an assistant may do |
|---|---|---|
| *They may do nothing* | `bws mcp deny` | Nothing. This is how it starts |
| *They may look* | `bws mcp allow read` | Read the services, drivers, snapshots and change history of this computer, and work out what a change would do |
| *They may look and ask for changes* | `bws mcp allow change` | Also save a snapshot, and ask you for a change |
| *They may look and ask for any change, risky ones too* | `bws mcp allow risky` | Also ask for a risky one: ending a process, another account, a program that runs after a failure, stopping something that protects this computer |

**Asking is all it can do.** When an assistant asks for a change, the window opens with the plan. It says
that an AI assistant asked, what is risky about it, and every step. Nothing happens until you press the
button, and closing the plan changes nothing. A password is never part of what an assistant sends - when a
change needs one, you type it in the window yourself.

A snapshot an assistant saves goes into the folder *Better Windows Services* in your *Documents*, and those are
the only snapshots it can read. If your Documents are kept on another computer, as some companies do, it can do
neither, because this program does not go there for an assistant.

`bws mcp config` lists the apps, and `bws mcp config claude-desktop` prints what to add to that one. The
window shows the same with a button that copies it.

Three things to know before you turn it on:

- **What an assistant reads goes to the company behind it.** `bws` itself still connects to nothing - it
  answers the app that started it, on this computer - but the app sends the answers on. The path of your
  own folder is shortened to `~` and the name of this computer is left out of account names. Everything
  else is as `bws list` prints it.
- **This is a limit on what an assistant can do through this program, and nothing more.** An app you let run
  commands in a terminal, or use your mouse, can do what you can do, with this program or without it.
- **Names and descriptions of services are written by whoever made them**, and one could be written to talk
  an assistant into something. That is why the plan comes to you, and why it is worth reading.

---

## Honest limits

A tool that quietly fails to cover something is worse than one that says what it cannot do.

**Not built yet - the second half of the audit story:**

- **No stock Windows baseline.** The opening screen has a place for *how many of these are not
  from a clean install* and says it is not counted yet rather than showing a number it cannot
  stand behind.
- **A thin change history.** `bws history` and the window's *Change history* read who changed a
  start type and who installed a service out of the System log, as far back as that log reaches.
  Windows writes nothing there about a changed account, launch path or recovery list, or about who
  stopped a service, so none of that is in it - a snapshot and a diff answer *what* changed for
  those.
- **No restore from a snapshot.** A diff tells you what drifted, and putting it back is by hand or
  by script from the commands the diff shows you.
- **No creating, deleting or repointing a service.** The launch path is read and reported, and it
  is not edited.

**By design:**

- **Local machine only.** Remote management is not in this version. To compare two machines, take a
  snapshot on each and diff the two files.
- **Windows only, 64-bit only**, Windows 10 1809 or Windows Server 2019 and later.
- **Operations on drivers are refused rather than attempted**, because stopping a kernel driver is
  often not reversible without a restart.
- **The tool does not raise its own privileges without asking you.** When the manager refuses, it
  says so and ends with exit code 3. The window offers to restart itself as administrator, and it
  asks for the rights when it opens only if you tick that box under *Settings* - Windows then shows
  its usual prompt, and *No* opens the window without them. The command line never asks.
- **The window is dark, and it stays dark whatever Windows is set to** - including a high contrast
  theme. Checked rather than assumed: it keeps its own colours and stays readable, and it does not
  follow that setting.
- **Certificate revocation is not checked.** That would mean asking the issuer of every certificate
  over the internet. So *Trusted* means the chain was valid on this machine, not that nobody revoked
  the certificate since.
- **The window unpacks part of the Windows user interface framework before it starts.** As one
  file it carries a few native libraries that Windows can only load from disk. Without
  administrator rights it writes them, on the first start of each version, to a `.net` folder under
  the account's temporary folder and loads them from there. With administrator rights it uses
  `ProgramData\BetterWindowsServices` on the Windows drive instead - a folder it creates so that
  only administrators can change it, and checks at every start. If that folder cannot be created,
  or others can change it, the window does not start and says which folder and what to do. Moving
  there means an elevated window starts itself a second time, which takes a fraction of a second,
  and each version leaves its libraries there (about 8 MB) until somebody deletes the folder. The
  command line carries no such libraries and unpacks nothing.
- **An elevated session names the .NET settings it inherits rather than refusing them.** A
  profiler, a trace or dump switch, or a diagnostic port set in the environment cannot be switched
  off from inside a .NET program, so with administrator rights both halves list any they find.
  Startup hooks are switched off outright.
- **An elevated window saves its settings into your profile, like any other window.** That is the
  column layout, your recent and saved searches, the language chosen under *Settings* and whether the
  window asks for administrator rights when it opens. The
  account itself decides where that folder is, so a program already running in your account without administrator
  rights could point the save somewhere else, or edit the file. The save writes only those settings,
  and a window started as administrator opens only in a language built into the program, so the
  worst such a program can do is make the window write its settings over another file, open in
  another built-in language, or have Windows ask you for administrator rights for this program when
  the window opens - which that program could ask for on its own. It cannot make the window run
  anything. Keeping such a program out of
  the account is the real protection, which is also why Windows does not treat User Account Control
  as a security boundary.

**Things Windows does that this tool reports as they are:**

- For a service hosted inside `svchost`, the launch path names the host, so *the file is there*
  and *who signed it* both say less than they do for a service with a process of its own.
- Where a file carries both its own signature and an entry in a Windows catalogue and the two
  name different signers, the publisher shown is the one inside the file - the one that stays the
  same when the file is looked at on another machine, and it can differ from what PowerShell
  reports.
- Without administrator rights the manager lists fewer entries and refuses more of what it lists.
  Both halves say so at the top, and a snapshot records it, because comparing an elevated snapshot
  against one taken without rights would otherwise report entries as removed that nobody removed.

**Measured, so you know what to expect** - on one machine with 804 services, and your figures
will differ: `bws list` reads them in about a fifth of a second, and the command line over the
same machine uses about 19 MB.

---

## Antivirus and EDR

This tool does what an administrator does with services, and some of that is what security
software watches for: it stops and starts services, it can end the process behind one, and it reads
every service's security descriptor and required privileges. An EDR that flags a process ending
`svchost.exe` is doing its job, and a forced stop here can look exactly like that.

What it does **not** do, so you can check the claim: it injects nothing into any process, it packs
or obfuscates nothing, it installs nothing and leaves nothing running, and it opens no network
connection. It is open source under GPL-3.0 and you can build both executables yourself from this
repository.

If your policy needs an exclusion, exclude the two executables by file rather than a folder, and
prefer the command line on a server - it is the smaller of the two and does everything the window
does. The one thing worth treating with the same care as the tool itself is a snapshot file: it
describes the whole machine.

---

## Requirements

- Windows 10 version 1809 or later, or Windows Server 2019 or later, 64-bit.
- Nothing to install. Both executables carry their own .NET runtime.
- Administrator rights to change anything. Reading, searching, snapshots and diffs work without,
  with fewer entries visible and the tool saying so.

The window keeps one file of its own, the layout you left the list in and your last five searches,
under `%APPDATA%\BetterWindowsServices`. A window started as administrator keeps its layout there too -
*Honest limits* above says what that accepts. A snapshot goes where you tell `bws snapshot create`
to put it, and into the current directory when you do not.

---

## Building from source

.NET 10 SDK, version 10.0.405 or a later 10.0 release, on Windows. `global.json` keeps the build on the 10.0 line: the newest 10.0 SDK on the machine is used, and a .NET 11 or preview SDK is not.

```
git clone https://github.com/donislawdev/BetterWindowsServices
cd BetterWindowsServices
dotnet build BetterWindowsServices.slnx -c Release
dotnet test BetterWindowsServices.slnx -c Release
```

Some tests read the real service control manager of the machine they run on and compare what this
tool says against what `sc.exe` says. They are read-only. The single-file executables the
releases carry are the two publishes below, each one file with the runtime inside:

```
dotnet publish src/Bws.Cli/Bws.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
dotnet publish src/Bws.Gui/Bws.Gui.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

They land as `bws.exe` and `BetterWindowsServices.exe` under each project's
`bin/Release/.../win-x64/publish/`. The `.pdb` files beside them are debugging symbols, and nothing
needs them to run.

---

# Reference

The short version of `bws --help`, which is the authoritative one and is longer.

## Commands

```
bws list [--query TEXT | --saved NAME] [--signatures] [--memory] [--required-by] [--follow-network] [--json] [--timing]
bws show NAME [--full] [--follow-network] [--json] [--timing]
bws check NAME --expect TEXT [--follow-network] [--json] [--timing]
bws check --query TEXT --expect TEXT [--follow-network] [--json] [--timing]
bws check --saved NAME --expect TEXT [--follow-network] [--json] [--timing]
bws stop|restart NAME [--dry-run] [--dependents] [--timeout SECONDS] [--json] [--timing]
bws start NAME [--dry-run] [--timeout SECONDS] [--json] [--timing]
bws pause|resume NAME [--dry-run] [--timeout SECONDS] [--json] [--timing]
bws kill NAME [--force] [--restart] [--dry-run] [--dependents] [--timeout SECONDS] [--json] [--timing]
bws start-type NAME automatic|delayed|manual|disabled [--stop [--timeout SECONDS]] [--dry-run] [--json] [--timing]
bws recovery NAME [ACTION ...] [--reset PERIOD] [--program TEXT] [--message TEXT] [--on-error-stops yes|no] [--dry-run] [--json] [--timing]
bws account NAME ACCOUNT [--password-stdin] [--restart [--dependents]] [--remove-logon-right ACCOUNT] [--dry-run] [--timeout SECONDS] [--json] [--timing]
bws snapshot create [FILE] [--note TEXT] [--follow-network] [--force] [--json] [--timing]
bws snapshot diff EARLIER LATER [--full] [--exit-code] [--json] [--timing]
bws snapshot diff EARLIER --live [--full] [--exit-code] [--json] [--timing]
bws history [NAME] [--since TIME] [--full] [--json] [--timing]
bws tag NAME TAG ... [--remove]
bws note NAME TEXT
bws note NAME --remove
bws tool
bws tool fix
bws tool fix NAME [--dry-run] [--timeout SECONDS] [--json] [--timing]
bws tool memory-integrity [--exit-code] [--json] [--timing]
bws mcp
bws mcp allow read|change|risky
bws mcp deny
bws mcp status
bws mcp config [APP]
bws license [--components]
bws --help
bws --version
```

| Switch | What it does |
|---|---|
| `--query TEXT` | on `list`, narrow the listing with the query language. On `check`, pick the services to check, in place of a name |
| `--saved NAME` | on `list` and `check`, in place of `--query`: run the search saved in the window under that name, whatever its case. Saved searches belong to the account that saved them. A name that is not saved ends with code 2 and the closest saved name, or the list of saved names when none is close. A preferences file that cannot be read ends with code 1 |
| `--expect TEXT` | on `check`, what every service checked should be like, in the query language - `status:running`, `start:auto`, `signed:yes`. Every word needs a field: a bare word would search names instead |
| `--dry-run` | print the plan and change nothing. The plan is the same one an execution runs |
| `--dependents` | put the services that would break into the plan as steps of their own |
| `--timeout SECONDS` | how long one step may go without progress before it is given up on, sixty unless you say otherwise. A service that keeps reporting progress is watched for as long as it takes. Running out is the end of watching, not a failure, and the report says where the entry was left. On `start-type` only beside `--stop`, because nothing else there is waited for |
| `--signatures` | read who signed each binary and whether Windows trusts it. Several seconds over a whole machine, so it is off unless asked, and a query about signatures turns it on by itself |
| `--memory` | read what each running entry's process is using. Off by default because it is a measurement, not a setting |
| `--required-by` | read which entries break if one is stopped, asked of Windows directly. A call per entry, so off unless asked. `show` and `snapshot create` always read it |
| `--follow-network` | let the tool reach off this machine: a launch path on another machine's share, and a certificate this machine does not already hold. Off by default for safety: one unreachable share costs twenty-one seconds and the connection authenticates as you, and fetching a certificate is a connection to a third party |
| `--json` | the same document, machine readable, on standard output |
| `--timing` | how long each part of the read took, on standard error |
| `--force` | on `kill`, end the process straight away without asking politely. On `snapshot create`, replace a snapshot that is already there - a file that is not a snapshot is never replaced |
| `--restart` | on `kill`, bring the entry back once the process is gone, with everything that shared it. On `account`, restart a running entry in the same plan so it runs as the new account now - `--dependents` beside it takes along what depends on it |
| `--password-stdin` | on `account`, read the password of the account from the first line of standard input instead of asking for it. The password is never on the command line, where shell histories and process lists keep it |
| `--remove-logon-right ACCOUNT` | on `account`, take the right to log on as a service away from ACCOUNT once no service is set to run as it. The line that puts an account change back carries it when that change gave the right |
| `--remove` | on `tag`, take off the tags named after it instead of adding them. On `note`, take the whole note off |
| `--stop` | on `start-type`, and only beside `disabled`, stop the entry in the same plan once the setting is written. A startup type changes the next boot and nothing now, so without it a running entry set to disabled keeps running |
| `--reset PERIOD` | on `recovery`, after how long without a failure Windows counts from the first failure again: a whole number with s, m, h or d, 0, or `never`, which waits for the computer to restart. Without it the entry keeps the period it has |
| `--program TEXT` | on `recovery`, the program a `program:DELAY` action runs, word for word. `%1%` in it stands for the number of the failure, and it runs on the account the service runs as. `--program=` with nothing after the equals sign removes it. `--program ""` does too, except in Windows PowerShell 5.1, which drops an empty value in quotes before `bws` sees it |
| `--message TEXT` | on `recovery`, the message sent to the people signed in before a `reboot:DELAY` action restarts the computer. `--message=` with nothing after the equals sign removes it. `--message ""` does too, except in Windows PowerShell 5.1 |
| `--on-error-stops yes\|no` | on `recovery`, whether the actions also answer a service that stops with an error, not only one that crashes |
| `--exit-code` | on `snapshot diff`, end with 5 when the configuration differs. On `tool memory-integrity`, end with 7 when a driver would be blocked, when Windows has recorded a problem with one, or when something could not be checked |
| `--live` | on `snapshot diff`, compare the file against this machine as it is now rather than against a second file |
| `--note TEXT` | on `snapshot create`, what the snapshot was taken for, kept inside the file |
| `--full` | on `show`, print the fields that are genuinely empty as well. On `snapshot diff`, print every field of every entry instead of gathering entries that went from one version to another together. On `history`, print every change on a line of its own instead of one line for a change made again and again |
| `--since TIME` | on `history`, only the changes since then: a length of time such as `24h` or `7d`, or a date such as `2026-12-01`, which counts from midnight. It reaches back only as far as the System log does, and the first line says how far that is |
| `--components` | on `license`, turn the notice into every component inside this executable with its version, its licence and where it came from. It reads nothing - no service manager, no disk, no network - so it answers on a machine with no internet |

Data goes to standard output and everything else to standard error, so `bws list --json | jq`
works and a warning never lands in your JSON.

Every JSON document is plain ASCII: a letter outside it, a Polish one for instance, is written as a
six character escape that every JSON reader turns back into the letter. That keeps
`bws list --json > file.json` a valid UTF-8 file and `| ConvertFrom-Json` right whatever code page
the console is set to. In the text a person reads, a character that would move the terminal rather
than print - a tab, a line break, an escape sequence, a direction override - is shown as its code
point, `<U+001B>`, so a snapshot from another machine cannot rewrite your screen.

`--` ends the switches, so a service whose name begins with a dash can still be named:
`bws show -- -odd`. The command lines this tool hands you - in the window, and after a run to put
things back - are written for PowerShell. A name with a space goes in double quotes, which cmd reads
the same way, and a name PowerShell would expand inside them, `MSSQL$SQLEXPRESS` for one, goes in
single quotes. In a batch file with delayed expansion turned on, cmd eats the `!` of a query such as
`"start:auto !status:running"` without a word - write it `^!` there.

## Exit codes

| Code | Meaning |
|---|---|
| `0` | done, and everything arrived where it was going |
| `1` | the tool failed - it could not do what was asked for a reason that is about the tool, not about the plan |
| `2` | the command line was wrong. A mistyped command is offered the one you probably meant |
| `3` | the plan was good, it ran, and something in it did not get where it was going - the manager refused, or the session had no rights to it |
| `4` | somebody stopped the run by hand. Non-zero even when every step still arrived, so a wrapper does not treat an interrupted run as clean |
| `5` | a comparison ran and found differences. Only with `--exit-code`, because drift is what this tool is for finding, and finding it is not a failure |
| `6` | a check ran and the answer is no: a service is not as `--expect` says, its answer could not be read, or there was nothing to check - a name that is not there, or a query that picks nothing. Only from `bws check` |
| `7` | something was found: a driver Memory integrity would block, or one Windows has recorded a problem with. Or something could not be checked. Only from `bws tool memory-integrity` with `--exit-code` |

Ctrl+C has three levels, each saying what the next one costs: the first stops going forward and
still puts back what was taken, the second leaves things as they are and still prints the report,
the third ends the process.

Closing the console window counts as the first Ctrl+C. Windows gives a program five seconds after
that, and in them this one stops going forward and puts back what it took down - a request already
handed to Windows is carried out either way. Signing out and shutting down end the program without
any warning it could act on, and a dropped remote session may too, so run a long plan where the
session will last.

## The window

`BetterWindowsServices.exe` takes one argument meant for a person: `--catalogue` opens a
developer's sheet that shows every component of the window in every state, and reads nothing from
your machine. A second one, `--carry`, is how a window hands what it was showing to the copy of
itself it restarts as administrator. A third, `--proposed`, is how `bws mcp` opens the window with a
plan an AI assistant asks for, and the window opens it only as far as you allowed. Nobody types either
of them, and anything in them this program could not have written is refused.

The row across the top holds the tabs: *Overview*, the three lists - *Services*, *Drivers*, *All*,
each saying how big it is - and *Tools*, a page of ready-made fixes that each open a plan. *Donate*,
*Settings* and *Help* stand at its right end. The row stays on every page, so a list's tab is also the
way back to it from the overview or a comparison. *Donate* opens the project's support page in your
browser, and *The project on GitHub* in the *Help* menu opens its repository - in a window running as
administrator both ask the desktop to open the page, so the browser does not get those rights.

*Settings*, or Ctrl+comma, is a page of its own. It holds the language of the window, from the
translations built into it - English and Polish - with *Same as Windows* first, so on a Windows set
to Polish the window opens in Polish until you choose English. Whether the search box remembers your
recent searches, with a button that forgets them. How far AI assistants may go, with what to add to
your app. And where the file with your settings is, with a button that opens its folder. A change takes effect at once, except the language, which the window
reads when it starts - *Restart now* opens it again in the language you chose. Numbers and dates
keep the format set in Windows, and `bws` on the command line always speaks English.

The search box takes the query language and suggests as you type - Tab or Enter writes the
highlighted word - and the filter buttons write into the box. Clicked while empty, it offers your
last five searches over the questions to start from, and Delete forgets the chosen one. The *?* at
its end, or F1 in it, opens *How to search*: one example of each way to write a value, which a click
or Enter adds to your query, and every field, which a click writes with its colon. A part of the
query that cannot be read gets a wavy red line under it, beside the sentence saying why. *Columns*
chooses what the list shows, a right-click on a column heading narrows the list to that value or
puts the column away, and the layout you leave is the layout it opens in - unless the file holding
it is one the window cannot use, from a newer version or held by another program, which it then
says, leaves alone and saves nothing over. A row's menu holds what fits that service as it is now -
no *Start* for one that is running - shows what each operation would do before anything is changed,
and copies the name or everything about the entry, display name and description included.
Ctrl+C over the list copies everything about the chosen entry, and Escape backs out of the
innermost thing first.

The buttons above the list act on whatever you have picked: *Start*, *Stop*, *Restart* and *Set
startup type*, with everything rarer under *More* - pause and resume, what Windows does after a
failure, the account, tags and a note, and a forced stop or restart. A button that does not fit is
grey and says why.

*Export...* writes the rows on screen, in the columns you have on and the order you sorted them
into, to a CSV file separated the way your Windows region settings separate lists, so a double
click opens it in columns. *Audit* beside it takes a snapshot of the machine to a file, the same
file `bws snapshot create` writes, with a note kept inside it if you type one, and compares one with
the machine as it is now, or two with each other, showing what changed in place of the list, one
row per field. *Show* above that table narrows it - to the differences alone, say, or to one field -
the search box beside it keeps the rows with every word you type, and *Export...* there writes the
comparison to a CSV file, what the window says above the table first. *Change history* under the
same button shows who changed a startup type or installed a service, from the System log, with the
same search and its own *Export...*. Ctrl+F under either puts the cursor in its search.

![The Better Windows Services window with the three lists above the search box - Services 335, Drivers 465, All 800 - an empty search box, the filter buttons open in rows for state, startup type, signature, disagreements and triggers, the row of operation buttons, the list with display name, description, status, startup type, account, memory and what each entry depends on, and a line under it saying that 23 per-user instances are folded under the templates they came from.](site/assets/window-list.png)

---

## Questions

### How is this different from `sc.exe`, `Get-Service` or `services.msc`?

`sc query` and `Get-Service` tell you what is running. `services.msc` lets you change it, one row at
a time, with no way to ask a question and no record afterwards. This tool asks the question
(`start:auto !status:running`), shows you the plan before it acts, and keeps a snapshot you can
diff a week later. Where it disagrees with `sc.exe` about a service, that is a bug - part of the
test suite runs both and compares them entry by entry.

### Does it need the internet?

Never. No telemetry, no update check, no crash reporting, no account, no client of anything. It
touches a network in two cases. One is when you pass `--follow-network`: then it may look at a
launch path on another machine's share, and let Windows fetch a certificate this machine does not
already hold - off by default, and the help says why. The other is a change of account to one of a
domain: Windows asks that domain's controller about the account and its password, because only the
domain knows them - your own server, for a change you asked for. An AI assistant you let in can name
such an account in a plan too. Then the controller is asked only whether the account exists, because
an assistant never has a password to give. What an assistant reads is a separate matter: `bws`
answers the app on this computer, and that app sends what it read to the company behind the assistant. It is
off until you turn it on. The *Donate* button in the window and the two
pages in its *Help* menu each hand one fixed address to your browser when you press them, and your
browser is what connects.

### Does it need administrator rights?

To look, no. To change, yes. Without them the manager shows fewer entries and refuses more, and
both halves say so at the top rather than pretending the list is the whole machine. The window
offers *Restart as admin*. Under *Settings* you can have it ask each time it opens. Either way Windows
shows its usual prompt, so nothing happens without your yes.

### Is it free? Can I use it at work?

Yes to both. GPL-3.0, no strings attached. A snapshot you take is your file.

### Will it break my server?

Not by itself. Nothing is changed without a plan you have seen, drivers are refused, and a plan
that would take down something the machine needs says so. What it cannot protect you from is
carrying out a plan you did not read. The list of services the machine needs is a starter list of
seven - the two halves of RPC and the DCOM launcher, the account manager, key isolation, the session
manager and plug and play - and Remote Desktop is not on it, so over a remote session, read the
plan.

### Is this a Microsoft product?

No. Better Windows Services is an independent open source project and is not affiliated with,
endorsed by or sponsored by Microsoft. Windows is a trademark of the Microsoft group of companies.

### What about the second half - who changed it, and putting it back?

Half of the first half. `bws history` and the window's *Change history* read who changed a start
type and who installed a service from the System log - see [And who changed it](#and-who-changed-it).
A stock Windows baseline per build, and restoring configuration from a snapshot with a dry run and a
checkbox per item, are the plan. A snapshot at deployment and a diff against the machine answer
*what* changed for everything the log does not record.

---

## Where this is

**Working end to end:** the window and the command line over the same engine, the query language,
plans with preview, cascade, refusal and the way back, stop, start, restart, force stop, force
restart and start type, snapshots and diffs between two files and against the live machine, in the
window and on the command line, who changed a start type or installed a service, from the System
log, in both, the quick fixes and the check of drivers against Memory integrity on the *Tools* tab
and in `bws tool`, signatures, privileges, security descriptors, triggers, memory, per-user folding,
keyboard and screen reader in the window, CSV export of the list, a comparison, the change history
and the driver check, JSON and exit codes on the command line.

**Not there yet:** everything under [Honest limits](#honest-limits), above all the stock baseline
and restore from a snapshot.

Found a problem, or a service this tool reports differently from `sc.exe`? The
[issue tracker](https://github.com/donislawdev/BetterWindowsServices/issues) is open, and a diff
between the two is the most useful thing you can paste into it.

---

## Contributing

The most useful contribution is evidence: a machine where the tool and `sc.exe` disagree, a
service whose plan was wrong, a snapshot diff that reported a change nobody made. Open an issue
with the output. [CONTRIBUTING.md](CONTRIBUTING.md) says what a change has to satisfy before it can
go in, what the test suite enforces, and what is not accepted. Behaviour here follows the
[Code of Conduct](CODE_OF_CONDUCT.md), and security problems go through
[SECURITY.md](SECURITY.md) rather than the issue tracker.

---

## Licence

Copyright (C) 2026 DonislawDev. The project is built with an AI-assisted workflow.

Released under the GNU General Public License, version 3 - see [LICENSE](LICENSE). Free, no
account, no telemetry, and it never talks to the internet. Other people's code is redistributed
with the program, and what it is and what its licences require is written down in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Better Windows Services is not affiliated with, endorsed by or sponsored by Microsoft. Windows is a
trademark of the Microsoft group of companies, and the name is used here only to say what the tool
manages.

If it saved you an afternoon, [donislawdev.com/support](https://donislawdev.com/support/) is where
that can be said in a way that keeps the next afternoon funded - the *Donate* button in the window
opens that page in your browser. The program itself opens no socket - your browser is what
connects.
