---
id: 1701
title: The sensors in the orders
status: Done
phase: S6.2
opened: 2026-12-26
depends-on: [1700]
governed-by: [0289, 0614, 0808, 0812, 0824, 0854, 0855]
writes:
  create:
    - tasks/TASK-1701-the-sensors-in-the-orders.md
    - docs/adr/0855-the-settings-of-a-sensor-and-the-wait-that-counts.md
    - Design.Core/Mechanics/**
    - Design.Tests/Mechanics/MotionInputsTests.cs
    - Design.Tests/Mechanics/MotionSensorTests.cs
  modify:
    - eng/test-floor.txt
    - Design.Tests/Governance/unused-known-cases.txt
    - tasks/TASK-1701-the-sensors-in-the-orders.md
    - Client.App/**
    - Client.App.Tests/**
    - Client.Core/Numeric/NumericPad.cs
    - Client.Core.Tests/NumericPadTests.cs
    - Design.Core/**
    - Design.Tests/**
    - docs/**
    - docs/register.md
---

# TASK-1701 — The sensors in the orders

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.2 of `docs/design/order.md`. An order that waits for a sensor ends when the sensor touches, or it stops the list.

## Acceptance criteria

- [x] Case 26: the current of a motor that moves the minus of a signal has its word (`ProtectionTests`, since S5.4).
- [x] Case 36: the order follows the component, and not its name.
- [x] « Attends Butée » stops the list: at the touch it goes on, and at the maximum the whole list stops.

## Progress

- 2026-12-26: the four settings, the wait in the calculation, the instant in the line « Capteurs », and the tests.

## Outcome

Status: Done · the commit that closes this task · v0.846

## Method

- Mechanical: `MotionSensorTests`, `MotionConditionsTests`, `OrdersToolTests`. Two planted faults, both seen.
- Weakest: the instant of a sensor is given by the person, not calculated.

Self-review: a pad with an empty field never applied, so a condition of S6.1 could not go back to « no value ». Corrected.
The review found a false "good" (a sensor that leaves when the wait starts, after some waits of 0.1 s) and three smaller
faults. All are corrected, each input is a test case. The second look at the correction has no finding.
