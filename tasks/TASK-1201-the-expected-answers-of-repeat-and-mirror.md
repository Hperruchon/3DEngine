---
id: 1201
title: The expected answers of repeat and mirror exist before their code
status: Done
phase: B6.0
opened: 2026-12-25
depends-on: [0640]
governed-by: [0173, 0289, 0290]
writes:
  create:
    - tasks/TASK-1201-the-expected-answers-of-repeat-and-mirror.md
    - Design.Tests/Repeat/Cases/repeat.json
  modify:
    - tasks/TASK-1201-the-expected-answers-of-repeat-and-mirror.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/nervures-fabrication.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - Design.Tests/Repeat/Cases/repeat.json
  forbid:
    - Design.Core/**
    - Design.Contracts/**
    - Design.Kernel/**
---

# TASK-1201 — The expected answers of repeat and mirror exist before their code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The function "Répéter" puts ribs on a flat face, and the ribs follow the size. The rows B6.1 to B6.8 write its code. A programmer who
also writes the expected numbers can put the same error in the two. So another agent writes them first
(`docs/design/order.md`, section 2, step 8). The sheet is `docs/design/sheets/nervures-fabrication.md`, sections 6.1 to 6.8.

## Goal

One file holds each case of milestone 6, with its given values, its answer and the faults that must make it fail.

## Scope (in)

- `Design.Tests/Repeat/Cases/repeat.json`: the cases M6-1 to M6-21, with the names REP-1 to REP-21.
- A case for each rule of section 6.5 or of the packages that has numbers and no case.
- Each number that a calculation gives, as an exact decimal or fraction where it has one.

## Scope (out)

- The code and the tests that read the file: B6.1 to B6.8.
- The cases of milestone 7: B7.0.

## Acceptance criteria

- [x] A second agent calculates each number again from the sheet, with a program of its own.
- [x] Each case names at least one planted fault.
- [x] No code of the engine was read to write a number.

## Outcome

See the ledger entry v0.640.

## Method

Mechanical: the numbers, by a program with exact fractions that follows section 6.5 of the sheet.
Judgement: the ten new cases, and the text of the volume check.
Weakest: REP-15 and a part of REP-20, which have no number. Their rows B6.8 and B6.6 make them.

Self-review: A second agent calculated each number again from the sheet, with its own program: 301 comparisons, no difference. It also ran 30 wrong
programs of the row and of the openings. The first file let 15 of them pass, and the merged file catches each one. Its findings on the texts
(1 critical, 11 high, 19 medium and 10 low) are corrected, and it accepted the change. It also proposed most words of the two changed checks.

## Progress

- 2026-12-25: opened on the branch `b6-0-repeat-answers`.
- 2026-12-25: a second agent calculated the 23 first cases again: 224 comparisons, no difference. It found rules that no case proved, so eight cases are
  new and ten are stronger. The volume check of the sheet refused a correct part, and its text is corrected.
- 2026-12-25: commit 9565bbb1 says that it holds the corrections of the sheet. It does not: the next commit holds them.
- 2026-12-25: the second look of the same agent: 301 comparisons, no difference, and 30 wrong programs of 30 are caught. It gave 13 more
  findings on the texts, and each one is corrected. The numbers leave the sheet, because the file holds them.
- 2026-12-25: the third look accepted the change, with one low finding on a name. It is corrected.
- 2026-12-25: main taken at v0.639, with no conflict.
