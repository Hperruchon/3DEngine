---
id: 1764
title: Expected answers of the repair, the text and the bends
status: Done
phase: B10.0
opened: 2026-12-28
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - Design.Tests/FreeForm/Cases/**
  modify:
    - tasks/TASK-1764-expected-answers-of-repair-text-and-bends.md
    - docs/**
  forbid:
    - Design.Contracts/**
---

# TASK-1764 — Expected answers of the repair, the text and the bends

## Goal

Write the answers C20 to C27, C34 and C36 of the sheet `forme-libre` before the code of rows B10.1 to B10.5.

## Acceptance criteria

- [x] Each case has a file with its given values, its answers, its planted errors and the rows that use it.
- [x] Each number is calculated from the sheet with a script that does not use the code of the product.
- [x] Each planted error has one right answer with the same name and a different value.

## Method

The volumes of C20, C21, C22, C26 and C34 are also sums over triangles. C25 and C36 are rules.
Self-review: I compared each case with its line in the sheet. All its numbers agree. Two lines of the sheet were not complete: C20 needs a corner at the origin, and the twist of C26 is 10,000 only for the true form. No test reads the files now.
A second agent calculated the eight files with numbers again, and all numbers agree. Its remarks on C20, C24, C25 and C26 are corrected.

## Outcome

Status: Done · the commit that closes this task · v0.911
