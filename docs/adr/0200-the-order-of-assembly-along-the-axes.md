---
id: 0200
title: The query CheckAssemblyOrder gives an order in which each part leaves along one of the six axis directions, or the parts that no such move takes out
status: Amended
topic: Kernel, queries, assembly
date: 2026-11-29
supersedes: []
superseded-by: []
amends: []
amended-by: ['0206', '0283', '0305', '0611', '0618', '0620']
affects:
  - Design.Core/Queries/CheckAssemblyOrderQuery.cs
  - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
  - Design.Core/Queries/ExactSweep.cs
  - Design.Core/Queries/CheckInterferenceQueryHandler.cs
  - Design.Core/Hosting/HandlerCatalog.cs
  - Design.Core/DiagnosticCodes.cs
  - Design.Api.Http/Endpoints/SchemaDiagnosticsEndpoint.cs
  - Design.Tests/Queries/CheckAssemblyOrderTests.cs
enforced-by: Design.Tests/Queries/CheckAssemblyOrderTests.cs
notes: Phase K19, TASK-0499. No change of Design.Contracts. The standing order of 2026-11-28 answered the open choices with the recommended option; the coordinating session gave the rule of a touch (item 4) as its recommendation.
---

# ADR-0200 — The query CheckAssemblyOrder gives an order in which each part leaves along one of the six axis directions, or the parts that no such move takes out

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row K19 of `docs/roadmap.md` asks for the order of assembly along the axes: a query moves a part or a group along each of the six
axis directions and each screw axis, and gives an order in which each part can leave, or says that this family of moves has none
(ADR-0157 item 14). The screw of P19 does not exist yet, so no screw axis exists.

The engine has the parts already. The owned kernel gives the exact solid of each body (ADR-0058), the pair check gives the exact
intersection of two solids (ADR-0182), and the travel of a slider has an exact sweep of one solid along a direction past another
(ADR-0196 item 2). A query is a part of `Design.Core`, so the query needs no change of `Design.Contracts`, and the standing order
of 2026-11-28 answered each open choice with the recommended option.

The parts of an assembly touch at the start: a block stands on a plate, and a pin fills a hole. So a touch must not stop each
move. The rule of the travel, where a pair that touches at the lower limit has its contact there (finding E257), is right for a
joint, which has no direction to leave, and wrong for an order of assembly.

## Decision

1. **The query.** `CheckAssemblyOrder` (schema version 1) takes `bodyIds`, the bodies of the assembly with the rules of
   `CheckInterference` (two or more; no value gives each live body in the order of the log), and `groups`, the groups that move
   as one, separated by commas, with the bodies of a group separated by colons. A group has two bodies or more of the order, and
   a body is in one group at most; else `E-CHECK-GROUP-INVALID` (new). A body that the owned kernel does not hold gives the codes
   of the measure queries. The query moves the solids in memory and writes nothing to the log; it needs no fork.
2. **The family of moves.** A part is one body, or one group. A part moves along one of the six axis directions of the Document,
   in this order: `+x`, `-x`, `+y`, `-y`, `+z`, `-z`, by any distance from zero, with no turn. The screw axes wait for P19; their
   moves join this family when a screw exists.
3. **The order and the answer (amended by ADR-0305 item 5, ADR-0618 item 6 and ADR-0620 item 1: a pressed pin leaves along its axis).** A part is free in a direction when no body of another part that stays shares a volume with it
   at any distance of the move. The first part in the order of the bodies that is free in some direction leaves in the first such
   direction, and the query continues with the parts that stay. The last part is the base and has no direction. A part that is
   free stays free when another part leaves, so when this family has an order, the query finds one. The answer gives
   `complete`, the `steps` in the order in which the parts leave (the order of assembly is the reverse), and, when the order is
   not complete, each part that stays with the first body that stops it in each direction and the distance of that stop.
