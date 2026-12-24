---
id: 0650
title: The expected answers of the rounds and the chamfers
status: Active
phase: B3.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
  modify:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
---

# TASK-0650 — The expected answers of the rounds and the chamfers

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B3.0 of `docs/design/order.md`. Another agent writes the code of B3.1 to B3.4 later. It must meet these answers and it cannot
change them. The source is `docs/design/annex.md`, section 7.

## Goal

Each case of milestone 3 has its answer and its calculation in `Engine.Tests/Rounds/Cases/`.

## Scope (in)

The cases of a chamfer, of a round, of the corners, of the edits and of the refusals. One JSON file for each group.

## Scope (out)

- The code, the tests that read the cases, and the names of new commands.
- The largest radius on box 1 (`docs/design/objects.md`, section 4.1): it needs the wall check and box 1 of B5.
- The wall of 1.586 mm of a hollow part: row B4.0.

## Acceptance criteria

- [x] Each number has its formula and its numbers beside it.
- [x] A second agent calculates 50, 57.942, 58.283 and 178,568.28 mm³ again. The values of the correction have one calculation and one
  check by a script (a decision of the owner, 2026-12-25).
- [x] Each case names a planted error that a wrong program would give.
- [x] Each reading of an unclear sentence is written in its case.

## Outcome

Text for the ledger:

The expected answers of milestone 3 are in `Engine.Tests/Rounds/Cases/`: 46 cases, RND-1 to RND-64 with gaps in the numbers.
`conventions.json` holds the rules. `chamfer.json` has 4 cases, `round.json` 7, `corners.json` 9, `edits.json` 9 and
`refusals.json` 17. Each case has its calculation and one planted error. No code changed, and no test reads the cases yet.

The four proofs of the sheet came out again: 50, 57.942496, 58.282977 and 178,568.282763 mm³. The whole box with facets must be between
178,559.658982 and 178,560.474399 mm³. For the first 38 cases, a second agent calculated the accepted cases again and did not see the
values: 94 values, no difference. A review then corrected and added cases. Their values have one calculation, and a script with
slices in place of the formulas checked them one time.

Readings of an unclear sheet, each one in the field `reading` of its case:

- RND-25 and RND-53: flat chamfers that meet at a corner are plain cuts, for two and for three edges.
- RND-31 and RND-57: a tap on a straight edge that ends at a round of the same step takes the whole smooth line (`screens.md` C27).
- RND-59: a tap on an edge that does not touch the list adds it to the same step. A step with no edge goes away.
- RND-60: « Tout le tour » takes the outline of the face that was selected first.
- RND-42 and RND-43: one chosen edge is refused at a corner that is not square, or between two faces that are not square.
- RND-51 and RND-61: a round that takes exactly the whole face is refused.
- RND-52: the arc at the end of a round, chosen alone, is refused.
- RND-54: a chamfer and a round at one corner are refused.
- RND-62: an outside edge that ends at an inside corner is refused.
- RND-63: a straight edge that ends in a tangent arc of the sketch is refused.

`docs/design/registry.md`, section 14.4, has the prefix `RND-` now. See the ledger entry v0.638.

## Method

Mechanical: the formulas and the numbers.
Judgement:  the choice of the cases, the readings above, and the interval of a ball with facets: the true ball is its high end, and a
ball of radius r - 2h is its low end.
Weakest:    the readings RND-31 and RND-62. The interval holds the sphere of ADR-0089 (178,560.02 mm³ for the whole box), and it does not
hold three plain cuts (178,573.60 mm³).
Self-review: another agent reviewed the cases. Its findings changed RND-35, the high end of each interval, RND-52 and RND-53, and
added RND-57 to RND-64. The same agent read the correction one time and found nothing to
change.

## Progress

- 2026-12-25: opened on the branch `b3-0-answers`.
- 2026-12-25: the 38 cases, and the second calculation with no difference. The merge is for the lane.
- 2026-12-25: the findings of the review are corrected, 46 cases.
- 2026-12-25: merged with B2.0 and B4.0 in one branch. Done at v0.638.
