---
id: 1662
title: The 60 runs of a machine on its floor
status: Done
phase: S7.19
opened: 2026-12-26
depends-on: [1652]
governed-by: [0004, 0016, 0028, 0060, 0239, 0288, 0289, 0292, 0402, 0408, 0605, 0811, 0815, 0821, 0824, 0829]
writes:
  create:
    - Design.Core/Mechanics/GroundScene.cs
    - docs/adr/0829-sixty-runs-and-the-word-of-a-fall.md
    - tasks/TASK-1662-sixty-runs-on-the-floor.md
  modify:
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionContact.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Core/Mechanics/RealShape.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Ground/RepeatedRuns.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
`CheckMotion` made one run of a machine on its floor, so it had no word for a machine that falls (ADR-0821).

## Goal
60 runs with small changes say if the machine falls, and a held machine can touch the floor.

## Scope (out)
The stops, the losses of a transmission, the springs, the rotors, the ranges of the masses and motors, the force of a shock and "good": the new row S7.20.

## Acceptance criteria
- [x] K24 for the query: 0 of 60 is "depends" with 4.87 %, 60 of 60 is "refused".
- [x] K48 for the query: 1 and 8 workers, and two sizes of slice, give the same bytes.

## Progress
- 2026-12-26: the runs and the held machine (ADR-0829). Two planted faults (each run falls, no change of the start) made tests fail.
- 2026-12-26: the review. No false "good". Corrected, each with its test: a false "refused" with a range of mass, a weak motor above the floor, the motors when the ground has no numbers, a limb that its motor lowers.

## Outcome
Status: Done · the commit that closes this task · v0.786

## Method
Mechanical: an own calculation of a ball that rolls, on 14 random machines at two times, gives the same word each time.
Judgement: what a fall is, and that a run with no answer never helps the word "refused".
Weakest: a flat foot has no answer in most of its runs.
Self-review: the first version refused a machine whose other runs had no answer; the count of the runs with an answer corrects it.
