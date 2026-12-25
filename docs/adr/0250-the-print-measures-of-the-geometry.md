---
id: 0250
title: The print measures of the geometry - the thinnest wall of a body and the smallest gap between two bodies
status: Amended
topic: Geometry, assembly, agent
date: 2026-12-18
supersedes: []
superseded-by: []
amends: []
amended-by: ['0252', '0299', '0305', '0615']
affects:
  - Design.Core/Queries/CheckWallsAndGapsQuery.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Queries/CheckWallsAndGapsTests.cs
enforced-by: Design.Tests/Queries/CheckWallsAndGapsTests.cs
notes: Row K30a, TASK-0565. The owner ordered autonomous work on 2026-12-18; the session took the recommended option for each choice and records the options here.
---

# ADR-0250 — The print measures of the geometry: the thinnest wall of a body and the smallest gap between two bodies

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

ADR-0213 item 10 (Q6 A of the owner, 2026-12-05) makes two print measures into checks: the thinnest wall of a body and the
smallest gap between two bodies. Each measure has the class "guaranteed from the nominal geometry" (ADR-0157 item 7). Row K30a
gives the measures, and the result names the bodies that each measure covers. Row K30b later compares each measure with a limit
of a requirement of P13a, with the class "depends on data". The print orientation and the supports stay outside the roadmap.

The engine already has the parts of the gap. The pair check (ADR-0182, ADR-0206, ADR-0210, ADR-0225) reads the solid of a body
of the owned kernel or the closed triangles of a mesh body, gives the class of each pair (Apart, Touching or Overlapping), and
gives the gap of a pair that is Apart as the root of an exact square. The engine has no measure of a wall.

On 2026-12-18 the owner ordered autonomous work on the roadmap and no design questions. The session took the recommended option
for each choice below and records the other options.

## Decision

1. **One query (choice C1, option A).** The query `CheckWallsAndGaps` gives the two measures in one answer. It reads the
   Document and writes nothing to the log. It is a query of `Design.Core`, as `CheckInterference` is, so `Design.Contracts` does
   not change.
2. **The bodies.** The parameter `bodyIds` is a text of identifiers separated by commas, one or more, each once. With no value the
   query measures each live body in the order of the log (ADR-0192). An item that is not an identifier and a body twice give
   `E-CHECK-PAIR-INVALID`, and a body that is not live gives `E-GEOM-BODY-NOT-FOUND`, as for `CheckInterference`. Each body is
   prepared as the pair check prepares it, with the same refusals (a faulted body, a mesh body that does not close a solid) and
   the same limit of 40,000 pieces (ADR-0206 item 4).
3. **The wall (choice C2, option A; amended by ADR-0305 item 2).** A piece is a convex polygon of the boundary, counter-clockwise about its Newell normal,
   which points out of the solid. Two pieces P and Q are opposite when the dot product of their normals is below zero. With less than 120 degrees
   between the normals, they are a wall only at their nearest place (ADR-0299 item 2). A wall
   is a segment from a point a of P to a point b of an opposite piece Q that:
   1. leaves P into the material: (b - a) · nP < 0;
   2. comes to Q from the material: (b - a) · nQ > 0;
   3. goes through no piece of the solid at a point strictly inside that piece.
   The thinnest wall is the shortest wall. Two pieces that meet, at a gap of at most the global length value (ADR-0225 item 2),
   give no wall: they meet at an edge or at a corner of the body. The answer for a body gives the thickness, a point of each
   piece, and null when the body has no wall.
4. **The search.** The search is best first. It keeps a queue of items in the order of a lower bound of their distance, and
   takes the item with the smallest bound each time. An item is a pair of nodes of the tree of the boxes of the pieces
   (ADR-0206 item 2), a pair of opposite pieces, or a pair of parts of two pieces. The bound of a node pair is the gap of its
   boxes, and the bound of a piece pair or a part pair is the distance of its nearest points. A pair of opposite pieces goes
   into the queue only when some segment of the pair satisfies conditions 1 and 2 together. An exact test of a small linear
   problem decides this (the rule "apart"). The first part pair whose nearest points satisfy conditions 1 to 3 is the
   thinnest wall, because each item later in the queue has a bound that is not smaller. When the nearest points of a part pair
   are no wall, the larger part splits (a triangle into four, a polygon into one triangle for each side, to the mean of its
   vertices), and each new part pair that is not "apart" goes into the queue, to a depth of 6. A part pair that is still
   undecided at that depth makes the answer incomplete: `complete` is false, and a thinner wall can exist. Each step uses + - *
   / and comparisons on exact rationals, so each platform gives the same answer. Items with an equal bound come out in the order
   in which the search made them, so a tie has one answer.
