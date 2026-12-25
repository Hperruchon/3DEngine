---
id: 0210
title: The class of a pair with a mesh body comes from the crossings of the boundaries and one test of a point inside, before the exact intersection
status: Amended
topic: Kernel, queries, assembly
date: 2026-12-05
supersedes: []
superseded-by: []
amends: ['0182']
amended-by: ['0239']
affects:
  - Design.Core/Queries/MeshCrossings.cs
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
enforced-by: Design.Tests/Queries/MeshCrossingsTests.cs
notes: Phase K27, TASK-0516. The owner answered the two questions of K27 and the four questions of R-0091 with the recommended option on 2026-12-04 and 2026-12-05.
---

# ADR-0210 — The class of a pair with a mesh body comes from the crossings of the boundaries and one test of a point inside, before the exact intersection

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The pair check `CheckInterference` (ADR-0182) runs the exact intersection of the owned kernel for each pair whose boxes share a
volume. For two meshes of an STL file this intersection is slow. The measure of P0.209 (TASK-0514, R-0091 Q4) found that a test
of an overlap of two meshes takes from 0.39 to 1.69 ms, not the 30 to 80 µs of ADR-0206 item 3. One check of the 7 SIXpack
files spent 179,307 tests and was refused after 83.4 s.

Row K27 of `docs/roadmap.md` gives the class of such a pair from exact crossings of the triangles over the tree of boxes of K24
(ADR-0206 item 2), with no overlap volume. A pair with no volume and no box is a new meaning of the result, so the session
asked two questions. On 2026-12-04 and 2026-12-05 the owner took the recommended option for each one, and for the four questions
of R-0091:

| Question | Answer of the owner |
| --- | --- |
| K27 Q1 The result | A new value `Crossings` of `basis`. An overlapping pair from crossings gives `volume` 0 and `box` null; no new field. |
| K27 Q2 The rule of a contact | Two triangles that cross through each other: `Overlapping`. Triangles that only meet at a point, on an edge or on a flat area: `Touching`. One body fully inside the other: `Overlapping`, by one test of a point inside. |
| R-0091 Q1 | The owner gives a new export of the Spiderbot files later. |
| R-0091 Q2 | A small P0 task corrects the message of `E-MESH-UNSUPPORTED` for a triangle with no plane, after K27. |
| R-0091 Q3 | The limit of 40,000 pieces (ADR-0206 item 4) does not change now. |
| R-0091 Q4 | No new row: the acceptance of K27 adds that one check of the 7 SIXpack files gives a class for each pair, within the limit of work and in less than 12 s. |

## Decision

1. **The basis `Crossings` (K27 Q1 A, amends ADR-0182 items 4 and 6).** `CheckBasis` gets the value `Crossings`: the class
   comes from the geometry of the Document alone, from the crossings of the two boundaries. Such a pair is `Overlapping` with
   `volume` 0, `box` null, `gap` 0, and `pointA` and `pointB` null. The marks `intended` and `fault` are as for each overlap. A
   pair of item 3 or item 4 has the basis `Guaranteed` and the values of ADR-0182 item 4. No record of `Design.Contracts`
   changes: `CheckBasis` is in `Design.Core/Queries`.
2. **The evidence of a crossing (K27 Q2 A).** For a pair with a mesh body whose exact boxes share a volume (ADR-0182 item 3),
   `MeshCrossings.Evidence` walks the two trees of boxes of ADR-0206 item 2. It visits each pair of nodes whose closed boxes
   meet, the left child first, and in two leaves each pair of polygons whose closed boxes meet. Each polygon is a convex
   polygon of the joined tiles (ADR-0206 item 1), with its vertices counter-clockwise about its normal, which points out of its
   solid. The walk stops at the first evidence, of one of two kinds:
   - an edge of a polygon of one side has its two ends strictly on the two sides of the plane of a polygon of the other side,
     and it goes through a point strictly inside that polygon. Near that point the other solid is a half-space. The edge is on
     the boundary of its own solid and enters that half-space, so the two solids share a volume;
   - two polygons in one plane, with normals in the same direction, share an area: no edge of one has each vertex of the other
     on its outer side or on its line. Near a point inside both, the two solids are the same half-space.

   Two polygons that only meet at a point, on an edge, or on a flat area with opposite normals give no evidence.
3. **A body inside the other (K27 Q2 A).** With no evidence, the check computes the gap of ADR-0182 item 4 by the walk of
   ADR-0206 item 2. When the gap is above zero, the two boundaries do not meet. When each body is a mesh body of one shell with
   no void (ADR-0182 item 7), one body is inside the other or the two are apart. A body is inside the other when its exact box
   is in the box of the other, faces included, and the first vertex of its first polygon is inside the other. The test of the
   point (`MeshCrossings.Inside`) counts the polygons that a ray from the point crosses strictly inside them: an odd count is
   inside. The ray takes the first direction of a fixed list of six that is of use. A direction is of no use when its ray
   meets an edge or a vertex, or lies in the plane of a polygon that it meets. The six directions are:
   (1, 1/7, 1/13), (1/17, 1, 1/29), (1/31, 1/37, 1), (−1, 3/41, 5/43), (7/47, −1, 9/53) and (11/59, 13/61, −1).
   A body inside the other gives `Overlapping` with the basis `Guaranteed`: the intersection is the whole inner body, so the
   values are its exact volume and its exact box. Else the pair is `Apart` with the gap of the walk. The check tests A inside B
   first, then B inside A.
