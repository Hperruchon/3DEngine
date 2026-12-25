---
id: 0304
title: The round of an edge is an operation of the engine, and its face is a true cylinder
status: Accepted
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Commands/EdgeCutHandler.cs
  - Design.Kernel/Brep.cs
  - Design.Core/Commands/RoundEdgesCommand.cs
  - Design.Core/Commands/RoundEdgesCommandHandler.cs
  - Design.Core/ShapeSteps/BallCorner.cs
  - Design.Core/ShapeSteps/CutSection.cs
  - Design.Core/ShapeSteps/EdgeCut.cs
  - Design.Core/ShapeSteps/EdgeStep.cs
  - Design.Core/ShapeSteps/RoundStep.cs
  - Design.Core/ShapeSteps/SquareEdge.cs
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StepRings.cs
  - Design.Core/Fasteners/ScrewPlace.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Queries/CutMass.cs
  - Design.Core/Queries/GetFacesQueryHandler.cs
  - Design.Core/Queries/HiddenParts.cs
  - Design.Core/Queries/MeasureTarget.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Tests/Rounds/CornerTests.cs
  - Design.Tests/Rounds/RoundTests.cs
enforced-by: Design.Tests/Rounds/RoundTests.cs
notes: Rows B3.2 and B3.3, TASK-0666 and TASK-0668. It adds a command and changes no old project. No change of Design.Contracts.
---

# ADR-0304 — The round of an edge is an operation of the engine, and its face is a true cylinder

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The owner opened rounds that meet in a square corner, with one radius for each step (`docs/limits.md`, 2026-12-23). The closed list of operations had
no round, and a change of this list needs an ADR. ADR-0301 already gives the name of an edge and the law of a cut. The answers were written before the
code (`Design.Tests/Rounds/Cases/`).

## Decision

1. **The operation.** The closed list of operations of `docs/limits.md` gets a seventh one: the round of an edge. `RoundEdges` (schema version 1) records
   `bodyId`, `edges` and `radius`. `edges` is the text of ADR-0301 item 2. The command makes one new body, as `ChamferEdges` does. The radius is at least
   0.001 mm, else `E-GEOM-INVALID-PARAM`.
2. **One code for two cuts.** A chamfer and a round differ in the section of the cut only (`CutSection`). The law of ADR-0301 item 5, the tool, the rebuild and
   the refusals are the same code for the two.
3. **The section.** It is the square of the radius beside the edge, less a quarter of the circle that touches the two faces. The quarter has 16 equal chords, with
   each corner on the circle, as each curve of ADR-0040 item 2. The tool goes 1/64 of the radius outside the body, and there it ends at the radius. So a
   wall on the face just after the round keeps its foot.
4. **The room.** No other face of the body comes into the cut, or nearer to its circle than 1/64 of the radius on the side of the matter, else
   `E-EDGE-NO-ROOM`. A face can start just after the end of the cut on one of the two faces, because the tool stops there. The true circle of a hole goes past
   its facets, so the test of its side adds this distance, divided by the sine of the angle at which a facet meets a flat face of the body. Where two holes meet, only the first distance is added. A round near a very
   large hole can then be refused up to one chord too early, which is safe. A chamfer reads the facets only: a file since v0.672 can hold a chamfer
   there, an open applies the command again, and a stricter law would stop the open.
5. **The face.** It has the feature of the step, the element `round`, and the item of ADR-0301 item 3. Its curve is a cylinder with the radius of the record,
   along the edge, at the radius from the two faces.
6. **The true volume.** `GetMassProperties` takes away `r² (1 - π / 4)` times the length for each round, and moves the centre. It needs a body with flat faces
   before the first round. After a round, a step that is no round, no move and no turn gives the volume of the facets, with its flag. Before, it can be each flat step.
7. **The checks.** A face with the element `round` is curved, also when a later cut leaves one flat facet of it. It is no plane for a measure. `CheckFits` never reads a
   gap from it, because it is not a whole turn. A screw does not take it as its hole. A body with a round that makes a hollow gives this hollow a curved wall.
