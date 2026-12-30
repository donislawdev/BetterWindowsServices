# Changelog

All notable changes to Better Windows Services are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this
project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

This file is for people who use the tool. Changes that only matter to somebody working on
it - internal structure, measurements, test guards - are kept in a developer changelog that
is not part of this repository.

## [Unreleased]

### Changed

- A search with a field that does not exist names the one you probably meant, in the window and in `bws`:
  `startup:disabled` is answered with *There is no field called startup. Did you mean start?* It guesses
  only when one field is clearly meant.

## [0.7.0] - 2026-12-29

### Added

- AI assistants can use this program to look at the services of this computer, and ask you for a change.
  It works with Claude Desktop, Claude Code, VS Code, ChatGPT, Codex, Gemini CLI and other apps that use MCP.
  It is off until you turn it on, under *Settings*, *AI assistants*, or with `bws mcp allow read`. There
  are three levels: look, look and ask for changes, and ask for risky changes too. An assistant never
  changes a service by itself: the window opens with the plan, says that an AI assistant asked for it and
  what is risky about it, and nothing happens until you press the button. `bws mcp config` and the same
  card in *Settings* say what to add to which app. What an assistant reads goes to the company behind it.
- A new tool says which drivers Memory integrity would block, before Windows turns it on or before you do.
  Memory integrity is a setting in Windows Security that keeps Windows from loading drivers that break its
  rules, and the device behind such a driver may stop working. The card *Which drivers would Memory
  integrity block?* on the *Tools* tab and `bws tool memory-integrity` look into the file of every
  installed driver, the ones no service runs included, and name each one that breaks a rule, with the reason,
  the publisher and the version. What Windows has already written about a driver in its own log is there too.
  The answer says what it cannot see: what a driver does while it runs, and the list of known bad drivers
  Windows keeps. In the window it is a table with a search, a filter and an export, and *Show in the list*
  leads from a driver to its entry. `--json` gives a script the whole answer, and `--exit-code` ends with
  the new code 7 when something was found or could not be checked. The tool changes nothing.
- Two more quick fixes on the *Tools* tab: *Downloads in the background stand still* (`bws tool fix
  downloads`, restarts BITS) and *Windows does not see your smart card* (`bws tool fix smartcard`,
  restarts SCardSvr).
- *Check this list...* under *Audit*: ask whether every entry on the list is as it should be, and
  get one answer, yes or no. The check is about what the list shows, with its tab, filters and search.
  Say what the entries should be, for example `status:running`, or press one of the ready answers:
  *Running*, *Stopped*, *Automatic*, *Disabled*, *Trusted* or *Running when it should be*. The window
  reads the computer again and names every entry that did not pass, with what it is now. An entry it
  could not read does not count as passed, and a search that finds nothing is a *no* too. *Show these
  in the list* goes back to exactly the entries that did not pass, and under the answer stands the same
  check as a `bws check` command, ready for a script. The check changes nothing.
- A comparison with this computer says who changed a startup type and who installed a new entry, and
  when, as far back as the System log goes. In the window it is the *Last recorded change* column. It
  shows the change the log recorded as well, because a program that writes a startup type straight into
  the registry leaves nothing in the log, and the last change there is then an older one. When the log
  does not reach back far enough, or holds nothing about a change, the comparison says so.
- `bws history --since 24h`, `--since 7d` or `--since 2026-12-01` shows only the changes made since
  then. The *Show* menu of *Change history* in the window has the same: *Last 24 hours*, *Last 7 days*
  and *Last 30 days*.
- `bws snapshot diff --full` prints every field of every entry, as `bws snapshot diff` did until now.
  `bws history --full` lists every change on a line of its own.

### Changed

- The program has a new icon that shows what it does: a window with a list of services, one running and
  one stopped, and a gear. You see it on the taskbar, in the Start menu and on the files of both programs.
- The window has fewer things to choose from at once:
  - The bar above the list has eight buttons, where it had thirteen. *Start*, *Stop*, *Restart* and *Set
    startup type* come first. Pause and resume, recovery, the account, tags and a note, and a forced stop or
    restart are under *More*. Over drivers the bar has one button on that side, *Tags and note...*,
    because this program never starts, stops or changes a driver.
  - A button that does not fit what you picked is grey and says why. A service that is already running
    cannot be started, and one that takes no pause cannot be paused.
  - The menu under a right click holds only what fits that service as it is now, in groups. *Force stop* and
    *Force restart* moved into a submenu of their own, *Force*.
  - The filters for the state and the startup type are always there, and the rest open with *More filters*. A
    filter that could find nothing on the tab you are on is not shown there, such as *Boot* over services. A
    filter that is on is always shown, so you can turn it off.
  - *Overview* is the first of the tabs, and the page on GitHub is in the *Help* menu.
- A plan that would leave everything as it is says *Nothing to do* and cannot be carried out. It used to show
  a step and a live button.
- The button that ends a service by force names the service, for example *Force stop Print Spooler*, and the
  step says which process ends. The button used to carry only the number of the process.
- The commands shown on a plan carry the seconds you typed in *Wait up to*, as `--timeout`, when they are not
  the usual 60. A copied line used to wait the usual 60 seconds whatever you had typed.
- `bws start-type NAME disabled --stop` takes `--timeout SECONDS`, how long the stop may go without progress.
  Until now it always waited 60 seconds.
- Every button that opens a menu has a small arrow, *Show* above a table and the choice of what a failure does
  included.
- Clearer words in the window. The first screen says *not running, but should be* and *with the program file
  missing*. The filters *In transition*, *Could not check* and *Disagrees with itself* are now *Changing
  state*, *Signature not checked* and *Does not match its startup type*. *Show every instance* is *Show
  every copy*, and the *Windows will* column is *On failure*.
- *Settings* has a *Back to the list* button, and long names of fields in the details of a service no longer
  push the values aside.
- The sentences above the change history are grey now, because most of them only explain the table. A sentence
  is amber when it says that changes are missing from what you see.
- A comparison of two snapshots is easier to read. It has three parts: entries whose settings changed,
  entries where only the program was replaced (an update of Windows or of a driver), and entries that
  merely started or stopped. After an update of Windows the one startup type somebody changed used to
  stand among hundreds of lines about new files. Now a new program file is one line with the version
  before and after, and entries that went from the same version to the same version are listed
  together. A program file that changed while its version stayed the same is named separately. In the
  window the table has a *Kind* column, and *Show* can leave only one kind on it. `--json` has the same
  shape as before.
- `bws history` puts the same change made more than once on one line, with how many times and when the
  first one was, the way the window already did. `--json` still lists every change.
- A comparison no longer reports a difference in *Required by* when all that changed is the name of a
  service copy Windows makes for each person who signs in. Those copies were already left out of the
  comparison, but their names stayed in that field, so signing out and in was enough for
  `bws snapshot diff --exit-code` to end with 5.
- A field with a minus in front of it, such as `-status:running`, is refused in a search and in a query on
  the command line, with a sentence that says what to write. Many search boxes use a minus to leave things
  out, and here that is `!status:running`. The minus used to be ignored, so such a search found exactly the
  entries it was meant to leave out. **Breaking for scripts and saved searches with such a minus:** the
  command now ends with exit code 2 and prints no list, where it used to end with 0. A search you saved
  stays under its name, and says the same when you open it or ask for it with `--saved`. In both, write `!`
  in place of the minus to leave those entries out, or remove the minus to get the list you had until now.
- When Windows refuses several fields of the same service to both sides of a comparison, one sentence says
  so instead of one for each field. Without administrator rights there could be twenty of them, and in a
  small window they left no room for the table.

### Fixed

- Comparing a snapshot taken with administrator rights with one taken without them no longer says that
  what needs a service has changed. Windows hides a few services from a session without the rights, in the
  list of services and in the list of what needs another one, and the second was reported as a change
  nobody had made. `--exit-code` ended with 5 because of it.
- When Windows refuses a command altogether, the message says why and what helps. `bws list` over ssh
  without administrator rights used to say only that it could not open the service control manager. Now it
  gives the answer of Windows with its number, and says to run the command from an elevated prompt.
- After a forced stop or restart that worked, the window no longer says that the process is still holding
  the service. It says that the service did not stop when asked, so its process was ended.
- A snapshot, settings or tags and notes file that cannot be read is refused with a sentence that says
  where in the file the problem is. The sentence used to carry internal names of the program's own
  parts.
- Comparing in the window with a damaged snapshot that has an entry without a display name, or does not
  name its computer, now says what is missing instead of failing.
- One damaged character in the tags and notes file no longer stops `bws list` from showing the list.
  It shows it and says what is wrong with that file. A file that holds two notes for one service, which
  a merge can leave behind, is refused rather than losing one of the two at the next change.
