---
id: 1215
title: The expected answers of "ready to make" exist before their code
status: Done
phase: B7.0
opened: 2026-12-25
depends-on: [0644]
governed-by: []
writes:
  create:
    - tasks/TASK-1215-answers-of-ready-to-make.md
    - Design.Tests/Making/Cases/**
  modify:
    - tasks/TASK-1215-answers-of-ready-to-make.md
    - Design.Tests/Making/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/lane/packages-b.js
    - docs/design/order.md
    - docs/design/sheets/faits-a-confirmer.md
    - docs/design/sheets/nervures-fabrication.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1215 — The expected answers of "ready to make" exist before their code

## Context

Block B7 says if a part can be printed and mounted. The sheet `docs/design/sheets/nervures-fabrication.md`, section 7, gives its rules and its cases.
A second agent writes the code later, and it cannot change these files.

## Goal

Each case of the block has one file with its inputs, its answers, its formulas and its planted errors.

## Scope

- M7-1 to M7-30, DAT-112, DAT-116 and FIT-106, in `Design.Tests/Making/Cases/`.
- Two false sentences of the sheet about a groove of 2.44, and the present edition of ISO 1173.
- No code and no test.

## Acceptance criteria

- The 117 widths are read in the standard.
- Each number comes from its own formula and agrees with the sheet, or the note of the case says why it does not.
- Each planted error misses its answer.
- Two agents calculate the gaps, the layers and the catch apart, and read the values of a standard apart (rule 3 of "Fast"). One agent is sufficient for a simple known formula.
- A number that nothing confirms gives "not-verified", never "good".

## Progress

- 2026-12-25: opened, with the 33 cases of the first agent and the two corrections of the sheet.
- 2026-12-25: the second agent agrees on 274 of 274 numbers and on 59 of 60 words; the file keeps the word of the sheet. Four planted errors and one false "good" (M7-29) are corrected.
- 2026-12-25: a second look of the same agent agrees on the corrected M7-29. Its two last findings are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.699

## Method

Mechanical: a script calculated each answer, compared it with the sheet, and refused a planted error that agrees with its answer.
Judgement:  the pocket of IT11 keeps "refused"; the sheet has two sentences that do not agree.
Weakest:    the sizes of the bit come from the edition of 1975, and nobody read the edition of 2001.
Self-review: another agent calculated first and read the diff after. Its findings are corrected, and the ledger names them. The diff was read again. The files hold short facts only, and no text of a standard.
