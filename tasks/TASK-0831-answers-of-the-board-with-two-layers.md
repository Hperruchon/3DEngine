---
id: 0831
title: The expected answers of the board with two layers and of the robot board exist before their code
status: Active
phase: S10.0
opened: 2026-12-26
depends-on: [0830]
governed-by: []
writes:
  create:
    - tasks/TASK-0831-answers-of-the-board-with-two-layers.md
    - Design.Tests/Boards/Cases/**
  modify:
    - tasks/TASK-0831-answers-of-the-board-with-two-layers.md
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

# TASK-0831 — The expected answers of the board with two layers and of the robot board exist before their code

## Context

Row S10.0. The sheet `docs/design/sheets/circuit-imprime.md` gives the rules and the cases. Another agent writes the code later, and it cannot change these files.

## Goal

The cases 15 to 18, 20 and 27 to 32 have one file each, with the inputs, the answers, the formulas and the planted errors.

## Scope

- `Design.Tests/Boards/Cases/PCB-15.json` and the ten other files.
- The false sentences of the sheet that the calculation finds.
- No code and no test.

## Acceptance criteria

- [ ] Each number comes from its own formula or its own program and agrees with the sheet, or a reading says why it does not.
- [ ] Each planted error misses its answer.
- [ ] A second agent calculates the answers again, with its own program.
- [ ] A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-26: opened, with the eleven files of the first agent.

## Outcome

Status: Active

## Method

- Mechanical: a script calculated each answer, compared it with the sheet, and refused a planted error that agrees with its answer.
- Judgement: the sizes of the part bodies for the cool side of the heat map are supposed.
- Weakest: the low side of the heat of the chip. No measure confirms it.

Self-review: pending.
