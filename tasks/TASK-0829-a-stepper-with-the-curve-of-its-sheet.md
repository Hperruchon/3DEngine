---
id: 0829
title: CheckMotion judges a stepper with the curve of its sheet
status: Done
phase: S6.9
opened: 2026-12-26
depends-on: [0828]
governed-by: [0289, 0290, 0412, 0614, 0807, 0812, 0815, 0824]
writes:
  create:
    - tasks/TASK-0829-a-stepper-with-the-curve-of-its-sheet.md
    - docs/adr/0412-the-curve-of-a-stepper.md
  modify:
    - tasks/TASK-0829-a-stepper-with-the-curve-of-its-sheet.md
    - Design.Core/Data/ComponentParts.cs
    - Design.Core/Data/DataKeys.cs
    - Design.Core/Data/MechanicsValues.cs
    - Design.Core/Data/SheetParts.cs
    - Design.Core/Mechanics/Machine.cs
    - Design.Core/Mechanics/MachineDrives.cs
    - Design.Core/Mechanics/MotionCheck.cs
    - Design.Core/Mechanics/MotionInputs.cs
    - Design.Core/Mechanics/MotorSupplyCheck.cs
    - Design.Core/Queries/CheckMotionQueryHandler.cs
    - Design.Core/Queries/CheckStanceQueryHandler.cs
    - Design.Core/Queries/GetMotorsQueryHandler.cs
    - Design.Core/Queries/MechanicsWords.cs
    - Design.Core/Wiring/PowerParts.cs
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motors/EffortInTime.cs
    - Design.Mechanics/Motors/JointMotor.cs
    - Design.Mechanics/Motors/SpeedLine.cs
    - Design.Tests/Components/ComponentSheetTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionSupplyTests.cs
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/MachineReaderTests.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Mechanics/MotorWordTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0812-the-electric-part-and-its-sheet.md
    - docs/adr/0815-the-word-of-a-motion.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0829 — CheckMotion judges a stepper with the curve of its sheet

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S6.9 of `docs/design/order.md` (section 4 of `docs/design/sheets/pieces-reliees.md`, case 38). A stepper that is asked for more than its curve loses its place. The sheet of a stepper could not
hold a curve, so its word was always "not verified".

## Goal

A person knows if a stepper keeps its place during the motion.

## Scope (in)

- A table of speed and torque for each voltage, in the sheet of a stepper.
- The word of a stepper in `CheckMotion`.

## Scope (out)

- A stepper on the floor, in `CheckStance` and in its circuit: each one stays "not verified", with its reason.
- The resonance of a stepper, and the current that its driver gives.

## Acceptance criteria

- [x] A stepper below its curve is good.
- [x] A stepper 1 % above its curve is refused, and not late.
- [x] A stepper with no curve, or faster than its curve, is not verified.

## Progress

- 2026-12-26: The task starts.
- 2026-12-26: The nine cases failed for two causes. The test wrote its numbers with the comma of the PC. The solver refused a curve that ends above the effort 0.
- 2026-12-26: The review found a false "good": one sheet with the same voltage two times. A servo had the same fault. The three findings are corrected, and each one has a case.
- 2026-12-26: The second look found another one: a servo beside a stepper on a driver. The circuit of such a driver is now "not verified".
- 2026-12-26: The key of a kept motion did not hold the curve of each motor in its test. The quick check found it.
- 2026-12-26: The branch `s6-9-stepper-b` holds the same content from `main` at v0.803, because one commit of the first branch did not change this file.

## Outcome

Status: Done · the commit that closes this task · v0.804

## Method

- Mechanical: the quick check, and the random judges of the reviewer.
- Judgement: the curve has no tolerance in a sheet, so the 10 % is the usual spread of the other motors.
- Weakest: the resonance of a stepper is not counted. The answer says it.
- Planted faults: two. The torque at rest in place of the curve, and no 10 % below the curve. A test failed for each.

Self-review: another agent read the row. It found one medium and two low findings: a false "good" for one voltage with two texts, a wrong reason for a protection, and a limit of the gears for a
motor with no gears. Its judges compared 375 random motions on a screw, 228 random arms with gears and 39,586 moves of an arm: no false "good". The second look at the correction found one more medium
fault, a servo beside a stepper on a driver. It is corrected with a case that failed before, and no agent read this last correction. The same agent accepts ADR-0412, item 8 on the condition of this correction.
