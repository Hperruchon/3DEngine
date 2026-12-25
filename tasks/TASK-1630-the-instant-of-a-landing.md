---
id: 1630
title: The search of the instant of a landing
status: Done
phase: S7.6
opened: 2026-12-26
depends-on: [1628]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402]
writes:
  create:
    - tasks/TASK-1630-the-instant-of-a-landing.md
    - Design.Mechanics/Ground/GapWalk.cs
    - Design.Mechanics/Motion/PathLimit.cs
    - Design.Tests/Mechanics/Ground/GapWalkTests.cs
    - Design.Tests/Mechanics/Ground/GroundInstantJudgeTests.cs
  modify:
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundShapes.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Motion/LinkedParts.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/Ground/GroundStepTests.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1630 — The search of the instant of a landing

## Context

The row S7.6 of `docs/design/order.md`. S7.2 looked at the gaps at the two ends of a step, and at one curve between them. A body that turns fast could touch the
floor between two steps with no landing.

## Goal

No point goes into its plane between two steps with no word.

## Scope (in)

- A walk along the way of each piece of a step, with a proved limit of the acceleration of each gap. At most 4,096 tests in a step.
- `GroundRun` gives no number when a point passes so near its plane that the error of the way decides.

## Scope (out)

- Part on part: S7.8. The shock: S7.9. The frictions between two runs (6.7): S7.12.

## Acceptance criteria

- [x] GND-13 has each answer.
- [x] Random machines land in the run when they land with much smaller steps, or the run gives no number.
- [x] Each planted fault makes a test fail.
- [x] Another agent reviewed the range.

## Progress

- 2026-12-26: the code and the judge exist. 4,500 random machines were compared with steps 32 times smaller: 1,807 land, and no run gives a number after a landing that it did not see. The five planted faults are caught: no walk, no rule for a near miss,
  no limit for a plane that turns, no turn in the limit, no limit of tests.
- 2026-12-26: the review found one high fault. One lowest gap for the whole machine hid a later landing of another point. Each point now has its lowest gap in each
  part of the motion. The same fault existed for two passes of one point (2 of 256 machines), and it is corrected too.
- 2026-12-26: the second look found two more high faults, and both are corrected. Two runs that cut their steps can be the same run: a run with a halved step is
  not compared now. The limit of 1,000 parts brought the first fault back in a motion of 40 s: each step of the first run now keeps its lowest gaps.
  `SettledMotion` (S2.6) does not have the first fault: it cuts a step only at an instant of a friction or of a stop, and never makes it half.

## Outcome
Status: Done · the commit that closes this task · v0.734

## Method
Mechanical: the case, the lists, the ledger.
Judgement:  the lowest gap must settle as each other number does (6.3), with itself as its margin.
Weakest:    a floor that moves gives no limit of its acceleration. Three instants of the step give it, times two.
Self-review: the diff was read before the review.
             The two new types got their line in the list of the code that waits, after the first quick check.
