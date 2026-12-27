---
id: 1721
title: A fuse that the card alone opens is refused with a motor in the circuit
status: Active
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
    - Design.Core/Wiring/PowerCheck.cs
    - Design.Electric/CircuitLines.cs
    - Design.Tests/Wiring/CheckElectricTests.cs
    - Design.Tests/Scenarios/FaultyMachines.cs
    - Design.Tests/Scenarios/Machines/faulty-machines.json
    - eng/quick-check/slow-tests.txt
  forbid:
    - Design.Contracts/**
    - Client.App/**
---

# TASK-1721 — A fuse that the card alone opens is refused with a motor in the circuit

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

`CheckElectric` refuses a fuse that the other loads alone open, also when the circuit has a motor.

## Acceptance criteria

- [ ] fuse-too-small has the word "refused" from `CheckElectric`, with no second word.
- [ ] A fuse just above the bound, a second source and a motor that brakes keep "depends".
- [x] The two slow tests of `MovingWireTests` have their line in `slow-tests.txt`.

## Method

- Self-review: the first commit changes only the list of slow tests. No calculation changed.
- Open: the first two criteria disagree. The motor of fuse-too-small is behind the fuse and can brake. `CheckElectric` does not read the motion, so it cannot separate this circuit from the one of the second criterion.

## Outcome

Status: Active
