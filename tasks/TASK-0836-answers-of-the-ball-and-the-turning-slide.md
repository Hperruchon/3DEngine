---
id: 0836
title: The expected answers of the ball joint and the turning slide exist before their code
status: Done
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

- [x] Each number comes from its own formula or its own program and agrees with the sheet, or a reading says why it does not.
- [x] Each planted error misses its answer.
- [x] A second agent calculates the answers again, with its own program, first of all JNT-25 and JNT-26.
- [x] A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-27: opened.
- 2026-12-27: the two calculations agree on each number and each word of the sheet, except the gap on facets of JNT-11. Each agent found the missing tolerance of section 3.5 without the other.
- 2026-12-27: the sheet is corrected in sections 3.4, 3.5 and 3.8 and in the cases 7 and 11. The cases 10, 12, 13 and 26 hold the corrections.

## Outcome

Status: Done · the commit that closes this task · v0.866

## Method

- Mechanical: a script calculated each answer, compared it with the sheet, and refused a planted error that agrees with its answer.
- Judgement: the sizes that the sheet does not give, as the thin wall of JNT-16 and the travel of JNT-26, are chosen here. Each file says so.
- Weakest: the behaviour cases 8, 9, 10, 17, 22, 23 and 24. They are read against the sheet and the list of codes, with no program.

Self-review: another agent calculated first with its own program and with no answers, then compared the files: 90 of 90 numbers agree, and no word is a false "good". It found nine points: two planted errors of JNT-26 did not show, three tolerances and one place were wrong, and the rules of the shallow cup and of the ball beside a wall were not complete. They are corrected. The small range of JNT-26 was calculated by one agent only.
