---
id: 0283
title: The order of assembly decides a convex prism in a passage of another body before the sweeps of the features
status: Amended
topic: Kernel, queries, assembly
date: 2026-12-20
supersedes: []
superseded-by: []
amends: ['0200']
amended-by: ['0305', '0611']
enforced-by: Design.Tests/Queries/CheckAssemblyOrderTests.cs
notes: Phase P0.262, TASK-0630. Finding E262 of the codebase review of 2026-11-29 (R-0089); the owner, 2026-12-20, answer 7 A.
---

# ADR-0283 — The order of assembly decides a convex prism in a passage of another body before the sweeps of the features

This document uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

`CheckAssemblyOrder` (ADR-0200) finds each stop with an exact sweep: it tests each vertex against each face and each edge against
each edge of the two bodies. Finding E262: a round pin in a through hole of the command `Hole` needs 5,458,464 such tests, 55 times
the bound of work of item 5 (100,000), so the order is refused with `E-CHECK-WORK-LIMIT`. The facets of the pin and of the hole
give the count. The owner answered A on 2026-12-20 (TASK-0624): a rule for a coaxial cylinder in a hole comes before the tests of
the features.

## Decision

1. A body is a prism when its solid is convex (no vertex is in front of the plane of a face), each face is parallel or
   perpendicular to one axis of the Document, and each vertex is on one of the two ends along that axis. Each axis
   that fits counts, in the order x, y, z. The second and the third axis have a count of work of their own, and above it the rule leaves them out. The section is the convex hull of the vertices across the axis. A cylinder of `CreateCylinder`
   is a prism along its axis; a box is a prism along x, y and z.
2. For each pair of a prism p and another body q in different parts, the rule comes before the sweeps. The column is the
   section of p, extended along the axis over the ends of p and of q. When the column shares no volume with q, q is a passage
   of p: q never stops p along the axis of p. In each other direction, q stops p when the volume that p sweeps up to the end of
   its reach (the convex hull of the section and of the section at the end of the move, between the ends of p) shares a volume
   with q. A move of q is a move of p in the opposite direction. A pair that the rule decides has no sweep.
3. The rule gives no distance. When the order is stuck, each stop of a stuck part that the rule decided gets its distance from
   the sweep of ADR-0200 item 4, under the same bound of work. Thus a complete order needs no sweep of the pair, and a stuck
   order gives the same distances as before.
4. When the column shares a volume with q, and p itself shares a volume with q, the two bodies already overlap. Each move that
   reaches q stops at the distance 0, as the sweep of item 4 also finds. A round pin of radius 3 in a hole of diameter 6 is such
   a pair: its facets go past the facets of the hole. When the column shares a volume with q and p does not, the rule does not
   apply, and the sweeps decide the pair as before (a blind hole, for example).
5. Each intersection of the rule counts its products of polygons in the work of item 5. Since ADR-0611 item 4 the rule has a count and a limit of its own.

Each test uses + - * / and comparisons on exact rationals, and the intersections of the kernel (ADR-0181). The rule changes no
result of the order: it gives the same stops as the sweeps, with fewer tests.

## Alternatives considered

- A rule that reads the records of a cylinder and a hole. It needs the tessellation of each, and it does not cover a square peg
  or a pin from an extrude.
- A larger bound of work. The pin needs 55 times the bound, and the time of a sweep grows with the product of the facets.

## Consequences

- The pin of radius 2.5 in the hole of E262 gives an order. The test of the two pins of E262 took about one second on the
  computer of the owner. `CheckAssemblyOrderTests` holds the rule on a peg of four sides since TASK-0645. A part whose
  distances need the sweeps of a round pin can still pass the bound when it is stuck.
- A pair of a prism and a body beside it costs up to five intersections, and no sweep.

## History

- 2026-12-20 · TASK-0630 · Created.
- 2026-12-24 · TASK-0645 · The test of the round pin is gone (ADR-0290 item 3). Small tests hold the direction, the refusal and the five intersections.
- 2026-12-25 · TASK-0667 · ADR-0305 amends the decision: a layer that only the rounding makes is no shared volume.
- 2026-12-25 · TASK-1217 · ADR-0611 amends item 5: the rule has its own count, and it stops before an intersection when it cannot apply.
- 2026-12-26 · TASK-1650 · Item 1: the rule tries each axis that fits, and not the first one only (R-0107).
