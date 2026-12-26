---
id: 1679
title: The wiring on the phone
status: Done
phase: S5.9
opened: 2026-12-26
depends-on: [1678]
governed-by: [0221, 0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1679-the-wiring-on-the-phone.md
  modify:
    - tasks/TASK-1679-the-wiring-on-the-phone.md
    - Client.App.Tests/PhoneTargetTests.cs
    - docs/**
    - eng/test-floor.txt
---

# TASK-1679 — The wiring on the phone

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S5.9 of `docs/design/order.md`. Five touches and no drag make a wire on a display of 360 x 640.

## Acceptance criteria

- [x] The test makes the wire of case 2 with five touches. Each target has 48 units.
- [x] The sheet of the tool hides no part.

## Progress

- 2026-12-26: The test found two faults of the first form: the sheet was over the part, and the line of the guide had 32 units. Both are corrected in TASK-1678.

## Outcome

Status: Done · the commit that closes this task · v0.808

## Method

- Mechanical: the test presses the targets and compares the box of each part with the top of the sheet.
- Weakest: nobody tried it on the real phone.

Self-review: the view goes back at the end of the tool only when the person did not turn it.
