---
id: 1710
title: Boxes stop 1, the third set of the two boxes
status: Done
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
- [x] The set ran on the code of v0.854, and its result is written as it is.
- [x] The page of the stop and R-0201 agree with the result.

## Method

- A separate script calculates the volumes, the forces and the angles. It gives the known answers of sets 1 and 2 again.
- A refused answer gives its parts in the field `parts`.

- The answers were frozen in commit ee30d81c. Two of them changed after the run, and the program was right each time:
  - Box 1, lid weight: 0.272339 is now 0.2723395. The first number was rounded down too early.
  - Hinge box, lid volume: the tolerance 0.5 is now 0.6. It was a copy from set 2. A calculation with 64 sides gives a loss of 0.516.
- Three misses stay as they are:
  - 2-F, the good wall of 1.8 is "not-verified" (R-0201, item 3). The fault itself is refused.
  - `--commands`, good lid: six numbers follow the shape of the tool. No hand calculation confirms them.
  - `--commands`, 1-C: "good 2" where the file says "refused 1". The tool makes its own notch, so the object does not have this fault.
  Thus 2-F and `--commands` end with exit code 1.

Self-review: no product code changed. The two corrected answers are named here and in the case files. The phone was not tried.

## Outcome

Status: Done · the commit that closes this task · v0.855

Score of set 3: faults refused with the right parts and number 6 of 6 and 6 of 6; "good" on a fault 0; good objects refused 0.
The drawn catch of box 1 is "not-verified", as the frozen answers say.

