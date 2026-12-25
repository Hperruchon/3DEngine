---
id: 0617
title: The mirror of a body is a new part that follows its source, or the second half of one body
status: Accepted
topic: Contracts, geometry
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0262']
amended-by: []
affects:
  - Design.Contracts/BodyRecord.cs
  - Design.Kernel/Geometry.cs
  - Design.Kernel/Polygon.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Core/Commands/MirrorBodyCommand.cs
  - Design.Core/Commands/MirrorBodyCommandHandler.cs
  - Design.Core/Commands/MirrorPlane.cs
  - Design.Core/Commands/Mirrors.cs
  - Design.Core/Commands/SetMirrorCommand.cs
  - Design.Core/Commands/SetMirrorCommandHandler.cs
  - Design.Core/ShapeSteps/JoinedMirror.cs
  - Design.Core/ShapeSteps/JoinedMirrorStep.cs
  - Design.Core/ShapeSteps/SharedShapeStep.cs
  - Design.Core/Commands/InstanceFollow.cs
  - Design.Core/Commands/MakingResults.cs
  - Design.Core/Features/FeatureList.cs
  - Design.Core/Features/StepPlace.cs
  - Design.Core/Queries/GetBodyInfoQuery.cs
  - Design.Core/Queries/HiddenParts.cs
  - Design.Core/ShapeSteps/IndependentStep.cs
  - Design.Core/ShapeSteps/ShapeStep.cs
  - Design.Core/Sketch/FeatureGraph.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/HistoryKinds/MakingFollow.cs
  - Design.Tests/Repeat/MirrorBodyTests.cs
enforced-by: Design.Tests/Repeat/MirrorBodyTests.cs
notes: Row B6.6, TASK-1227. It adds one optional field to BodyRecord, so another agent reviews it (ADR-0289).
---

# ADR-0617 — The mirror of a body is a new part that follows its source, or the second half of one body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A left part and a right part, and a body with two equal halves, need a mirror. A placement is a turn and a move, and each reader of a body counts on
that (ADR-0191 item 1). No turn gives the mirror of a part, so the mirror must be in the shape.

## Decision

1. **The commands.** `MirrorBody` takes `bodyId`, `mode` (`new` or `joined`) and one plane: `plane` (`xy`, `xz` or `yz` of the project), or `datumId`, or a
   flat face of the body (`featureId`, `element`, `itemId`). No plane, two planes, a face that is not there or a curved face gives `E-MIRROR-PLANE`.
2. **The solid.** `PlaneR.Mirror` gives p - n · 2(n · p - d) / (n · n) in exact fractions. A mirror turns each loop the other way, so each polygon takes its
   corners in the opposite order: the faces look out and the volume is positive. `KernelSolid.Rotate` still refuses a mirror.
3. **The place of a new part.** `BodyRecord` gets the optional field `Mirror`, the normal of a plane through the origin of the shape. A point of the copy is
   p' = R (H p) + t'. The turn R is the one of the source, and t' = t + m · 2(d - m · t) / (m · m). The command reads the plane one time, and the copy
   then moves freely. The mirror of a mirrored body is no mirror: it is the shape of the source with another turn.
4. **The shape of a new part.** The copy is an instance (ADR-0262) with a geometry key of its own, from the key of the source and the normal. It follows each
   change of its source, and no step consumes it before `MakeIndependent`. An instance or a pattern of the copy is mirrored too.
5. **One body.** `joined` is a step of the body, as a hole is. Its plane is a plane of the project or a flat face of the body: a datum can follow a face of the
   result, and the step would then wait for itself. A flat face at 0.000001 mm or less from the plane is on the plane. The result must be one closed piece,
   or the answer is `E-MIRROR-APART`. Two halves that touch only on an edge are not one piece. A body that is its own mirror gives `E-MIRROR-EMPTY`.
6. **The names.** Each face of a new part has the name of the face of its source. In a joined body, a face that the mirror makes longer in its own plane keeps its
   name. Each other mirrored face has the identifier of the mirror, the word of its source face, and an item that comes from the name of the source face.
7. **The change.** `SetMirror` takes `mirrorId` and another plane. A new part goes where `MirrorBody` would put it now, and a part that a joint holds is refused.
   A joined mirror follows the rules of ADR-0609: a face that something reads cannot leave. `RemoveFeature` takes a joined mirror out.
8. **What the copy takes.** The copy has the role, the material, the filling, the process and the mirrored direction down of its source. It has no joint, no fit, no screw
   and no typed mass. The output `notTaken` names each of them that the source has: `joints`, `fits`, `screws`, `mass`. The inertia comes from its own shape.
   A mass and a direction that a person types on the copy stay with it: `SetMirror` keeps the mass, and the direction stays on the same face.
9. **The answer.** `GetBodies` and `GetBodyInfo` give `mirrored`. `GetFeatures` gives the mode and the plane in effect in `choices`.

## Alternatives considered

- **A mirror in the placement.** Each reader of a turn would need a second case, and a file format with a turn only would lose it.
- **A new body with its own solid.** The left part and the right part would stop being equal at the first change.
- **A copy of the typed mass.** A mass that someone measured belongs to one part.

## Consequences

**Good:** one change of the source changes the two parts. An old project has no `Mirror` and opens as before.

**Bad:**
- An app older than this version does not know the two commands and does not open a project with a mirror.
- A datum cannot be put on a mirrored face of a joined body.
- Two copies with planes that are not parallel have two solids in memory, although one turn makes them equal.

**Next:** B6.7 gives the axis of a round row, and B7.6 writes the files.

## History

- 2026-12-25 · TASK-1227 · Accepted during the run (ADR-0289), after the review of another agent.
