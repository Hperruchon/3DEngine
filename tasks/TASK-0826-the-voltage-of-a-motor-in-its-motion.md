---
id: 0826
title: CheckMotion says if each motor gets the voltage that its motion needs
status: Done
phase: S6.5
opened: 2026-12-26
depends-on: [0823, 1635, 1640]
governed-by: [0289, 0290, 0400, 0408, 0410, 0614, 0813, 0815, 0824]
writes:
  create:
    - tasks/TASK-0826-the-voltage-of-a-motor-in-its-motion.md
    - docs/adr/0410-the-voltage-of-a-motor-in-its-motion.md
    - Design.Core/Mechanics/MotorSupplyCheck.cs
    - Design.Electric/MotorSupply.cs
    - Design.Mechanics/Motors/MotorMoments.cs
    - Design.Tests/Electric/MotorSupplyTests.cs
    - Design.Tests/Mechanics/CheckMotionSupplyTests.cs
  modify:
    - tasks/TASK-0826-the-voltage-of-a-motor-in-its-motion.md
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Core/Wiring/ElectricCheck.cs
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Core/Wiring/PowerIsland.cs
    - Design.Electric/CircuitIsland.cs
    - Design.Electric/CircuitLines.cs
    - Design.Electric/MotorRow.cs
    - Design.Mechanics/Motors/MotorLoad.cs
    - Design.Tests/Electric/CircuitLinesTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionGroundTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0815-the-word-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/lane/packages-s.js
    - docs/design/order.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
---

# TASK-0826 — CheckMotion says if each motor gets the voltage that its motion needs

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S6.5 of `docs/design/order.md` (EL-21 of `docs/design/sheets/electronique.md`, sections 4.13 and 4.14). `CheckMotion` gives the torque of each motor at the
voltage of its sheet, and `CheckElectric` gives the voltages for motors that are blocked. No program says if the voltage at a motor is sufficient at each
instant of a motion.

## Goal

A motor that comes late because of a thin wire or an empty battery has its line, with its place in the time.

## Scope (in)

- The voltage and the current of motors that move together, with the row of the sheet at this voltage.
- One line for each motor that has wires, in the answer of `CheckMotion`.

## Scope (out)

- The window: S6.6. The fuse, the heat of the wires and the battery time with the motion: S6.9.
- A motor behind a regulator, and the free motion of a motor that comes late (4.14 item 4): "not verified".

## Acceptance criteria

- [x] Cases ELE-41 to ELE-44, ELE-46 and ELE-50.
- [x] A project with a battery, wires and a motor gets the line from the commands.
- [x] A project with no wire keeps its words, and the answer says that the voltage of the sheet counts.

## Progress

- 2026-12-26: The row is open.
- 2026-12-26: The review found a false "good" for a motor that brakes, and two circuits where the worst case is not one case. All six findings are corrected.
- 2026-12-26: `main` at v0.781 is in the branch. One conflict in `docs/fr/choix-faits-sans-toi.md`: the lines of the two rows stay.

## Outcome

Status: Done · the commit that closes this task · v0.782

## Method

- Mechanical: the cases, a comparison with 400 random machines, and the quick check.
- Judgement: the old test of a motor that brakes and the answer ELE-41 did not agree. The answer stays, because two agents calculated it before the code.
- Weakest: the voltage that a motor raises when it sends current back to a battery is not calculated.
- Planted faults: two. The lowest effort in place of the highest one, and cold wires in place of hot ones. A test failed for each.

Self-review: another agent read the row. It found one critical, one high, two medium and two low findings. A second look at the correction found one
high, one medium and two low findings: a motor between the two ends that sends current back, and a full battery that fails alone. Each finding is corrected and has a case, or a sentence of
ADR-0410. No agent read the last correction.
