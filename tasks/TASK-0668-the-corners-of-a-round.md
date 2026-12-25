---
id: 0668
title: The rounds of one step meet at a corner
status: Done
phase: B3.3
opened: 2026-12-25
depends-on: [0666]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0048, 0057, 0058, 0060, 0070, 0076, 0083, 0089, 0112, 0143, 0180, 0181, 0191, 0198, 0206, 0239, 0240, 0242, 0245, 0247, 0259, 0262, 0263, 0265, 0269, 0270, 0271, 0272, 0275, 0279, 0286, 0288, 0289, 0290, 0291, 0301, 0304, 0602, 0606, 0607]
writes:
  create:
    - tasks/TASK-0668-the-corners-of-a-round.md
    - Design.Core/ShapeSteps/BallCorner.cs
    - Design.Tests/Rounds/CornerTests.cs
  modify:
    - tasks/TASK-0668-the-corners-of-a-round.md
    - Design.Core/Commands/EdgeCutHandler.cs
    - Design.Core/Export/StepExport.cs
    - Design.Core/Export/StepRings.cs
    - Design.Core/Queries/CutMass.cs
    - Design.Core/ShapeSteps/BallCorner.cs
    - Design.Core/ShapeSteps/CutSection.cs
    - Design.Core/ShapeSteps/EdgeCut.cs
    - Design.Core/ShapeSteps/EdgeStep.cs
    - Design.Core/ShapeSteps/RoundStep.cs
    - Design.Core/ShapeSteps/SquareEdge.cs
    - Design.Kernel/Brep.cs
    - Design.Kernel/KernelSolid.cs
    - Design.Tests/Export/StepExportTests.cs
    - Design.Tests/Rounds/CornerTests.cs
    - Design.Tests/Rounds/RoundTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0304-the-round-of-an-edge.md
    - docs/design/lane/done.json
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Rounds/Cases/**
    - Design.Contracts/**
    - Design.Mechanics/**
    - testdata/**
---

# TASK-0668 — The rounds of one step meet at a corner

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.3 of `docs/design/order.md`. B3.2 refuses two edges with a common corner, so nobody can round a whole box. The owner opened rounds that meet in a
square corner, with one radius.

## Goal

`RoundEdges` takes edges that meet: two edges end on a mitre, and three edges end on an eighth of a ball.

## Scope (in)

- The mitre and the ball in the solid, in the true volume and in the STEP file, and ADR-0304 item 10.
- The cases of B3.3 in `corners.json`.

## Scope (out)

- Two radii at one corner, and an edge that ends at an earlier round. They stay refused (RND-41, RND-52, RND-54).
- The window, `SetRound` and `RemoveFeature`: B3.4.

## Acceptance criteria

- [x] A box of 100 x 60 x 30 mm with 12 rounds of 3 mm has 178,568.28 mm³ true, and the volume of its facets is in the interval of RND-24.
- [x] The STEP file of this box holds 6 planes, 12 cylinders and 8 balls, and its shell is closed.
- [x] A turned body with two or three rounds or chamfers at a corner goes to a STEP file with a closed shell.
- [x] The rounds and the balls follow a new size of the box, and they come back from a file.
- [x] A hollow in the ball refuses the step.
- [x] No check gives a word "good" from the face of a ball.
- [x] Each old project opens with the same design, and the determinism hash does not change.

## Method

The cases were written before the code, and no case changed. The true volume has a second judge, which adds columns of matter in random boxes. The ball that the
kernel puts in place is compared with the ball of a boolean, digit for digit. Twenty-five planted faults of twenty-five make a test fail. Four passed first, and each one
got its test. Ninety turned rectangles with random angles, places and sizes went to a file with a closed shell. This run is not in the tests.

Weakest: the STEP file on a turned body, where the rounding of a double decides if a curve is a true one.

Self-review: another agent read the diff and found one high finding: a turned body with two or three edges at a corner gave no STEP file. The file now joins the
corners that are one point of a double. A second look at this correction found one medium finding, a lost blind hole, and one low
finding in ADR-0304. Both are corrected.

## Progress

- 2026-12-25: opened on the branch `b3-3-corners`, from main at v0.683. The mitre, the ball, the true volume and the STEP file.
- 2026-12-25: a test found an open shell in the STEP file of a turned body with a ball. The fast way for the ball is now for exact directions only.
- 2026-12-25: the finding of the review is corrected. `ChamferEdges` had the same fault since v0.672.
- 2026-12-25: the count of the tests is corrected: 32 more, not 33.
- 2026-12-25: the second look found that the file still accepted a body that lost a blind hole of no size. It is refused now, with a test.
- 2026-12-25: rebased on main at v0.689 (67493424), as v0.690. Main had the same method `KernelSolid.Apart`, so the one of this task is gone. The task is Done.
