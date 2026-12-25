---
id: 0656
title: Each step of a saved project records the version of the app
status: Done
phase: P0.274
opened: 2026-12-25
depends-on: [0800, 0654]
governed-by: [0002, 0004, 0006, 0007, 0015, 0016, 0018, 0019, 0020, 0021, 0024, 0025, 0028, 0029, 0031, 0033, 0037, 0045, 0072, 0083, 0092, 0127, 0153, 0155, 0158, 0159, 0160, 0161, 0179, 0185, 0188, 0190, 0191, 0193, 0194, 0197, 0198, 0204, 0205, 0211, 0220, 0223, 0226, 0227, 0228, 0231, 0232, 0235, 0242, 0249, 0251, 0254, 0255, 0262, 0263, 0265, 0275, 0277, 0281, 0286, 0289, 0290, 0291, 0296]
writes:
  create:
    - tasks/TASK-0656-each-step-records-the-version-of-the-app.md
    - docs/adr/0296-each-step-records-the-version-of-the-app.md
    - Design.Tests/Persistence/AppVersionTests.cs
  modify:
    - tasks/TASK-0656-each-step-records-the-version-of-the-app.md
    - Directory.Build.targets
    - Design.Core/Persistence/EntryCodec.cs
    - Design.Core/CommandBus.cs
    - Design.Core/Hosting/DesignHosting.cs
    - Design.Api.Http/DesignHost.cs
    - Design.Cli/Cli.cs
    - Client.App/LocalSessionHost.cs
    - Design.Tests/History/GroupHistoryTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - Client.App.Tests/PhoneFilesTests.cs
    - testdata/projects/README.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/adr/0015-command-log-persistence.md
    - docs/adr/README.md
    - docs/CURRENT-STATE.md
    - docs/roadmap.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
  forbid:
    - Design.Contracts/**
    - Client.App/SessionScreen.cs
    - testdata/projects/*.3de
    - testdata/projects/*.json
---

# TASK-0656 — Each step of a saved project records the version of the app

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.274 of `docs/design/order.md`, and W2 of `docs/design/annex.md`, section 3. The later rows change the commands. A fault in an old
project must name the version of the app that wrote the step.

## Goal

Each step that a host writes in a saved project records the version of the app, and nothing else of the file changes.

## Scope (in)

- The member `app` of the line of a step, and its text from the build (ADR-0296).
- The hosts of the PC, of the phone and of the command line.

## Scope (out)

- A reader of the member, and a place for it in the window. No function needs it now.
- The contracts and `SessionScreen.cs`.

## Acceptance criteria

- [x] An old file opens with no byte changed, and a new step changes no old byte.
- [x] The build of v0.622 opens a new file and gives the same design.
- [x] The determinism hash does not change.

## Outcome

Status: Done · v0.649. See the ledger entry v0.649.

## Method

Mechanical: the hosts pass the text, and the line of a step holds it.
Judgement: the contracts and the readers do not change, because no function needs the version now. The three assemblies with a host hold the text:
the gates refuse a source that the build makes, and they refuse reflection in `Design.Core`.
Weakest: the mark `.modified`. No test holds it. A build before and after the first commit of this task shows it by hand.
The proof with v0.622 used the command line of `d617d28f` in a temporary worktree, which is removed. The old projects got the member by a
script and one new step by the new command line. The part references give no body, so their STL export stops with the same answer in the two files.

Self-review: another agent read the row, the sheet and the diff one time. It found 2 medium and 5 low findings, no critical and no high one, and it
accepts ADR-0296 after corrections. Each finding is corrected: the test compares the commit with git, the cost of a build is stated, a message of git and a
setting of git do not change the mark, a repository with no commit gives `unknown`, and two texts are more exact.

## Progress

- 2026-12-25: opened on the branch `p0274-app-version`, from main at v0.646.
- 2026-12-25: the member, the text of the build, the tests and ADR-0296. The review of another agent is corrected.
- 2026-12-25: the build of the first commit has no mark, and the build with changed files has it. Done at v0.649.
