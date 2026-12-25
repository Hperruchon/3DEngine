---
id: 1220
title: The expected answers of "pull the shape" exist before their code
status: Done
phase: B9.0
opened: 2026-12-25
depends-on: [0644]
governed-by: []
writes:
  create:
    - tasks/TASK-1220-answers-of-pull-the-shape.md
    - Design.Tests/FreeForm/Cases/**
  modify:
    - tasks/TASK-1220-answers-of-pull-the-shape.md
    - Design.Tests/FreeForm/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/objects.md
    - docs/design/sheets/forme-libre.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1220 — The expected answers of "pull the shape" exist before their code

## Context

Block B9 lets a person pull the skin of a body while its exact zones stay. The sheet `docs/design/sheets/forme-libre.md` gives its rules and its cases.
Another agent writes the code later, and it cannot change these files.

## Goal

Each case of the row has one file with its inputs, its answers, its formulas and its planted errors.

## Scope

- C1 to C19, C28 to C33, C35 and C37 to C40, in `Design.Tests/FreeForm/Cases/`. The other cases belong to B10.0.
- The false numbers of the sheet and of `docs/design/objects.md` that this row finds.
- No code and no test.

## Acceptance criteria

- Each number is calculated again from the rules and agrees with the sheet, or the note of the case says why it does not.
- Each planted error misses its answer.
- Two agents calculate C8 to C14, C16 to C18, C30 and C33 apart: they have a gap, a wall or an exact zone (rule 3 of "Fast"). One agent is sufficient for the others.
- A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-25: opened, with the 30 cases of the first agent and the corrections of C12 and C17 in the sheet.
- 2026-12-25: the second agent agrees on 59 numbers and 19 words. Its findings are corrected: the recess of C18 (high), the level of the radius of C35, and missing inputs.

## Outcome

Status: Done · the commit that closes this task · v0.711

## Method

Mechanical: a script wrote each file, compared each answer with the sheet, compared each number with the output of the program, and refused a planted error that agrees with its answer.
Judgement:  the part is the mesh, so an answer of the mesh wins over a number of the ideal surface.
Weakest:    the levels, the areas and the volumes come from one new program and from the older programs of the sheet; no code of the app reads them yet.
Self-review: the diff was read again. A typed number of C3 with no calculation was found and replaced by its calculated value. Another agent calculated 12 cases apart and read the diff; its findings are corrected.
