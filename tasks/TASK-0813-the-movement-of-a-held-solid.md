---
id: 0813
title: The movement of a held solid comes from bricks with 27 nodes and a direct solver
status: Done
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

- [x] The cases 23, 24 and 34 pass, and case 39 on case 23 with 1, 4 and 16 threads and one hash in the code of the test.
- [x] A second way, with another formula of the brick and a dense solution, gives the same movements on small random grids.
- [x] A constant state of stress gives the exact movements on whole bricks of different sizes.
- [x] A part that is not held, a loose piece and bricks that touch only at an edge give a reason and no number.

## Progress

- 2026-12-25: opened.
- 2026-12-25: the solver and its 14 tests. A second way agrees on random parts, and fourteen planted faults each made a test fail.
- 2026-12-25: another agent reviewed the code. One medium finding and three low ones are corrected.
- 2026-12-25: closed at v0.710. The solver has 15 tests, and 17 planted faults each made a test fail.

## Outcome

- The reasons differ from section B4 of the sheet, which this row cannot change. The count of the free movements of each piece gives "not held". A small pivot, forces
  that do not balance and a large correction then give "not accurate". Row S8.2 writes a text for each reason: "tenue nulle part" is for "not held" only.
- Row S8.2 also writes the text of SOL-34, because no program calls the solver yet. The program stops before the pivots of a free cube, thus no test reads their ratio.
- SOL-39 asks which device ran the hash. No phone and no emulator ran it. The unit tests of the pipeline run it on three systems after the merge.
- When a thread fails, the caller gets the first exception. No input of the solver can cause this, thus no test stays. A test of one time gave 1000 of 1000.
- For row S8.3: the review found that one brick in the thickness is 2.8 % too stiff at a side contraction of 0.499, against three bricks.

## Method
Mechanical: the case files, a second way on random parts, exact movements under an even stress, one hash, and 17 planted faults.
Judgement:  the limit of 1e-6 on the correction, and the split of the reasons.
Weakest:    no outside program judged the solver. CalculiX does it in row S8.13. The second way uses the same curves and the same laws of the material.
Self-review: the diff was read again, and another agent read it with fresh eyes. Its medium finding was a lost exception when two threads fail. Its low findings
were a limit that judged the whole part and not each piece, sizes with no limit, and the missing record of the reasons. All are corrected.
