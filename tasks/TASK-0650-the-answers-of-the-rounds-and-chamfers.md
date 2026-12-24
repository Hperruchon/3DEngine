---
id: 0650
title: The expected answers of the rounds and the chamfers
status: Active
phase: B3.0
opened: 2026-12-25
depends-on: [0644]
governed-by: []
writes:
  create:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
  modify:
    - tasks/TASK-0650-the-answers-of-the-rounds-and-chamfers.md
    - Engine.Tests/Rounds/Cases/**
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
- [x] A second agent calculates 50, 57.942, 58.283 and 178,568.28 mm³ again, and each other volume of an accepted case.
- [x] Each case names a planted error that a wrong program would give.
- [x] Each reading of an unclear sentence is written in its case.

## Outcome

Text for the ledger:

The expected answers of milestone 3 are in `Engine.Tests/Rounds/Cases/`: 38 cases, RND-1 to RND-56 with gaps in the numbers.
`conventions.json` holds the rules. `chamfer.json` has 4 cases, `round.json` 6, `corners.json` 8, `edits.json` 5 and
`refusals.json` 15. Each case has its calculation and one planted error. No code changed, and no test reads the cases yet.

The four proofs of the sheet came out again: 50, 57.942496, 58.282977 and 178,568.282763 mm³. The whole box with facets must be between
178,559.658982 and 178,568.282763 mm³. A second agent calculated each accepted case again, in two ways, and did not see the first
values. Of 94 compared values, none differs, so no third calculation was necessary.

Readings of an unclear sheet, each one in the field `reading` of its case:

- RND-25: a chamfer on an outline joins with plain flat cuts. The sheet names the mitre for rounds only.
- RND-35: the sheet does not say which shape stays when a new size leaves no room. The case asks for the fault only.
- RND-42 and RND-43: one chosen edge with a corner that is not square is refused.
- RND-51: two rounds that take exactly the whole face are refused.
- RND-52: the arc at the end of a round is refused. `annex.md` 7 and `screens.md` C27 disagree here.
- RND-53: three chamfers at one corner are refused, because the sheet gives no shape for them.
- RND-54: a chamfer and a round at one corner are refused.

Open: `docs/design/registry.md`, section 14.4, has no prefix for the area Rounds. The cases use `RND-`.

## Method

Mechanical: the formulas and the numbers.
Judgement:  the choice of the cases, the readings above, and the interval of a faceted ball: a ball of radius r - 2h is its low end.
Weakest:    the interval of the ball. The sphere of ADR-0089 gives 178,560.02 mm³ for the whole box, which is inside. A coarser ball
fails.
Self-review: a second agent calculated the numbers again. No agent reviewed the readings and the codes of the refusals yet.

## Progress

- 2026-12-25: the 38 cases, and the second calculation with no difference. The merge is for the lane.

- 2026-12-25: opened on the branch `b3-0-answers`.