- A language file of your own beside the program no longer keeps the window from opening when it is not
  saved as UTF-8 or has a damaged character in it. The window opens in English.
- The details of a service that was removed while the pointer rested on the list now say that it is no
  longer there. They used to describe it as if it still were.
- A service removed and installed again, as an update of a program does, is shown as it is now even
  while the pointer rests on the list, and details left open on it no longer say that it is gone.
- The *Copy* button beside a command says *Not copied* when another program is holding the clipboard.
  It used to say *Copied* either way, so the next paste could put something else into your terminal.
- `bws snapshot diff FILE --live` in a terminal without administrator rights now says that Windows
  shows such a session fewer services, so *No differences.* is not an answer about the whole
  machine. It used to say nothing about it. `bws history`, `bws tag` and `bws note` say the same
  when they cannot find the name you typed, because the service may exist and only be hidden from
  that session. The sentence also says what to do about it now: run the same command from an
  elevated prompt.
- *Pause* in the window no longer refuses a service that was still starting when the list was read. The
  window now notices when a service begins to accept a pause.
- `bws --help` no longer shows `--dependents` beside `bws start`. The command always refused it,
  because Windows starts whatever a service needs by itself.

## [0.6.0] - 2026-12-09

### Added

- *Settings*, at the top right beside *Help*, or Ctrl+comma: a page where you choose the language
  of the window (*Same as Windows* or one of the languages built into the program), turn off
  remembering your recent searches or forget them, and see where the file with your settings is,
  with a button that opens its folder. A new language is used the next time the window starts, and
  *Restart now* opens it again at once. Turning off recent searches forgets the ones already kept.
  With two windows open, a setting changed in one is no longer undone when the other closes. When the
  window found a file with your settings it could not use and leaves it as it is, the page says that
  changes made on it are not saved.
- *Ask for administrator rights when the window opens*, a box in *Settings*. With it ticked, Windows
  asks for administrator rights every time you open the window, so you no longer have to right-click
  the program and choose *Run as administrator*. If you answer *No*, the window opens without them and
  says so in the line under the list. If Windows asks for another administrator's password and you give
  it, the window opens as that account, with that account's settings. The box is off until you tick it,
  and the command line never asks.
- The window in Polish. On a Windows set to Polish it opens in Polish, with the words Windows itself
  uses for startup types, states and accounts, and *Settings* switches between Polish and English.
  The command line stays in English. Where the Polish words do not fit on one line, the row of
  buttons above the list breaks onto a second one instead of running off the edge of the window. The
  items of a list in a cell (dependencies, privileges, tags) are separated by a comma and a space, as
  Polish writes them.
- What Windows does when a service fails - the *Recovery* tab of services.msc - is shown: in
  `bws show`, in `--json`, and in the window under *When it fails*, as five columns you can turn on
  and in the details of every service. `recovery:` finds it in a query, and `recovery:none` finds the
  services with nothing set. A program to run, or a message to show before the computer restarts,
  that no failure uses is marked as not used. Snapshots keep it too and are written in version 8 - compared with a snapshot
  from an earlier version, recovery is left out and the comparison says so.
- `bws recovery NAME` sets what Windows does when a service fails. The words after the name are the
  actions, one per failure - `restart:1m`, `program:30s`, `reboot:5m`, `nothing` - and `--reset`,
  `--program`, `--message` and `--on-error-stops` set the rest of the *Recovery* tab. Whatever you leave
  out stays as it is. Like every change, it shows the plan first with `--dry-run`, and after it runs it
  prints the line that puts the service back the way it was. A list that restarts the computer is
  allowed and the plan says so. The plan also warns when the list it writes would never get past its
  first action - two or more actions with a reset period of 0 - and when a program or a message would
  be kept that no failure uses.
- *Set recovery...* in the window - under *Edit...* above the list, and in the menu of a
  row - opens the same change as a form over the plan, for one service or for many at once. Each part has a tick: what you edit is ticked and written, and everything without
  a tick stays as it is on each service. The plan under the form follows what you type, and the line
  at the top of the sheet says how many warnings are under the form before you carry it out.
- `bws account NAME ACCOUNT` sets the account a service runs as - the *Log On* tab of services.msc.
  ACCOUNT is `LocalSystem`, `LocalService`, `NetworkService`, `NT SERVICE\NAME` for the service's own
  virtual account, `.\NAME` for an account of this computer or `DOMAIN\NAME` for one of a domain. For an
  account with a password, the plan is shown first and then the password is asked for without showing it,
  or read from standard input with `--password-stdin` - it is never on the command line. The password is
  tried once before anything is written, so a wrong one changes nothing. An account that needs the right
  to log on as a service is given it, which Windows does not do by itself. A running service keeps its old
  account until it restarts, and `--restart` restarts it in the same plan. The plan says when the service
  shares its process with others that will stop it starting, when the account is denied that right, and
  when a domain policy can take the right away again. After it runs, the line that puts the service back
  is printed, with `--remove-logon-right` when this change gave the right - that takes it away again once
  no service is set to run as that account.
- *Change account...* in the window, beside *Set recovery...* under the same button and in the menu of a
  row, opens the same change as a form over the plan, for one service at a time: *Local System*, *Local Service*, *Network Service*, the service's own
  virtual account, or *This account* with its password. The form opens on the account the service runs
  as now, or with no option picked when that account could not be read, and changes nothing until you
  pick an account. *Also restart it* restarts a running service in the same plan. When the account has a
  password, the button stays off until you type it. The password is never shown and never kept after the
  window lets the form go.
- `bws pause NAME` and `bws resume NAME` pause a running service and resume a paused one - the
  *Pause* and *Resume* of services.msc. A service that does not accept a pause, or one that is not
  running, is refused before anything is sent - resume does not start a stopped service, and says how
  to start it. The plan names the running services that depend on the one being paused, which keep
  running, and says so when it cannot read them. After a pause, the line that resumes it is printed. In
  the window, *Pause...* and *Resume...* stand beside *Restart...* and in the menu of a row, and open
  the same plans for every service you picked - the services that cannot be paused are named together
  in one sentence, and a service you picked to pause as well is not named as one that keeps running.
- `bws check` answers with its exit code whether services are as you expect, for monitoring and
  scripts: `bws check Spooler --expect status:running` ends with `0` when it is running and `6` when
  it is not. `--query` checks every service it picks instead of one name, and `--expect` takes the
  same query language, so it can ask about the start type, the account or the signature too. Every
  service that is not as expected is named with the reason. A service whose answer could not be read,
  a name that is not there and a query that picks nothing all end with `6`, so `0` always means
  checked and fine. `--json` gives the same answer for a script to read.
- Clicking the empty search box shows your last five searches above the questions to start from,
  with a clock beside each. Delete forgets the chosen one. A search is kept when you leave the box or
  press Enter in it, and only if it can be read. They are kept in the same file as the column
  layout, so a version older than this one leaves that file alone and saves no layout while the file
  is there.
- Saved searches: the button in the search box, just before the *?*, or Ctrl+S, saves the search in
  the box under a name you choose. The button stays greyed out while the box holds no search that can
  be read, or one longer than 500 characters, and its tooltip says so. Saved searches are listed
  under the empty search box, above your recent ones, name first, and choosing one puts its search in
  the box. Saving under a name that is already kept replaces that
  search, and Delete on its row deletes it. `bws list --saved NAME` and `bws check --saved NAME` ask
  the same question from the command line, whatever the case of the name. Saved searches belong to the
  account that saved them, so a script running as another account does not see them. A saved search
  that this version can no longer read stays in the list with a mark, instead of disappearing, and
  choosing it shows its mistake under the box instead of running the rest of it.
- *How to search*: the *?* at the end of the search box, F1 while you type in it, or the new item
  under *Help*. It lists one example of each way to write a value, from a plain word to `trigger:any`,
  and a click or Enter adds the example to the end of your query. Under them every field of the query
  language is a button that writes the field and its colon and shows its values.
- A part of the query that cannot be read gets a wavy red line under it in the search box, so you
  can see which part the sentence under the box is about.
- Tags and notes: `bws tag Spooler prod "do not touch"` pins tags to a service, and
  `bws note Spooler "Restart only after 22:00"` a note. `--remove` takes tags off, or the note. They
  are kept in one file on the computer, `ProgramData\BetterWindowsServices\bws-notes.json` on the
  Windows drive, shared by everyone who uses the tool there, so changing them needs administrator
  rights and reading them does not. Two changes made at the same moment wait for each other, so
  neither is lost. `tag:prod` and `note:billing` find them in a query, in the window too, and
  `bws show` and `--json` print them. A snapshot leaves them out, because they are your words about a
  service rather than its settings. Where an older version of the window made that folder, an account
  without administrator rights sees the tags and notes as unreadable until the window of this version
  runs once as administrator or a tag is changed.
