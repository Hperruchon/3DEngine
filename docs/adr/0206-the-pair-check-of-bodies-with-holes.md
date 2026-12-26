---
id: 0206
title: The pair check of bodies with holes joins the tiles of each face, walks a tree of boxes, and counts its tests as they run
status: Amended
topic: Kernel, queries, assembly
date: 2026-12-04
supersedes: []
superseded-by: []
amends: ['0182', '0188', '0195', '0196', '0200']
amended-by: ['0611', '0619']
affects:
  - Design.Kernel/Bsp.cs
  - Design.Kernel/KernelSolid.cs
  - Design.Kernel/PlanarBoolean.cs
  - Design.Kernel/SplitCount.cs
  - Design.Core/Queries/NearestPoints.cs
  - Design.Core/Queries/CheckInterferenceQuery.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Queries/CheckTravelQuery.cs
  - Design.Core/Queries/CheckTravelQueryHandler.cs
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Design.Core/Queries/ExactSweep.cs
  - Design.Core/Preview/PreviewDifferences.cs
  - Design.Tests/Queries/PairCheckWorkTests.cs
  - Design.Tests/Queries/CheckInterferenceQueryTests.cs
  - Design.Tests/Queries/CheckTravelTests.cs
  - Design.Tests/Scenarios/ScenarioFixtures.cs
  - Design.Tests/Http/ProposalAcceptTests.cs
enforced-by: Design.Tests/Queries/PairCheckWorkTests.cs
notes: Phase K24, TASK-0493. The owner answered "Join tiles + box tree (Recommended)" on 2026-11-30 (P0.205). The values of the limits and the way of the count are choices of the session under the standing order of 2026-12-04. No change of Design.Contracts, of a command or of an event kind.
---

# ADR-0206 — The pair check of bodies with holes joins the tiles of each face, walks a tree of boxes, and counts its tests as they run

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K24: the bound of work of ADR-0182 item 8 refused 8 of the 21 pairs of the lamp case of K10b with `E-CHECK-WORK-LIMIT`, from
126,968 to 2,801,550 products of pieces for one pair, above the limit of 100,000. The bound counted f_A × f_B before the first
split, because the old gap search compared each piece of one body with each piece of the other. The booleans of the holes cut
each plane face into many convex pieces (tiles), so a body with a hole has many pieces. The travel of K12a used the same bound
for each sample, so the lamp case had no travel either.

The proposal `e4ded768:docs/proposals/2026-11-28-the-pair-check-of-bodies-with-holes.md` gives the measures. On 2026-11-30 the owner
answered "Join tiles + box tree (Recommended)": join the tiles in a copy for the check and the travel (Q2 A), take a tree of
boxes built in a fixed order for the gap, and set a new bound from a new measure that stays a count (Q3 A).

The measures of TASK-0493 (2026-12-04, a Debug build on the computer of the owner, probe tests that were not committed):

- The join: the crossbar goes from 1,966 to 784 pieces, the bracket from 1,425 to 599, the knob from 538 to 322 and the arm
  from 236 to 196. The join of the crossbar takes 264 ms. Each volume stays.
- The tree: the gap search of the 21 pairs of the lamp case needs about 92,000 tests in all. The worst pair, the bracket and
  the knob (gap 0.25 mm), needs 58,142 tests and 4.5 s, about 78 µs for each test. Two spheres of 3,968 triangles, 10 mm
  apart, need 1,115 tests and 73 ms; until TASK-0493 they needed 15,745,024 products and 101 s.
- The intersection: the three pairs of the lamp case whose boxes share a volume take from 20 to 98 ms and give no volume. Two
  spheres that overlap need 28.8 million splits of the kernel and 14 s; a sphere and a plate 6.2 million splits and 1.2 s. A
  split took from 0.2 to 0.64 µs.

## Decision

1. **The joined tiles.** `KernelSolid.JoinedTiles` gives a copy of the solid with fewer polygons. Two convex polygons of one
   plane, with the same side, that share a whole edge become one polygon when their union is convex; a vertex on a straight
   line between its neighbours goes. A map of the directed edges gives the polygon on the other side of each edge, and the
   walk takes the polygons in their order, so each run gives the same polygons. The union takes the place and the tag of the
   earlier polygon. Each test uses `+ - *` and comparisons on exact rationals, so each point, each volume and each distance of
   the copy is the value of the solid. Tiles that meet at a T-junction do not join. The pair check and the travel read the
   copy (Q2 A); the solids of the Document, the faces, the exports, the hashes and the images do not change.
2. **The tree of boxes.** `NearestPoints.Tree` holds the pieces of one side in a tree of exact boxes: a node of more than 4
   pieces splits on the axis where its box is longest (x, then y, then z), the pieces go in the order of the centre of their
   box on that axis and then of their index, and the first half goes left. The search walks the two trees with a stack, the
   nearer pair of children first. It skips a pair of nodes whose boxes are further than the best pair, or at the same distance
   when its first pieces come after the best pair. The answer is the answer of the old loop: the least square of the distance,
   and of those the first pair in the order of a, then of b (ADR-0180 item 4). The public search with no count stays, for the
   measure queries.
