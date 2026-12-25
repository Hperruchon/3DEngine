---
id: 0813
title: The movement of a held solid comes from bricks with 27 nodes and a direct solver
status: Active
phase: S8.1
opened: 2026-12-25
depends-on: [0812]
governed-by: [0275, 0288, 0289, 0290, 0291, 0292, 0801]
writes:
  create:
    - tasks/TASK-0813-the-movement-of-a-held-solid.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
  modify:
    - tasks/TASK-0813-the-movement-of-a-held-solid.md
    - Design.Mechanics/Solid/**
    - Design.Tests/Mechanics/Solids/**
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-0813 — The movement of a held solid comes from bricks with 27 nodes and a direct solver

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.1 of `docs/design/order.md`, package S50 of `docs/design/sheets/resistance.md`, sections B3 and B4. The answers are the files `SOL-23`, `SOL-24`,
`SOL-34` and `SOL-39` of row S8.0.

## Goal

`Design.Mechanics/Solid/` gives the movement of each node of a part that is held and pushed. The part is a grid of straight lines, and a brick is full or empty.
When the solver cannot solve, it gives the reason and no number.

## Scope

In: the grid, the brick, the direct solver, the three checks of section B4, the same bits for each number of threads.

Out: the kinds of supports and loads (S8.2), three grids and the error (S8.3), cut bricks (S8.4), stress (S8.6), the forecast of memory and time and the
stop button (S8.9). No program calls the solver yet.

## Acceptance criteria

- [ ] The cases 23, 24 and 34 pass, and case 39 on case 23 with 1, 4 and 16 threads and one hash in the code of the test.
- [ ] A second way, with another formula of the brick and a dense solution, gives the same movements on small random grids.
- [ ] A constant state of stress gives the exact movements on whole bricks of different sizes.
- [ ] A part that is not held, a loose piece and bricks that touch only at an edge give a reason and no number.

## Progress

- 2026-12-25: opened.
- 2026-12-25: the solver and its 14 tests. A second way agrees on random parts, and fourteen planted faults each made a test fail.
- 2026-12-25: another agent reviewed the code. One medium finding and three low ones are corrected.
