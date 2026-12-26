---
id: 1703
title: The current on the card of a motion
status: Done
phase: S6.6
opened: 2026-12-26
depends-on: [1701]
governed-by: [0289, 0410, 0411, 0614, 0824, 0858]
writes:
  create:
    - tasks/TASK-1703-the-current-on-the-card-of-a-motion.md
    - docs/adr/0858-the-voltage-that-the-card-gives-to-the-check.md
    - Client.App.Tests/MotionCircuitTests.cs
  modify:
    - tasks/TASK-1703-the-current-on-the-card-of-a-motion.md
    - Client.App/**
    - eng/test-floor.txt
    - docs/**
---

# TASK-1703 — The current on the card of a motion

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S6.6 of `docs/design/order.md`. The card of a motion shows the voltage of the motors, the fuses, the wires and the battery.

## Scope

In: the lines, the reasons and « Voir » of the card, and the voltage that the card gives to the check. Out: the calculation
(S6.5) and the curves of voltage and current, which are not in the answer.

## Acceptance criteria

- [x] Machine A (supply of 5 V) on PC and phone: a slow motion is "good", a quick one is "it depends", with its numbers.
- [x] Machine B (old battery) on PC and phone: "it depends" at best. The lever of the test is shorter than the true one.
- [x] « Voir » goes to the instant and selects the part, and the card remains.

## Progress

- 2026-12-26: the lines of the circuit, the voltage of the check, the tests and eleven pictures. No text is cut.
- 2026-12-26: the texts of the circuit are in a table that the gate of the texts can read. All 1737 window tests passed before this move.

## Outcome

Status: Done · the commit that closes this task · v0.850

## Method

- Mechanical: `MotionCircuitTests` (cards, voltage, machines, pictures), `MotionCardTests`, `ReasonTextsTests`.
- Weakest: the real phone was not used, and the pictures of the phone are of its size only.

Self-review: the card gave no voltage, so a motor with two voltages in its sheet never had a word. ADR-0858 gives the rule.
