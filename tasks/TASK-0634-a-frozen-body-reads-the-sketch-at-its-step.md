---
id: 0634
title: The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step
status: Done
phase: P0.266
opened: 2026-12-20
depends-on: [0633]
governed-by: [0004, 0006, 0015, 0020, 0021, 0028, 0031, 0033, 0035, 0037, 0039, 0045, 0054, 0058, 0059, 0076, 0083, 0089, 0112, 0143, 0153, 0179, 0180, 0181, 0185, 0188, 0190, 0191, 0193, 0194, 0197, 0198, 0204, 0226, 0227, 0228, 0231, 0232, 0235, 0245, 0246, 0254, 0255, 0262, 0263, 0265, 0275, 0277, 0279, 0281, 0286]
writes:
  create:
    - tasks/TASK-0634-a-frozen-body-reads-the-sketch-at-its-step.md
    - docs/adr/0286-a-frozen-body-reads-the-sketch-at-its-step.md
    - Design.Core/Features/FrozenState.cs
  modify:
    - tasks/TASK-0634-a-frozen-body-reads-the-sketch-at-its-step.md
    - tasks/TASK-0633-a-gate-follows-each-value-to-a-code.md
    - Design.Core/CommandBus.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Features/KernelProjection.cs
    - Design.Core/Sketch/FeatureGraph.cs
    - Design.Tests/Commands/MakeIndependentTests.cs
    - docs/adr/0265-an-instance-becomes-independent.md
    - docs/adr/README.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Design.Contracts/**
---

# TASK-0634 — The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0103: a `MoveSketchPoint` on the sketch of the source after a `MakeIndependent` changed the kernel solid of the frozen body,
and the backend kept the old shape. The roadmap order had no row, so the owner said "next" on 2026-12-20 and this task took the
first open register entry with no change of `Design.Contracts`.

## Goal

The owned kernel and the backend give the same frozen body after a later edit of the sketch of the source.

## Scope

In: the record of the state at the step in the bus, its path through the feature list and the graph, its use in the kernel,
ADR-0286 and one test.

Out: a refusal of the edit, and a log with no Document.

## Acceptance criteria

- [x] After two moves of the points of the sketch, the backend and the kernel give the box of 10 by 10 for the new body, and the
  source is 20 wide.
- [x] An Undo and a Redo of the last move, and an open of the file, give the same body and the same solid.
- [x] The test fails before the change, and fails again when the feature list does not keep the state.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.618.

## Method

Read `KernelProjection.FrozenSolid`, `FeatureList`, `FeatureGraph`, `CommandBus.PlacedBy`, `MakeIndependentTests` and
ADR-0265. The test first failed with a kernel box of 100 to 120 against the backend box of 100 to 110.

Self-review: the state holds all sketches and datums of the Document at the step, not only the ones that the body reads. The
records are immutable, so this costs two dictionaries of references for each step.

## Progress

- 2026-12-20: opened from R-0103, written, proved by injection, and closed at v0.618.
- 2026-12-20: run 50681502716 of the branch (`80678e16`) failed at attempt 1 (the artifact of the determinism hash of the macOS gate timed out at upload) and passed at attempt 2; merged to `main` at `a9e85f62` (TASK-0635).
