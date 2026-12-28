---
id: 1761
title: Expected answers of the assembly, the screws and the clamp
status: Done
phase: B11.0
opened: 2026-12-28
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - Design.Tests/Assembly/Cases/**
  modify:
    - tasks/TASK-1761-expected-answers-of-assembly.md
    - docs/**
    - Design.Tests/Queries/ScrewHoldTests.cs
  forbid:
    - Design.Contracts/**
---

# TASK-1761 — Expected answers of the assembly, the screws and the clamp

## Goal

Write the answers C1 to C35, DAT-117, DAT-118 and the list of the false "bon" before the code of rows B11.1 to B11.22.

## Acceptance criteria

- [x] Each case has a file with its given values, its answers, its planted errors and the rows that use it.
- [x] Each number that a formula gives is calculated apart from the sheet. A difference is visible in the field `sheet` or in `readings`.
- [x] `false-good.json` gives the eleven lines of section 9 of the sheet, each with its case and its row.

## Method

The numbers come from scripts that do not use the code of the product. C5, C6, C17 and C21 have a line `readings`.
Self-review: I compared each case with its line in the sheet. C5 (angle), C6 (movements) and C21 (pressure and force) differed from the sheet, which is corrected; no word changes. No test reads the files now.
Another agent calculated C5, C6, C16, C17 and C21 again. Its six findings are corrected, and each planted error now has its right answer with the same name.

## Outcome

Status: Done · the commit that closes this task · v0.908
