---
id: 1710
title: Boxes stop 1, the third set of the two boxes
status: Active
phase: B5.9
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0618, 0824]
writes:
  create:
    - tasks/TASK-1710-boxes-stop-1-third-set.md
    - Design.Tests/Objects/Cases/box-1-set-3.json
    - Design.Tests/Objects/Cases/hinge-box-set-3.json
  modify:
    - docs/**
    - tasks/TASK-1710-boxes-stop-1-third-set.md
    - Design.Tests/Scenarios/**
    - eng/scenario-run/**
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1710 — Boxes stop 1, the third set of the two boxes

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row B5.9, R-0201. TASK-1705 corrected the checks on the numbers of set 2. A third set judges the corrected checks with numbers that never showed a fault.

## Scope (out)

- A correction of the product code. The real phone. The question of the owner about a drawn catch.

## Acceptance criteria

- [x] Each box has one good version and six faults with other numbers. At least two faults of each box have a new kind or a new place.
- [x] The answers were written and committed before the first run, and before a look at the calculation code.
- [ ] The set ran on the code of v0.854, and its result is written as it is.
- [ ] The page of the stop and R-0201 agree with the result.

## Method

- A separate script calculates the volumes, the forces and the angles. It gives the known answers of sets 1 and 2 again.
- A refused answer gives its parts in the field `parts`.

Self-review: this commit has no product code and no result. The set did not run.

## Outcome

Status: Active