- *Tags and note...* in the window - under *Edit...* above the list, and in the menu of a row - opens
  a form where the list was, for one service: tags separated by commas and a note of a few lines. The
  line under each box says what will be saved and what is wrong before you press *Save*, and if
  somebody else changes the same service while the form is open, nothing is written over their change.
  The *Tags* and *Note* columns can be turned on under *Columns*, and the details panel shows both
  right under *Basics*. A note of several lines reads on one line in the list and in full in the panel,
  and a copied entry keeps every value on one line, so a spreadsheet does not split it into rows.

### Changed

- A copied entry puts an apostrophe in front of a value that starts with `=`, `+`, `-` or `@`, the
  way the export already does, so a spreadsheet you paste it into reads the value as text and does
  not run it as a formula. The window itself still shows the value as Windows reports it.
- The file with your column layout now also keeps your recent searches, the language you choose and
  whether the window asks for administrator rights, and the window's messages about it speak of your
  settings. A version older than this one leaves that file alone and saves nothing over it while it is
  there.
- A window started as administrator now keeps the column layout you arrange in it, the same way a
  window without administrator rights does. Until now it saved nothing, and switching to *All* or
  *Drivers* said "The column layout was not saved" every time. The README's *Honest limits* says what
  this costs.
- When a plan has been carried out, the top of the sheet says plainly how it ended, with a green
  tick when every entry got where you asked and an amber mark when something did not - for one entry
  in words such as "Done. Print Spooler is running." The button that ran the plan is replaced by
  *Close*, which also has the keyboard, so Enter closes the sheet.
- The *Wait up to ... seconds without progress* box on a plan has a line of its own above the
  buttons, so a long service name on the button no longer covers the end of the sentence. During a
  run the box stays where it is, greyed, holding the number the run is using.
- The tooltip of the search box is one sentence pointing at *How to search*, instead of the whole
  query syntax. F1 in the search box opens *How to search*, and anywhere else it still opens the
  *Help* menu.
- Each value is offered once. The menu of the *Startup type* heading, the suggestions under the search
  box and the "It accepts:" line no longer list `auto` beside `automatic`, or `yes` beside `trusted`
  for signatures, because each pair means the same thing. Typing `start:auto` or `signed:yes` still
  works. A filter chip or a tick in a heading menu now lights up for a search that means its value,
  however it was typed, so `start:auto` lights `automatic`, and unticking it takes `start:auto` out.

### Fixed

- The window started as administrator now refuses to start when the folder
  `ProgramData\BetterWindowsServices` on the Windows drive belongs to somebody other than SYSTEM, the
  Administrators group or TrustedInstaller, and says so. Anybody can make a folder in ProgramData, and
  one made by an ordinary user before the window first ran as administrator could be locked so that it
  passed the check, with files of theirs inside. A folder the program made itself belongs to the Administrators
  group and is not affected. If you see the refusal and do not know who made the folder, delete it.
- The list of suggestions under the search box now closes when you click anywhere else in the
  window, not only on Escape. The click still does what it does, so clicking a row closes the list
  and selects the row.
- A plan over several entries, some of which could not be planned at all, no longer ends by saying
  every entry is done. The entries listed under the plan as not going to happen now count, so
  picking four rows with one refused reads "3 of 4 entries ended where you asked", and an interrupted
  run counts them the same way.
- A switch that needs a value and is followed straight away by another switch written with `=`, such
  as `bws list --query --note=before`, now ends with "--query needs a value after it." and code 2.
  Before, the second switch was read as the value of the first.
- A stop of a service that is in the middle of pausing now waits for the pause to finish and is
  sent after it. Windows accepts a stop sent in the middle and drops it, so the service used to end
  up paused rather than stopped, and the stop waited until it ran out of time.
- The warning that a paused service cannot be started now points at `bws resume` instead of
  `sc.exe continue`.
- A settings file edited by hand to hold a character code that is only half of a character no longer
  stops the window from opening. The window moves such a file aside and says so, as it does with any
  settings file it cannot read.

## [0.5.0] - 2026-11-03

### Added

- A *Tools* tab in the window and `bws tool` on the command line - ready-made answers to common
  problems, the same ones in both. The first is *Quick fixes*: `printer` (the Print Spooler),
  `sound` (the Windows Audio Endpoint Builder and Windows Audio), `indexing` (Windows Search) and
  `search` (the Windows Font Cache Service, which Microsoft suggests for a search box that does not
  respond). Each is a restart of one service together with what depends on it, through the ordinary
  plan: `bws tool fix printer` is exactly `bws restart Spooler --dependents`, with the same output and
  exit codes, and a card in the window opens the same plan sheet, saying which fix it came from.
  `bws tool` and `bws tool fix` list what there is. A card for a service this machine does not have
  says so and cannot be pressed.

- `bws history [NAME]` - who changed the start type of a service, and who installed one, read out of
  the System log, newest first. The first line says how far back the log reaches and whether, when
  and by whom it was cleared, or that it is overwriting its oldest events. With a name it lists that
  service's start type changes. Installations are listed only without a name, under the display
  name in quotes, because Windows records an installation without the service name. An account is
  named where this machine can name it on its own and shown as its SID otherwise, so nothing asks a
  domain controller. Start types are in the words Windows wrote, in the language of the machine. A
  name with no change and no service behind it ends with code 2. `--json` gives the same as a
  document with `log` and `changes`, and the words Windows wrote are kept under `windowsWords`.
- A Windows installer, `BetterWindowsServices-win-x64.msi`, beside the two archives, which stay as
  they are. It installs the window and the command line into `Program Files\Better Windows Services`
  for every account on the machine, with the window in the Start menu and the folder on the
  machine's PATH, so `bws` answers in a new terminal and in a scheduled task. It is signed like the
  programs and carries its own bill of materials and attestation. A newer version installs over an
  older one, an older one is refused, and nothing that is running is closed - close the window and any
  running `bws` before you upgrade, because a copy left running can stop with an error. Uninstalling removes
  the programs, the Start menu entry and the PATH entry, and leaves the window's own file in
  `%APPDATA%` and the folder it unpacks into as administrator under `ProgramData` alone.
- Snapshots in the window. An "Audit..." button beside Export... offers "Take snapshot...", which
  writes this machine to a file you choose - the same file `bws snapshot create` writes, readable by
  either - and "Compare with this machine...", which reads a snapshot and shows what changed since it
  in place of the list: one row per field that differs, the entries added and removed, and above
  the table everything that makes the comparison less than exact, such as a snapshot taken on
  another machine or without administrator rights. "Back to the list" or Escape returns. Nothing in
  either changes a service, and a file at the chosen path that is not a snapshot is refused and left
  as it was. A value read from a snapshot shows a control or text direction character as its code
  point, as the command line does.
- More for snapshots in the window. "Compare two snapshots..." asks for two files, one after the
  other, and compares them the same way - two days of one machine, or two machines - with the
  snapshot taken earlier on the left whichever file you chose first, both notes shown, and the
  caveats saying "the two snapshots". "Show" above the table narrows it to the differences, to one field such as the startup
  type, to the entries one side could not see, or to the fields that were not compared, each with its
  number of rows, and says how many rows are hidden. "Export..." writes the comparison to a comma
  separated file - first what the window says above the table, then the rows as you sorted them.
  "Take snapshot..." now opens a short page first: it says whether the window reads the machine
  with administrator rights, and takes a note that is kept inside the snapshot and shown whenever it
  is compared, as `bws snapshot create --note` does.
- The change history in the window. "Change history" under "Audit..." shows, in place of the list,
  who changed the startup type of a service and who installed one, from the System log - what
  `bws history` reads - with the same sentences above it about how far back the log reaches and
  whether it was cleared. Changes that are identical apart from their time share one line, which
  says how many times and since when, so Windows switching a service back and forth by itself takes
  two lines rather than a page. "Show" above the table puts each change on a line of its own, or
  narrows it to the changes SYSTEM did not make, to installations or to startup type changes, and
  says how much is on screen. The panel about one entry ends with a "History" section: that entry's
  startup type changes, gathered the same way. The log is read the first time you ask, again on F5, and again
  each time the history is opened. "Back to the list" or Escape returns.
- A search box and a sort arrow over both tables under "Audit...". The box beside "Show" above a
  comparison and above the change history keeps the rows with every word you type somewhere in
  them, upper and lower case alike, together with what "Show" chose, and the line beside it says
  how many rows are on screen or that nothing matches. In the change history it also reads the time,
  so 2026-10-16 keeps that day and 2026-10 that month, the display name and the account's SID.
  Ctrl+F puts the cursor in it, and Escape empties it before it puts the view away. Each table opens
  sorted, the change history newest first and a comparison by entry, with the arrow on that heading
  saying so, and a click on any heading sorts by that column.
