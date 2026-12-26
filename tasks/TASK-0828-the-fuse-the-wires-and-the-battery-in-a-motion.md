---
id: 0828
title: CheckMotion judges the fuses, the heat of the wires and the time of the battery
status: Done
phase: S6.10
opened: 2026-12-26
depends-on: [0826]
governed-by: [0289, 0290, 0400, 0408, 0410, 0411, 0614, 0813, 0815, 0824]
writes:
  create:
    - tasks/TASK-0828-the-fuse-the-wires-and-the-battery-in-a-motion.md
    - docs/adr/0411-the-fuse-the-wires-and-the-battery-in-a-motion.md
    - Design.Core/Mechanics/MotionCurrents.cs
  modify:
    - tasks/TASK-0828-the-fuse-the-wires-and-the-battery-in-a-motion.md
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotorSupplyCheck.cs
    - Design.Core/Wiring/ElectricCheck.cs
    - Design.Core/Wiring/ElectricSheet.cs
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Electric/CurrentCycle.cs
    - Design.Electric/MotorRow.cs
    - Design.Electric/MotorSupply.cs
    - Design.Mechanics/Motors/EffortInTime.cs
    - Design.Mechanics/Motors/MotorSheet.cs
    - Design.Tests/Electric/CircuitLinesTests.cs
    - Design.Tests/Electric/MotorSupplyTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionSupplyTests.cs
    - Design.Tests/Mechanics/MotorRecordTests.cs
    - Design.Tests/Mechanics/MotorTests.cs
    - Design.Tests/Mechanics/MotorWordTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0410-the-voltage-of-a-motor-in-its-motion.md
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
    - tasks/TASK-1621-a-motor-follows-its-order-or-says-why-not.md
  forbid:
    - Design.Contracts/**
    - Design.Tests/Electric/Cases/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0828 — CheckMotion judges the fuses, the heat of the wires and the time of the battery

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S6.10 of `docs/design/order.md` (sections 4.7, 4.8 and 4.10 of `docs/design/sheets/electronique.md`). It is the first part of the old row S6.9. The stepper stays in S6.9, because its curve needs a
new table in the saved sheets.

## Goal

A person knows if the fuse holds during the motion, if a wire becomes too hot, and how long the battery holds.

## Scope (in)

- One line for each fuse, each wire and each battery that gets the current of a motor, in the answer of `CheckMotion`.
- The parts of `MotorSheet.cs`, `EffortInTime.cs` and `Design.Electric` that no program uses leave.

## Scope (out)

- The stepper: S6.9. The window: S6.6. The air of a closed box: S5.12.

## Acceptance criteria

- [x] A peak of the motion that the fuse holds is good, and a long one is not.
- [x] The time of the battery uses the mean current of the motion.
- [x] A wire that becomes too hot is not good.

## Progress

- 2026-12-26: The row S6.9 is cut. This task is its first part.
- 2026-12-26: The review found a false "good": a motion that starts after a long stop. All five findings are corrected, and each one has a case.
- 2026-12-26: `main` at v0.793 is in the branch. Five conflicts, all in lists or in lines that the two sides added: `MotionCheck.cs`, `PowerCheck.cs`, `docs/adr/README.md`, `ce-que-l-app-sait-faire.md` and `eng/test-floor.txt`.

## Outcome

Status: Done · the commit that closes this task · v0.794

## Method

- Mechanical: a comparison of each wire with 400 random machines, and the quick check.
- Judgement: the comparison showed that the strong motor does not always take the least current. The least current now uses each choice of the sheet.
- Weakest: the time of the battery is never "good", because no sheet gives the capacity at a current.
- Planted faults: two. The peaks of the fuse left out, and the stop at the last place left out. A test failed for each.

Self-review: another agent read the row. It found one high, two medium and two low findings: a false "good" for a motion after a long stop, a battery time that changed other lines, a false "refused"
for a battery with pauses, the friction at rest, and a free current between two rows. Each one is corrected and has a case. The second look at the correction found no false "good", with 1302 fuse cycles and
600 wire cycles, and two low findings, which are corrected too. The same agent accepted ADR-0411. No agent read the last two lines.
