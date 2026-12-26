---
id: 1652
title: The ground in the check of a motion
status: Done
phase: S7.18
opened: 2026-12-26
depends-on: [1640, 1646, 1648]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0239, 0240, 0242, 0247, 0259, 0275, 0288, 0289, 0291, 0292, 0402, 0408, 0605, 0801, 0809, 0810, 0815, 0818, 0821]
writes:
  create:
    - Design.Core/Mechanics/MotionGround.cs
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - docs/adr/0821-the-ground-in-the-check-of-a-motion.md
    - tasks/TASK-1652-ground-in-check-motion.md
  modify:
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineReach.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MachineReading.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionContact.cs
    - Design.Core/Mechanics/RealShape.cs
    - Design.Core/Mechanics/StanceReader.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Mechanics/Ground/ContactSolver.cs
    - Design.Mechanics/Ground/FrictionRuns.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundShock.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Ground/SolidStep.cs
    - Design.Mechanics/Ground/SolidTouch.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/FloorRecordTests.cs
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
    - docs/register.md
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
- [x] K48: one slice, 4 slices and 40 slices give the same bytes.
- [x] `missing` has no floor only where the ground is really calculated.

## Progress
- 2026-12-26: E296. An unknown friction could leave the solver without its state; the answer now has it.
- 2026-12-26: the ground in one run (ADR-0821). The rest is the row S7.19.
- 2026-12-26: five planted faults (friction, start height, distance of the feet, slip, place of the second body). The last one passed; a new test catches it.
- 2026-12-26: the review found a false "good": a given ball hid the faces of a held body that went into the floor. It is corrected, with a test. Six smaller findings are corrected too.
- 2026-12-26: the second look found no false "good". It found that a wall inside the ball of a free machine was named as too far away. The box of the ball counts now, with a test.

## Outcome
Status: Done · the commit that closes this task · v0.779

## Method
Mechanical: each expected number is calculated by hand: the fall, the slide, and the turn of a machine against its arm.
Judgement: the word is at most "it depends", because one run proves nothing about another start.
Weakest: a box that lands flat has no number when the order of its corners decides.
Self-review: the first version used the frame of the project and not the mass centre; the test of the machine in the air found it.