- "Export..." beside "Back to the list" in the change history writes it to a comma separated file:
  first what the window says above the table, what "Show" and the search leave on screen, then the
  lines as you sorted them, with the number of times on every line and each account's SID beside
  its name. It is off until the log has been read.
- A "GitHub" button left of Donate at the right end of the row above the search box. It opens the
  project's repository - the source, the issues and the releases - in your browser, the way Donate
  opens its page, and in a window running as administrator it asks the desktop to open it, so the
  browser does not get those rights.

### Changed

- The row across the top of the window - *Services*, *Drivers*, *All*, now *Tools*, and *GitHub*,
  *Donate* and *Help* - stays on every page. It used to go away over the first-run overview and the
  views of the audit, which left the first screen without Help. Over the overview or a comparison the
  list's own tab stays marked, and pressing it goes back to the list.
- A comparison no longer lists, entry by entry, a field Windows refused to both sides. On a real
  machine a few service descriptions point at a language file that is not there, and Windows refuses
  them to every reader - so every comparison listed the same entries as "not fully compared" while
  nothing about them had changed. Such a field is now one line among the caveats, naming the entries,
  and a snapshot compared with a copy of itself says "No differences." again. In `--json` the field
  and its entries are in a new `refusedByBoth` list at the end of the document, and those entries are
  no longer in `notFullyCompared`. A field one side holds a value for and the other does not is still
  listed against its entry, and the sentence there now says "holds no value for" rather than "never
  read".
- The window cannot be made narrower than 1000 points, up from 900, so the new button fits in the
  bar of actions.
- A snapshot now keeps what exactly each trigger waits for: its subtype - the device class, the
  event provider, or which of a kind's two halves it is, such as a port opening rather than closing -
  and its data, such as the RPC interface, the hardware ID or the port and protocol. Until now it kept
  only the kind and the action, so two machines whose triggers waited for different things compared as
  the same. Snapshots are now schema version 7, and this version still reads versions 4 to 6. A
  comparison of a version 7 snapshot with an older one compares triggers by kind and action only and
  says so once. Between two version 7 snapshots the data is compared exactly, including upper and lower
  case, because Windows matches some of it exactly. The same subtype and data are in `bws list --json`
  and `bws show --json`, as `subtype` and a `data` list of items with a `type` and their `values`. In
  the JSON of a comparison the new caveat is `triggerDetailDiffers`, at the end of `caveats`. An older
  version of this tool refuses a version 7 snapshot by name.
- `bws show` prints each trigger on a line of its own with what it waits for, and each of its data
  items on a line under it - for example `Firewall port/Start  Port opened` and under it
  `500, UDP, %windir%\system32\svchost.exe, IKEEXT`. The ten subtypes Microsoft documents are named in
  words (RPC interface, named pipe, joined or left a domain, port opened or closed, machine or user
  policy, first IP address arrived, last one removed), any other one is shown as its GUID, and bytes
  are shown in pairs the way `sc qtriggerinfo` shows them. A value holding a comma, a `|` or a quotation
  mark, or starting or ending in a space, is shown in quotation marks, so one value never reads like
  two. It used to print the kinds and actions only, all on one line.
- The details panel of the window has a *Triggers* section after the fields, one line per trigger with
  its subtype and data drawn at the full width of the panel, and a copy of the entry carries it too.
  The *Triggers* line among the advanced fields still names the kinds, once each.
- A comparison shows a change of triggers as one line per trigger that only one side has, with
  "nothing" on the other side - in the terminal and as rows of the window's table. It used to show the
  two whole lists of triggers as JSON, which for an entry losing one of thirteen triggers was a line of
  about three thousand characters. `--json` is unchanged and still carries both whole lists. A snapshot
  edited by hand into a trigger this program never writes - an empty one, or data without its type or
  values - still shows the two whole lists for that entry.
- A trigger of the kind the Windows SDK calls an aggregate trigger is named *Aggregate*, in
  `bws show`, the window, a snapshot and `--json`. It used to be *Unknown* - `sc qtriggerinfo` names no
  kind for it either - so a change from it to another kind nobody could name went unseen.
  `trigger:aggregate` asks for it, and `trigger:unknown` no longer finds it. Compared with a snapshot
  taken by an earlier version, where it is still *Unknown*, it does not show as a change.

### Fixed

- A list of triggers that Windows hands back damaged - too short for its own header, or counting more
  triggers than it holds - is now reported as a field that could not be read. It used to come back as
  no triggers at all, or as the triggers that fitted, as if the list were complete. Nothing like this
  has been seen on a real machine.

- A restart no longer starts, at its end, a service this run did not stop - one somebody else was
  already stopping when the step came, or one that was starting and then stopped by itself. The step
  asked for nothing and only watched the service get there, and its line in a terminal now says so -
  the service "got there by itself" and "nothing was asked".
- A step whose request Windows took, after which the service could no longer be read, now counts as
  something the run may have done. It used to read as a refused request, so a restart did not try to
  start the service again and the list of what undoes the run left it out. Both the terminal and the
  window now say the request was taken and that where the service went is not known.
- Interrupting a run - the Interrupt button in the window, or the first Ctrl+C in a terminal - while a
  step is getting ready no longer lets that step send its request. Before asking for anything a step
  reads the service, and before ending a process it reads the whole process, and a press during those
  readings used to be noticed only after the request had gone. Such a step is now held as one not
  reached, a change of startup type included.
- A restart no longer stops a service that was set to Disabled after its plan was shown, which Windows
  would then refuse to start again. Just before the first step the run reads the startup type of
  everything it would stop and start again, and when one is Disabled it changes nothing and says the
  machine changed since the plan was shown. The window used to build the plan from the startup type it
  read at the last full refresh.
- Setting a service to Disabled together with stopping it now always stops it, also when the plan read
  the service as stopped. One started between the plan and the run used to be left running.
- `bws kill`, and Force stop and Force restart in the window, read once more, just before ending a
  process, whether Windows marks the process critical and what Windows does to each service in it once
  the process dies (its recovery actions). When the process became critical, when either could not be
  read, or when any of those recovery actions differ from what the plan showed, the process is not
  ended and the step says why. It used to go ahead on what the plan had read, however long before.
- `bws kill`, and Force stop and Force restart in the window, refuse to end the process of a service
  that can share its process while Windows does not show this account every service that could share
  one. Windows leaves such a service out of the list without an error, so the plan could name fewer
  services than the ending would take down. The list does not say which process a hidden service
  lives in, so on such a machine every shared process is refused, even one holding a single service.
  The refusal names the services Windows did not show, or says that the list of them could not be
  read. Where an account is shown every service - as an administrator was on the machine this was
  measured on - nothing changes.
- `bws snapshot create` without `--force` no longer replaces a snapshot that appeared under the same
  name while the machine was being read. Two runs started together by a script, naming the file from
  the same second, used to leave only the second snapshot. The second one now says a snapshot is
  already there and writes nothing.
- A snapshot too large for this version to read back - over 64 MB, which a very long note could make -
  is no longer written. It used to be written and announced, and then refused by the same version as
  not a snapshot it wrote. The terminal and the window now say why nothing was written. A path that is
  not a file on a disk, such as `NUL`, is refused as one rather than read.
- A snapshot file that begins with a byte order mark is now refused when a byte in it is not valid
  text, as a file without the mark always was. With the mark, the broken byte used to be read as a
  replacement character, and a comparison reported the damage as a change on the machine.
- A snapshot that says two things about one field that cannot both be true - holds a value for it and
  lists it as not read, or lists it both as refused and as never read - or that holds an entry with an
  empty name, is refused when it is read, naming the entry and the field. Such a file used to be read,
  and the comparison quietly left the field out.
- A comparison now reports a change in the case of a service's launch arguments - `--tenant=ACME`
  becoming `--tenant=acme` - as a change of configuration. The whole launch command used to be
  compared without case, because Windows paths ignore case, and the arguments are read by the
  service's own program, which may not. The path is still compared without case.
- Comparing a snapshot with this machine (`bws snapshot diff --live`, and *Compare with this machine*
  in the window) no longer calls a service removed when Windows still has it but no longer shows it to
  this account - after its permissions changed, for example. Every service the reading lacks is asked
  about by name. One Windows still holds is listed under its own heading as still there and not
  compared, and is not a change of configuration - in `--json` it is in a new `unlisted` list at the
  end of the document. One Windows no longer holds is removed, also when the snapshot was taken with
  administrator rights and the comparison runs without them, where the answer used to be "cannot tell".
- The caveat about fields neither side of a comparison holds now says it applies to at least one entry.
  It used to say no entry was compared on them, also when only one entry lacked them.
- In the window, a comparison that finishes after you have gone to another tab, opened the form for a
  new snapshot or put the comparison away no longer takes the middle of the window back - the line at
  the foot says it finished and was not shown. Saving a snapshot no longer closes a form for a new
  snapshot opened while the first one was being read.
