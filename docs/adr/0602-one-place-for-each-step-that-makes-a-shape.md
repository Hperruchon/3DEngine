---
id: 0602
title: One place for each step that makes a shape
status: Accepted
topic: Geometry, feature graph
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/ShapeSteps/**
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Features/Regeneration.cs
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Core/Sketch/DatumResolver.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/Queries/MeasureCurve.cs
  - Design.Tests/Features/ShapeStepTests.cs
enforced-by: Design.Tests/Features/ShapeStepTests.cs
notes: Phase P0.288, TASK-1203. It moves code and changes no answer, no event and no saved form.
---

# ADR-0602 — One place for each step that makes a shape

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Sixteen commands make a shape:

- the first shapes: box, cylinder, cone, sphere, torus, STL file and extrude;
- the moves: translate and rotate;
- the cuts and the joins: subtract, union, intersect and hole;
- the copies: instance, pattern and independent copy.

Fifteen files asked for the type of the step. Some asked for one type, and others had a list of almost all types. An author who forgot a list got a
wrong rebuild, a wrong plane or a wrong volume, and often no error. Milestone 3 adds a chamfer (row B3.1).

## Decision

1. **The step.** `ShapeStep` in `Design.Core/ShapeSteps/` holds each thing that the engine asks of a step. It has five groups: the line in the list,
   the rebuild, the shape, the planes and the volume. Each member is abstract, so a step with a missing part does not compile. A step has one class.
2. **The list.** `ShapeStepList.All` has one line for each step: its command, its class, and the command that changes its size. `ShapeStepList.Of`
   gives the step of a command, or null for a command that makes no shape. Its order has no effect.
3. **The families.** `FirstStep` makes a body from no other body, and `LaterStep` makes one from other bodies. They give the answers that follow from
   this fact, and a step cannot change them. Smaller families hold the code that two or three steps share: a move, a pair, a curved surface, a shared shape.
4. **The walks stay.** `KernelProjection`, `Regeneration`, `DatumResolver`, `CutMass`, `MeasureCurve` and `FeatureList` keep their walks, their stores and
   their order. They ask the step for its answer. `KernelWalk` holds one state of the Document, so the frame of the recursive walk stays small.
5. **No other question.** No file outside the folder asks for the type of the command of a step. The handler of a command can cast to it. A command that makes no
   shape is not a step: `PlaceBody`, `RemoveBody`, `CreateDatum`, `CreateSketch` and the commands that change a size or a distance.
   One question stays: some files ask if the kind of a body is the kind of a mesh file (R-0500).
6. **The extrude.** `ShapeStep.Profile` gives the `ExtrudeCommand` whose sketch and distance make the shape. A walk that needs a sketch asks for it, and
   not for the type of the step.

## Alternatives considered

- **Members with a default answer.** A new step is shorter, but a forgotten part gives a silent wrong answer. This is the fault that the row removes.
- **One interface for each group.** A step then says which groups it has. A forgotten interface compiles, so it has the same fault.
- **One step object with the command as a parameter.** Each member then has a cast. A small object for each question costs less than one boolean.

## Consequences

**Good:** a new step needs its command, its handler, one class and one line. The compiler names each missing part. The files of the walks lose about
900 lines.

**Bad:** a new step must answer 14 or 15 of the 25 parts, also when the answer is "none". A smaller family leaves fewer.

**Limits:** the window still compares the kind of a step in the answer of a query, such as `Extrude` or `Translate`. It reads a text and not a step, so
the gate does not refuse it. The gate reads the form of the code. It does not find a comparison with a constant, or a table of names.

## History

- 2026-12-25 · TASK-1203 · Written.
