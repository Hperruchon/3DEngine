---
id: 1652
title: The ground in the check of a motion
status: Active
phase: S7.18
opened: 2026-12-26
depends-on: [1640, 1646, 1648]
governed-by: [0275, 0289, 0291, 0292, 0605, 0614, 0801, 0809, 0810, 0811, 0815, 0818, 0821]
writes:
  create:
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - docs/adr/0821-the-ground-in-the-check-of-a-motion.md
    - tasks/TASK-1652-ground-in-check-motion.md
  modify:
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/RealShape.cs
    - Design.Core/Mechanics/StanceReader.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Ground/ContactSolver.cs
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundShock.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Ground/SolidStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/FrictionAndStopsTests.cs
    - Design.Tests/Mechanics/Ground/ContactSolverTests.cs
    - Design.Tests/Mechanics/Ground/GroundShockJudgeTests.cs
    - Design.Tests/Mechanics/Ground/GroundShockTests.cs
    - Design.Tests/Mechanics/Ground/TouchingBodies.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0809-the-machine-of-a-motion.md
    - docs/adr/0815-the-word-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - docs/design/registry.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
    - CLAUDE.md
---

## Context
`CheckMotion` said "not verified" for each project with a floor. The blocks of the ground exist (S7.5 to S7.10), and only `CheckStance` used them.

## Goal
`CheckMotion` calculates the motion of a machine on its floor.

## Scope (in)
- E296: the answer of the contact solver has the state of its numbers.
- One run of the ground in `CheckMotion`: the shocks, the real faces, two parts of the machine that touch, the progress and the cancel (ADR-0821).
- K48 for the query: the same bytes for each size of slice.

## Scope (out)
- The changes of the start, of the friction and of the bounce: row S7.19, new. So the word on the floor is at most "it depends".
- The window: S7.13. A machine that walks: S7.15.

## Acceptance criteria
- [ ] K48: one slice, 4 slices and 40 slices give the same bytes.
- [ ] `missing` has no floor only where the ground is really calculated.

## Progress
- 2026-12-26: E296. An unknown friction could leave the solver without its state; the answer now has it.

## Method
Self-review: the diff of E296 only, for this commit.