- A query with a pattern that only the slower regular expression engine can run - a lookahead or a
  backreference - now spends about a fifth of a second in it over the whole list, and the entries
  left after that are reported as never checked. Each entry used to have fifty milliseconds of its
  own, so such a pattern could hold `bws list` and the window still for over half a minute.
- In the window, a service that stops or starts again in another process no longer shows the memory
  of the process it had before. A stopped service shows no memory in use, and the panel reads the new
  process's figure, as does the memory column when it is shown.
- After a plan run from the window, the change history - the view and the section in the panel - is
  read again once the System log has had time to record the change, about two seconds later. It used
  to stay as it was until F5, without the change the plan had just made.
- The change history no longer says the System log "has lost nothing since" its oldest record: nothing
  about a log shows it was written without a gap. A log set to be archived when full now says that
  older events may be in archive files, which are not read, instead of being said to overwrite its
  oldest events. `bws history --json` names the log's mode in a new `mode` field at the end of `log`:
  `Circular`, `AutoBackup` or `Retain`, as `Get-WinEvent -ListLog` names it.
- *Not by SYSTEM* in the window's change history no longer includes changes the log recorded without
  an account, which may have been made by SYSTEM. They stay under *All changes*.
- The window's change history sorts by when a change happened rather than by the time as written on
  this machine, so the hour the clocks go back is in order. The exported file writes each time with its
  offset from UTC, so two changes in that hour no longer look like one moment.
- A file whose signature is in an SHA-1 catalogue that Windows finds but cannot verify is now reported
  as a signature that could not be read, with Windows' error number. It used to be reported as not
  signed. A file in no catalogue, or a machine that cannot check SHA-1 catalogues, is still not signed.
- `bws kill`, and Force stop and Force restart in the window, now ask the other services living in the
  same process to stop in an order Windows accepts: a service another of them needs is asked after
  it. They used to be asked in the order of the list, so a service another one still needed was
  refused its stop, ended with the process instead, and the report showed a failed step for it.
- On a machine where services depend on each other in a circle, a plan no longer stops the service
  you asked about twice, or names it among the services that stop with it, and the services outside
  the circle are stopped in an order Windows accepts.
- A restart, a forced one included, no longer starts again a service that somebody else was already
  stopping when its step came and that did not finish stopping in time. Nothing had asked that
  service to stop, so its step now says exactly that, and the service is left as it is rather than
  started at the end of the run.
- `bws kill`, and Force stop in the window, no longer announce that they end a service's process
  when the ordinary stop in front of that step has already worked. The step finds the service
  stopped and ends nothing, and its progress line now says so up front: "end process 5476
  Spooler, if the stop did not work" in a terminal, and the same words under the buttons of the
  window's plan. The report after the run is unchanged.
- The dialogs that save a snapshot or an export, and the one that opens a snapshot to compare, no
  longer start in the folder Windows started the program in - the Windows system folder,
  System32, when it was opened from Explorer - while Windows remembers no folder for the program. They start in your
  Documents folder instead, and once you have saved or opened a file somewhere, Windows remembers
  that folder as before.
