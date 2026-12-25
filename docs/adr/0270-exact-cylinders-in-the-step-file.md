---
id: 0270
title: A whole ring of a cylinder of the design is one cylindrical face in the STEP file
status: Amended
topic: Export
date: 2026-12-19
supersedes: []
superseded-by: []
amends: []
amended-by: [0272]
affects:
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StepRings.cs
  - Design.Tests/Export/StepCylinderTests.cs
enforced-by: Design.Tests/Export/StepCylinderTests.cs
notes: Row K6e, TASK-0587. ADR-0070 item 6 and its section "Next" keep the surfaces of K5 for a later slice of K6. The owner ordered autonomous work until 2026-12-20; the coordinator named this row on 2026-12-18. The session took the recommended option.
---

# ADR-0270 — A whole ring of a cylinder of the design is one cylindrical face in the STEP file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0070 writes each face of the owned kernel as a `PLANE`. The kernel holds a cylinder, a hole and an extrude of a circle as
64 plane facets (ADR-0040, ADR-0076). A program that reads the file shows 64 flat faces, and a person cannot select the hole as
one face or read its diameter. The design knows the exact curve of each such face: `KernelProjection.Curves` gives the base,
the axis and the radius of a cylinder for the tag of its facets, and the drawings use it (ADR-0118). The kernel has no
cylindrical face, and the facets are not on the cylinder between their vertices. No field of `Design.Contracts` changes.

## Decision

1. **The ring.** For each tag of the B-Rep whose curve is a cylinder, the facets with that tag are a ring when they make one band
   of the whole turn (`StepRings.Of`). The file writes a ring as one `ADVANCED_FACE` on a `CYLINDRICAL_SURFACE` with the base,
   the axis and the radius of the curve. The facets, the edges between them and with their neighbours, and the vertices of the
   boundary are not written.
2. **The conditions.** A set of facets is a ring only when each condition is true; otherwise its facets stay planes, as before
   this ADR:
   - each facet has one loop, and no facet is a face of a void;
   - the edges with one facet of the set make exactly two loops, and each of them is a whole loop of one other face;
   - no other face has a vertex of those loops;
   - each loop lies in one plane at a right angle to the axis, exactly, and the two planes differ;
   - each vertex of the loops is at the radius, within a relative tolerance of 1e-9 (`StepRings.RadiusTolerance`).
3. **The circles.** Each boundary loop is one `CIRCLE` with its centre on the axis in the plane of the loop, its first
   direction to the first vertex of the loop, and the radius of the curve. Its one `VERTEX_POINT` is on the circle. The face
   that held the loop uses the circle in its turn, and the ring uses it the other way. The ring has the sense `.T.` when its
   facets point away from the axis (a shaft), and `.F.` when they point to it (a hole). A plane whose outer loop is a circle has
   its origin at the centre of the circle.
4. **The text.** A file with at least one cylindrical face has the description "3DEngine STEP export, planar and cylindrical
   faces, millimetres". A file with none has the same bytes as before this ADR, so the hash of ADR-0070 item 1 does not change.
   The computation uses `+ - * /` and `sqrt` only.

## Alternatives considered

- **Each facet on the cylindrical surface.** It keeps the topology, but each line edge is not on the surface, and a reader of
  ISO 10303-42 refuses the face.
- **A cylinder that a cut opens (a part of the turn).** It needs circle arcs that end at the cut, and the cut faces change. It
  is a later slice; such facets stay planes now.
- **The cone, the sphere and the torus.** They are meshes in the kernel, with no plane loops at their ends. They wait for a
  kernel with their faces.

## Consequences

**Good:** a reader shows a hole or a shaft as one face with its diameter, and a file with no cylinder does not change.

**Bad:** a cylinder that a cut opens stays 64 faces. No program of another vendor read a file of this ADR in the session.

## History

- 2026-12-19 · TASK-0587 · Accepted.
- 2026-12-19 · TASK-0589 · Amended by ADR-0272: its test of a cylinder cut on one side moves to `StepOpenBandTests`, where the
  cylinder is one band.
- 2026-12-25 · TASK-0666 · Item 2: the vertices of a loop can be 1e-14 of the radius apart along the axis (ADR-0304 item 8), so a cylinder on a
  turned body is one true cylinder. Until then it stayed 64 planes.
