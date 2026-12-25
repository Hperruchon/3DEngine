---
id: 0271
title: A band of an arc of the design is one cylindrical face between two arcs in the STEP file
status: Accepted
topic: Export
date: 2026-12-19
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StepRings.cs
  - Design.Tests/Export/StepArcTests.cs
enforced-by: Design.Tests/Export/StepArcTests.cs
notes: Row K6f, TASK-0588. ADR-0270 keeps a part of the turn of a cylinder for a later slice. The owner ordered autonomous work until 2026-12-20. The session took the recommended option.
---

# ADR-0271 — A band of an arc of the design is one cylindrical face between two arcs in the STEP file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0270 writes a whole ring of a cylinder as one cylindrical face. An extrude of a sketch with an arc (a rounded corner, a
slot, a bulge) has a side that is a part of the turn, so its facets stay planes. `KernelProjection.Curves` gives the exact
cylinder of such a side for the tag of its facets. No field of `Design.Contracts` changes.

## Decision

1. **The band.** For each tag of the B-Rep whose curve is a cylinder and whose facets are no ring of ADR-0270, the facets are a
   band when their boundary is one cycle of four sides: an arc, a line, an arc and a line (`StepRings.Bands`). The file writes a
   band as one `ADVANCED_FACE` on a `CYLINDRICAL_SURFACE` with the base, the axis and the radius of the curve. The facets, the
   edges between them and the vertices inside the arcs are not written.
2. **The conditions.** A set of facets is a band only when each condition is true; otherwise its facets stay planes:
   - at least two facets, each with one loop, and no facet is a face of a void;
   - the edges with one facet of the set make one cycle in the turn of the facets;
   - the cycle has four runs, each run along one other face: an arc in one plane at a right angle to the axis, one line, an
     arc in another such plane, and one line;
   - each vertex of an arc is at the radius within the tolerance of ADR-0270 item 2, and each arc turns one way about the axis;
   - a vertex inside an arc is in no face but the facets and the face of its arc.
3. **The arcs.** Each arc is one `EDGE_CURVE` from its first vertex to its last, in the turn of the facets, on a `CIRCLE` with
   its centre on the axis and its first direction to the first vertex. Its sense is `.T.` when that path turns counter-clockwise
   about the axis. The band uses the arc as it is, and the face of the arc uses it the other way. Each line is the edge of
   ADR-0070, which the band and its other face share. The band has the sense `.T.` when its facets point away from the axis.
4. **The text.** The description of ADR-0270 item 4 covers a band too. A file with no ring and no band keeps its bytes.

## Alternatives considered

- **A band with more than four sides (a notch in its rim, a cut through it).** It needs arcs that end at the cut. Its facets
  stay planes now.
- **The cone, the sphere and the torus.** They wait for a kernel with their faces, as ADR-0270 says.

## Consequences

**Good:** a rounded corner, a slot or a bulge reads as one curved face with its radius in another program.

**Bad:** a band that a later cut opens stays planes. No program of another vendor read a file of this ADR in the session.

## History

- 2026-12-19 · TASK-0588 · Accepted.
- 2026-12-25 · TASK-0666 · Item 2: the vertices of an arc can be 1e-14 of the radius apart along the axis (ADR-0304 item 8). The round of an edge
  is a band.