8. **The STEP file.** The face is one `CYLINDRICAL_SURFACE` between two arcs (ADR-0271). A turned body has the rounding of nine doubles, so the corners of an arc are not
   exactly in one plane at a right angle to the axis. `StepRings` accepts a difference of 1e-14 of the radius there. This changes the file of each cylinder on a
   turned body: it was 64 planes, and it is one true cylinder now. Two cylinders can meet on one line, as a hole through a round. When one of them moves an
   end of this line (ADR-0272 item 1), the first one in the file is a cylinder, and the other one stays planes.
9. **An earlier round.** An edge that ends at an earlier round gives `E-EDGE-CORNER`. So two radii cannot meet, and the edges of one corner are in one step.
10. **The corners of one step** (row B3.3).
    - **Two edges.** The two cylinders meet on a mitre, the plane at the same angle to the two axes. The two cuts one after the other give this shape.
    - **Three edges.** An eighth of a ball closes the corner. The ball has the radius of the step, and its centre is at the radius from the three faces. Its facets have
      16 chords on each side, with the points of the three arcs, and each facet is flat. The face has the feature of the step and the element `round`. Its item
      comes from the names of the three faces, so the order of the edges does not change it. Its curve is a sphere.
    - **The room of the ball.** The ball takes more than the three rounds together. No other face comes into the ball or nearer to it than item 4 says, else
      `E-EDGE-NO-ROOM`.
    - **The solid.** The kernel puts the facets of the ball in place of the ends of the three rounds when the directions of the corner are exact numbers.
      A turned body has a rounding there, so a boolean closes it. The two ways give the same solid. The backend needs `ISolidMeshOps` for a ball,
      else `E-GEOM-CAP-MISSING`.
    - **The true volume.** With two edges, the two cuts share `r³ (5/3 - π / 2)`, which counts one time only. With three edges, each cut ends at the radius
      from the corner, and the ball takes `r³ (1 - π / 6)`. The centre moves in the same way.
    - **The STEP file.** The mitre is one `ELLIPSE`, and the ball is one `SPHERICAL_SURFACE` between three circles. The file has one curve for the two faces of a
      side. So when one of the two faces stays planes, the other one stays planes too.
    - **A turned body in the file.** The rounding of its planes leaves corners at a corner of rounds that are one point of a double. The file joins the corners that
      are nearer than sixteen steps of a double at the largest coordinate, and the edges and faces with no size go away. It does so only when two corners are
      one double. The solid of the engine does not change. The file stays refused when a hole, a pin or a shell would go away, when the solid would touch
      itself, or when a wall whose two sides have the same corners would have no thickness. This is also true for `ChamferEdges`.

## Alternatives considered

- **A cylinder in the owned kernel.** `docs/limits.md` keeps the exact booleans for plane faces only. The facets with a curve beside them already give a true
  STEP file, a true volume and a true radius for an extrude.
- **A tool whose last chord goes on outside the body, as the slope of a chamfer.** The chord makes an angle of 2.8 degrees with the face, so it goes 0.3 of the radius
  past the cut and takes the foot of a near wall.
- **Three rounds one after the other, with no ball.** The corner keeps a point, which a person does not expect from a round, and which prints badly.
- **The ball by a boolean each time.** The solid is the same, but a whole box needs some seconds for its eight balls.
- **The true volume of a body with a round and a hole.** A hole can go through the round face, whose facets are not its curve. The query says "facets" and
  gives no false digit.

## Consequences

**Good:** a round is right, or it is refused with its reason. Another program reads one true cylinder. An old project does not change.

**Bad:** a version of the app before row B3.2 refuses a file that holds `RoundEdges`, and v0.683 refuses a file with two edges at one corner. A body with a round and a
hole has no true volume.

## History

- 2026-12-25 · TASK-0666 · Written.
- 2026-12-25 · TASK-0668 · Item 10: two edges on a mitre and three edges on a ball, and the file of a turned body. Item 9 keeps the refusal of an earlier round only.
