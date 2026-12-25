---
id: 1625
title: Balls, wheels and round feet touch the floor as true circles
status: Active
phase: S7.3
opened: 2026-12-25
depends-on: [1623]
governed-by: [0275, 0289, 0290, 0291, 0292, 0402, 0801]
writes:
  create:
    - tasks/TASK-1625-shapes-on-the-floor.md
    - Design.Mechanics/Ground/GroundShapes.cs
    - Design.Tests/Mechanics/Ground/GroundShapeTests.cs
  modify:
    - Design.Mechanics/Ground/GroundMachine.cs
    - Design.Mechanics/Ground/GroundRun.cs
    - Design.Mechanics/Ground/GroundStep.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/Ground/GroundScenes.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/sol-chocs-marche.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/long-cases/Program.cs
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1625 — Balls, wheels and round feet touch the floor as true circles

## Context

The row S7.3 of `docs/design/order.md`. S7.2 moves machines on corners and balls. A wheel and a round foot need a rim.

## Goal

A rim touches a plane at its true lowest point, or at the spots of its whole circle when it lies flat.

## Scope (in)

- A rim: a circle with an axis. A wheel or a cylinder has two rims.
- A rim that rolls, a rim that lies flat, and the change from one to the other, which is a landing.

## Scope (out)

- A part against a part: S7.5 and later. A file with almost round faces: S7.7. The low and the high friction: S7.6.
- The friction of a flat end against a turn on itself. The state does not say how the load goes around the rim.

## Acceptance criteria

- [x] GND-05, 06, 08, 10 and 42 have each answer. The whole times and 64 directions run in `eng/long-cases`.
- [x] Two judges: a disc that rolls on a circle has a formula. For random cylinders, the pushes at the rims explain the change of the two momenta.
- [x] Five planted faults each make a test fail.
- [x] Another agent reviewed the range.

## Progress

- 2026-12-25: the shapes, the step, the cases and the judges exist. Planted faults, each one seen: a division by 0 when the axis is along the normal, 8 spots
  for 64, a contact fixed to the foot, a fall to flat that nobody sees, a flat rim that never gets one more spot.
- 2026-12-25: a sweep of 300 random cylinders found no false motion. Ten of them wobble fast and almost flat, and they stop with "the step is too long".
- 2026-12-25: the review found one high and two low findings. High: a flat end that turns while it slides gave a settled number that the choice of the spots decided
  (up to 0.115 mm wrong), and a side force with a twist held up to 7 % too much. `GroundRun` now gives no number there. This includes two rims of one end. Low: the gap of
  an open rim is measured again after the correction. Low: the energy of a disc that wobbles, one line in the sheet.
- 2026-12-25: the second look closed the high finding and found a medium one: two feet of one part on two frictions. All floors with one normal now count together,
  and two linked parts with a friction give no number. Open, from S7.2: a block that turns while it slides has the same doubt about its four corners.

## Outcome
Status: Active

## Method
Mechanical: the cases, the lists, the roadmap, the ledger.
Judgement:  a rim is flat when its whole circle is within 0.01 mm of the plane, not at an angle of 1e-6. A fall to flat is then a landing, and its shock is seen.
Weakest:    a disc that wobbles fast near flat needs small steps, or it gives no answer.
Self-review: the diff was read before the review.
