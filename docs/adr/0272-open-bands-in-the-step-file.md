---
id: 0272
title: A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file
status: Accepted
topic: Export
date: 2026-12-19
supersedes: []
superseded-by: []
amends: [0270]
amended-by: []
affects:
  - Design.Core/Export/StepExport.cs
  - Design.Core/Export/StepRings.cs
  - Design.Tests/Export/StepOpenBandTests.cs
  - Design.Tests/Export/StepCylinderTests.cs
enforced-by: Design.Tests/Export/StepOpenBandTests.cs
notes: Row K6g, TASK-0589. The coordinator relayed on 2026-12-19 to start option B of the session (a band that a later cut opened) under the autonomous order of the owner. The session took the recommended option. It amends ADR-0270, whose test of a cylinder cut on one side kept planes.
---

# ADR-0272 — A band of a cylinder that a cut along the axis opened is one cylindrical face in the STEP file

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0271 writes a band of four sides as one cylindrical face when each vertex of its arcs is at the radius. A cut of a cylinder
by a plane along the axis (a flat on a shaft, a slot into a hole) puts the ends of the arcs on a chord of a facet, inside the
circle, so the facets stayed planes. ADR-0270 has a test that kept such a cylinder as planes. No field of `Design.Contracts`
changes.

## Decision

1. **The move.** When a line of a band is parallel to the axis, exactly, and an end of it is not at the radius, each end of the
   line moves to the point of the circle that is in the plane of its arc and in the plane of the other face of the line, the
   nearer of the two points. The file writes the vertex at that point, and the circle of its arc starts at it
   (`StepRings.Band.Moved`). The point is a double; the computation uses `+ - * /` and `sqrt` only.
2. **The conditions.** The move is valid only when the two planes meet the circle and the point is no farther from the vertex
   than the edge of the arc at that end, and when the vertex is the corner of the band, the face of its arc and the face of its
   line only (P0.225, `StepRings.Corner`). Otherwise the facets stay planes. Each other condition of ADR-0271 item 2 holds.
3. **ADR-0270.** The test of ADR-0270 for a cylinder cut on one side moves to `StepOpenBandTests`, where the cylinder is one
   band. ADR-0270 item 2 stays true for a ring.

## Alternatives considered

- **Keep the vertex of the kernel and bend the face to it.** The vertex is off the cylinder by the sagitta of a facet, about
  one thousandth of the radius, so a reader refuses the face.
- **A cut that is not along the axis.** Its trace on the cylinder is an ellipse, not a line. Its facets stay planes.

## Consequences

**Good:** a shaft with a flat and a hole that a slot opens read as one curved face each.

**Bad:** a moved vertex is up to one thousandth of the radius from the vertex of the kernel. No program of another vendor read
a file of this ADR in the session.

## History

- 2026-12-19 · TASK-0589 · Accepted.
- 2026-12-19 · TASK-0591 · Item 2 gets the condition of the three faces of a moved vertex (finding E276 of the codebase review
  of 2026-12-19).
- 2026-12-25 · TASK-0666 · Item 1: when two bands share a vertex that one of them moves, the later band stays planes (ADR-0304 item 8). Before, the export
  stopped with an exception.
