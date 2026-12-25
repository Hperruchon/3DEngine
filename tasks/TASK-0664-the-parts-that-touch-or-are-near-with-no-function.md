---
id: 0664
title: The app names the parts that touch or are near with no function, and one action gives a function to the contacts
status: Done
phase: B1.4
opened: 2026-12-25
depends-on: [0658, 0660, 0661]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0182, 0188, 0191, 0192, 0194, 0200, 0206, 0210, 0215, 0225, 0229, 0239, 0240, 0242, 0247, 0252, 0253, 0254, 0259, 0267, 0275, 0276, 0288, 0289, 0290, 0291, 0295, 0298, 0299, 0303]
writes:
  create:
    - tasks/TASK-0664-the-parts-that-touch-or-are-near-with-no-function.md
    - docs/adr/0303-the-parts-with-no-function.md
    - Design.Core/Queries/ContactPlaces.cs
    - Design.Core/Queries/DrawnPieces.cs
    - Design.Tests/Fits/NoFunctionTests.cs
  modify:
    - tasks/TASK-0664-the-parts-that-touch-or-are-near-with-no-function.md
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckInterferenceQuery.cs
    - Design.Core/Queries/CheckInterferenceQueryHandler.cs
    - Design.Core/Queries/FlatGap.cs
    - Design.Core/Queries/RoundGap.cs
    - Design.Values/FitTable.cs
    - Design.Tests/Assembly/BookcaseScenarioTests.cs
    - Design.Tests/Fits/CheckFitsTests.cs
    - Design.Tests/Fits/RoundFitsTests.cs
    - Design.Tests/Queries/GapRuleTests.cs
    - Design.Tests/Queries/PlantedFaults/KnownFalsePassTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0253-the-rule-of-a-gap-in-the-pair-check.md
    - docs/adr/0299-the-check-of-a-gap-and-what-is-a-wall.md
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

# TASK-0664 — The app names the parts that touch or are near with no function

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.4 of `docs/design/order.md`. `CheckFits` says nothing about two parts with no function, and the rule of a gap of `CheckInterference` passes
when two parts touch.

## Goal

Each pair of parts that touches or is near with no function is "not verified", and one action gives a function to all the contacts.

## Scope (in)

- The distance below which two parts are near, for each size of the table and above it.
- The contacts in one line, also in a joint, in a group, and beside a function of the same two parts.
- The overlap of two parts with no function. The gap rule of `CheckInterference`.
- The time of a plate with ten holes.

## Scope (out)

- The window and its button "Poser" (B1.6). The travel (B1.5). The motion of a joint.

## Acceptance criteria

- [x] FIT-9, FIT-65, FIT-104 and FIT-105 have their answers, and their planted errors fail.
- [x] A touch with no function is not "good" in a joint, in a group and as an intended contact.
- [x] One proposal with the function `rest` for each contact makes the answer good.
- [x] The pieces of a body are read one time for all its pairs, and a far pair reads nothing.

## Method

The cases were written before the code, and no case changed. 52 planted faults of the final code each made a test fail. The agent that stopped before the
end of this task wrote this number, and the agent that closed the task did not run them again.

Mechanical: the distance of the table, the lines, the list of the contacts. Judgement: when a place is a known contact (ADR-0303 item 3), and the word
"not verified" for each other place.

The time of a plate with ten holes of `HoleCommand` and ten pins, in a debug build, with other work on the PC: `CheckFits` needs 6.1 seconds with no function,
and 8.8 then 8.0 seconds with ten functions. Row B1.3 measured 8 seconds with ten functions. So the search of the contacts adds no large part.

Weakest: `ContactPlaces` and `RoundGap`, where a place is explained by a known contact. Each look of the review found a hidden contact there. A new form of
round face must be read there.

Self-review: another agent read the diff and calculated FIT-104 and FIT-9 by itself; the numbers agree. It looked four times.

- First look, 2 critical, 1 high, 1 medium and 3 low findings. A head on the sharp rim, the true edge of a collar, a slope that touches alone, and a piece
  with no area: each one is corrected with a test. A contact with a small gap that `rest` refuses, a contradiction in "Consequences" and a wrong item number:
  the ADR and the comment are corrected.
- Second look, 3 critical findings. A second pin, a narrow arm on a large rim and an oblique post: the whole pieces decide, with a test for each.
- Third look, 1 high and 1 medium finding. A square hole above the round hole, and a blade beside a table: corrected, with a test for each.
- Last look, 1 medium and 1 low finding, and the ADR accepted if it names them as limits. The code refuses both forms now, with a test for each, so the ADR
  has no such limit. No other agent read this last correction (`cfa8ad43`). It only gives more answers "not verified".

## Progress

- 2026-12-25: opened on the branch `b1-4-poser`, from main at v0.668. The code, the tests and ADR-0303.
- 2026-12-25: the review found three ways to a false good word: a flat head on the sharp rim of its hole, a collar whose true edge touches, and a slope
  that touches alone on a part of its length. Each one has its correction and its test. The search in doubles now knows a piece with no area.
- 2026-12-25: the second look found three more ways: a second pin, a narrow arm on a large rim, and an oblique post. One rule corrects them: the two
  whole pieces decide, with their true circles, and not their nearest drawn points.
- 2026-12-25: the third look found two more: a square hole above the hole of the function, and a sharp edge beside a known contact of a collar. The
  function now speaks only at the heights of its wall, and a known contact must bound the whole piece beside a round face.
- 2026-12-25: the last look accepted ADR-0303 with two limits: a flat post beside a wall that is on one side only, and a face in the plane of a known
  contact. The code now refuses both, so they are no limits. An edge under a collar that goes from one land of a table to another is refused too.
- 2026-12-25: the time of the plate, the ledger, the roadmap and the pages of the owner. Done at v0.682.
