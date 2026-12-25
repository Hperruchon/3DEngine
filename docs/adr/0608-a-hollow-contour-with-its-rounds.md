---
id: 0608
title: A hollow contour with its rounds
status: Accepted
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: [0607]
amended-by: []
affects:
  - Design.Core/Commands/HollowBodyCommandHandler.cs
  - Design.Core/ShapeSteps/HollowContour.cs
  - Design.Core/ShapeSteps/HollowPart.cs
  - Design.Core/ShapeSteps/HollowShape.cs
  - Design.Core/ShapeSteps/HollowStep.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Hollow/HollowContourTests.cs
enforced-by: Design.Tests/Hollow/HollowContourTests.cs
notes: Row B4.2, TASK-1211. The record of the command does not change, and no old project changes. No change of Design.Contracts.
---

# ADR-0608 — A hollow contour with its rounds

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0607 makes only a whole box and a whole cylinder hollow. A box for a tool often has round corners, or a drawn outline. The answers were written
before the code (`Design.Tests/Hollow/Cases/`).

## Decision

1. **The form.** `HollowBody` accepts a box, a cylinder and an extrude, with moves after it. A box and an extrude can also have rounds of
   `RoundEdges`. The open faces of an extrude are its two ends: `+z` is the end on the side of the normal of its sketch. A copy of an extrude, a hole, a chamfer, a second
   body, a sketch that is not solved and a round of a cylinder give `E-HOLLOW-FORM`, as before. This replaces the first sentence of ADR-0607 item 4.
2. **The contour on the other side of the wall.** Each line moves by the thickness along its normal. Each arc and each circle keeps its centre, and its
   radius changes by the thickness. A sharp corner stays sharp. An arc must touch its two neighbours with no corner, else the form is refused. A corner so
   narrow that its point goes farther than 20 times the thickness is refused.
3. **No room.** `E-HOLLOW-INVALID` refuses a side that is too short or that turns round, two walls that come together in a neck, and a contour that is not one
   loop. A wall of one side must keep the thickness from each other side. The app does not remove a short side to find a smaller contour.
4. **The rounds.** The rounds of a box and of an extrude come back on the other side, with the same centre. The inside radius is the outside radius less
   the wall. A radius that is not above zero is a sharp corner. A radius between zero and the smallest length of ADR-0607 item 5 is refused. A round on the edge of an
   open face is accepted only when the outside stays and the rim keeps a flat part. Else the step refuses with `E-HOLLOW-FORM`.
5. **A sharp corner is said.** `W-HOLLOW-SHARP-CORNER` gives the radii that have no round on the other side. The step is applied, because the walls are not thinner
   there: the material is thicker. The data has `radii` and `thickness`.
   A round on edges of an open face only gives no warning: there is no corner on the other side.
6. **The true values.** The faces of the two sides have their true cylinders and balls, so the STEP file holds them. The volume and the centre come from
   the lines, the arcs and the balls and not from facets. A cylinder keeps the way of ADR-0607 item 8.
7. **A new size.** A change of the sketch, of the distance or of a size makes the two solids again, with each check. An impossible size keeps the last good shape
   and the body gets its fault, as in ADR-0607 item 7. The code follows the command that changed the size.

## Alternatives rejected

- **Shorter walls that lose their small sides.** The result is right for some contours, but the names of the faces go away with no word to the person.
- **An arc in place of a sharp corner when the outside grows.** The cases ask for a sharp corner, and a person adds the round if he wants it.
- **The facets of the body, each one moved.** The wall is thinner than the thickness at each arc, and the radius is not true.

## Consequences

**Good:** the walls of a rounded box have one thickness around each corner. The app says where the corner is sharp.

**Bad:** a hollow of a box with twelve rounds takes one to three seconds, because the corners are cut on the two sides. A box that is turned before the hollow takes up to
30 seconds; turn it after the hollow. The check of the walls stops at its work limit for a box with eight rounds. A `Hole` after a hollow with rounds or arcs has a volume from the
facets. A new size that makes a corner sharp does not repeat the warning.

## History

- 2026-12-25 · TASK-1211 · Written.
