---
id: 1676
title: The word "good" and the force of a shock on the floor
status: Done
phase: S7.21
opened: 2026-12-26
depends-on: [1664, 1665]
governed-by: [0004, 0016, 0028, 0060, 0239, 0288, 0289, 0292, 0402, 0605, 0811, 0815, 0821, 0824, 0829, 0830, 0839]
writes:
  create:
    - Design.Core/Mechanics/GroundStand.cs
    - Design.Tests/Mechanics/GroundStandTests.cs
    - docs/adr/0839-a-machine-that-stands-on-the-floor-is-good.md
    - tasks/TASK-1676-the-word-good-on-the-floor.md
  modify:
    - Design.Core/Mechanics/GroundScene.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - docs/**
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
On a floor, the best word was "it depends", and the force of a shock was not in the answer (ADR-0830).

## Goal
A machine that stands can be "good", only when each condition of the sheet 6.7 to 6.9 holds.

## Scope (out)
"Good" for a walk, for several feet and for a held machine, with the other frictions, the bounces and the orders of the shocks: the new row S7.22. The coordinator permits this scope.

## Acceptance criteria
- [x] Each condition of 6.7 to 6.9 has its case, on both sides of its limit.
- [x] The force of a shock is a range, equal to the closed form.

## Progress
- 2026-12-26: the word, the friction that the machine needs and the force of a shock (ADR-0839). Two planted faults, each one caught: the highest friction in the place of the lowest one, and
  no other start at the border.
- 2026-12-26: the review found four faults in the proof behind "good" and in the lowest force: the size at the start only, no lean of the load, a lighter load when an arm goes down, and a
  force that a joint can carry. Each one is corrected and has its case.
- 2026-12-26: the second look gave three suspicions. A start can slide far, arms can add energy at each swing, and a second corner can carry a part of a shock. Each one now has its limit in
  the calculation. The reviewer checked this correction and found no wrong "good". A ball beside the mass centre had a lowest force that was too high: it is 0 now.

## Outcome
Status: Done · the commit that closes this task · v0.809

## Method
Second way of the tests: the tangent of a slope, the distance to the border by hand, and the laws of Hertz.
Self-review: read the diff of each file before the commit.
