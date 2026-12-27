---
id: 1733
title: The expected answers COL-1 to COL-11 for the colour and the texture of a part
status: Done
phase: B18.0
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - Design.Tests/Look/Cases/**
  modify:
    - tasks/TASK-1733-expected-answers-of-colour.md
    - docs/**
  forbid:
    - Design.Contracts/**
---

# TASK-1733 — The expected answers COL-1 to COL-11

## Goal

Write the expected answers of the look of a part before the code of B18.1 to B18.5.

## Acceptance criteria

- [x] `Design.Tests/Look/Cases/` has one file for each of COL-1 to COL-11.
- [x] Each number of COL-5, COL-6, COL-7 and COL-9 is calculated in two ways, and each one agrees with the sheet.
- [x] Each difference from the text of the sheet is written in its case file.
- [x] The task writes no product code.

## Method

The agent used a new Node.js program that does not enter the repository.
OKLab is calculated with the matrices from linear sRGB, and again through XYZ.
One difference from the sheet: in COL-11 a hole cannot change the box of a box part. The case uses a Subtract that keeps the longest side.

Self-review: the case files agree with part 1 of the sheet. A second agent did not calculate the numbers again.

## Outcome

Status: Done · the commit that closes this task · v0.874
