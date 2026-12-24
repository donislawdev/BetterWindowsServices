# Security

## Reporting a vulnerability

**Please do not open a public issue for a security problem.**

Use GitHub's private vulnerability reporting on this repository: go to the **Security** tab
and choose **Report a vulnerability**. That gives us a private thread, and it needs no email
address from either of us.

## What is supported

Only the latest release - the one the Releases page marks as *Latest*. A fix goes into the next
release rather than into an older one.

## What to expect

**This is a one-person project.** Saying so is more useful than a promise nobody would keep:
expect a first reply within about a week, and expect it from one person who may be busy.

If a report is valid, the fix and the credit both happen in the open once the problem is
closed. If a report describes something already known and deliberate, you will get the
reasoning rather than silence - see the scope below.

## Scope

This tool reads the Windows service control manager and changes services through a plan. It
runs with whatever rights the person running it has, which on a server is usually
administrative.

**In scope**, and worth reporting:

- Anything that makes the tool change a service nobody asked it to change.
- Anything that makes it write outside the file the operator named.
- Anything that makes it reach off the machine it is running on.
- Anything that makes it execute a program, load code, or interpret data as code.
- A crash, a hang, or a wrong answer caused by a malformed snapshot file, a query, or a
  service registered on the machine with an unusual configuration.
- Anything that lets an AI assistant change a service without a person pressing the button in the window,
  ask for or read more than the choice under *AI assistants* allows, or put a plan on the screen that says
  something else than what the button does.
- A reading reported as complete when part of it was refused. A tool that hides a refusal is
  worse than one that fails.

**Out of scope**, deliberately, and each of these is a decision rather than an oversight:

- **Anything that requires administrative rights on the machine to begin with.** Somebody who
  can already replace this executable does not need a vulnerability in it.
- **The tool doing what it was told.** Stopping a service is the point of the program.
- **Signature verification as a trust decision.** The tool reports what Windows says about a
  binary's signature. A signed binary can still be hostile, and this tool does not claim
  otherwise.
- **Memory use and start-up time.** Those are budgets, tracked as such, not security issues.
- **An AI assistant that may run commands in a terminal or use the mouse.** It can do what the person at
  the computer can, with this program or without it. The choice under *AI assistants* limits what an
  assistant does through `bws mcp`, and any program running as the same account can change that choice, as
  it can change any file of that account.
- **The `--follow-network` switch reaching a network path when explicitly asked.** It is off
  by default for exactly this reason, and turning it on is a deliberate act.

**Code running as the same account without elevation**, trying to reach the elevated tool, is
handled as defence in depth rather than as a promise. Microsoft does not treat User Account Control
as a security boundary, so neither does this project - but the tool is meant to run elevated on
servers, and what is cheap to close is closed. Reports in this area are welcome. Two things are
known and not closed, and both are described in the README under *Honest limits*: a .NET profiler
or diagnostic setting in the account's environment is named by an elevated session rather than
refused, because a program cannot switch those off for itself, and an elevated window saves its
settings - the column layout, recent searches and the chosen language - into the account's profile,
whose location the account chooses. The native
libraries the window unpacks before it starts are kept, when it runs elevated, in a folder only
administrators can change, and the window does not start when that folder cannot be trusted.

A fuller version of the same boundary, including what the project deliberately does not
protect, is kept with the project's own documentation.