- Turning a filter on in the window while the search box ends in a backslash, as a path like
  `C:\Windows\` does, now adds the filter. The backslash used to join the filter to the path as one
  word, so the filter stayed dark, the list searched for text no service has, and a second click
  added the filter again. The box now reads `C:\Windows\\ status:stopped` - two backslashes are one
  literal backslash, so the path searched for is still the one you typed.
- The window opens again when the file that keeps its column layout names the same setting twice,
  as a hand edit or a piece of the file pasted in twice can leave it. Such a file used to stop the
  window from opening at every start until somebody deleted it. It is now treated like any other
  layout file the window cannot read: the usual columns are shown, the file is moved aside rather
  than overwritten, and the line under the list says where it went.

## [0.4.0] - 2026-10-07

### Added

- A plan run from the window can now be left undone, the way a second Ctrl+C leaves one in a
  terminal. After Interrupt has been pressed and the run is still going three seconds later, a
  "Leave the rest undone" button appears to its left: it stops watching the step in flight and puts
  nothing back. It exists for a service that keeps reporting progress and never finishes, which
  used to leave a window that could only be closed from the task manager. Pressing Interrupt twice
  never reaches it.
- When a stop or restart would be refused because other services running on this machine depend on
  the one you picked, the plan offers "Also stop the 2 in the way" under the sentence naming them.
  Pressing it builds the same plan again with those services stopped first, as `--dependents` does
  in a terminal. A force stop refused for the same reason offers the same, and it is the way forward
  from that sheet. Nothing is carried out until you press the button at the foot of the plan, and a
  restart as administrator keeps the choice.
- After a plan that ended a process - `bws kill`, or Force stop in the window - the report says which
  services Windows will start again by itself, how long after the ending and on which failures, as
  their recovery actions say. The step that ended the process is reported done the
  moment it happens, and a service set to restart after a minute was back a minute later with nothing
  on screen saying so. A forced restart that started everything again itself adds nothing.

- `--` ends the switches, so a service whose name begins with a dash can be named:
  `bws show -- -odd`.
- `--timing` gives asking which services depend on each entry a line of its own - "Asked who depends
  on each entry in N ms" - on `list --required-by`, `show`, `snapshot create` and
  `snapshot diff --live`. On a listing that time used to be counted as filtering.

### Changed

- **The file version is the one the file carries itself**, the same one Explorer shows on its
  Details tab. It used to be read the way Windows reads it for display in the user's language, which
  for many Windows files gave a version taken from elsewhere - on the machine this was built on,
  127 files and 382 services, among them every service in `svchost.exe` (10.0.26100.8875 where the
  file says 10.0.26100.8737). **Snapshot files are now schema 6** for this reason alone - nothing
  else in them changed. A comparison between a schema 6 file and an older one does not compare file
  versions and says so in one line, and `snapshot diff --json` carries it as
  `"fileVersionSourceDiffers": true`, the last field of `caveats`. Older versions of the tool refuse a
  schema 6 file by name.
- Every `--json` document is now plain ASCII. A letter outside it is written as a six character
  escape that every JSON reader turns back into the letter, so `bws list --json > file.json` is a
  valid UTF-8 file on a console set to code page 852, where it used to hold bytes no UTF-8 reader
  accepts, and `| ConvertFrom-Json` keeps working whatever the code page. On such a console a
  description holding a typographic quote mark used to break the document outright - Windows wrote
  the mark as a plain double quote, which ended the string early. The values are the same
  once read. A script that searched the raw text for a letter outside ASCII has to read the JSON
  instead. The plan and the snapshot receipt stop escaping the apostrophe and the ampersand. The
  snapshot file itself is unchanged.
- The command lines the tool hands you - on the window's plan sheet, the line to put things back
  after a run, the hint when a disabled service is started - quote a service name that needs it:
  double quotes for a space, single quotes for a name PowerShell would expand inside them, such as
  `MSSQL$SQLEXPRESS`. They are written for PowerShell. A name that begins with a dash comes after
  `--`.
- In the text a person reads - the listing, `show`, `snapshot diff`, a plan - a control character or
  a direction override inside a name, a path, a description or a value from a snapshot file is shown
  as its code point, `<U+001B>`, instead of reaching the terminal.
- **Breaking for scripts reading `--json`:** every word-valued field in the JSON of a plan and of a
  comparison is now spelled the way the listing and the snapshot spell theirs - `"outcome":
  "Succeeded"` beside `"status": "Running"`, where one result used to say `"succeeded"` beside
  `"Running"`. Field names are unchanged. What changed:

  | Field | Before | Now |
  |---|---|---|
  | `action` | `stop`, `start`, `restart`, `setStartType`, `forceStop`, `forceRestart` | `Stop`, `Start`, `Restart`, `SetStartType`, `ForceStop`, `ForceRestart` |
  | `operation` | `stop`, `start`, `setStartType`, `terminate` | `Stop`, `Start`, `SetStartType`, `Terminate` |
  | `reason` | `requested`, `cascade`, `sharesTheProcess`, `restore`, `escalation` | `Requested`, `Cascade`, `SharesTheProcess`, `Restore`, `Escalation` |
  | `outcome` | `succeeded`, `failed`, `timedOut`, `skipped` | `Succeeded`, `Failed`, `TimedOut`, `Skipped` |
  | `skippedBecause` | `alreadyThere`, `earlierStepFailed`, `cancelled`, `processStays`, `nothingToPutBack` | `AlreadyThere`, `EarlierStepFailed`, `Cancelled`, `ProcessStays`, `NothingToPutBack` |
  | `kind` of a warning | `cascade`, `dependentsInTheWay`, `sharedProcess` and the rest | `Cascade`, `DependentsInTheWay`, `SharedProcess` and the rest - the first letter raised on every one |
  | `group` in `snapshot diff --json` | `configuration`, `runningState` | `Configuration`, `RunningState` |

  PowerShell compares text without case by default, so `$step.outcome -eq 'succeeded'` keeps
  working. A comparison that is case-sensitive - `-ceq`, `jq`, most other languages - needs the new
  spelling.
- `snapshot diff --exit-code` ends with 5 only when the configuration differs: an entry added or
  removed, or one set up differently. A service that only stopped or started by itself between the
  two snapshots is still reported, under "Changed" and marked as running state, and no longer makes
  a nightly check fail. `"differs"` in `--json` answers the same way.
- Per-user service copies - the ones Windows makes for each signed-in session, named like
  `CDPUserSvc_1036d1` - are left out of a comparison on both sides and counted in one line at the
  top, and in `"instancesLeftOut"` in `--json`. They come and go with the people signed in, so they
  used to appear as added and removed every time. The template they are made from is still compared.
- A snapshot now records Windows down to the monthly update (`operatingSystemVersion`, for example
  `10.0.26200.9550`) and the language the service manager names things in (`namesLanguage`). The
  comparison says when the two were taken on different updates, when they were taken by different
  accounts, and when the names are in different languages - and then leaves display names and
  descriptions out, instead of reporting every translated one as changed. Snapshots are now schema
  version 5. Files written by 0.3.0 (version 4) are still read and compared, with a line saying they
  do not record the update or the language. A file written by this version is refused by 0.3.0.

- The warning that Windows starts a service again once its process is ended now says when, beside
  every name: "Spooler (5 s later)", or "W32Time (60 s or 120 s later)" when the recovery actions
  name several delays - which of them applies depends on how often the service has failed, and
  Windows does not say. With `--json` this is in the `message` of the warning. No field was added.
- That warning, and the line after a run, also say on which failures Windows starts the service
  again when its recovery actions do not restart it on every one. On the machine this was built on
  that is 190 of the 204 services with a restart in their recovery actions - Print Spooler's restart
  it on its first two failures and do nothing on the third - and the warning used to say "Windows
  starts Spooler again" of every ending. It now
  reads "Spooler (5 s later, on failure 1 or 2 only)", says after how long without a failure the
  service counts from 1 again, and that Windows does not say which failure an ending is. The advice
  to look at `sc.exe qfailure` is gone from these warnings, and from the one about a recovery action
  the tool cannot name, because `sc.exe` does not print the very items they are about.

- Interrupt goes grey once pressed, and the line at the top of the plan says the run was
  interrupted and is finishing the step in flight. Until now pressing it left no trace on the screen.
- Closing the window while a plan is being carried out now shows the same thing as Interrupt and
  says the window closes when the run has ended.
- A run that was interrupted says so when it ends, and says when nothing was put back, instead of
  reading like any run that fell short.
- The line saying which step is running moved under the buttons at the foot of the plan, where it
  has the whole width and no longer wraps beside them.

- A minimised window no longer reads the list of services every second. It reads it again the
  moment it is restored, so the list is current as soon as it is on screen. A window started
  minimised, from a shortcut set to "Run: Minimized", reads it once and then waits the same way.
- Stopping, starting and restarting a service, from the window or with `bws`, no longer waits
  about a quarter of a second longer than the service needs on every step. A service that stops
  in 10 ms is now reported done after a few tens of milliseconds, where it used to be reported
  after about 260, so a restart with a cascade of dependents finishes seconds sooner. The
  `milliseconds` of each step in the JSON of a plan is smaller for the same reason. How long a
  service is given before it is reported as not responding has not changed.
- Reading who depends on each entry - the Required by column, `required:` in a query and
  `bws list --required-by` - asks about several entries at once and takes a fraction of the time
  it did.
- After a plan is carried out, after something is installed or removed, and when a column or a
  query needs something the window has not read yet, the window no longer verifies every
  signature again. It keeps what it already knows about files whose path has not changed and
  verifies only new or changed ones. F5 still verifies everything again, so a file replaced by
  someone else in the meantime shows its new verdict after the next F5.
- The text on the plan sheet is sharper - it is drawn with ClearType like the rest of the window.
  The sheet's shadow looks the same, but it no longer makes the whole sheet redraw with every blink
  of the cursor. Where the window is drawn without the graphics card, as it is over Remote Desktop,
  that cost a third to half of a processor core for as long as the box a name is typed into was
  waiting.
- A plan with more than twenty commands shows them in one field that can be selected and copied,
  instead of a box and a Copy button for every line. *Copy all* still takes all of them. The same
  goes for the way back after a run. A plan over a whole scope opens noticeably faster.
- When a plan touches several entries this machine does not work without, the sheet names them all
  in one sentence instead of one sentence each. On a plan over a whole scope those sentences used
  to push every step off the sheet.
- The plan for a large selection appears sooner. Working out what stopping or restarting it
  involves asks Windows about each entry's dependents once instead of several times, and the
  plan for stopping every service on the test machine appeared in about 100-170 ms instead of
  about 185-275.
- In a query, two bounds on the same number now narrow: `pid:>1000 pid:<2000` is the range
  between them, where it used to mean either and matched everything above 1000. The same goes for
  `memory`. The same field written twice with values is still either - `status:running
  status:stopped`, `pid:4 pid:8` - and a comma still means or, so `pid:<100,>60000` asks for both
  ends outside a range.
- `?` in a query now also finds a field the tool has not read, not only one it was refused - a
  signature on a network share when network paths are not followed, for example. `none` and `any`
  no longer give a confident no about such a field: the entry is counted among the ones the answer
  is unsure about, the way every other value counts it.
- A value that opens with `/` and never closes - `name:/^sql` with the last slash forgotten - is now
  a mistake that says how to close it, where it used to search for the text with the slash in it
  and answer with an empty list. To search for a slash, write `\/svc` or `"/svc"`. While you are
  still typing it in the window, the member is left out rather than marked. An empty `//` is a
  mistake too, where it used to match every entry.

### Fixed

- `bws kill NAME --restart` on a service that shares its process, when asking it to stop was
  enough, ends with exit code 0 and `"completed": true`. It used to end with exit code 3 over a
  machine standing exactly where it was asked to be, because the services sharing the process -
  never stopped, so never started again - were counted as not where you asked. The window's Force
  restart said "The entry is not where you asked" over an empty list for the same reason, and now
  says Done.
- The window no longer writes over a column layout file it said it left alone. A file from a newer
  version, a damaged file that could not be moved aside, and a file another program held open while
  the window started are now left exactly as they are, the window says that changes to the columns
  will not be saved over them, and nothing it does afterwards writes to them. Before, the first
  column moved - or simply closing the window - replaced them with the default layout. A file that
  could not be opened is no longer described as one that could not be moved.
- Export separates the values with the list separator set in your Windows region settings, so a
  double click opens the file in columns where that separator is a semicolon, and a value holding
  the separator is quoted. The sentence after the export also says how many per-user copies went in
  folded into their template's row.
- Restarting as administrator with a very long search no longer loses everything else: the search
  stays behind and the new window says so, while the list, the picked entries and the open plan come
  back. A plan opened from a failure - a force stop offered after a stop gave up - comes back about
  the service that failed, where it used to come back about the row you had picked. And the new
  window finds the picked entries even when it opens under the mouse pointer.
- A search with a mistake in it no longer freezes the list: switching between services and drivers,
  and services appearing or going away, show up under the last search that could be read.
- Escape straight after typing empties the search box, and a restart as administrator carries the
  search as it stands in the box rather than as it stood a moment before.
- The machine overview shows placeholders rather than zeroes when the first reading failed, and a
  number clicked there from the Drivers tab opens the list that holds what it counted.
- F1 on the machine overview no longer opens the help menu under a button that is not on screen.
- A failure the window cannot recover from before it has appeared ends the program with a message
  naming the cause, where it used to leave a program running with no window. A language file beside
  the program that is not a JSON object leaves the window in English rather than stopping it.
- Closing the console window while a plan runs counts as the first Ctrl+C: the tool stops going
  forward and puts back what it took down, in the five seconds Windows gives a program after the
  window closes. A restart closed between its stop and its start used to leave the service stopped.
- `bws snapshot --help` shows the help instead of "There is no snapshot --help", and
  `bws snapshot --json create` works the way `bws --json list` always has.
- `bws show` with a name the session was not shown, and a plan refused before it runs, now say that
  the session has no administrator rights when it has none. A service hidden from such a session used
  to be reported as simply not existing.
- A service whose program sits in a folder only the system may open no longer shows as "file
  missing" when the tool runs without administrator rights. Whether the file is there, its
  signature, its version and its hash are reported as refused ("no access") instead of missing, and
  a snapshot taken that way leaves those fields out of a comparison instead of reporting them as
  changed. In `--json`,
  `binaryOnDisk` is then `null` and named under `unreadable` with the reason, where it used to be
  `false`.
