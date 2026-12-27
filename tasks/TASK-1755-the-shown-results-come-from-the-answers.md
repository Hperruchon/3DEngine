---
id: 1755
title: The common test of the screens compares each shown number and each shown "good" with the answers
status: Done
phase: P0.561
opened: 2026-12-27
depends-on: [1752]
governed-by: [0289, 0614, 0824, 0884]
writes:
  create:
    - tasks/TASK-1755-the-shown-results-come-from-the-answers.md
    - Client.App.Tests/ShownResults.cs
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/EachScreenTests.cs
    - Client.App.Tests/StartScreen.cs
    - eng/quick-check/slow-tests.txt
    - Design.Tests/Governance/UiLibraryGateTests.cs
    - docs/adr/0027-text-and-panels.md
  forbid:
    - Design.Contracts/**
---

# TASK-1755 — The common test of the screens compares each shown number and each shown "good" with the answers

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The owner asked for this on 2026-12-27. A new screen that shows a result gets a common check, with no test code of its own.

## Acceptance criteria

- [x] Each number with a unit on a screen comes from an answer or a parameter, after the common rounding and change of unit.
- [x] Each "good" on a screen comes from an answer. The three other words are not compared, because only a false "good" lets a bad part through.
- [x] An old "good" or an old number that stays after a change of the design fails.
- [x] A new screen enters with no change of the test.
- [x] The class runs in about 110 seconds, of which 52 are true calculations. It stands in the list of the slow tests, so it runs only when its files change.
- [x] The governance tests pass. `UiLibraryGateTests` permits this one test file, and ADR-0027 item 8 says so.

## Progress

218 cases pass, in 1 min 9 s to 1 min 59 s. The first form of the class took 42 s. About 52 s are true calculations.
Three planted faults fail: a wrong factor (2 cases), a forced "good" (2 cases), an old answer kept (16 cases).
Open: the check reads the letters from the fonts of the library. ADR-0027 item 8 permits its name in two folders of the
product only.

## Outcome

Status: Done · the commit that closes this task · v0.903

## Method

Self-review: the first form did not see an old answer that was not good at the start. Now all answers are good before the
screen opens, and then none is good. The product files are restored after the planted faults. A calculation that never ends,
a mark without text and a swapped field with the same number are not seen.
