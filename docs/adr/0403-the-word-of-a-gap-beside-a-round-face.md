---
id: 0403
title: The word of a gap holds for the true round faces, and one function gives it
status: Amended
topic: Geometry, assembly, calculation
date: 2026-12-25
supersedes: []
superseded-by: []
amends: ['0253', '0299', '0303', '0401']
amended-by: ['0307']
affects:
  - Design.Core/Queries/GapLimit.cs
  - Design.Core/Queries/WallLimit.cs
  - Design.Core/Queries/RoundFaces.cs
  - Design.Core/Queries/CutRoundEdge.cs
  - Design.Core/Queries/RoundGap.cs
  - Design.Core/Queries/CheckFitsQueryHandler.cs
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckWallsAndGapsQuery.cs
  - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
  - Design.Tests/Queries/RoundGapLimitTests.cs
enforced-by: Design.Tests/Queries/RoundGapLimitTests.cs
notes: Phase P0.504, TASK-0811. Findings E290, E282 and E283 of the two codebase reviews of 2026-12-25.
---

# ADR-0403 — The word of a gap holds for the true round faces, and one function gives it

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The kernel draws a round face as 64 flat facets. The corners of the facets are on the true surface, so the middle of a facet is inside a shaft or a
ball. Two checks compared the gap of the facets with the limit of a requirement. So two shafts of radius 100 in contact had a gap of 0.2409 mm and
the word "pass" for a limit of 0.2 mm (finding E290). `CheckFits` did not have this fault: it adds the depth of the facets (ADR-0299 item 6).

`CheckInterference` also had no tolerance for a gap on its limit (E282), and it judged the gap of an excluded body (E283). `CheckFits` judged a
function on such a body.

## Decision

1. **The word holds for the true shapes.** The depth of a round face is the greatest distance of its true surface from its facets. "Pass" needs a
   true gap that cannot be below the limit. "Fail" needs a true gap that cannot reach the limit. Each other case is "undecided".
   - Outside a hole, the true surface can be nearer than the facets. In a hole, it can only be farther.
   - The depth is 0.00125 of the radius for a cylinder and a cone, and 0.0025 for a ball. The true values are 0.0012045 and 0.00241. `CheckFits`
     uses the same numbers. They replace 0.0025 and 0.035 of ADR-0299 item 6.2, which refused to judge good parts.
   - At a sharp edge where another face cuts a round face, the true edge is farther from the drawn edge. The distance is the depth divided by the sine
     of the angle of the edge. At a point of two cuts it is longer. `CutRoundEdge` gives this distance for each facet.
   - At an inner edge, where a round face comes out of another face at less than 90 degrees, the true surface goes past the drawn edge. The distance
     is the same: the depth divided by the sine.
   - A wall behind a hole that is not thicker than the depth can be absent in the true part. The word beside it is "undecided" and not "fail".
   - A round face with no curve in the design, as a torus, has a depth of 0.01 of its size, and it counts for the two sides.
2. **Only the faces of the near place count.** A large round face far from the gap does not change the word of two flat faces. When the drawing
   and the depth do not decide, the curve of the design does: the centre of a ball or the axis of a shaft with the radius, and the two ends of the axis.
   So the flat end of a shaft can be on its limit and pass.
   - Two flat faces keep the word that they had.
   - An STL model does not say which of its faces is round. Its word is for its triangles, and `meshOnly` says so.
   - A contact is undecided (ADR-0303 item 5). An overlap that nobody declared fails, except when only the drawing of a hole can make it.
3. **One function gives the word.** `CheckInterference` and `CheckWallsAndGaps` call `GapLimit.Item`, so one pair has one word.
   - A gap that is less than 0.000001 mm below its limit is on the limit, and it passes (ADR-0401).
   - `CheckWallsAndGaps` gives the pair with the worst word, and the smallest drawn gap of these pairs. Its field `gap` stays the smallest drawn gap.
   - The crossings of two meshes that a joint puts together are undecided in the two checks (ADR-0239 item 3). `CheckWallsAndGaps` said "fail".
4. **An excluded body has no check of a gap** (`docs/design/registry.md`, section 11.7). `CheckInterference` leaves its pairs out of the limit, and it
   keeps them in the list of the overlaps. A query that names the body judges it. `CheckFits` does not count a function on a face of such a body. If no
   other function stays, the word is "not verified".

## Alternatives considered

- **One depth for the whole body.** It is shorter. It gives "undecided" for a good box with a large round far from the gap.
- **"Undecided" for each round face near the limit.** It is shorter too, and also true. It doubts the flat end of each shaft that is on its limit.
- **More facets.** The error is smaller, but it stays, and each old project gets another shape.
- **The exact distance of the true surfaces** for each pair of kinds. `CheckFits` does this for a shaft in its hole. The other pairs need one
  formula each. A later row can add one, and "undecided" then becomes a word.

## Consequences

**Good.** No round part passes because of its drawing, with the exceptions of the last three items below. A shaft, a ball and a round have the same depth in the three checks.

**Bad.**

- A gap that is within the depth of its limit can be "undecided" when neither the axis nor the centre decides. An example is the limit 0.38 mm for a
  shaft of radius 30 in a hole, with a true gap of 0.4 mm.
- The thin sharp edge of a cut round part has a longer distance, so its word is "undecided" more often.
- A torus that a cut makes very small can have a depth that is too small, because its size gives the depth.
- A true round surface that comes out of a flat face by less than the depth, where the drawing is all inside, is not seen.
- When the round face goes on over a next, lower face that its drawing does not come out of, the true surface can be above that face by less than the
  depth. This part is not counted. The first face can be several millimetres wide.

## History

- 2026-12-25 · TASK-0811 · Written.
- 2026-12-25 · TASK-0671 · ADR-0307 item 3 extends item 1 to the limit of a wall, and `WallLimit.cs` is in the affects field.
