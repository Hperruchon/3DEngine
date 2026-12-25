---
id: 0607
title: A hollow box and a hollow cylinder
status: Amended
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: [0608]
affects:
  - Design.Core/Commands/HollowBodyCommand.cs
  - Design.Core/Commands/HollowBodyCommandHandler.cs
  - Design.Core/ShapeSteps/HollowShape.cs
  - Design.Core/ShapeSteps/HollowStep.cs
  - Design.Core/ShapeSteps/ShapeStepList.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/Queries/HiddenParts.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Hollow/HollowBodyTests.cs
enforced-by: Design.Tests/Hollow/HollowBodyTests.cs
notes: Row B4.1, TASK-1210. It adds a command and changes no old project. No change of Design.Contracts.
---

# ADR-0607 — A hollow box and a hollow cylinder

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A box for a tool has a space and walls with one thickness. A person made it from two bodies and a `Subtract`, and calculated each size by hand. The walls
did not keep their thickness after a change of size. The answers were written before the code (`Design.Tests/Hollow/Cases/`). Row B4.2 adds the drawn
contour, and row B4.4 adds the window and the change of a hollow.

## Decision

1. **The record.** `HollowBody` (schema version 1) records `bodyId`, `thickness`, `openFaces` and `keep`. `openFaces` holds the names of the faces with no
   wall, with `|` between two names. `keep` is `outside` when the outside of the body stays, and `inside` when the body becomes the space. The record
   holds no calculated size. The command consumes the body and makes one new body, as a `Hole` does (ADR-0198). The new body keeps the name, the
   place, the role and the visibility.
2. **The two solids.** The result is always one solid less a second one. With `outside` the first solid is the body, and the walls go inward. With
   `inside` the second solid is the body, and the walls go outward. A closed face gets one wall. An open face gets no wall, and the second solid goes past it
   by the thickness. So no face of the two solids is on the plane of an opening.
3. **The names of the faces.** The faces of the body keep their names on the side that the person chose with `keep`. The other side has the
   identifier of the hollow, with the same element. With `inside`, the rim is a face of the hollow. So the name of an open face goes away, and a datum
   on it gets its fault. A new datum or sketch cannot go on a face of the hollow (`E-DATUM-REFERENCE-INVALID`), as on the bottom of a `Hole`.
4. **The form.** Only a `CreateBox` or a `CreateCylinder`, with moves after it and no other step, can become hollow. An independent
   copy of such a body (`MakeIndependent`) can too. Each other body gives
   `E-HOLLOW-FORM`, and so does the open side of a cylinder. The form is judged before the values. A hollow body cannot become hollow again.
5. **The values.** `E-HOLLOW-INVALID` refuses a closed space, a body with no wall, an unknown name, a name given two times, an unknown value of `keep` and a
   thickness that is not a finite number above zero. A box with only two opposite faces closed would be two parts, so it is refused. A wall and a space must
   have 0.001 mm at least, and 1 part in 1,000,000,000 of the largest size of the body and of
   its distance from the origin. The numbers of the mesh cannot hold a smaller wall.
6. **The backend.** The two solids become two meshes from the numbers of the owned kernel, and one subtract makes the body.
7. **A new size.** `SetBoxSize` and `SetCylinderSize` make the two solids again with the same thickness, and with each check of item 5. An impossible size
   is applied. The body keeps its last good shape and gets the fault `W-FEATURE-SIZE-REBUILD-FAILED` with the reason. A check of a body with this fault gives
   no answer (`E-GEOM-BODY-FAULTED`), so nothing says "good". A later possible size removes the fault.
8. **The true volume of a cylinder.** The volume and the centre come from the two circles, not from their 64 facets. With `inside`, the calculation starts from the
   outer cylinder, which is no body of the Document. A later `Hole` on the axis keeps the true volume. The inner side is the wall of a hole for the check of a
   fit. The outer side of a cylinder with `outside` has a cut that this check cannot read, as after a `Hole`, so its fit is "not verified".

## Alternatives rejected

- **Two joins and a `Subtract` of existing commands.** The walls do not follow the size, and the step has no name.
- **A `Subtract` of a smaller box with the same open plane.** Two faces on one plane depend on the rounding of a turned body.
- **Two parts as one body.** A body of two parts cannot be printed or moved as one part, and nothing would say so.

## Consequences

**Good:** the walls keep their thickness after a change of size. An old project does not change.

**Bad:** a version of the app before this row refuses a file that holds `HollowBody`. A body with a hole, a round or a chamfer cannot become hollow. Make it
hollow first. No command changes the thickness after the step: undo it, or wait for row B4.4.

## History

- 2026-12-25 · TASK-1210 · Written.
- 2026-12-25 · TASK-1211 · ADR-0608 replaces the first sentence of item 4: a contour and rounds are accepted.
