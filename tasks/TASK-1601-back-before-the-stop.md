---
id: 1601
title: The test of the emulator waits for the stop of the activity before Back
status: Done
phase: P0.283
opened: 2026-12-25
depends-on: []
governed-by: [0074, 0173, 0208, 0219, 0221, 0275, 0289, 0291]
writes:
  create:
    - tasks/TASK-1601-back-before-the-stop.md
    - eng/android/picker-loop.sh
  modify:
    - tasks/TASK-1601-back-before-the-stop.md
    - Design.Tests/Pipeline/EmulatorLifeCycleTests.cs
    - eng/android/picker-loop.sh
    - eng/android/smoke-emulator.sh
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Core/**
    - Design.Contracts/**
---

# TASK-1601 — The test of the emulator waits for the stop of the activity before Back

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row P0.283 of `docs/design/order.md`. Run 51438539407 failed at attempt 1 on the emulator: "after the picker: the engine drew no
frame in 60 seconds". That commit changed no program, and the cause was not known (ledger entry v0.624). The full log needs a sign-in.
The public report shows that the program wrote no line after the picker: no lost surface, no background and no error.

The idea to test: the script pressed Back before Android stopped the activity. SDL pauses only at the stop, so the same engine
drew on. The script waits for the line of a new engine, which then never comes. The Home key had the same fault (TASK-0531).

## Goal

The cause is known from the lines of a log, and the test does not fail for this cause again.

## Scope

In: a loop that repeats the start, the picker and Back, the wait for the stop, and the lines that the next failure needs.

Out: the program, if the loop shows that it is right.

## Acceptance criteria

- [x] At least 20 starts with Back at once, and 20 with Back after the stop, ran on the emulator of the pipeline.
- [x] The lines of a run show the cause.
- [x] After the correction, 20 starts of 20 draw document 1 with a new engine.
- [x] The smoke test does not call the loop on main.

## Outcome

See the ledger entry v0.643. The idea of "Context" was wrong in one part: the activity stopped after Back, because the key was lost.

## Method

Mechanical: the loop and the wait for the stop.
Judgement: the program does not change, because the log of Android names the lost key, and the program is stopped behind the picker as it must be.
Weakest: nobody read the full log of run 51438539407. In the bad run of the loop, a second Back after 20 seconds did not bring the program
back, and the cause of that is not known.

Self-review: another agent reviewed the first scripts and found 1 high, 1 medium and 1 low finding in them. Each one is corrected. The
loop then changed after its first run. A run on the emulator, and no second review, checked that change.

## Progress

- 2026-12-25: done at v0.643.
- 2026-12-25: main taken at v0.642. The conflict was in `eng/test-floor.txt`: the counts of the two changes are added.
- 2026-12-25: the call of the loop leaves the smoke test.
- 2026-12-25: run 51683988492 refuted a part of the idea: Back came early, the picker stayed and the activity stopped later. The loop
  left that picker open, so its other runs failed and the job reached its 40 minutes. The loop now closes it and tries a second Back.
- 2026-12-25: opened on the branch `p0283-emulator-start`, in the lane S2. The loop and the wait for the stop are written.
