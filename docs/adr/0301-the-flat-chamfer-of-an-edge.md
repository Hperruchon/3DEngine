---
id: 0301
title: The flat chamfer of an edge, and the name of an edge in a command
status: Accepted
topic: Geometry, commands
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Commands/ChamferEdgesCommand.cs
  - Design.Core/Commands/ChamferEdgesCommandHandler.cs
  - Design.Core/ShapeSteps/ChamferStep.cs
  - Design.Core/Commands/EdgeCutHandler.cs
  - Design.Core/ShapeSteps/CutSection.cs
  - Design.Core/ShapeSteps/EdgeCut.cs
  - Design.Core/ShapeSteps/EdgeStep.cs
  - Design.Core/ShapeSteps/EdgeName.cs
  - Design.Core/ShapeSteps/SquareEdge.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Core/GeometryKeys.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/Sketch/FaceGone.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Rounds/ChamferTests.cs
enforced-by: Design.Tests/Rounds/ChamferTests.cs
notes: Row B3.1, TASK-0662. It adds a command and changes no old project. No change of Design.Contracts.
---

# ADR-0301 — The flat chamfer of an edge, and the name of an edge in a command

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Milestone 3 needs a chamfer, then a round (`docs/design/annex.md`, section 7). The flat chamfer is already in the closed list of operations. No
command names an edge of a body: a reference of ADR-0052 names an edge of a box or of an extrude only. The answers were written before the code
(`Design.Tests/Rounds/Cases/`).

## Decision

1. **The record.** `ChamferEdges` (schema version 1) records `bodyId`, `edges` and `size`. The cut meets each of the two faces at the distance
   `size` from the edge. The command consumes the body and makes one new body with its own identifier, as a `Hole` does (ADR-0198). The record holds
   the inputs only, so each apply, replay and rebuild makes the cut again.
2. **The name of an edge.** It is the names of its two faces with a comma between them: `face:<featureId>:<element>`, with `:<itemId>` when the face
   has one, as `GetFaces` gives them. `|` is between two edges. The order of the two faces has no effect. A wrong text, or an edge that is two times
   in the list, gives `E-GEOM-INVALID-PARAM`. Each later step on an edge uses `EdgeName`.
3. **The name of the new face.** It has the feature of the step, the element `chamfer`, and an item that comes from the name of the edge only
   (version 5 of RFC 9562). So the face keeps its name when a later command changes the size or the list of the step.
4. **The edge.** The two faces are flat and meet on one straight part. No such edge, a curved face, or two parts give `E-EDGE-INVALID`. One name cannot
   say which part the person means. The face of a sphere or of a torus is curved, also when one flat facet of it is left.
5. **The law.** The step makes a cut only when each point below is true for the body before the step:
   1. the edge is an outside edge, no curved face is at the edge or at its ends, and the edge does not go on between faces with other names, else
      `E-EDGE-INVALID`. A body of an STL file gives this code too;
   2. the two faces are square to each other, and each end is one outside corner of three square faces, else `E-EDGE-CORNER`;
   3. each of the two faces has more than the size beside the whole edge, and two cuts with no common corner stay apart, else `E-EDGE-NO-ROOM`. A cut that
      takes exactly the whole face is refused;
   4. no other face of the body is in the cut or within 1/64 of the size around it, on the side of the cut too, else `E-EDGE-NO-ROOM`. So a hollow never
      touches the cut, and the wall between them has a thickness. The test reads the faces and not a volume, because a corner that touches the cut
      changes no volume;
   5. the size is at least 0.001 mm, else `E-GEOM-INVALID-PARAM`. The backend and a STEP file cannot keep the corners of a smaller cut apart.

   A test of a direction or of an area accepts a relative error of 1e-9, because the faces of a turned sketch come from doubles.
6. **The cut.** The tool of an edge is a prism with a triangle as its section. It goes 1/64 of the size outside the body, so none of its faces is on a face
   of the body. The owned kernel joins the tools and subtracts them one time, with rational numbers. The backend subtracts them one by one. Two or three
   chosen edges can meet at a corner: each cut goes to the end of its edge, and the common part leaves one time.
7. **What stays.** The new body has the name, the visibility, the placement and the role of the body. Each old face keeps its name. A datum on a face that
   the cut removes completely gets a fault (ADR-0059).
8. **The rebuild.** A new size or a new sketch reads the edge and its law again. When the law is not met, the body keeps its last solid and gets the fault
   of the rebuild with the reason (ADR-0245).

## Alternatives considered

- **The edges of ADR-0051, as `+x-z`.** They name an edge of one box or one extrude. An edge between two features, as after a cut, has no such name.
- **An index of an edge.** It changes when the body changes.
- **Accept a corner that is not square.** The case RND-42 refuses it, and `docs/limits.md` opens square corners only.
- **Take the whole edge when two features have a face on one plane**, as after a union of two blocks side by side. One name then changes an edge of
  another feature too. It is refused with its reason, and row B3.4 can decide with the window.
- **Accept the two parts of an edge that a slot cuts.** One tap must change one edge (`screens.md` C27). A later version can add a point to the name.

## Consequences

**Good:** one form of an edge for the chamfer, the round and the rows after them. A cut is right, or it is refused with its reason. An old project does not
change.

**Bad:** a version of the app before this row refuses a file that holds `ChamferEdges`. An edge along two features with their faces on one plane
is refused. A second chamfer step at a corner that a first step cut is
refused: the two edges must be in one step. A body with a round hole gives the volume of its facets after a chamfer, and `GetMassProperties` says so.

## History

- 2026-12-25 · TASK-0662 · Written.
- 2026-12-25 · TASK-0666 · `RoundEdges` (ADR-0304) uses the same law, tool and rebuild, so `FlatCut.cs` is `EdgeCut.cs` now, and the triangle is in `CutSection.cs`. A corner with
  an earlier round gives `E-EDGE-CORNER` for a chamfer too. Item 5: the test of an edge that goes on has the tolerance of the other tests, because it refused good
  edges of a turned body. The test of the room adds the distance between the facets of a hole and its true circle.
