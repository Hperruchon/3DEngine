---
id: 1650
title: Five faults of the register
status: Done
phase: P0.519
opened: 2026-12-26
depends-on: [1645]
governed-by: [0004, 0012, 0016, 0018, 0021, 0028, 0031, 0033, 0037, 0048, 0060, 0200, 0206, 0245, 0246, 0247, 0259, 0270, 0271, 0272, 0275, 0276, 0283, 0288, 0298, 0299, 0303, 0304, 0305, 0403, 0609, 0611, 0618, 0620]
writes:
  create:
    - Design.Core/Queries/TrueRoundSpace.cs
    - tasks/TASK-1650-five-faults-of-the-register.md
  modify:
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/Export/StepRings.cs
    - Design.Core/Queries/CheckAssemblyOrderQueryHandler.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/PinchedPlaces.cs
    - Design.Core/Queries/PrismPassage.cs
    - Design.Core/Queries/RoundGap.cs
    - Design.Tests/Commands/RemoveBodyTests.cs
    - Design.Tests/Export/StepArcTests.cs
    - Design.Tests/Fits/CheckFitsTests.cs
    - Design.Tests/Fits/RoundFitsTests.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Queries/CheckAssemblyOrderTests.cs
    - Design.Tests/Queries/OrderSweepTests.cs
    - Design.Tests/Queries/PlantedFaults/BadObjectsTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0246-the-removal-of-a-body-and-its-dependants.md
    - docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
    - docs/adr/0304-the-round-of-an-edge.md
    - docs/diagnostics.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1650 — Five faults of the register

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The register had 13 open entries, and its limit is 15. Five of them were known faults with a known place.

## Goal

The five entries leave the register, and each one has a test that fails without its repair.

## Scope (in)

- R-0200: a round face beside the way of a function does not stop `CheckFits`.
- R-0110: the STEP file keeps the facets of a round face whose true circle crosses another edge.
- R-0114: the direction of a round step does not change the word of a pressed pin.
- R-0107: the quick rule of the order tries each axis of a box.
- R-0501: a new size of a removed part is refused.

## Scope (out)

- The other entries of the register.

## Acceptance criteria

- [x] The ends of the knuckles and the ten bits of the hinge box have a word.
- [x] The five tests fail without their repairs.
- [x] The reviewer accepts the changes of `CheckFits` and of the pins, after two medium findings that are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.780

## Method

Mechanical: the documents and the lists.
Judgement:  between flat faces, only the direction of the function decides, and the true round surface stops at the flat faces beside it.
Weakest:    an edge that touches the pin of the bad box 2-D is now a line "contact on an edge". The box is refused before and after.
Self-review: I read the diff of each file. The read found that the test of the bar passed without its repair; the rule is now alone in that test.

## Progress

- 2026-12-26: opened on the branch `p0-519-five`, and the five repairs are written.
- 2026-12-26: the STEP file keeps the facets of a round face whose circle crosses another edge.
- 2026-12-26: the quick rule of the order tries each axis of a box.
- 2026-12-26: a new size of a removed part is refused.
- 2026-12-26: the review of `CheckFits` had two medium findings. The depth of the round faces of the other body counts beside the direction, and
  each side has its own gap, so a pin that is not in the middle gets its word. The five entries leave the register.
- 2026-12-26: closed at the next free version, after 1296 tests with the hinge box.
