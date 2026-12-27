---
id: 0836
title: The expected answers of the ball joint and the turning slide exist before their code
status: Active
phase: S11.0
opened: 2026-12-27
depends-on: [0835]
governed-by: []
writes:
  create:
    - tasks/TASK-0836-answers-of-the-ball-and-the-turning-slide.md
    - Design.Tests/Joints/Cases/**
  modify:
    - tasks/TASK-0836-answers-of-the-ball-and-the-turning-slide.md
    - Design.Tests/Joints/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/design/sheets/step-couleur-liaisons.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-0836 — The expected answers of the ball joint and the turning slide exist before their code

## Context

Row S11.0. The sheet `docs/design/sheets/step-couleur-liaisons.md`, part 3, gives the rules and the cases. Another agent writes the code later, and it cannot change these files.

## Goal

The cases JNT-1 to JNT-27 have one file each, with the inputs, the answers, the formulas and the planted errors.

## Scope

- `Design.Tests/Joints/Cases/JNT-01.json` to `JNT-27.json`.
- The false sentences of the sheet that the calculation finds.
- No code and no test.

## Acceptance criteria

- [ ] Each number comes from its own formula or its own program and agrees with the sheet, or a reading says why it does not.
- [ ] Each planted error misses its answer.
- [ ] A second agent calculates the answers again, with its own program, first of all JNT-25 and JNT-26.
- [ ] A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-27: opened.

## Outcome

Status: Active

## Method

- Mechanical: to write.
- Judgement: to write.
- Weakest: to write.

Self-review: not done yet.
