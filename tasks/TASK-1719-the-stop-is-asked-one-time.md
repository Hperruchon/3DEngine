---
id: 1719
title: The test of a stopped motion asks for the stop one time
status: Done
phase: P0.542
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614]
writes:
  create:
    - tasks/TASK-1719-the-stop-is-asked-one-time.md
  modify:
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - tasks/TASK-1719-the-stop-is-asked-one-time.md
  forbid:
    - Design.Contracts/**
---

# TASK-1719 — The test of a stopped motion asks for the stop one time

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

The job of Windows on GitHub was red at v0.856: the stop of the test came after the end of a calculation of about 1 s. The test used `CancelAfter`, whose timer needs a free thread of the pool, and the calculation uses the pool. Each report also started the 10 ms again (a report each 5 ms, measured).

## Acceptance criteria

- [x] The stop comes from its own thread, one time. The test passes many times with 1 to 4 processors.

## Progress

- 2026-12-27 · The run of `d11d8b833` gave "No exception was thrown" in `A_Stop_Ends_The_Work_At_Once`.

## Outcome

Status: Done · the commit that closes this task · v0.859

## Method

Self-review: only the way to ask for the stop changed. The limit of time stays. The old form was not seen to fail on this PC (9 runs), so the cause is probable and not proved.
