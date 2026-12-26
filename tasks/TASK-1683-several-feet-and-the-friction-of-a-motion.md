---
id: 1683
title: Several feet on the floor, and the friction that a motion needs
status: Done
phase: S7.22
opened: 2026-12-26
depends-on: [1676]
governed-by: [0004, 0016, 0028, 0060, 0239, 0288, 0289, 0292, 0402, 0605, 0811, 0815, 0821, 0824, 0829, 0830, 0839, 0843]
writes:
  create:
    - Design.Core/Mechanics/GroundFrictions.cs
    - Design.Tests/Mechanics/GroundFrictionsTests.cs
    - docs/adr/0843-several-feet-and-the-friction-that-a-motion-needs.md
    - tasks/TASK-1683-several-feet-and-the-friction-of-a-motion.md
  modify:
    - Design.Core/Mechanics/GroundScene.cs
    - Design.Core/Mechanics/GroundStand.cs
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - Design.Tests/Mechanics/GroundStandTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
"Good" on the floor was only for a machine whose feet are one piece. An unknown friction gave no number (ADR-0839).

## Goal
A machine on several feet with motors can be "good". A motion that slips gives the friction that it needs.

## Scope (out)
"Good" for a walk that lands or slips, and for a held machine, with the bounces and the orders of the shocks: the new row S7.23. The row permits this smaller scope ("The seven frictions only").

## Acceptance criteria
- [x] Two feet with motors are "good" only when one motor can hold the whole push of the floor.
- [x] An unknown friction gives the friction that the motion needs, equal to the closed form of a slide.

## Progress
- 2026-12-26: the feet, the frictions and their tests (ADR-0843). Two planted faults, each one caught: a short reach of the leg, and a need that skips a fall.
- 2026-12-26: the review found one false "good" (a motor that turns fast gives less effort) and one wide range of frictions (a body that never touches the floor). Both are corrected and have a case. The second look accepts the correction. One low finding stays open: a run that stops at its first landing with an unknown friction gives no range of tried frictions. Its word stays "not verified", and no needed friction existed there before.

## Outcome
Status: Done · the commit that closes this task · v0.817

## Method
Second way of the tests: the effort of one leg by hand, and the closed form of a slide.
Self-review: read the diff of each file before the commit. The governance tests found a line of ADR-0843 with two test files: it names one now.
