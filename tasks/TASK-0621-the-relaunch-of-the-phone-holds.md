---
id: 0621
title: A run of the relaunch on the S23 Ultra shows the fix of the crash at a start
status: Done
phase: P0.253
opened: 2026-12-20
depends-on: [0620]
governed-by: []
writes:
  create:
    - tasks/TASK-0621-the-relaunch-of-the-phone-holds.md
    - eng/android/relaunch-loop.sh
  modify:
    - tasks/TASK-0621-the-relaunch-of-the-phone-holds.md
    - tasks/TASK-0620-the-tests-of-the-judge-hold-each-step.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - 3DEngine.Android/**
---

# TASK-0621 — A run of the relaunch on the S23 Ultra shows the fix of the crash at a start

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding V141 of the codebase review of 2026-11-08 (high): the program of the phone crashed in native code in run 42433201851,
after Android destroyed the first activity during its start. TASK-0294 (v0.277) made the main function of a stale session wait
and not return (ADR-0079 item 5). No run repeated the relaunch, so each later review kept V141 open. On 2026-12-20 the owner put
the S23 Ultra on the cable and said "let's start".

## Goal

A repeatable relaunch runs on the phone, and its result decides V141.

## Scope (in)

1. `eng/android/relaunch-loop.sh`: start, wait, start again with NEW_TASK and CLEAR_TASK, and read the process and the crash
   buffer of the log.
2. A run of 100 relaunches on the S23 Ultra with the APK of v0.604.

## Scope (out)

- A change of the program of the phone: the run gave no crash.
- A step of the pipeline: each relaunch takes about 6 seconds, and the job of the emulator already destroys the activity.

## Acceptance criteria

- [x] The relaunch reaches the stale session: its line "the main function of this stale session waits" is in the log.
- [x] 100 relaunches on the S23 Ultra give no crash, and the program draws after a relaunch.
- [x] The write-set check and `eng/repo-gates` pass, and continuous integration passes on the branch.

## Outcome

V141 is fixed: 100 relaunches, 20 at each delay of 0.05, 0.2, 0.5, 1 and 2 seconds between the two starts. The stale session
waited in 82 runs (in 18 runs at 0.05 seconds the first session had not started yet), and no run crashed or lost its process.
A screenshot after a relaunch shows the home view of "Start". V143 (the race between the check of the turn and a new create)
gave no crash in the same runs.

## Method

A rotation does not destroy the activity, which is locked to portrait and handles each change of the configuration. A start
with the flags 0x10008000 (NEW_TASK and CLEAR_TASK) does.

Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-20: the script, 100 relaunches on the S23 Ultra (serial R3CW30FFPCP, APK of v0.604), entry v0.605. Records the green
  run of TASK-0620. Closed at v0.605.
- 2026-12-20: run 50610478426 of the branch (`0e825261`) and run 50611184659 of the merge `4123e328` on `main` passed at attempt 1 (TASK-0622).
