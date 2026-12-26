---
id: 1665
title: The test robot and its walk
status: Done
phase: S7.14
opened: 2026-12-26
depends-on: [1664]
governed-by: [0288, 0289, 0292, 0614, 0815, 0824, 0829, 0830]
writes:
  create:
    - Design.Tests/Mechanics/Ground/WalkRobot.cs
    - Design.Tests/Mechanics/Ground/WalkTests.cs
    - tasks/TASK-1665-the-test-robot-and-its-walk.md
  modify:
    - Design.Tests/Mechanics/Ground/**
    - eng/long-cases/**
    - docs/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
The calculation of the ground had no machine that walks.

## Goal
A robot with six legs walks, and its numbers are those of the cases.

## Scope (out)
The word of a walk in the app: rows S7.15 and S7.21. `ScenarioHarness.cs` did not need a change.

## Acceptance criteria
- [x] GND-26 to GND-31, GND-33, GND-35 and GND-51 pass.
- [x] The pipeline runs one walk of 1 s, and `eng/long-cases` runs the full walks.

## Progress
- 2026-12-26: the robot, its walk and the cases. 282 tests of the ground and the long cases pass. Local on Windows.

## Outcome
Status: Done

## Method
Mechanical: each number comes from a case file that two agents calculated before the code.
Judgement: the walk of the pipeline has steps of 20 ms. It gives 80.2 mm, as steps of 1 ms.
Weakest: some sizes of step have no answer (R-0708). The coordinator runs the full check on the new main.
Self-review: the efforts were read as parts of the limit, and they are in N.m. The bits of the robot scene are new, because its masses are now calculated in another order.