3. **The work as a count of tests (amends ADR-0182 item 8).** The check counts its tests as they run, in place of a count of
   products before the first split. A test of two boxes of the trees is 1; a test of two pieces is the product of the counts of
   their vertices; 100 splits of an intersection or a subtract of the kernel are 1 (`SplitsPerTest`). The limit of one check is
   150,000 tests (`WorkLimit`): at the slowest measured rate, about 80 µs for a test, one check takes about 12 s at most, as
   the old limit gave for an intersection. When the count passes the limit, the check stops and is refused with
   `E-CHECK-WORK-LIMIT`; a refused check gives no pair. `PlanarBoolean.Intersect` and `Subtract` take a `SplitCount`: the
   walk throws `SplitLimitException` at the split that passes the count, and the count gives the splits that the walk did.
   The limit is a count on the thread and not a time, so each platform and each replay stops at the same test. The limit
   changes no result of a walk that ends under it. The test of the shells of a mesh body (ADR-0182 item 7) runs under the
   same count; its count of products before the test goes.
4. **The count of the pieces before the solids (amends ADR-0182 item 8, finding E237).** Before the solid of each body, the
   check adds the counts of the pieces of the bodies, one for each triangle of a mesh body. Above 40,000 (`PieceLimit`) it is
   refused with `E-CHECK-WORK-LIMIT`, so a large STL file is refused before its exact volume, its B-Rep and its shells, as
   TASK-0449 decided.
5. **The preview (amends ADR-0188 item 8).** The bound of one preview is the limit of one check, now 150,000 tests. The fork
   gives each check the work that the bound leaves, and the check gives the work that it counted. A check that the count stops
   has spent the work that it got, so it and each pair after it in the order of the plan have the state `limit`.
6. **The travel (amends ADR-0195 item 5 and ADR-0196 item 3).** The travel joins the tiles of each body once, builds the tree
   of each body that does not turn once, and gives each sample of a pivot a new count with the limit of one check. A sample
   whose count passes the limit refuses the travel with `E-CHECK-WORK-LIMIT`. Before the join, the count of the pieces of the
   bodies has the limit of item 4. The test of the contacts of a slider at its lower limit has one count with the limit of one
   check.
   Since ADR-0619 a pivot has cells and no samples: only its exact overlap tests use this count.
7. **The sweeps keep their own limit (amends ADR-0196 item 3 and ADR-0200 item 5).** A sweep of a slider and the sweeps and the
   intersections of the order of assembly count products of features, as before. Their limit is `ExactSweep.SweepLimit`,
   100,000, the value of the old limit of the pair check. The new count of item 3 does not count them. Finding E262 (one round
   pin in its hole passes the limit of the order) stays open: register entry R-0089.
   Since ADR-0611 item 4 this limit is for the slider only. The order has three limits of its own.

The alternatives:

- **A larger bound with a time limit (Q1 C).** Refused by the owner: a time decides an answer, and a slow runner gives another
  answer than a fast one.
- **A filter of the boxes in doubles that still loops over each pair of pieces (item 2 of the proposal).** Replaced by the
  tree in the answer of the owner: the loop stays f_A × f_B steps.
- **A count of products before the split, with the tree.** Refused: the work of the tree depends on the place of the bodies,
  not on the counts of the pieces, so a count before the search cannot bound it.
- **A count that includes the sweeps.** Refused in this row: the sweeps count features and not tests of the tree, and a change of
  their limit changes the order of assembly (E262), which this row does not measure.

## Consequences

**Good:** the check gives the class of each of the 21 pairs of the lamp case; the test that built the case and checked the
pairs one by one took 10 s (Debug build) until TASK-0645 removed it. Two spheres apart need about 1,100 tests in place of a refusal. The answer of each check that ran before TASK-0493 stays: the class, the volume,
the box and the square of the gap are the same. A check stops at a count, so each platform gives the same refusal.

**Bad:**
- The work of a pair now depends on the place of the two bodies and on their order, not on the counts of their pieces only.
  A refusal is known only after part of the work, so a refused check can hold the session up to its limit, about 12 s.
- The two points of a gap come from the joined pieces. When several pairs of points give the least distance, the pair of points
  can be another pair at the same distance than before TASK-0493.
- Two spheres that overlap are refused after about 15 million splits, from 3 to 10 s at the measured rates (the preview test of two
  spheres takes 6 s), where the old bound refused them before the first split.
- The join costs up to about 0.3 s for a body of 2,000 pieces, at each check of that body.

**Next:** R-0089 for the limit of the sweeps (E262). Row K12 checks the travel of the pivot of the lamp case.

## History

- 2026-12-04 · TASK-0493 · Created (phase K24).
- 2026-12-15 · TASK-0557 · The class of each pair of the lamp moved into the fixture of the scenario harness (ADR-0244 item
  4), so the affects field names `Design.Tests/Scenarios/ScenarioFixtures.cs`. No change of the decision.
- 2026-12-24 · TASK-0645 · The tests of the lamp case are gone (ADR-0290 item 3). `NearestTreeTests` and `PairCheckWorkTests` hold the tree of boxes on
  small pieces. No change of the decision.
- 2026-12-25 · TASK-1217 · ADR-0611 amends item 7: the order of assembly has its own three limits.
- 2026-12-26 · TASK-1637 · ADR-0619 amends item 6: the turn of a pivot is cells, with their own two limits.
