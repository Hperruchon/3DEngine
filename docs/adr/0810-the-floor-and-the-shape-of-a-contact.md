---
id: 0810
title: A project has one floor, and a body has the shape and the surface of its contact with it
status: Accepted
topic: Contracts, calculation
date: 2026-12-26
supersedes: []
superseded-by: []
amends: ['0808']
amended-by: []
affects:
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Api.Http/Endpoints/SchemaEventsEndpoint.cs
  - Design.Contracts/Mechanics/ContactShapeRecord.cs
  - Design.Contracts/Mechanics/FloorRecord.cs
  - Design.Core/Commands/ContactShapeResults.cs
  - Design.Core/Commands/FloorResults.cs
  - Design.Core/Commands/MotionResults.cs
  - Design.Core/Commands/RemoveContactShapeCommand.cs
  - Design.Core/Commands/RemoveContactShapeCommandHandler.cs
  - Design.Core/Commands/RemoveFloorCommand.cs
  - Design.Core/Commands/RemoveFloorCommandHandler.cs
  - Design.Core/Commands/SetContactShapeCommand.cs
  - Design.Core/Commands/SetContactShapeCommandHandler.cs
  - Design.Core/Commands/SetFloorCommand.cs
  - Design.Core/Commands/SetFloorCommandHandler.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/HistoryKinds/ContactShapeFollow.cs
  - Design.Core/HistoryKinds/ContactShapeKind.cs
  - Design.Core/HistoryKinds/FloorKind.cs
  - Design.Core/HistoryKinds/StepFollow.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Mechanics/MachineReader.cs
  - Design.Core/Mechanics/MotionInputs.cs
  - Design.Core/Mechanics/SurfaceFriction.cs
  - Design.Core/Queries/GetContactShapesQuery.cs
  - Design.Core/Queries/GetContactShapesQueryHandler.cs
  - Design.Core/Queries/GetFloorQuery.cs
  - Design.Core/Queries/GetFloorQueryHandler.cs
  - Design.Tests/Mechanics/FloorRecordTests.cs
  - Design.Tests/Persistence/DocumentFileTests.cs
enforced-by: Design.Tests/Mechanics/FloorRecordTests.cs
notes: Row S7.5, TASK-1632. It adds two records to Design.Contracts, so another agent reviews it (ADR-0289).
---

# ADR-0810 — A project has one floor, and a body has the shape and the surface of its contact with it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The calculation of a machine on a floor exists (S7.1 to S7.4 and S7.6), but a project cannot keep a floor. The faces of a printed foot can also be a bad
description of its contact: a ball is a set of flat faces, and a wheel turns. The friction depends on two surfaces, and a wrong friction
gives a false "good" for a foot that slips.

## Decision

1. **Floor.** A project has one `FloorRecord` at most: a plane with no end through (0, 0, Height), its normal, and the name of its surface. The Z
   number of the normal is above 0. A slope is this direction and never an angle. The surface is necessary. "unknown" is the floor that
   nobody chose yet, « Sol inconnu ».
2. **Contact shape.** A body has one `ContactShapeRecord` at most: `faces`, `ball` or `wheel`, its numbers in the frame of the shape of the
   body, and an optional surface. The key of the body is its origin. The record keeps the geometry key of the shape for which the numbers
   were given. A place or a value of a joint changes nothing in it. An instance with no record of its own uses the one of its source, and a
   mirror uses the mirror of the numbers.
3. **Steps.** A move of the shape in its frame carries the numbers. A frozen copy takes a copy of the record. Each other step leaves the numbers
   with their old key, and the answer says that they are of an old shape. A union keeps the numbers of the
   first body, or those of the second body when the first one has none, and they are of an old shape. Two different surfaces give "unknown". When a source
   leaves the project, each of its copies receives the record that it used.
4. **Friction.** The friction and the bounce come only from the data sheet `surface-pair` that has the exact names of the two surfaces. The surface of a body
   is the one of its record, or the one of its material. With no such sheet, the friction is 0 to 1.0, the bounce is 0 to 0.9, and the state
   is "unknown". The value of a near pair is never used. So a check that needs the friction says "not verified" (case DAT-113).
   A body with the surface "unknown" has no pair. A floor with the surface "unknown" can have one: a person can write that his floor holds
   sufficiently, for example in the sheet `pla+unknown`. The friction at the start of a slip and the friction during a slip are two ranges, because the first one is
   higher, and it would give a false "good" for the second one.
5. **Queries.** `GetFloor` gives the floor, and for each body its surface, its pair and the three ranges with their state, and the conditions of the measures. `W-FLOOR-FRICTION-UNKNOWN` names the
   bodies with a friction that is unknown, at the start of a slip or during it. `GetContactShapes` gives each record that a body uses, and says if the numbers are of the shape of now.
6. **Motions.** A motion can have an empty list of held bodies only when the project has a floor. This changes item 3 of ADR-0808. The floor and the
   contacts are in the key of a kept result, so a changed floor, surface, foot or pair makes the result out of date. The calculation of a motion does not use the
   floor yet: until it does, a motion of a project with a floor is "not verified" and names the floor.

## Alternatives considered

- **Several floors, or a stair.** Refused now: no row calculates two planes. A list can be added later with no loss, because the record is one kind.
- **The floor as a body.** Refused: a body has an end, a mass and a place in each list, and the floor has none.
- **The numbers of the ball or of the wheel found from the faces.** Refused: a mesh foot has no exact sphere, and a guess can give a false "good".
- **The nearest pair when a pair is absent.** Refused: painted steel is not steel.
- **The values with oil in the same sheet.** Refused: a surface with oil is another surface, so they are not written.

## Consequences

Good: a kept old project opens with the same design and the same bytes, because the change only adds record kinds. The library has four pairs.

Bad: a pair has names, so a person must use the same word for the same surface. No list of the names exists yet.

Next: the rows S7.7 and after give the word of a machine on the floor. The window shows the floor in a later row.

## History

- 2026-12-26 · TASK-1632 · Accepted during the run (ADR-0289), after the review of another agent.
