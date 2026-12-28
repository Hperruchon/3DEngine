---
id: 1766
title: The test of the screens waits for the trial of a tool
status: Done
phase: P0.567
opened: 2026-12-28
depends-on: []
governed-by: [0289, 0614, 0884]
writes:
  create:
    - tasks/TASK-1766-hollow-screen-test.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/EachScreenTests.cs
    - Client.App.Tests/ShownResults.cs
    - Client.App.Tests/StartScreen.cs
  forbid:
    - Client.App/**
    - Design.Core/**
---

# TASK-1766 — The test of the screens waits for the trial of a tool

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The screen « Creuser » failed sometimes on GitHub and on the PC. The size "Inside 95.2 × 55.2 × 27.6 mm" shows only when the
trial of the tool ends in time, and the test did not wait for the trial.

## Acceptance criteria

- [x] The test waits for each trial of a tool, so it gives the same result at each run.
- [x] The size of the inside that is not made yet stands in the list of the sizes with no answer, as the size of the outside does.
- [x] A failure gives its whole message, and the piece `HollowTool` is now reached by the test.

## Outcome

Status: Done · the commit that closes this task · v0.913

## Method

Self-review: with the wait and the old list, the case failed at the first run; with the new list it passes. The pattern does not take the text of a finished hollow.
