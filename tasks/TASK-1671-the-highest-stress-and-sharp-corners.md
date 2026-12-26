---
id: 1671
title: The stress at one place has an error, and a sharp corner has no number
status: Done
phase: S8.6
opened: 2026-12-26
depends-on: [0819]
governed-by: [0402, 0404, 0405, 0406, 0614, 0824, 0835]
writes:
  create:
    - tasks/TASK-1671-the-highest-stress-and-sharp-corners.md
    - docs/adr/0835-the-stress-at-one-place-has-an-error.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - eng/long-cases/**
  modify:
    - tasks/TASK-1671-the-highest-stress-and-sharp-corners.md
    - docs/adr/**
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Client.App/Texts/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/design/order.md
    - docs/fr/**
    - docs/limits.md
    - eng/long-cases/**
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1671 — The stress at one place has an error, and a sharp corner has no number

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S8.6 of `docs/design/order.md`. The calculation of a cut solid gives the stress at one place with its error, and the highest stress of a part. ADR-0835 gives the rules.

## Scope (out)

- The law of a printed sharp corner and the law of the tongue (S8.13), the layers (S8.7), the first program that uses the code (S8.10).

## Acceptance criteria

- [x] Cases 27, 32, 37 and 38 hold in `eng/long-cases`. Case 33 holds in the quick tests.
- [x] The ball `SOL-30` has its stress at each point, inside the error of the point. `StressAtOnePoint` leaves.
- [x] An uncertain corner has no number and a reason.

## Progress

- 2026-12-26: The code, its tests and the long cases hold.
- 2026-12-26: The review found a false number at a shallow groove inside one brick. The correction compares the turn of two faces with their distance. Four small forms are tests.
- 2026-12-26: The second look found the same for a groove with a turn of 8 to 10 degrees. Its turn is now in the error, and the groove is a test.

## Outcome

Status: Done · the commit that closes this task · v0.811

## Method

- Mechanical: a judge out of the repository compared about 33000 places of four balls and two shafts with their formulas. No true error was above the error of the calculation.
- Planted faults: two. An error that is too small, and no look for a sharp corner. A test failed for each one.
- Weakest: the error is an estimate from three grids. The angle of 41 degrees and the 5 % are choices.

Self-review: the diff has no change of a contract, and the texts are in the two languages.
