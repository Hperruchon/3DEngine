---
id: 0830
title: The expected answers of the printed board with one layer exist before their code
status: Done
phase: S9.0
opened: 2026-12-26
depends-on: [0829]
governed-by: []
writes:
  create:
    - tasks/TASK-0830-answers-of-the-printed-board.md
    - Design.Tests/Boards/Cases/**
  modify:
    - tasks/TASK-0830-answers-of-the-printed-board.md
    - Design.Tests/Boards/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/circuit-imprime.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-0830 — The expected answers of the printed board with one layer exist before their code

## Context

Row S9.0. The sheet `docs/design/sheets/circuit-imprime.md` gives the rules and the cases of the board. Another agent writes the code later, and it cannot change these files.

## Goal

The cases 1 to 14, 19, 21 to 26 and 33 have one file each, with the inputs, the answers, the formulas and the planted errors.

## Scope

- `Design.Tests/Boards/Cases/PCB-01.json` and the 21 other files.
- The false sentences of the sheet that the calculation finds.
- The row S5.14 enters `done.json`. It is merged since v0.802, and the list did not have it.
- No code and no test.

## Acceptance criteria

- [x] Each number comes from its own formula and agrees with the sheet, or a reading says why it does not.
- [x] Each planted error misses its answer.
- [x] A second agent calculates the answers again, with its own program.
- [x] A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-26: opened, with the 22 files of the first agent.
- 2026-12-26: the second agent agrees on 145 of 145 numbers, on 49 of 51 words and on 69 planted errors. Its twelve findings are corrected: the state of an input, a word that was missing, or a reading.

## Outcome

Status: Done · the commit that closes this task · v0.814

## Method

- Mechanical: a script calculated each answer, compared it with the sheet, and refused a planted error that agrees with its answer.
- Judgement: a missing connection has no word in the sheet, so the files only refuse "good". Between 15 and 16 V the larger gap counts.
- Weakest: the names of the faults of KiCad and the ring of a bare hole there. The first run of S9.15 shows them.

Self-review: another agent calculated first with its own program, then compared the files. The readings, the corrections of the sheet and the diff were read again.
