---
id: 1631
title: A kept result of a motion knows when it is out of date
status: Done
phase: S3.5
opened: 2026-12-26
depends-on: [1206, 1629]
governed-by: [0059, 0289, 0292, 0605, 0805, 0809]
writes:
  create:
    - Design.Core/Mechanics/MachineReading.cs
    - Design.Core/Mechanics/MotionInputs.cs
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - tasks/TASK-1631-a-kept-result-of-a-motion.md
  modify:
    - Design.Core/Analysis/CalculationRunner.cs
    - Design.Core/Mechanics/MachineReader.cs
    - Design.Core/Queries/GetInertiaQueryHandler.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Mechanics/MachineReaderTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0605-the-results-beside-the-project-and-the-one-runner.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  forbid:
    - Design.Core/Analysis/CalculationInputs.cs
    - Design.Core/Persistence/**
    - Design.Mechanics/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1631 — A kept result of a motion knows when it is out of date

## Context

The row S3.5 of `docs/design/order.md`. ADR-0605 gives the store, the runner and the key. The key of each calculation is the work of its row.

## Goal

A result of a motion is "périmé" when a number that the calculation reads has changed, and it is never "bon" then.

## Scope (in)

- `MachineReading`: all that the long part reads. The masses come from it and from no other source.
- `MotionInputs`: the key and the name of the kept file.
- `KeptResult.Verdict`: the word of a result that is out of date is "not-verified" at best.
- `GetInertiaQueryHandler` gives its copied inputs to the reader. Its answer is the same.

## Scope (out)

- The calculation, its queries, its method number and `W-MOTION-RESULT-NOT-SAVED`: S3.6. The runner already gives `Saved` and the reason.

## Acceptance criteria

- [x] A changed lead, mass, material, shape, joint value, stop, motor, spring, order or method, and a part that comes near, give "périmé".
- [x] A changed name does not. An undo gives the result back.
- [x] A test walks each member of `MachineReading`, so a new input that the key does not have makes it fail.

## Progress

- 2026-12-26 — The key and its tests are written.
- 2026-12-26 — The affects field of ADR-0605 names the key.

## Outcome

Status: Done · the commit that closes this task · v0.730

## Method

- Mechanical: the lines of the key.
- Judgement: an identifier is in the key, because the answer names its bodies and joints. The key takes the inputs of a mass, because its sums are too long for the section.
- Weakest: the shape enters by the key of its geometry. A shape that is made again with the same sizes gives "périmé" too.

Self-review: read the whole diff. One planted fault: the key without the ratio of a transmission makes two tests fail.
