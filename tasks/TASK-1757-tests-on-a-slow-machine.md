---
id: 1757
title: The tests of the window end in time on a slow machine
status: Done
phase: P0.562
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0884]
removed-tests: [Client.App.Tests.EachScreenTests 1]
writes:
  create:
    - tasks/TASK-1757-tests-on-a-slow-machine.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/EachScreenTests.cs
    - Client.App.Tests/NamedSizesTests.cs
    - Client.App/Ui/Theme.cs
  forbid:
    - Design.*/**
---

# TASK-1757 — The tests of the window end in time on a slow machine

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

GitHub found on v0.903 two tests that fail on macOS because the machine is slow. The app has no fault there. B11.8 also found a line that lost its count with no word.

## Acceptance criteria

- [x] No test of `EachScreenTests` opens all the screens again: the last case also checks that each piece is reached.
- [x] A piece taken out of the list of exceptions makes that last case fail.
- [x] `NamedSizesTests` waits for the part and for the page.
- [x] A line of the window that is drawn whole and has other texts stops the test.

## Progress

- 2026-12-27 · 217 cases pass in 1 min 46 s. The planted fault (`FrameAxes` out of the list) failed the last case.
- 2026-12-27 · Limit: the check of the pieces runs only when all cases run together. A run with a filter does not do it.

## Outcome

Status: Done · the commit that closes this task · v0.905


## Method

Self-review: the diff of the three files was read again, and a planted fault made the last case fail.
