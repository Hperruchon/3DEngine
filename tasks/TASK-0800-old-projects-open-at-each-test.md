---
id: 0800
title: Old projects open at each test with the same design
status: Done
phase: P0.273
opened: 2026-12-25
depends-on: [0646]
governed-by: [0275, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-0800-old-projects-open-at-each-test.md
    - Design.Tests/Persistence/OldProjectTests.cs
    - Design.Tests/Persistence/OldProjectContent.cs
    - testdata/projects/**
  modify:
    - tasks/TASK-0800-old-projects-open-at-each-test.md
    - eng/quick-check/slow-tests.txt
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-0800 — Old projects open at each test with the same design

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.273 of `docs/design/order.md`, and W1 of `docs/design/annex.md`, section 3. No test opens a project file that an older version
wrote. Each present test writes its file and reads it with the same code. So a removed command, or a changed result, stays silent.
Rows P0.274 and P0.287 change the saved file, and they wait for this test.

## Goal

A test fails when a project of an older version does not open, or when its design changes.

## Scope (in)

- Project files that the program of v0.622 wrote: the bookcase, the lamp, the modules, and projects with each other command, an undo of each kind of record, and faults.
- The design that v0.622 read from each file, stored beside the file.
- A test that opens a copy of each file and names each difference.
- The setting `ENGINE_OLD_PROJECTS`: the same test on copies of the projects of the owner, on the PC only.

## Scope (out)

- The answers of the checks (screw, tool, gap). Milestone 1 changes them on purpose.
- The projects of the owner. The folder has no name yet.
- A form for an accepted change of an old design. The owner accepts such a change, and the version that makes it then stores the new design.

## Acceptance criteria

- [x] Each stored project opens on Windows and Linux (run 51683880108, first form) with the same bodies, names, places, volumes, boxes, triangles, joints and faults.
- [x] A removed command handler makes the test fail, and the message names the file and the step.
- [x] The files of v0.622 hold each command of the catalog of v0.622.
- [x] An open changes no byte of a file.

The proof on macOS, and of the last form on the three systems, is the run of `main` after the merge (ADR-0290).

## Outcome

Status: Done · v0.634. See the ledger entry v0.634.

## Method

Mechanical: the program of v0.622 wrote the eight projects and the designs in a folder outside the repository, from `git archive d617d28f`.
Judgement: the design holds no answer of a check, because milestone 1 changes these answers on purpose. New information is no
difference. A stored design keeps each default value, so a lost value cannot look like new information.
Weakest: a part of the design that no query gives, or a combination of commands that no file holds. The correction of v0.631 is such a case.

Self-review: another agent read the row, the sheet and the diff, two times. The first review gave 2 high, 4 medium and 4 low findings, and
each one is corrected. The second one gave 6 low findings. Four are corrected. Two stay: no stored screw has a fault, and no file has the undo
of a group that failed (ADR-0190).

## Progress

- 2026-12-25: opened on the branch `p0273-old-projects`.
- 2026-12-25: another agent reviewed the first form: 2 high, 4 medium and 4 low findings. The second form corrects each of them.
- 2026-12-25: `main` at v0.633 taken in. The count of the tests was the only conflict.
- 2026-12-25: the second review found no fault of medium or higher. Done at v0.634.
