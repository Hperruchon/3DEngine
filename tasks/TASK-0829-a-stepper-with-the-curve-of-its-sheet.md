---
id: 0829
title: CheckMotion judges a stepper with the curve of its sheet
status: Active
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
    - Design.Mechanics/Motion/MotionStep.cs
    - Design.Mechanics/Motors/EffortInTime.cs
    - Design.Mechanics/Motors/JointMotor.cs
    - Design.Mechanics/Motors/SpeedLine.cs
    - Design.Tests/Components/ComponentSheetTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/CheckMotionTests.cs
    - Design.Tests/Mechanics/MachineReaderTests.cs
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

- [ ] A stepper below its curve is good.
- [ ] A stepper 1 % above its curve is refused, and not late.
- [ ] A stepper with no curve, or faster than its curve, is not verified.

## Progress

- 2026-12-26: The task starts.
- 2026-12-26: The code is written and it builds. The older tests of the motion, the motors, the supply and the sheets pass. The nine cases of `A_Stepper_Keeps_Its_Place_Below_Its_Curve` fail, and
  nobody looked for the cause yet. No review, no quick check and no merge of this row.

What is left, in this order:

1. Find why the nine cases fail (`CheckMotionTests.cs`, the text of the sheet in `StepperOf` first), and correct the test or the code.
2. Write ADR-0412. The code cites it already. Its items: (1) the table `curve`, with `condition`, `speed` and `torque`; (2) a stepper follows or loses its place, and it is never late; (3) above the curve
   is refused, and the low side is 10 % below the curve; (4) one step counts in the play; (5) no word on the floor, in `CheckStance` and in the circuit.
3. Correct ADR-0812 item 5 ("A table is for a fuse only") and ADR-0815 item 4 (the stepper), the guide of the agent, the limits, and the three French pages. The 10 % goes in `choix-faits-sans-toi.md`.
4. Fill `governed-by`, plant at most two faults, and ask one review of another agent: this calculation can say "good".
5. Run the quick check, take `main`, close the row and merge.

## Outcome

Status: Active

## Method

- Mechanical: the quick check.
