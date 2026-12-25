---
id: 0286
title: The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step
status: Accepted
topic: Assembly
date: 2026-12-20
supersedes: []
superseded-by: []
amends: [0265]
amended-by: []
affects:
  - Design.Core/CommandBus.cs
  - Design.Core/Features/FrozenState.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Tests/Commands/MakeIndependentTests.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/MakeIndependentTests.cs
notes: Phase P0.266, TASK-0634. Register entry R-0103.
---

# ADR-0286 — The owned kernel builds a body of MakeIndependent from the sketches and the datums at its step

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

R-0103: ADR-0265 item 2 builds the frozen body from the steps in effect before the step, but the owned kernel read the points of
a sketch and the frames of the datums as they are now. A `MoveSketchPoint` on the sketch of the source after the step changed the
kernel solid of the frozen body (a square of 10 became 20 wide), and the backend kept the old shape under its geometry key. The
register gave two exits: the kernel reads the state before the step, or the command refuses such an edit. A refusal stops an
edit of the source, which is the purpose of an independent copy, so this ADR takes the first exit.

## Decision

1. At the commit of a `MakeIndependent`, the bus records the sketches and the frames of the datums of the Document, with the
   place of the entry in the log as the key, as it records the placements of a step (ADR-0193 item 9). The type is
   `FrozenState`, internal to `Design.Core`. `Design.Contracts` does not change.
2. The feature list of a Document keeps that state for each `MakeIndependent` step in effect, and the graph gives it
   (`FeatureGraph.Frozen`).
3. The owned kernel builds the frozen body with the sketch of each extrude and the frame of each datum from that state. An origin
   plane does not move. A sketch or a datum that the state does not hold reads as it is now.
4. A replay and an open commit the same steps in the same order through a bus, so they record the same state. A log with no
   Document (`FeatureGraph.Of(log)`) has no frozen state and reads the sketches as they are now, as before this ADR.

## Alternatives considered

- Refuse a sketch edit that a frozen body reads. It keeps the source fixed after each copy is made independent.
- Replay the sketch commands of the log to the step. It needs the handlers and a backend for each read.
- Keep the state in the command payload or the Document. It changes the public shape of `Design.Contracts`.

## Consequences

- Each `MakeIndependent` holds references to the sketch records and the datum frames of that moment. The records are immutable,
  so the cost is two dictionaries for each such step.
- The test of R-0103 moves two points after the step, checks the backend and the kernel, then an Undo and a Redo of the move,
  then an open of the file.

## History

- 2026-12-20 · TASK-0634 · Accepted.
- 2026-12-25 · TASK-0657 · No change of a decision. The code moved from the command bus to `Design.Core/HistoryKinds`, so `affects` names it.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
