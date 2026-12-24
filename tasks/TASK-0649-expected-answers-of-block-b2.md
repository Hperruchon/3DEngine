---
id: 0649
title: The expected answers of block B2 exist before its code
status: Active
phase: B2.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-0649-expected-answers-of-block-b2.md
    - Engine.Tests/Data/Cases/**
  modify:
    - tasks/TASK-0649-expected-answers-of-block-b2.md
    - Engine.Tests/Data/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0649 — The expected answers of block B2 exist before its code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The row B2.0 of `docs/design/order.md` asks for the answers before the code (section 2, step 8). The programmer of B2.1 and B2.4
cannot change them.

## Goal

The list of the units, five bad data sheets and the wall of 1.0 mm have answers that two agents calculated from the plan.

## Scope

In: the case files in `Engine.Tests/Data/Cases/`, and the units that the table of `docs/design/registry.md` 10.2 does not have.

Out: each program. The rows B2.1 and B2.4 write the tests that read these files.

## Acceptance criteria

- [x] Each key of `docs/design/registry.md` 3.3 and 12.1 that holds a number has a unit of the table.
- [x] Each bad sheet has its code. Each one except the text that is too large has its line and its key.
- [x] The thin wall has its size, its places and its word.
- [x] A second agent calculated each answer again and did not see these numbers.

## Outcome

See the ledger entry v0.637.

## Method

The first agent calculated from `docs/design/` and read no engine code for a number. A second agent got the inputs only, in a folder
with no answer. One answer differed: the unit mT. A third agent read the sheets again for the absent units and also added mT.
Where a sheet was not clear, the member `readings` or `keysRule` of the file says which reading was taken.

Weakest: the choice of the five faults, because the plan does not name them, and the unit of a value that is a text.

Self-review: a fresh agent read the diff against the sheets and calculated a sample again. It found no critical and no high fault. It found
3 medium and 6 low ones, and the task corrected each of them. The largest: no answer refused a unit of another dimension, for
example a density in MPa. The lines of `keyCases` came after that review. The second
agent then answered them from the inputs only, with the same answers. It gave a text value the unit 1, and the first agent had given it no
unit. The file takes the unit 1, which refuses more.

## Progress

- 2026-12-25: opened on the branch `b2-0-answers`. The first agent wrote its answers.
- 2026-12-25: the second and the third calculation agree on six absent units. The findings of the review are corrected. Done at v0.637.
