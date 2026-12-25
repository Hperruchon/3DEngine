---
id: 0630
title: The order of assembly decides a convex prism in a passage of another body before the sweeps of the features
status: Done
phase: P0.262
opened: 2026-12-20
depends-on: [0629]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0200, 0206, 0275, 0283]
writes:
  create:
    - tasks/TASK-0630-a-prism-in-a-passage-before-the-sweeps.md
    - docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md
    - Design.Core/Queries/PrismPassage.cs
  modify:
    - tasks/TASK-0630-a-prism-in-a-passage-before-the-sweeps.md
    - tasks/TASK-0629-the-reserved-markers-leave-the-contracts.md
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Tests/Queries/CheckAssemblyOrderTests.cs
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/README.md
    - docs/register.md
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid: []
---

# TASK-0630 — The order of assembly decides a convex prism in a passage of another body before the sweeps of the features

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Finding E262 of the codebase review of 2026-11-29 (R-0089): one round pin in a through hole needs 5,458,464 tests of the sweeps of
`CheckAssemblyOrder`, so the order is refused with `E-CHECK-WORK-LIMIT`. Answer 7 of the owner on 2026-12-20 (TASK-0624): A, a
rule for a coaxial cylinder in a hole before the tests of the features.

## Goal

A round pin in its through hole gets an order, with the same stops as the sweeps give.

## Scope

In: `PrismPassage` (the prism of a solid and the rule of a passage), its use in `CheckAssemblyOrderQueryHandler`, ADR-0283, the
History of ADR-0200, three tests in place of the test of the refusal, and the close of R-0089.

Out: a larger bound of work, and the travel of `CheckTravel`, which uses the same sweep.

## Acceptance criteria

- [x] The pin of radius 2.5 of E262 gets a complete order; the test fails when the rule is off (the old refusal comes back).
- [x] The pin of radius 3, which overlaps the facets of the hole, is stuck with a stop at 0 in each direction.
- [x] A stuck peg gets the distances of the stops of its passage from the sweeps; the test fails when those distances are not
  computed.
- [x] A box is a prism along x, a cylinder along its axis, and a plate with a hole is no prism.
- [x] `dotnet test` passes, and the write-set check and the repository gates pass.

## Outcome

See the ledger entry v0.614.

## Method

Read `CheckAssemblyOrderQueryHandler` (items 3 to 5 of ADR-0200), `ExactSweep`, `KernelSolid.Extrude` and
`PlanarBoolean.Intersect`, which gives null when two solids only touch. A probe printed the counts of the pin (66 polygons, a
section of 64 points) and of the plate (233 polygons), and showed that the column of the pin of radius 3 shares a volume with
the plate.

Self-review: the rule gives the stops of the sweeps. Along the axis, the column holds each place of the moved prism up to the
end of the box of the other body. Across the axis, the swept volume of a convex prism is the convex hull of its section at the
start and at the end, and an interior point of it is an interior point of the prism at one distance.

## Progress

- 2026-12-20: opened from answer 7 of TASK-0624.
- 2026-12-20: the change, entry v0.614. Records the green run of TASK-0629. Closed at v0.614.
- 2026-12-20: run 50627191595 of the branch (`abc6ae3b`) passed at attempt 1; merged to `main` at `6a1ae168` (TASK-0631).
