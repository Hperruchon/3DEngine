---
id: 0554
title: A drag of a held body along its free motions
status: Done
phase: R38b2
opened: 2026-12-14
depends-on: [0553]
governed-by: [0007, 0009, 0019, 0022, 0023, 0025, 0026, 0029, 0032, 0034, 0038, 0041, 0072, 0075, 0076, 0077, 0080, 0081, 0082, 0083, 0085, 0086, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241]
writes:
  create:
    - tasks/TASK-0554-a-drag-of-a-held-body-along-its-free-motions.md
    - docs/adr/0241-a-drag-of-a-held-body-along-its-free-motions.md
  modify:
    - tasks/TASK-0554-a-drag-of-a-held-body-along-its-free-motions.md
    - docs/adr/0241-a-drag-of-a-held-body-along-its-free-motions.md
    - docs/adr/0026-intent-layer.md
    - docs/adr/0038-translate-gizmo.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0240-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/README.md
    - 3DEngine.Core/Input/Intents.cs
    - 3DEngine.App/JointGizmo.cs
    - 3DEngine.App/TurnHandle.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.ImageTests/JointGizmoTests.cs
    - 3DEngine.Tests/IntentParityTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0554 — A drag of a held body along its free motions

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

On 2026-12-14 the owner chose the drag of the body itself and "Selected body only" for R38b, and split the row into R38b1 and
R38b2 (ADR-0240, "Context"). R38b1 (TASK-0553) gives the joint gizmo and its drag. On 2026-12-14 the owner said "Start R38b2".

## Goal

A person moves the selected body that a joint holds by a drag of the body itself, along its free motions.

## Scope (in)

1. The handle `Body` of the hit test, for a press on the selected held body that can move (ADR-0241 item 1).
2. The drag of the body: the free square or the free arrow through the point under the press, and the turn of a pivot (item 2).
3. The open findings of the files that this task changes: V242 and V246.

## Scope (out)

- A drag of a body that is not selected, and a drag along a motion of a joint higher in the tree (item 3).
- The rest of V242 (a token that a new command cancels) and V247.

## Acceptance criteria

- [x] A press on the selected body of a slider, of a planar joint and of a pivot takes the handle `Body`; a press beside it, and a
      press on a body whose joint is fixed, take none.
- [x] A free arrow, a free square and the ring come before the body.
- [x] A drag of the body keeps the point under the press under the pointer: a slider moves along its normal, a planar joint in its
      face, and a pivot turns.
- [x] A press on the body that does not move selects, and a drag on it does not orbit, with the mouse and with a finger.
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49307360306).

## Decisions

The owner took the answers of ADR-0240, "Context", on 2026-12-14. The session chose: the body as a handle of the hit test; the
free square before the free arrow; the projection through the point under the press; the turn of a pivot by its body; the ring
for the turn of a planar joint. The owner can change these choices.

## Method

Mechanical: the history lines and the index rows of ADR-0026, 0038, 0199 and 0240; the counts of the tests.
Judgement:  which press takes the body; the point of the projection; the turn of a pivot by its body.
Weakest:    no person dragged a body in the window or on the phone; the tests drive the functions and the intent machine only.
Self-review: the diff of the host and of the two drags. The turn drag comes before the move drag, so the body of a pivot
            turns; a body press reads the pick only for a body that can move. Injection 5 was not caught at first, because the
            ray left the small square of the test; a larger square now catches it. 10 of 10 were caught.

## Progress

- 2026-12-14: opened. The owner said "Start R38b2".
- 2026-12-14: run 49307360306 of `179121fe` passed each of its 7 jobs in attempt 1. Done at v0.538.
