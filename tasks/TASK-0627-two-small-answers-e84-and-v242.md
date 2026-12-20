---
id: 0627
title: The answers on E84 and V242, a broken journal and the read of the screws
status: Done
phase: P0.259
opened: 2026-12-20
depends-on: [0626]
governed-by: []
writes:
  create:
    - tasks/TASK-0627-two-small-answers-e84-and-v242.md
  modify:
    - tasks/TASK-0627-two-small-answers-e84-and-v242.md
    - tasks/TASK-0626-on-main-the-judge-starts-at-the-last-green-judge.md
    - Engine.Tests/Persistence/DocumentFileTests.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.ImageTests/JointGizmoTests.cs
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0627 — The answers on E84 and V242, a broken journal and the read of the screws

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Answers 2 and 8 of the owner on 2026-12-20 (TASK-0624), both A.

- E84 (low): when the write of a line succeeds and the flush and the cut both fail, the file can keep the line of a command that
  its client saw rejected. Answer A: break the journal in this case too, so the next command fails.
- V242 (low): a read of the window holds the serial section of the session, so a command of the window waits for it. Answer A:
  start a new read only after an event that changes a shape, a place or a joint.

## Goal

E84: a test holds the broken journal after a failed cut. V242: no read of the window starts again after an event that changes no
shape, place, joint or screw.

## Scope

In: one test for E84, and the key of the read of the screws for V242, one commit for each.

Out: a token that cancels a read when a command comes (a change of `DocumentSession`, not the answer).

## Acceptance criteria

- [x] E84: after a failed write and a failed cut, the journal is broken, the next command is refused with `E-IO-WRITE-FAILED`
  before it writes, and a save is refused with `E-IO-SAVE-FAILED`. An injection that keeps the journal whole fails the test.
- [x] V242: the read of the screws takes the count of `ShapeChanges`, as the travel, the marks and the overlaps do; an event of a
  screw counts.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.611.

## Method

Read `DocumentJournal.Append`, `CommandBus` (the refusal of a broken journal), `DocumentSession.SaveAs`, `ShapeChanges` and the
reads of the frame in `NativeThreeDEngine`.

Self-review: the code of `DocumentJournal` already set `Broken` before the cut; the question of 2026-12-20 said that it did not.

## Progress

- 2026-12-20: opened from answers 2 and 8 of TASK-0624.
- 2026-12-20: E84, the test of the refusals after a failed cut.
- 2026-12-20: V242, the key of the read of the screws; entry v0.611. Records the green run of TASK-0626. Closed at v0.611.
- 2026-12-20: the ledger entry v0.611 said by error that a review is due; the gate counts product milestones only.
- 2026-12-20: run 50623871119 of the branch (`ba8ab4cd`) passed at attempt 1; merged to `main` at `34dda2ee` (TASK-0628).
