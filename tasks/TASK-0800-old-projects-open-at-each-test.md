---
id: 0800
title: Old projects open at each test with the same design
status: Active
phase: P0.273
opened: 2026-12-25
depends-on: [0646]
governed-by: [0275, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-0800-old-projects-open-at-each-test.md
    - Engine.Tests/Persistence/OldProjectTests.cs
    - Engine.Tests/Persistence/OldProjectContent.cs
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
    - Engine.Contracts/**
    - Engine.Core/**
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

- Project files that the program of v0.622 wrote: the bookcase, the lamp, the modules, and projects with each other command, each undo and each fault.
- The design that v0.622 read from each file, stored beside the file.
- A test that opens a copy of each file and names each difference.
- The setting `ENGINE_OLD_PROJECTS`: the same test on copies of the projects of the owner, on the PC only.

## Scope (out)

- The answers of the checks (screw, tool, gap). Milestone 1 changes them on purpose.
- The projects of the owner. The folder has no name yet.
- A form for an accepted change of an old design. The owner accepts such a change, and the version that makes it then stores the new design.

## Acceptance criteria

- [ ] Each stored project opens on the three systems with the same bodies, names, places, volumes, boxes, triangles, joints and faults.
- [ ] A removed command handler makes the test fail, and the message names the file and the step.
- [ ] The files of v0.622 hold each command of the catalog of v0.622.
- [ ] An open changes no byte of a file.

## Progress

- 2026-12-25: opened on the branch `p0273-old-projects`.
- 2026-12-25: another agent reviewed the first form: 2 high, 4 medium and 4 low findings. The second form corrects each of them.
- 2026-12-25: `main` at v0.633 taken in. The count of the tests was the only conflict.
