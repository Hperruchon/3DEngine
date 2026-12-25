---
id: 1629
title: A project gives the numbers of its machine
status: Done
phase: S3.4
opened: 2026-12-25
depends-on: [1626, 1627]
governed-by: [0004, 0016, 0018, 0028, 0033, 0037, 0060, 0275, 0288, 0289, 0291, 0292, 0604, 0801, 0803, 0807, 0808, 0809]
writes:
  create:
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineDrives.cs
    - Design.Core/Mechanics/MachineReach.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Mechanics/MachineTree.cs
    - Design.Mechanics/FreeFall.cs
    - Design.Tests/Mechanics/MachineReaderTests.cs
    - docs/adr/0809-the-machine-of-a-motion.md
    - tasks/TASK-1629-from-a-project-to-numbers.md
  modify:
    - Design.Core/Data/MechanicsValues.cs
    - Design.Core/Queries/GetMotionsQueryHandler.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/GetSpringsQueryHandler.cs
    - Design.Core/Queries/GetTransmissionsQueryHandler.cs
    - Design.Mechanics/Bars/Catch.cs
    - Design.Mechanics/Bars/HeldBar.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/MotorRecordTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Mechanics/Motion/**
    - Design.Tests/Data/Cases/**
    - Design.Tests/Mechanics/Cases/**
    - testdata/**
---

# TASK-1629 — A project gives the numbers of its machine

## Context

The row S3.4 of `docs/design/order.md`. The calculation of motion takes numbers, and a project holds bodies, joints and sheets.

## Goal

One motion of a project gives its machine in numbers, and each thing that the numbers do not show has a name.

## Scope (in)

- `MachineReader` and its records (ADR-0809): the tree, the masses, the joints with their stops, the motors, the springs and the transmissions.
- The finding E288 of the last review: one constant for the free fall.

## Scope (out)

- The kept result: S3.5. The orders, the calculation and the word of a motion: S3.6. The floor: S7.5.

## Acceptance criteria

- [x] The words of case 44: the cover, the loose joint, the load with no joint and the body far away.
- [x] A robot of 28 bodies, made by commands, gives its tree and the list of what is held.
- [x] Each joint moves the parts as the project does, from two different held bodies.
- [x] Another agent accepts ADR-0809.

## Progress

- 2026-12-25 — The reader and its tests are written. Pas essayé sur son robot: `ENGINE_ROBOT_FILES` is absent.
- 2026-12-25 — The review gave three high, two medium and one low finding. Each one is corrected and has a test: the
  limits of a motor, a loose joint, a value of another voltage, a value with no side, a mass with no typical value, and the turn of the stops.
- 2026-12-26 — The second look gave two high, three medium and one low finding on the correction: the turn of the stops, a spring one full turn away, and five
  values that nobody named. Each one is corrected. A search over whole turns judges the turn of 20 000 random pivots, and it fails on the old code.
- 2026-12-26 — The third look accepted ADR-0809. The text of its item 5 and one unknown value at a voltage are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.728

## Method

- Mechanical: the units and the reading of the sheets.
- Judgement: which thing lowers the word, and to what.
- Weakest: the ball of item 3 is large, so a free body near a machine often gives "pas vérifié".

Self-review: read the whole diff. 5 planted faults, each caught. The fault in the reach of a slider first passed, and the row has a test for it now.