4. **The exact intersection in the other cases.** A gap of zero with no evidence, a body that is not a mesh body of one shell
   with no void, or a point whose six directions each meet an edge, a vertex or a plane, runs the exact intersection of ADR-0182
   item 3, with the gap of item 3 when it gives no volume. So a contact with no crossing keeps the exact class and the exact
   values, as does a native body or a mesh body of more than one shell when no crossing is found. A native body that crosses
   a mesh body gives `Crossings`.
5. **The work (amends ADR-0182 item 8).** Each test counts in the work of the check (ADR-0206 item 3), with the limit of 150,000
   tests: a test of two boxes of the trees is 1; a test of two polygons is the product of the counts of their vertices; a
   test of the point against one polygon is the count of its vertices. In the walk of item 2, the test of a pair of leaves
   holds the tests of the boxes of their polygons, at most 4 × 4. The walk of the gap counts each of those as 1 (ADR-0206
   item 3). The walk of item 2 and the test of item 3 read the cancellation token as the walk of the gap does. With this rule
   one check of the 7 SIXpack files on the computer of the owner gives 10 pairs apart and 11 overlapping, with 143,903 tests in
   3.3 s to 5.5 s (R-0091 Q4 A: less than 12 s). With each box of two polygons counted as 1, the same check counts 180,049
   tests and is refused. The walk of item 2 comes before the gap: with the gap first, Body × Lid counts 54,096 tests in place
   of 41,053, because the walk of the gap at a gap of zero is long, and the same check is refused.
6. **Determinism.** Each step uses `+`, `-`, `*`, `/` and comparisons on exact rationals, in a fixed order: the walk of the
   trees, the order of the pieces and the order of the six directions. Each platform gives the same class, the same values and
   the same count of work.
7. **The amendments.** This ADR amends ADR-0182: item 3 (the class of a pair with a mesh body comes from items 2 to 4 of this
   ADR first), item 4 and item 6 (the basis `Crossings`, with no volume and no box), item 8 (the counts of item 5) and item 10 (a
   mesh body in a check).

## Alternatives considered

- **The exact intersection for each mesh pair.** Refused: the SIXpack check is refused after 83.4 s (R-0091 Q4).
- **A volume from a sample of points.** Refused: it is not exact, and the answer depends on the sample.
- **A new field "volume known" in the pair.** Refused by the owner (K27 Q1): a value of `basis` says the same thing, as ADR-0157
  item 7 gives for a later check.
- **A contact with no crossing as `Overlapping`.** Refused by the owner (K27 Q2): two parts that touch by design are not a fault,
  as in ADR-0182 item 5.

## Consequences

**Good:** a check of the parts of the two robots of the owner gives a class for each pair in seconds, with one answer on each
platform. A nested body keeps its exact volume. A contact with no crossing keeps the exact path.

**Bad:** an overlap from crossings has no volume and no box, so a client cannot say how deep the overlap is; the basis says so.

A contact of two meshes with no crossing runs the walk of item 2, then the gap, then the exact path. The walk counts each pair
of polygons along the contact. The bracket of `testdata/stl/bracket.stl` and a mesh box flush on its base and its wall count
7,843 tests in about 233 ms, against 158 tests in about 178 ms before this ADR. So a check of an assembly with many contacts reaches the
limit of work sooner (R-0092). A mesh of more than one shell with no crossing also runs the exact path. A point whose six
directions each meet an edge also does; a design of round numbers can hit this, and the result stays exact.

Item 2 needs a solid that is a half-space near each point strictly inside a polygon. `Brep.Valid` (ADR-0182 item 7) does not
refuse material of zero thickness: a void with a face on a face of the outer shell, or a fin of zero thickness. A body that
crosses such a face strictly inside it gives `Crossings` where the exact path gives `Touching`.

**Next:** P0 corrects the message of `E-MESH-UNSUPPORTED` for a triangle with no plane (R-0091 Q2 A). R37 checks the SIXpack
scenario from start to end.

## History

- 2026-12-05 · TASK-0516 · Accepted: the answers K27 Q1 A and Q2 A and R-0091 Q1 A to Q4 A of the owner, the evidence, the test of
  a point inside, and the measure of the 7 SIXpack files.
- 2026-12-14 · TASK-0552 · ADR-0239 amends item 2: a joint pair whose class comes from the crossings keeps `Overlapping` and
  `Crossings`, with no fault (row P11e, R-0098).
