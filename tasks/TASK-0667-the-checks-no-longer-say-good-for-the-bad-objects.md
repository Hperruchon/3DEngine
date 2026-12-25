---
id: 0667
title: The checks no longer say "good" for the known bad objects
status: Active
phase: B1.5
opened: 2026-12-25
depends-on: [0664, 0801]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0050, 0060, 0200, 0206, 0225, 0239, 0240, 0242, 0247, 0250, 0252, 0253, 0254, 0256, 0259, 0264, 0275, 0276, 0283, 0287, 0288, 0289, 0290, 0291, 0299, 0302, 0305, 0401]
writes:
  create:
    - tasks/TASK-0667-the-checks-no-longer-say-good-for-the-bad-objects.md
    - docs/adr/0305-no-good-word-without-a-proof.md
    - Design.Core/Queries/AxisCylinder.cs
    - Design.Core/Queries/PinchedPlaces.cs
    - Design.Core/Queries/PinchedSlide.cs
    - Design.Core/Queries/ScrewWay.cs
    - Design.Core/Queries/ToolWay.cs
    - Design.Tests/Queries/PlantedFaults/BadObjectsTests.cs
    - Design.Tests/Queries/PlantedFaults/RightWordJudgeTests.cs
  modify:
    - tasks/TASK-0667-the-checks-no-longer-say-good-for-the-bad-objects.md
    - Design.Core/Exact/LengthTolerance.cs
    - Design.Core/Queries/CheckAssemblyOrderQuery.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckScrewsQuery.cs
    - Design.Core/Queries/CheckScrewsQueryHandler.cs
    - Design.Core/Queries/CheckToolAccessQuery.cs
    - Design.Core/Queries/CheckToolAccessQueryHandler.cs
    - Design.Core/Queries/CheckWallsAndGapsQueryHandler.cs
    - Design.Core/Queries/PrismPassage.cs
    - Design.Core/Queries/UnreadBodies.cs
    - Design.Tests/Queries/CheckAssemblyOrderTests.cs
    - Design.Tests/Queries/CheckWallsAndGapsTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalsePassTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalseRefusalTests.cs
    - Design.Tests/Queries/WallAndGapLimitsTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0250-the-print-measures-of-the-geometry.md
    - docs/adr/0252-the-limits-of-the-print-measures.md
    - docs/adr/0256-the-check-of-a-screw.md
    - docs/adr/0264-the-access-of-a-tool.md
    - docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md
    - docs/adr/0401-one-rule-for-a-body-with-a-fault.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Fits/Cases/**
    - Design.Contracts/**
    - testdata/**
---

# TASK-0667 — The checks no longer say "good" for the known bad objects

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.5 of `docs/design/order.md`. Row P0.275 kept eight bad objects with the word "good" and one good object with the word "refused", each in a test with
a mark. The review `docs/reviews/2026-12-25-b-codebase-review.md` names one of them as finding E291.

## Goal

No known bad object has the word "good". A shape that a check cannot judge is "not verified".

## Scope (in)

- The wall: a body with no measured wall, a sharp edge, and a solid that holds by an edge or a point only.
- The screw: one whole turn of thread, and the space of its head and of its shank.
- The tool: a straight way from outside to its place.
- The order of assembly: a word, the slide with no gap, the way of the screws, and the rounding of a place.

## Scope (out)

- The other marks of `KnownFalseRefusalTests` (B5.1 and B5.8). The real calculation of the screws, the tools and the order (B5).
- The findings E282, E283, E290 and E292 of the same files (P0.504, lane S).
- A countersunk head with no countersink (R-0111).

## Acceptance criteria

- [x] No mark "known false pass" is left. The marks "known false refusal" that are left name B5.1 or B5.8.
- [x] A body with no pair of opposite faces is "not verified".
- [x] Each of the nine objects has a test of its right word.
- [x] The good box 1 and the other kept objects keep their words.

## Method

Each changed rule was compared with a second simple method on small random inputs, before the first commit. `RightWordJudgeTests` keeps five of these
comparisons. 33 planted faults, one for each rule or more, each made a test fail. The first run left 8 of them alive, and each one got its test.

Mechanical: the edges, the turns, the space of a head, the ways of a tool. Judgement: the angle of 60 degrees, one whole turn of thread, and the rounding of
1E-12 mm (ADR-0305 items 2, 3 and 6).

Weakest: `PinchedSlide`, because it looks for a small free move among a list of directions, and `ToolWay`, because it knows straight ways only.

Self-review: the author read the diff before the first commit. Two faults of the author were found by tests and corrected: a round bar on the axis was read
as a tapped hole, and a cone at the end of a tapped hole refused a good screw.

## Progress

- 2026-12-25: opened on the branch `b1-5-false-words`, from main at v0.682, then moved to v0.685. The code, the tests and ADR-0305.
