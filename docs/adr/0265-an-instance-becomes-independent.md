---
id: 0265
title: MakeIndependent gives an instance the shape of its source at the step, which the owned kernel builds from the steps before it
status: Amended
topic: Assembly
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: ['0286', '0609']
affects:
  - Design.Core/Commands/MakeIndependentCommand.cs
  - Design.Core/Commands/MakeIndependentCommandHandler.cs
  - Design.Core/Commands/InstanceFollow.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/KernelProjection.cs
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Commands/MakeIndependentTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
  - Design.Core/ShapeSteps/**
enforced-by: Design.Tests/Commands/MakeIndependentTests.cs
notes: Row P20b, TASK-0581. Q2 A of 2026-12-18 asked for MakeIndependent. The session took the recommended option of each choice in the loop of the owner of 2026-12-18.
---

# ADR-0265 — MakeIndependent gives an instance the shape of its source at the step, which the owned kernel builds from the steps before it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner chose on 2026-12-18 (Q2 A) the commands `AddInstance` and `MakeIndependent`. P20a (ADR-0262) gives the instance, and
its item 5 keeps `MakeIndependent` for row P20b, whose ADR decides how the owned kernel builds a frozen shape again. The owned
kernel builds each solid from the steps in effect now (ADR-0058), so a body whose shape must not follow a later step needs a
rule. No field of `Design.Contracts` changes.

## Decision

1. **The command.** `MakeIndependent` takes a live instance. It consumes the instance and creates a body with the identifier of
   the command, at the placement of the instance, with the name, the visibility and the role of the instance. The new body is
   not an instance: it has no source, and each command takes it as it takes a body. A later edit of the source changes the
   source and its instances only. A body that is not live gives `E-GEOM-BODY-NOT-FOUND`; a body that is not an instance gives
   the new code `E-INSTANCE-EXPECTED`; an instance whose source is gone gives `W-INSTANCE-SOURCE-GONE` as the refusal.
2. **The frozen shape.** The new body takes the geometry key of the instance at the step, which is the key of the shape of the
   source then, so the backend needs no new solid. The owned kernel builds the shape of the new body as the shape of the
   instance in the graph before the step: `FeatureGraph.Before(place)` sees only the steps in effect before the place. A
   creator, a consumer, a datum, a size of `SetBoxSize` or `SetCylinderSize`, a distance of `SetExtrudeDistance` and a placement
   at the place or after it are not in that graph. So a later size, distance, move or boolean of the source does not change the
   new body, and a replay gives the same solid.

## Alternatives considered

- **The solid of the kernel in the Document.** It is exact and complete, but it is a new field of `Design.Contracts` and a large
  record in each file. The graph before the step gives the same solid from the log that the file holds.
- **A copy of the steps of the source in the log.** A copy of a chain of commands needs a new identifier for each step, and the
  faces of the new body would get new tags. The graph before the step keeps the tags of the source.
- **A log cut at the step.** `FeatureList.Build` of the entries before the step gives the same state, but it walks the log a
  second time for each new body, and it has no placements that the joints gave.

## Consequences

**Good:** a part of a pattern can change alone, for example one shelf with a hole that the other shelves do not have.

**Bad:**
- The points of a sketch and the frames of the datums come from the Document as it is now. A later `MoveSketchPoint` on the
  sketch of an extruded source changes the solid of the kernel of the new body, and the backend keeps the old shape. Register
  entry R-0103 holds the gap.
- Each read of the solid of the new body walks the chain of the source again, as the read of an instance does.

## History

- 2026-12-18 · TASK-0581 · Accepted.
- 2026-12-20 · TASK-0634 · Amended by ADR-0286: item 2 reads the sketches and the frames of the datums at the step (R-0103).
- 2026-12-25 · TASK-1214 · Amended by ADR-0609 item 7: a rebuild makes the solid of the state before the step again, so a later step on the body can change.
- 2026-12-25 · TASK-1203 · The code of the steps is in `Design.Core/ShapeSteps/` (ADR-0602), so `affects` names it. No item changes.
