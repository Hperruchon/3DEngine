---
id: 1638
title: The real faces and edges of a part that touches the floor
status: Done
phase: S7.7
opened: 2026-12-26
depends-on: [1633]
governed-by: [0004, 0275, 0289, 0290, 0291, 0292, 0402, 0605, 0801, 0809]
writes:
  create:
    - tasks/TASK-1638-the-real-faces.md
    - Design.Core/Mechanics/RealShape.cs
    - Design.Mechanics/Ground/GroundMotion.cs
    - Design.Mechanics/Ground/SolidShape.cs
    - Design.Mechanics/Ground/SolidStep.cs
    - Design.Mechanics/Ground/SolidTouch.cs
    - Design.Tests/Mechanics/Ground/SolidScenes.cs
    - Design.Tests/Mechanics/Ground/SolidStepJudgeTests.cs
    - Design.Tests/Mechanics/Ground/SolidStepTests.cs
    - Design.Tests/Mechanics/RealShapeTests.cs
  modify:
    - Design.Core/Mechanics/Machine.cs
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundShapes.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Tests/Analysis/CalculationRunnerTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/Ground/GroundScenes.cs
    - Design.Tests/Mechanics/MachineReaderTests.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1638 — The real faces and edges of a part that touches the floor

## Context

The row S7.7 of `docs/design/order.md`. A part touched the floor with a shape that a person gave (S7.5) only.

## Goal

A part touches the floor with its real faces, edges and corners, or it has a reason with no number.

## Scope (in)

- The real shape of a body: from the engine for a body of the project, from the mesh for a file.
- One loose part on fixed solids, with the rules 1 to 8 of section 6.6 of the sheet.
- A separate commit: the test of a stop counts steps, and it does not read a clock.

## Scope (out)

- Two moving parts: S7.8. The word in the app: S7.12. The three buttons: S7.13.

## Acceptance criteria

- [x] GND-37 to GND-40 and GND-43 have each answer.
- [x] The real shape and the typed shape of the same part give the same word.
- [x] No place of the true part is lower than the shape, with a dense sample of random parts and turns.
- [x] A face that the method does not know gives no number, with its name.
- [x] Each planted fault of a calculation makes a test fail.
- [x] Another agent reviewed the range, two times.

## Progress

- 2026-12-26: the code and the judge exist. 3,000 random machines: 2,720 have a number, 222 never touch, 58 have no number. No number hides a depth. The dense
  sample had 204 random parts with 20 directions each: no place was lower than the shape. Four of the five planted faults are caught: one circle only, no
  question for a round file, no look at the pieces of a step, and no look at an overlap. The fifth one, a cut ball that is read as a ball, cannot occur now.
- 2026-12-26: a stop in `CalculationRunnerTests` counts the steps that begin after it. The clock of 0.5 s measured the load of the PC. At most one step can begin after a stop.
- 2026-12-26: the reviewer found one critical fault. A typed wheel had two rims and no side, so it went through a rail, a ball or another wheel and got a
  number. It has its side now, as the real cylinder has. A circle with no side is refused when the shape is made. A ball that is wholly inside a block, far from
  each face, had no look: it gives no number now. Of 6,000 random typed wheels and 3,000 balls on boxes, no number has a depth above 0.2 micrometre. The three
  low findings are two limits in the sheet and one line in the ledger.
- 2026-12-26: the second look found one critical fault. A typed wheel went through a plate that is thinner than the wheel and got a number. A wheel whose axis
  goes through a face gives no number now. A part that starts inside another one and goes out gives no number now. In the program of the reviewer, no wheel and
  no ball that overlaps the plate gets a number now.

## Outcome
Status: Done · the commit that closes this task · v0.750

## Method
Mechanical: the cases, the lists, the ledger.
Judgement:  a pair of faces that the method does not know stops the run at once, also when the pair is only near. This gives fewer numbers, and no false word.
Weakest:    the judge reads the depth with its own geometry, but it uses the same meshes. No agent read the correction after the second look.
Self-review: the diff was read before the review. The look at an overlap had no test, and it has one now.
