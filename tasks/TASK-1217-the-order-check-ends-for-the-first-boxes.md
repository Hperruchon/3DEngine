---
id: 1217
title: The order check ends for box 1 and for the hinge box
status: Done
phase: B5.1
opened: 2026-12-25
depends-on: [1213]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0050, 0060, 0196, 0200, 0206, 0225, 0275, 0283, 0288, 0289, 0290, 0291, 0305, 0611]
writes:
  create:
    - tasks/TASK-1217-the-order-check-ends-for-the-first-boxes.md
    - docs/adr/0611-the-order-looks-for-the-first-shared-volume.md
    - Design.Tests/Queries/OrderSweepTests.cs
  modify:
    - tasks/TASK-1217-the-order-check-ends-for-the-first-boxes.md
    - Design.Core/Exact/LengthTolerance.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/ExactSweep.cs
    - Design.Core/Queries/PrismPassage.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Queries/CheckAssemblyOrderTests.cs
    - Design.Tests/Queries/OrderSweepTests.cs
    - Design.Tests/Queries/PlantedFaults/CalculationLimitTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalseRefusalTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0196-the-exact-sweep-of-a-slider.md
    - docs/adr/0200-the-order-of-assembly-along-the-axes.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md
    - docs/adr/0611-the-order-looks-for-the-first-shared-volume.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Kernel/**
---

# TASK-1217 — The order check ends for box 1 and for the hinge box

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.1 of `docs/design/order.md`. The good files of B5.0 stop at the work limit of the order, so the query says nothing for them. The method is in the
annex of the plan, section 9, item 5a.

## Goal

The order check gives its answer for box 1, sharp and rounded, and for the hinge box with its 13 bodies, in a few seconds.

## Scope (in)

- The search for the first shared volume of a move, its filter and its three limits (ADR-0611).
- The words of the order in `today.json`, with the part and the distances of each stop.

## Scope (out)

- The catch that bends (B5.5) and the pin that is pressed in (B5.8, with R-0114). Until then the order refuses the two good files.
- The travel of a slider: its way, its count and its limit stay.
- The turn of the lid on its hinge.

## Acceptance criteria

- [x] The new way gives the words of the old way on small random bodies, with no false "free".
- [x] The sharp box 1, a box 1 with rounds and the hinge box with 13 bodies end below the limits.
- [x] The faults 1-C and 2-F are refused with the part that is stuck.
- [x] The old tests of the order keep their answers.
- [x] The table of the counts is in the ledger.

## Outcome

The ledger entry of B5.1 in `docs/CURRENT-STATE.md` holds the result.

## Method

The old way stayed in a program apart, and the two ways judged the same random bodies before the first commit.

Mechanical: the words of the two ways on about 9,650 random pairs in six directions, the counts, the times, the lines of today.
Judgement:  the three limits. The distance 1e-12 mm under which a place after the entry is a rounding.
Weakest:    2-F gives the same lines as the good hinge box, because its good pin is refused too until B5.8. Two smaller tests separate the two pins.
Self-review: another agent accepts ADR-0611. It compared 48,480 stops of random tilted bodies with its own exact way, and found no difference. It calculated the stop
of the catch, 1-C and 2-F again, and they agree. It found one medium and one low finding, and both are corrected.

## Progress

- 2026-12-25: opened on the branch `b5-1-order`. The search, its limits and its tests are written. Each planted fault that changes an answer makes a test fail.
- 2026-12-25: rebased on v0.710. The lists and the ledger entry are written.
- 2026-12-25: the findings of the review are corrected. An area above the range of a double made each overlap a rounding, also before this task. Two sentences of
  ADR-0611 were too strong.
- 2026-12-25: the quick check passes on the content of v0.712. The task is done.
