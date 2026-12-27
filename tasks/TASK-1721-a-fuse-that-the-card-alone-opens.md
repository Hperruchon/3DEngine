---
id: 1721
title: A fuse that the card alone opens is refused with a motor in the circuit
status: Done
phase: P0.544
opened: 2026-12-27
depends-on: [1712, 1714]
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1721-a-fuse-that-the-card-alone-opens.md
  modify:
    - docs/**
    - tasks/TASK-1712-ten-faulty-machines.md
    - tasks/TASK-1721-a-fuse-that-the-card-alone-opens.md
    - Client.App/WiringWords.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Electric/CircuitLines.cs
    - Design.Tests/Wiring/CheckElectricTests.cs
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/Machines/faulty-machines.json
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1721 — A fuse that the card alone opens is refused with a motor in the circuit

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

`CheckElectric` refuses a fuse that the other loads alone open, also when the circuit has a motor.

## Acceptance criteria

- [x] fuse-too-small has the word "refused" from `CheckElectric`, with no second word.
- [x] A current just below the bound of the fuse, a second source and a missing number keep "depends".
- [x] The two slow tests of `MovingWireTests` have their line in `slow-tests.txt`.

## Method

Self-review: the first commit changes only the list of slow tests. The second one adds one bound to the fuse line: the least current with each motor at 0 A. It only makes the word stricter, so it had no review by another agent.
- The case of a motor that brakes left the acceptance. The machine is at rest with its power on before it moves, so this current is real.
- The line says "motors-still" only when its word is "refused". A circuit with a part that has no model stays "not-verified".
- Limit: the output of a regulator or of a card counts as a second source.

## Outcome

Status: Done · the commit that closes this task · v0.885