4. **The rule of a touch (amended by ADR-0305 item 6; recommended: an exact intersection between two events).** The sweep of ADR-0196 item 2 gives each
   distance at which the two solids touch. Between two such distances the solids keep the same faces in contact, so they share a
   volume at each distance of the interval or at none. The exact intersection of the kernel at the middle of each interval
   decides, and a stop is at the start of the first interval with a shared volume. So a touch that slides along a face or leaves
   it stops nothing; a touch where the move goes into the other body stops at its distance, 0 for a touch at the start; a slide
   along a face into a step stops at the step. The same test holds for a touch at an edge or a vertex only. The sweep and its
   count of the work move with no change from `CheckTravelQueryHandler` to `Design.Core/Queries/ExactSweep.cs`, and the travel
   keeps the rule of E257.
5. **The work (replaced by ADR-0611 items 3 and 4: the first shared volume, and three limits).** The query counts the work of the sweeps of each pair of a body that moves and a body of another part whose
   boxes the move can bring together, before the first sweep, and the products of the polygons of each intersection, as they
   come. Each count has the limit of the pair check (ADR-0182 item 8); above it the query gives `E-CHECK-WORK-LIMIT`. ADR-0206
   item 7 (TASK-0493): the limit of each count is `ExactSweep.SweepLimit`, 100,000, the value of the old limit of the pair check;
   the new count of the pair check does not apply here.
6. **Exact and the same on each platform.** Each decision uses `+ - * /` and comparisons on exact rationals, and the directions
   are exact. A distance of the answer leaves as the nearest double.

## Alternatives considered

- **A test of the normals of the faces in contact (the first recommendation of the coordinating session).** A touch stops a move
  when the direction has a negative dot product with the outward normal of a face of the fixed body in contact, or a positive one
  with that of the moving body. For a touch inside the faces it gives the result of item 4. For a vertex or an edge on the border
  of a face it stops a move that slides past the edge: a block beside a cube, which touches the top edge of the cube with its
  bottom edge, can go down along the side of the cube, but the normal of the top face of the cube stops it. Item 4 needs no such
  case.
- **A small step from the start, with no events.** A step of a fixed length misses a stop nearer than the step, and a step
  smaller than each feature has no exact bound.
- **The screw axes now.** No body is a screw before P19.
- **A search of each order.** The greedy order of item 3 finds an order when one exists, so a search adds work and no answer.

## Consequences

**Good:**
- An agent gets an order of assembly of the parts of a document, or the parts that block each other, with the body and the
  distance of each stop.
- A touch at the start does not stop a part that leaves it, and the answer is exact.

**Bad:**
- A part that leaves only by a turn, or along another direction, is stuck in this family.
- A pair that shares a volume at the start, as a press fit, stops each direction, also when the person intends that overlap.
- The work of the intersections grows with the count of the touches along a move; bodies with holes reach the limit soon (K24).

## History

- 2026-11-29 · TASK-0499 · The record, Accepted under the standing order of 2026-11-28. The sweep of ADR-0196 moved to
  `ExactSweep.cs`.
- 2026-11-29 · TASK-0502 · Finding E261 of the codebase review of 2026-11-29: with no `bodyIds` the order needs two live bodies
  or more too, else `E-CHECK-PAIR-INVALID`, as an explicit list of one body gets (item 1). Until TASK-0502 a Document of no live
  body threw, and one live body gave a complete order. Finding E262: one round pin in its hole passes the bound of work of item 5;
  row K24 decides that bound.
- 2026-12-04 · TASK-0493 · ADR-0206 amends item 5: the counts of the order keep the limit of 100,000 as `ExactSweep.SweepLimit`; the new count of the
  pair check does not apply. Finding E262 stays open in R-0089.
- 2026-12-20 · TASK-0630 · ADR-0283 amends items 3 to 5: a convex prism in a passage of another body is decided before the
  sweeps, and a stuck part gets the distances of those stops from the sweeps. Finding E262 is fixed; R-0089 closes.
- 2026-12-25 · TASK-0667 · ADR-0305 amends items 3 and 4: a pinched slide or a held screw makes the order undecided, and a layer of rounding is a touch.
- 2026-12-25 · TASK-1217 · ADR-0611 amends items 4 and 5: the query looks for the first shared volume of a move, and it has three counts with their limits.
  The answer does not change.
- 2026-12-26 · TASK-1229 · ADR-0618 amends item 3: the hook of a lid goes past its bump, and nothing else of the two bodies.
- 2026-12-26 · TASK-1645 · ADR-0620 amends item 3: a pin with the function `press` and a tightening in its range does not stop a move along its axis.
