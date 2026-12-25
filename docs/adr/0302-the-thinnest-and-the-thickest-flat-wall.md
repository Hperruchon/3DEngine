---
id: 0302
title: The thinnest and the thickest flat wall of a body
status: Accepted
topic: Geometry, agent
date: 2026-12-25
supersedes: []
superseded-by: []
amends: []
amended-by: []
affects:
  - Design.Contracts/Geometry/WallRange.cs
  - Design.Core/Queries/GetWallRangeQuery.cs
  - Design.Core/Queries/GetWallRangeQueryHandler.cs
  - Design.Core/Queries/FlatWalls.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Tests/Hollow/WallRangeTests.cs
enforced-by: Design.Tests/Hollow/WallRangeTests.cs
notes: Row B4.3, TASK-0663. Another agent reviewed it (ADR-0289).
---

# ADR-0302 — The thinnest and the thickest flat wall of a body

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

A hollow part has walls of a wanted thickness. `CheckWallsAndGaps` gives the thinnest wall only. So a box with three walls of 2 mm and one of
2.3 mm gives 2, and nothing shows the wrong wall. The cases of `Design.Tests/Hollow/Cases/walls.json` give the expected answers.

## Decision

1. **The query `GetWallRange`.** It takes the `bodyId` of one body. It gives the thinnest and the thickest flat wall. Each wall has its thickness
   in mm, a point on each of its two faces and the names of these faces. The answer is a record of `Design.Contracts`, as the row says. Nothing enters a
   saved file.
2. **What is a flat wall.** Four conditions:
   1. The two faces are flat, and their normals are opposite within the global sine value (ADR-0225 item 4).
   2. A circle whose diameter is the thickness fits on both faces, at one place. So the rim and the bottom of a box are no wall.
   3. Behind the whole circle there is only material.
   4. The segment at the centre of the circle is a wall for `CheckWallsAndGaps` (ADR-0299 item 2). The query calls the same code.

   The parts of one plane are one flat face, also when they come from two steps, because a person sees one face. A step of at most
   0.000001 mm between two parts is the rounding of a turn, and the seam there does not cut the circle. A round face is no flat face, also when a cut leaves
   one facet of it: the design says what is round. Facets of one name that meet at an edge and are not parallel are round too. A name on two
   planes is not enough, because a copy of a tool keeps the names of its faces. Two faces with at most 0.01 mm between them touch, and they are no wall (ADR-0225).
3. **The search.** The pairs of planes go from the thinnest to the thickest, then from the thickest to the thinnest. For each pair, a search of cells
   finds a centre that is far enough from each edge, or it proves that no centre exists. The circle can be 0.000001 mm smaller in radius, for the rounding of
   a turned body. The search uses `+ - * /` and the square root on doubles. The segment and the thickness come from exact numbers.
4. **The limit of the work.** `complete` is false when a limit stopped a search. An absent wall is then "not known", and not "none". A body with more
   than 40,000 pieces is refused with `E-CHECK-WORK-LIMIT`, as in the other checks.
5. **An STL body is refused** with `E-MESH-UNSUPPORTED`. Its triangles do not say which faces are round, so a facet of a tube would count as a flat wall.
   `CheckWallsAndGaps` takes an STL body.

## Alternatives considered

- **Only the segment at one point, with no circle.** The rim and the bottom of an open box are then a wall of 32.
- **Each named face alone.** Two blocks side by side then have no wall when each one is narrower than its thickness.
- **An STL body with each pair of parallel triangles.** The query then gives a round tube a flat wall.
- **More fields in `CheckWallsAndGaps`.** Its thinnest wall also counts places that are not flat, so one answer would hold two meanings of "wall".

## Consequences

**Good:** the wall of 2.3 mm is found, with its place and its faces.

**Bad:** the query does not see the thin place at a round: `CheckWallsAndGaps` gives it. It does not see a wall that is narrower than its thickness, or a wall
between faces that are not parallel. The design does not say that a torus is round, so one facet that a cut leaves alone from a torus counts as flat.
Two blocks that a turn leaves 1e-15 mm apart have a real cut between them, and each side of it is a face, as for `CheckWallsAndGaps`.

## History

- 2026-12-25 · TASK-0663 · Written.
