---
id: 0658
title: The expected answers of the gaps
status: Active
phase: B1.0
opened: 2026-12-25
depends-on: [0644, 0801]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-0658-the-answers-of-the-gaps.md
    - Design.Tests/Fits/Cases/**
  modify:
    - tasks/TASK-0658-the-answers-of-the-gaps.md
    - Design.Tests/Fits/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Kernel/**
---

# TASK-0658 — The expected answers of the gaps

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row B1.0 of `docs/design/order.md`. Another agent writes the code of B1.1 to B1.5 later. It must meet these answers and it cannot
change them. The sources are `docs/design/annex.md`, sections 4 and 5, and `docs/design/sheets/faits-a-confirmer.md`, section 2.

## Goal

Each case that the row names has its answer and its calculation in `Design.Tests/Fits/Cases/`, and the table of ranges is read in
the standard.

## Scope (in)

The table of ranges with its cases FIT-101 to FIT-105 and FIT-107, the ten lids, hole and shaft, STL, tilted, lost face, the V hollow
and the triangular hole.

## Scope (out)

- The code, and the tests that read the cases.
- The other sentences of section 4 of the annex: a contact with no function, "Serrer", the hold of a screw. The row does not name them.
- FIT-106, the class widths: row B7.0.

## Acceptance criteria

- [ ] Each number has its formula beside it, and each case has a tolerance, a planted error and the row that reads it.
- [ ] Each cell of the table was read in the public copy of the standard, and a second agent read 20 cells again.
- [ ] A second agent calculated each number again from the given values only.
- [ ] The answers agree with the planted faults of P0.275.

## Method

Two calculations for each number, because no other program judges a gap (rule 3 of "Fast").

## Progress

- 2026-12-25: opened on the branch `b1-0-answers`. The table of the standard is read.
- 2026-12-25: the ten lids are written.
- 2026-12-25: hole and shaft, STL, tilted and lost face are written.
- 2026-12-25: the V hollow and the triangular hole are written.
- 2026-12-25: the lists, the ledger entry and the choices are written. The second calculation is next.
- 2026-12-25: the review found one high and eight medium findings. They are corrected, with five more lids.