- A driver whose path holds a space and no quotes is looked for under that whole path. A file
  called `C:\Program.exe` used to be taken for it, and the signature and hash then described that
  file instead of the driver.
- A driver path written in the kernel's own form (`\Device\...`) is no longer looked for under
  `C:\Device\`, and a service written as a bare file name (`agent.exe -run`) is looked for where
  Windows looks: System32 first, then System, the Windows folder and the folders on the machine's
  PATH.
- Three more ways of writing a path that leads to another machine - `\\.\UNC\...`,
  `\\?\GLOBALROOT\...` and `\??\UNC\...` - are no longer followed unless `--follow-network` is
  given. A path starting `\\?\` or `\\.\` is followed only when it names a drive letter or a
  volume. As before, such a file is reported as not read, never as missing.
- A file listed only in an older catalogue, one that names its files by SHA-1, is no longer
  reported as not signed.
- "No access" is said only when Windows refused access. Any other failed reading - a service
  removed while it was being read, for example - says "could not be read", and `bws show` gives
  the error code beside it as before.
- A listing no longer fails as a whole when the service manager's answer grows between asking how
  much room it needs and handing it over. It asks again, up to three times.
- A backslash inside a regular expression now reaches it. `name:/a\?/` matched every entry, because
  the question mark lost its backslash before the expression was read, and `path:/C:\\Windows/`
  matched nothing.
- A comma inside a regular expression no longer cuts it in two: `name:/^w{2,}/` works.
  `name:/a/,/b/` is still two expressions.
- A path pasted into the search - `C:\Windows\System32\svchost.exe` - is searched for instead of
  being refused as a field called C.
- Turning a filter off in the window when the box holds `status:running,stopped` takes only that
  value out and leaves `status:running`. It used to empty the box, and the Running filter went dark
  with it.

- A plan over a selection that includes an entry this machine does not work without - stopping
  a whole scope, for example - asked for a name to be typed, and typing it changed nothing: the
  button stayed off. Such a selection cannot be carried out, and the sheet now says so, with the
  entries named above it and a sentence saying to deselect them or deal with each one on its own.
  A plan for one such entry still asks for its name, as before.
- While a plan is being carried out, Escape and the close mark on the sheet no longer put the
  sheet away. Putting it away used to let a second plan be carried out beside the first, after
  which Interrupt and the guard against closing the window followed only the second one. The close
  mark is greyed while the run goes on and says why. A preview or the details of a row asked for
  during a run are refused, with the reason in the line at the bottom of the window.
- A plan that could not be carried out at all no longer reports "Done. All 0 entries are where you
  asked." The sheet says nothing was carried out.
- The list is read again after a plan has run even when the window was in the middle of another
  reading at that moment. The Startup type column used to keep showing the old value until F5.
  F5 pressed while signatures are being verified is carried out once they are done, instead of
  doing nothing.
- After a reading of the list fails once and the next one works, the window says so straight away.
  It used to go on saying it could not read the list until something on the machine changed.
- A force stop no longer ends a process under services that still need it. While services depending
  on the entry are running outside the plan, `bws kill` and the window's Force stop refuse and name
  them. The same goes for running services that depend on anything sharing the entry's process.
  `bws kill NAME --dependents` still stops the dependents as part of the plan, and if one of them
  will not stop, the process is not ended.
- `bws kill NAME --force --dependents` is refused. Its preview listed the dependents as stopping,
  while the run skipped their stops along with the polite one and ended the process under them.
- A force stop asks the entry itself to stop before the other services sharing its process, and asks
  those only if the entry did not stop. A service sharing the process that refused to stop used to
  make the plan skip the entry's own polite stop and end the process at once, and when the entry
  would have stopped on its own, the others had been stopped for nothing. In the JSON of a run, the
  steps not needed are reported with `"skippedBecause": "ProcessStays"`, and the run still counts as
  completed.
- The preview of a force stop names a critical service arriving with `--dependents`, a service
  sharing the process that does not accept a stop, and one that is disabled and could not be
  started again by `--restart`.
- The way back after a force stop includes the services that ended with the process without stopping
  on their own. After `bws kill NAME --restart --force` it used to tell you to stop a service that was
  running before and after.
- After a stop refused because other running services depend on the entry, or because of missing
  rights, the window no longer offers Force stop, which could not help with either.
- The equivalent command of a force stop planned with its dependents includes `--dependents`.
- Restarting a service that takes longer than the limit to stop no longer leaves it stopped. The
  limit - `--timeout`, and "Wait up to" on the plan sheet - now counts time without progress: a
  service that keeps reporting progress is watched for as long as it takes, and one that sits still
  is given up on once the limit has passed since it last moved. The start that brings a service
  back waits for it to finish stopping instead of being refused while it is still stopping.
- A stop asked of a service that is already stopping waits for it instead of failing, and a start
  asked of one still stopping waits for it to stop first and then starts it.
- A service that stops again while starting is reported at once as not started, with its exit code
  and what Windows says about it, instead of after the whole limit as having run out of time.
- The plan to start a disabled service warns that Windows will refuse it, and says how to change
  the startup type first. The plan to start a paused service warns that a start does not resume it.
- The second Ctrl+C during `bws stop`, `start`, `restart` or `kill` takes effect while a step is
  still being waited for, instead of only after it.
- The note under a run that says the manager took longer than `--timeout` to answer appears only
  when the manager really did, not for a step that simply kept making progress.
- The window's reason for offering Force stop after a stop that was given up on no longer names a
  number of seconds that could be wrong. The line under a step being waited for says the limit is
  about progress.
- A force stop is refused when the process is one Windows marks critical, or when a service living
  in it has "restart the computer" among its recovery actions - ending such a process takes the whole
  machine down. It is refused as well when those recovery actions cannot be read.
- The preview of a force stop says when Windows will start a service living in the process again by
  itself once the process is ended, when it will run a program named in a service's recovery
  actions, and when a service has a recovery action of a kind the tool cannot name. In the JSON of a
  plan these are the warnings `RecoveryRestarts`, `RecoveryRunsProgram` and `RecoveryUnnamed`. Until
  now `bws kill` reported such a service stopped while Windows was already starting it again.
- A force stop whose service Windows starts again at once is reported straight away as the process
  ended and the service running again, with its new process, instead of after the whole limit as
  having run out of time. In the JSON of a run that step is `"outcome": "Failed"` with `errorCode` 0.
- Just before the process is ended, a force stop looks at it once more. If a service has started
  inside it since the preview, or a running service outside it has started to depend on something
  inside it, the process is not ended and the step says why.
- Stop pressed before the first step of a restart, or Ctrl+C, no longer starts a service that was
  not running. A run now starts again only what it stopped itself: after an interruption, after a
  stop that was refused, and for a dependent somebody else stopped between the preview and the
  run, the step says "not started, this run never stopped it" and `skippedBecause` in the JSON of
  a run is `NothingToPutBack`. The same goes for a restart of a whole selection interrupted half
  way. A service stopped by somebody else after the preview of its own restart is left stopped,
  and the run says it did not end where the plan wanted it.
- Restarting a service that is not running only starts it, from the window and with
  `bws restart`, and the preview says so - one step and the warning "is not running, so
  restarting it only starts it" (`RestartOnlyStarts` in the JSON). Until now the preview showed a
  stop and a start. A disabled service that is not running is no longer refused with a sentence
  about stopping it - the plan warns that Windows will refuse to start it, the same as a plan to
  start it.
- `snapshot diff` on a snapshot with an empty name in an entry's list of fields nobody read says
  which entry is damaged and ends with code 2, instead of "Object reference not set to an instance
  of an object." and code 1.
- `snapshot create` given a folder instead of a file name says so at once and ends with code 2. It
  used to verify every signature on the machine first and then answer "Access to the path is
  denied."

### Security

- **With administrator rights, the window loads its native libraries only from a folder only
  administrators can change.** The few libraries of the Windows user interface framework that the
  window unpacks before it starts used to be loaded from a folder under the account's temporary
  folder, which other programs can write to. An elevated window now keeps them in
  `ProgramData\BetterWindowsServices` on the Windows drive, a folder it creates with permissions only
  administrators can change and checks at every start, and starts itself a second time to load them
  from there. When that folder cannot be created, can be changed by others or is a link, the window
  does not start and says in a box which folder and what to do. Without administrator rights nothing
  changes.
- **`bws snapshot create --force` replaces only a snapshot.** A file at that path that this version
  cannot read as a snapshot - another program's file, a snapshot from a newer version, anything too
  large or unreadable - is refused with code 2, with or without `--force`, and left exactly where it
  is. It used to be moved aside under a new name so the snapshot could take its place, which took the
  file away from whatever reads it, and a mistyped path in a script running as administrator ended
  with code 0. The refusal now comes before signatures are read, and a very large file there no
  longer ends the command with an out of memory error.
- A window started as administrator under User Account Control writes nothing into your profile: it
  reads the kept column layout as before, but does not save it, create its folder or move a damaged
  file aside, and says so in the line under the list the first time a change would have been saved.
  Programs in your account that run without administrator rights can change where that folder is and
  what is in it. The built-in Administrator account and a machine with User Account Control turned
  off save the layout as before.
- With administrator rights, the window does not read a language file placed beside the program and
  opens in English, saying so in the line under the list when such a file is there. A file beside the
  program is only as safe as the folder it lies in, and its sentences include the plan's warnings.
- A launch command naming `%ProgramFiles%`, `%ProgramData%` or another variable no longer reads
  it from the environment of whoever runs the tool. That environment is the account's own, and an
  elevated window or console inherits it, so a variable set there could make the tool describe,
  sign-check and hash a different file from the one Windows starts. Those names now come from
  Windows itself, the machine's own variables are read as written, and a name the tool cannot
  answer for leaves the file "not read" rather than "missing".
- Neither program runs code named in `DOTNET_STARTUP_HOOKS` any more.
- With administrator rights, the window (in the line under the list) and the command line (on the
  error output) name any .NET setting in the environment that can load code into the program or
  make it write files - a profiler, a trace or dump switch, a diagnostic port, and for the window
  the folder its native libraries are unpacked to. A program cannot switch those off for itself,
  so it says they are there.
- A publisher name is only taken at its word beside a *Trusted* signature. Beside any other verdict
  it is what the certificate claims - a Microsoft file changed after it was signed still carries a
  Microsoft certificate - so it is now shown as "Microsoft Windows (not verified)" in the window's
  Publisher column, its details panel and its export, in `bws show`, and in the listing's signature
  cell ("Tampered (Microsoft Windows, not verified)"). A query such as `!publisher:microsoft` used to
  leave exactly that file out with full confidence. It now keeps it, `publisher:microsoft` leaves it
  out, and both say in a line of their own how many entries were judged on a publisher their
  signature does not prove. `publisher:any`, `none` and `?` answer as before. The JSON and the
  snapshot file still carry the name as the certificate gives it.
- A file that carries its own signature and was changed after it was signed is now reported as
  *Tampered*. It used to come back as *Not signed*, because the tool asked Windows with a setting
  under which a file whose bytes no longer match its signature counts as having none - so
  `signed:tampered` never found anything, and comparing two snapshots showed *Trusted* becoming
  *Not signed*. `signed:no` found the file either way. Verdicts on files nobody changed are the same
  as before.
- What *Trusted* does not mean is said where the fields are described - the window's suggestions,
  the query language page and the README: revocation is not checked, so it means the chain was valid
  on this machine, not that nobody revoked the certificate since.
- The signature, publisher, version and hash of a service's file now come from one opening of the
  file, held so that nobody can change, rename or delete it until all four are read. They used to
  come from up to five separate openings, so a file replaced in between could get one file's verdict
  beside another file's hash. A file another program holds open for writing is now "not read" in all
  three fields with the reason, where only the hash used to say so. The publisher is now the signer
  of the signature Windows actually verified - on the machine this was built on, four drivers
  changed from a vendor's or a test certificate's name to "Microsoft Windows Hardware Compatibility
  Publisher", which is what `Get-AuthenticodeSignature` reports for them. Reading the signatures
  this way is also faster - 17 to 25 percent on that machine.
- A launch path that names a named pipe, a mailslot, a device or a `GLOBALROOT` object is never
  opened, with `--follow-network` or without it - its signature, version and hash say "not read".
  `--follow-network` still lets the tool read a file on a share.

## [0.3.0] - 2026-09-25

### Added

- "Automatic (delayed)" in the startup type menu, and the word `delayed` on the command line:
  `bws start-type <name> delayed`. An entry that belongs to a load order group is refused, with
  the name of the group, because Windows does not let such an entry start late. The Print
  Spooler is one of them.
- Setting a running entry to Disabled says that it keeps running until it is stopped or the
  machine restarts, and offers "Also stop it", drawn in red like "Force stop...". That adds a step
  to the same plan which stops the entry after its startup type is set, so there is one plan and
  one confirmation. On the command line the same is `--stop`, accepted next to `disabled` only.
- Setting a stopped entry to Automatic or Automatic (delayed) says that it starts at the next
  restart of the machine.
- The JSON of a plan carries `delayedAuto` next to `startType`, the same way `bws list --json`
  does, and `alsoStop` for a plan that also stops.
- A Help button in the top right corner, also opened with F1. It opens the query language page
  on the project's website in your browser.
- After the list is exported, the foot of the window says how many entries went into which file.
  The sentence goes away as soon as you change the search.
- "Set startup type" in the row menu, with the same four settings as the action bar.
- Each startup setting in both menus says what it means when you point at it.
- The machine overview says in one sentence what the tool does.

### Changed

- Setting a startup type now also sets or clears the delayed start, the way `sc.exe config`
  does. Before, Automatic on a delayed entry left it delayed and said it was already there.
- The way back after changing the startup type of a delayed entry is now
  `bws start-type <name> delayed`. Before, there was no way back for such an entry.
- When the details panel could not read some of its fields, it now says that F5 reads the
  machine again and the panel tries once more.
- The window starts with the cursor in the search box, so you can type a query straight away. The
  same happens after "Show the list" on the overview. The list of suggestions under the box does
  not open by itself.
- Folding the filters away with the Filters button is remembered, so the window opens the way you
  left it. The first time the window opens, the filters are showing.
- The Description column comes last in the usual columns, so the state and the startup type stand
  next to the name even in a maximised window. A layout you have already arranged keeps its order -
  "Restore the usual columns" under Columns gives you the new one.
- The row menu shows Ctrl+C next to "Copy everything".
- The details panel reads the signature, publisher, file version, file hash, memory and
  "Required by" of its entry when it opens, instead of showing "not read" and asking you to
  turn on a column. While it reads, those lines say "reading...". A file on another machine is
  still not read, and the panel says why.
- The details panel takes a third of the window, between a lower and an upper limit, instead
  of a fixed width. While it is open, the Description column leaves the list, because the
  panel shows the description in full. The column comes back when the panel closes, and your
  choice of columns is kept.
- "What it runs" comes second in the details panel, before "About the entry".
- "Show the list" on the machine overview clears the search box, so it always shows the whole list
  rather than the answer to the last number you clicked.
- On the orphans card of the overview, the second number counts only entries whose file is gone
  and that are not set to start automatically, so the two numbers add up to every missing file.
- The sentence about the number the overview cannot count yet no longer talks about planned work.
- Export offers a file name after the tab you are on: services.csv, drivers.csv or
  services-and-drivers.csv.
- The rules for the filters are in one place, on the Filters button: two filters in one row show
  both, and rows narrow each other. The row labels no longer repeat the same tooltip.
- The row menu names its actions the way the action bar does: "Stop...", "Start...",
  "Restart...", "Force stop..." and "Force restart...". Each still opens a plan first.
- "Show the list" on the machine overview is a blue button, so it is easy to find the first time
  the window opens.
- In the plan panel, the name of the entry stands out in bold in the title and in every step.
- The search box has a magnifier and a lighter fill. Before, it was darker than the window.
- Every text box has a light blue line under it while you type in it. Before, the line took the
  accent colour of your Windows.
- A mistake in the query, or a note about something still being read, no longer takes a line under
  the search box, so the window no longer moves when you start typing. While you are in the box,
  a panel under it shows every message in full, over the filters. When you leave the box, the box
  keeps its red edge and a short form of the message at its right end.
- The column headings are semibold and grey, with a line under them, so they no longer look like
  one more row.
- A button that cannot be pressed has no fill, and one that can has a slightly lighter fill than
  before.
- The state and startup type marks in the list and in the details panel are a little larger.
- Tab in the search box writes the highlighted suggestion, the same as Enter, and keeps the cursor
  in the box - so `sta`, Tab, Tab gives `status:running`. When there is nothing to write, or the
  list shows the example questions, Tab moves on to the next control as before. While an input
  method is still composing a character, neither Tab nor Enter writes a suggestion.
- The list of suggestions opens when you type, not when you only move the cursor with the arrow
  keys or a click. Down still opens it wherever the cursor is.

### Removed

- "Copy display name" and "Copy description" from the row menu. Both are still copied by "Copy
  everything".

### Fixed

- The details panel no longer stays open over the machine overview.
- The numbers on the machine overview light up under the pointer where you can see it.
- Opening the details panel on another entry no longer shows the previous entry's "no longer
  in the listing" notice.

## [0.2.0] - 2026-09-24

First release. What the tool does is described in the [README](README.md).
