---
id: 1692
title: A rigid machine that slides on the floor can be "good"
status: Done
phase: S7.23
opened: 2026-12-26
depends-on: [1683]
governed-by: [0004, 0016, 0028, 0060, 0239, 0288, 0289, 0292, 0402, 0605, 0811, 0815, 0821, 0824, 0829, 0830, 0839, 0843, 0849]
writes:
  create:
    - docs/adr/0849-a-rigid-machine-that-slides-can-be-good.md
    - tasks/TASK-1692-a-machine-that-slides-can-be-good.md
  modify:
    - Design.Core/Mechanics/GroundFrictions.cs
    - Design.Core/Mechanics/GroundScene.cs
    - Design.Core/Mechanics/GroundStand.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Mechanics/Ground/SolidStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - Design.Tests/Mechanics/Ground/SolidScenes.cs
    - Design.Tests/Mechanics/Ground/SolidStepTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
A motion that slips or lands was "it depends" at best, because one run has one friction, one bounce and one order of the shocks (ADR-0843).

## Goal
`CheckMotion` says "good" for a machine that slides, only when each friction, bounce and order of the shocks gives the same answer.

## Scope (out)
A held machine, and a machine whose motors move on the floor (R-0711). The row permits a smaller scope ("The walk only"), and this one is smaller again. Each other result keeps its word.

## Acceptance criteria
- [x] "Good" for a slide whose way stays in the gap for each friction, bounce and order, and the slip is the one of the closed form.
- [x] "It depends" when one end of the friction leaves the gap, when the bounce is unknown or a range, and when a motor holds a joint.

## Progress
- 2026-12-26: the runs, the word and its table. Before the first commit, a judge with the closed form read 170 random slides: 23 "good", none false. Two planted faults, each one caught: only the middle friction, and a joint with a motor.
- 2026-12-26: another agent found a false "good" of the line of the floor: a pole of 600 mm on a wedge that lands moves 4.5 mm at its top, with a gap of 1.8 mm. The way counted only the mass centre of the first body. It now counts each corner of each body, and the input is a test.
- 2026-12-26: the second look of the reviewer, only at the correction, is sound. The seven false pairs say "it depends" now.

## Outcome
Status: Done · the commit that closes this task · v0.837

## Method
Second way of the tests: the closed form of a slide.
Self-review: read the diff of each file before the commit. A gap of zero would have given "good" to a long way: it is refused now.