5. **The gap (choice C3, option A).** The gap is the smallest gap of the pairs that the pair check classes as Apart, with its two
   bodies in the order of the query and a point of each. A pair that touches or overlaps is not a gap: the answer gives the
   count of such pairs as `contacts`, and `CheckInterference` gives each of them. No pair is intended and no joint changes a
   class here, because a print measure is the same for each pair. With fewer than two bodies, or with no pair Apart, the gap is
   null.
6. **The class and the marks (ADR-0157 items 6 and 7).** The answer gives `basis` = `Guaranteed`: each measure comes from the
   nominal geometry alone. Each wall and the gap give `meshOnly`, true for a mesh body or a body with a curved face, as in the
   pair check: the value is then exact for the triangles or the facets only. The facets of a hole lie inside its circle, so
   the wall at a hole on the facets is at most the depth of one facet thicker than on the circle.
7. **The work.** The wall of each body and the gap of each pair have the limit of 150,000 tests of the pair check (ADR-0206 item
   3). A measure that passes the limit is refused with `E-CHECK-WORK-LIMIT`, and the message names the body or the pair.

## Alternatives considered

- **C1 B: two queries, `GetThinnestWall` and `GetSmallestGap`.** Each is smaller, but row K30b reads both measures for one
  requirement, and one answer names the bodies of both.
- **C1 C: a member of `CheckInterference`.** The pair check gives one answer for each pair, and a wall is a measure of one body.
- **C2 B: the wall along the inner normal from each point of the boundary (a ray method).** It is common in print software, but
  it samples points, so the answer depends on the count of the samples and is not exact.
- **C2 C: the wall from a medial axis.** It is exact for a polyhedron but much larger work, and the kernel has no medial axis.
- **C2 D: refuse a body with a curved face, as `GetDistance` does (ADR-0180 item 6).** Most parts have a hole, so most parts then
  have no measure. The pair check already measures such a body on its facets with a mark.
- **C3 B: the gap of each pair.** The pair check already gives it. Row K30a asks for the smallest gap only.
- **C3 C: a contact as a gap of 0.** For a print, two bodies that touch fuse, but that is a fault of the pair check
  (`CheckInterference`), not a gap.

## Consequences

**Good:** an agent and a client read the thinnest wall of each body and the smallest gap in one query, with the bodies that each
covers and the class of ADR-0157 item 7. The gap reuses the pair check, so the two answers agree. The answer is exact and the
same on each platform.

**Bad:**
- A sharp edge between two opposite faces (an angle below 90°) is no wall, so its thin tip is outside the measure. On a mesh
  body the triangles of a face can split such an edge in another way, so a mesh can give a wall near the tip that a native body
  does not give.
- Condition 3 tests a crossing strictly inside a piece. A segment that leaves the body exactly through an edge or a vertex of
  another piece is not seen.
- The search can stop undecided at the depth limit. The answer then says so with `complete`, and the value is a wall of the body,
  not the thinnest one with certainty.
- The print orientation, the supports and the overhangs are outside this record (ADR-0213 item 10).
- The time on a large body is long. On the lamp support case of seven bodies (the test fixture `LampSupportCase`) the query takes about 34 seconds on the
  computer of the owner, of which the pair check takes 10 seconds and the wall of one body 18 seconds. Row K30b examines the
  time.

## History

- 2026-12-18 · TASK-0565 · Accepted: the recommended option for C1 to C3, under the autonomous order of the owner of
  2026-12-18.
- 2026-12-18 · TASK-0568 · ADR-0252 amends items 1 and 6: the query also takes a requirement for the wall and one for the gap,
  and gives the pass or the fail of each measure against its value, with the class `DependsOnData`.
- 2026-12-25 · TASK-0660 · ADR-0299 amends item 3: 120 degrees, or the nearest place. The query has the name `CheckWallsAndGaps`.
- 2026-12-25 · TASK-0667 · ADR-0305 amends item 3: a sharp edge or a pinched place makes the answer not complete.
- 2026-12-25 · TASK-1224 · ADR-0615 amends the last line of the limits: the person gives the face on the plate, and a surface in the air is
  information.
