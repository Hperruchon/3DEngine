---
id: 1637
title: The travel of a hinge ends in seconds
status: Done
phase: B5.11
opened: 2026-12-26
depends-on: [1229]
governed-by: [0004, 0007, 0016, 0018, 0019, 0025, 0028, 0029, 0033, 0037, 0060, 0072, 0195, 0196, 0199, 0206, 0231, 0237, 0239, 0240, 0241, 0242, 0247, 0259, 0275, 0276, 0288, 0289, 0291, 0309, 0616, 0618, 0619, 0800, 0807]
writes:
  create:
    - Design.Core/Queries/TravelCells.cs
    - Design.Tests/Queries/TravelCellsTests.cs
    - docs/adr/0619-the-turn-of-a-pivot-as-cells.md
    - tasks/TASK-1637-the-turn-of-a-hinge-ends-in-seconds.md
  modify:
    - Client.App.Tests/JointTurnTests.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Design.Core/Queries/CheckTravelQuery.cs
    - Design.Core/Queries/CheckTravelQueryHandler.cs
    - Design.Tests/Objects/Cases/today.json
    - Design.Tests/Objects/ObjectFileTests.cs
    - Design.Tests/Queries/CheckTravelTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0195-the-travel-of-a-pivot.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0239-the-overlap-of-a-joint-pair-is-a-fault.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid: []
---

# TASK-1637 — The travel of a hinge ends in seconds

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B5.11 of `docs/design/order.md`. The travel of a hinge took steps as long as the smallest gap, and the hinge box had no answer in minutes.

## Goal

`CheckTravel` turns a pivot by cells of the turn (`docs/design/annex.md`, section 9), and it says "free" only with a proof.

## Scope (in)

- The cells, the rings and the certified gap in `TravelCells.cs`, and their two limits.
- The field `verifiedTo` of the answer, and its sentence on the handle that turns a joint.
- The hinge box with its two angles in the object files.

## Scope (out)

- The slider, the search of another range (S11.5, B11.11) and the shape of the hinge (B5.8).

## Acceptance criteria

- [x] The good hinge box is free from 0 to 110 degrees in at most 10 s on the PC, with its counts in the ledger.
- [x] 2-C touches between 5.04 and 5.10 degrees.
- [x] A pin of 8 mm completely inside a knuckle with no hole is a contact at the start.
- [x] The old tests of the travel keep their words.
- [x] A limit of 10 cells gives "not verified" with the range that is done.

## Outcome

Status: Done · the commit that closes this task · v0.748

## Method

Mechanical: the texts, the lists and the counts.
Judgement:  what may touch at a limit of the joint, and how deep the two bodies of a joint may cross before the exact overlap decides.
Weakest:    the two bodies of a joint can overlap by a mean thickness of up to 0.02 mm with no word (`docs/limits.md`).
Self-review: I read the diff of each file. The unused step `JointStep` left the pivot, and the comments of the query follow ADR-0619.

## Progress

- 2026-12-26: opened on the branch `b5-11-turn`. The cells, the answer and the tests are written. A fine search of angles on 7,000 random lids at rest, 400 random
  pairs and 1,500 random joints found no contact that the cells miss. Five planted faults on the calculation:
  four made a test fail at once. The rest that lasts for the whole turn did not, so a new test of a second touch now holds it.
- 2026-12-26: the review found that two bodies with faces in one plane can overlap with no word: the two bodies of a joint, and a lid at a limit. The exact
  overlap now also decides there (ADR-0619 items 1 and 5). 32,000 random hinges with such faces, 5,500 other pairs and 300 joints have no contact that the cells miss.
- 2026-12-26: the second look says "merge". Its one medium finding is corrected: two wide round faces that turn on each other took 55 s at a radius of 60 mm, and they
  now take 15 s. The search for the depth stops at a touch. 35,000 more random hinges and the tests give the same words.
