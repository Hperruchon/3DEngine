---
id: 1732
title: The expected answers for named sizes, sketch tools, turn, sweep and join
status: Done
phase: B17.0
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1732-sketch-shape-answers.md
    - Design.Tests/Features/Cases/**
    - Design.Tests/Sketch/Cases/**
    - Design.Tests/Sizes/Cases/**
  modify:
    - docs/**
    - tasks/TASK-1732-sketch-shape-answers.md
  forbid:
    - Design.Contracts/**
---

# TASK-1732 — The expected answers for named sizes, sketch tools, turn, sweep and join
## Goal
Write the answers of the 84 cases of the sheet `plus-de-formes` before any code of the rows B17.
Out of scope: the code, and the tests that read the files.
## Acceptance criteria
- [x] TURN-1 to 27, SWEEP-1 to 14, LOFT-1 to 11, SKT-1 to 17 and SIZE-1 to 15 each have one file.
- [x] Each file has its inputs, its numbers with a tolerance, its words, its rows and the planted error of the sheet.
- [x] Each calculated number comes from two ways, apart from the code of the app.
- [x] Each difference from the sheet has the two numbers in the file, and says which one is right.
- [x] `docs/design/registry.md` has the areas Features, Sketch and Sizes and the five prefixes. They were there before this task.
## Method
- The form is the form of B9.0. The text and the planted error of a case are copied from the sheet.
- The first way is a closed formula. The second way is an integral, a sum over the facets or an own solver. Named sizes use exact fractions.
- The programs are Node.js programs outside the repository.
- One number of the sheet was wrong: TURN-24 is 4806.636760 and not 4806.636759. The sheet is corrected.
- One constant of the sheet is too small: 0.0012045 for the deviation of a round face. TURN-19 and TURN-23 give the proof.
  The rule in the sheet is not changed here. Row B17.9 must use a larger value, such as 0.0012258.
- The sheet gives no code for a curve that crosses a line (SKT-16) and for 7/2 in a count (SIZE-5). The files say it.
Self-review: a program compared each number that the sheet gives with the value of the file, at the digits of the sheet. No test reads the files yet. The refusals and the words come from the rules of the sheet, not from a second calculation.
## Outcome
Status: Done · the commit that closes this task · v0.871
