---
id: 1664
title: The ranges, the stops, the springs and the losses on the floor
status: Done
phase: S7.20
opened: 2026-12-26
depends-on: [1662]
governed-by: [0004, 0016, 0028, 0060, 0239, 0288, 0289, 0292, 0402, 0408, 0605, 0811, 0815, 0821, 0824, 0829, 0830]
writes:
  create:
    - Design.Mechanics/Ground/GroundStep.Joints.cs
    - Design.Tests/Mechanics/Ground/GroundJointTests.cs
    - docs/adr/0830-the-ranges-the-stops-and-the-losses-on-the-floor.md
    - tasks/TASK-1664-the-rest-of-the-ground.md
  modify:
    - Design.Core/Mechanics/GroundScene.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Mechanics/Ground/**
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
The run on the floor gave no word for a spring, a gear with losses and a stop, and the 60 runs had the middle of each mass (ADR-0829).

## Goal
A joint on the floor moves as in the air, and the runs go through the ranges.

## Scope (out)
"Good" and the force of a shock: the new row S7.21. The proof costs much, and the coordinator permits this scope.

## Acceptance criteria
- [x] A joint at its stop, a gear with losses, a spring and a rotor move as in the calculation in the air: seven machines, 2 mrad.
- [x] A range of mass that decides the fall gives "depends", and a small one keeps "refused".

## Progress
- 2026-12-26: the joints and the ranges (ADR-0830). No planted fault: the row says no "good".
- 2026-12-26: the review agrees with two cases of its own and finds no false "good". Its three findings are corrected: the lost line of a spring that gets too much (test
  `A_Spring_On_The_Floor_Keeps_Its_Largest_Effort`), the limit of the draws inside a range, and a wrong word in the ADR. 325 tests of the ground pass. Local on Windows.

## Outcome
Status: Done

## Method
Mechanical: the second way is the calculation in the air, that is another program.
Judgement: "good" goes to its own row.
Weakest: a hit at a stop on a machine that stands has no number.
Self-review: a weak motor on the floor differed from the air, because the step did not have the limit of the acceleration.
