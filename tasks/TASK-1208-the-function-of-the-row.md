---
id: 1208
title: One function gives the places of a row of repeated shapes and the pieces of each copy
status: Done
phase: B6.1
opened: 2026-12-25
depends-on: [1201]
governed-by: [0057, 0275, 0289, 0290, 0291, 0292]
writes:
  create:
    - tasks/TASK-1208-the-function-of-the-row.md
    - Design.Kernel/RepeatLayout.cs
    - Design.Tests/Repeat/RepeatLayoutTests.cs
  modify:
    - tasks/TASK-1208-the-function-of-the-row.md
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Tests/Repeat/Cases/**
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1208 — One function gives the places of a row of repeated shapes and the pieces of each copy

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B6.1 of `docs/design/order.md`. The function "Répéter" puts ribs on a flat face, and the ribs follow the size. The step that makes them (B6.2)
needs their places. The rules are in `docs/design/sheets/nervures-fabrication.md`, section 6.5.

## Goal

One pure function gives the exact places of the copies on a face, and the pieces of each copy between the openings.

## Scope (in)

- `Design.Kernel/RepeatLayout.cs`: the three modes of the row, the refusals with their numbers, and the pieces.
- The cases REP-1, 2, 4, 5, 7, 8 and 22, and the pieces of REP-6, 24, 25, 26 and 27.

## Scope (out)

- The command, the frame of the face, the solid, the volumes, the codes and the messages: B6.2.
- `skip` and the grid: B6.5. The closed row: B6.7.

## Acceptance criteria

- [x] Each case gives its answer, with exact numbers and with each number as a double.
- [x] Each planted error of these cases makes a test fail.
- [x] Another agent reviews the diff and calculates two cases again.

## Outcome

The step of B6.2 can ask for the places of a row and for the pieces of each copy. v0.677.

## Method

Mechanical: the three modes, from section 6.5 of the sheet. No case changed.
Judgement: what is an opening (each place in the convex hull of the outline that is not on the face), and a margin that stays free when an opening ends
in it. The two are in `docs/fr/choix-faits-sans-toi.md`. No ADR: ADR-0057 governs the kernel, and B6.2 writes the decision of the repeat.
Weakest: a face with a side that is a little out of upright, with a margin of 0. The end copy becomes short or is left out, and it is not "cut".

Self-review: another agent read the diff, calculated REP-24 and REP-27 again, and compared 8000 random faces with its own program. It found 2 medium and 7
low findings, with no critical or high one. The medium ones: five faults of the openings and of the wish passed the tests. Eight findings are
corrected. One is not: a loop whose points all have one X gives a less clear exception, and no face has such a loop. No second look, because no finding
was critical or high.

## Progress

- 2026-12-25: opened on the branch `b6-1-row`, from main at v0.673. The function and its tests.
- 2026-12-25: the findings of the review are corrected, and 41 planted faults of 41 are caught. The ledger and the pages of the owner. Done at v0.677.
