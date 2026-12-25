---
id: 0812
title: The expected answers of the strength of a whole part exist before their code
status: Active
phase: S8.0
opened: 2026-12-25
depends-on: [0808]
governed-by: [0244, 0275, 0289, 0290, 0291, 0294]
writes:
  create:
    - tasks/TASK-0812-answers-of-the-strength-of-a-whole-part.md
    - Design.Tests/Mechanics/Cases/Solid/**
    - Design.Tests/Mechanics/SolidCaseTests.cs
    - Design.Tests/Mechanics/ExpectedCaseFiles.cs
  modify:
    - tasks/TASK-0812-answers-of-the-strength-of-a-whole-part.md
    - Design.Tests/Mechanics/Cases/Solid/**
    - Design.Tests/Mechanics/SolidCaseTests.cs
    - Design.Tests/Mechanics/ExpectedCaseFiles.cs
    - Design.Tests/Mechanics/GroundCaseTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Design.Mechanics/**
---

# TASK-0812 — The expected answers of the strength of a whole part exist before their code

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S8.0 of `docs/design/order.md`: the cases 23 to 39 and 41 of `docs/design/sheets/resistance.md`, and the clamp of `docs/design/objects.md`, sections 8.1
to 8.3, with its fault 5-E. The rows S8.1 to S8.14 write the code later. They must meet these answers, and they cannot change them.

## Goal

Each case has one file, with its complete inputs, its answers, their tolerance, how a person calculates each one, and the wrong answers of the planted errors.

## Scope

In: the files of `Design.Tests/Mechanics/Cases/Solid/`, and one test of their form.

Out: case 40, a real measure that the owner can make. All code of the solver.

## Acceptance criteria

- [x] Each case of the row has its file.
- [x] A second agent calculated the numbers with its own program, and it did not see the first ones.
- [x] Each file says if its number is a formula, a published value or a calculation that no independent judge proved yet.
- [x] Each place where the sheet is not clear is in the notes of its case.

## Progress

- 2026-12-25: opened.
- 2026-12-25: 20 files. A second agent calculated 68 numbers with its own program, and it did not see the first ones. The 68 agree inside their tolerances.
- 2026-12-25: a third agent calculated two numbers again, because they differ from the sheet. It agrees with the second one on the two. The first agent had 0.2184 for case 36, from the grids of the sheet, and it had the same fault:
  - Case 36: the movement with no grid error is 0.2194 mm, and not 0.2182 mm. The grids of the sheet do not cut each brick of the thin walls in two.
    The error bar of B6 on these grids ends at 0.2187 mm. It does not contain the answer. Row S8.3 must compare grids where each brick is cut in two.
  - Case 27, free lid: the ratio is 1.042, and not 1.146. No word changes, because the law takes 1.7.
- 2026-12-25: not calculated two times: the turned bar in a grid (case 29), the fault of 0.13 (case 25) and the 64 sides (case 30). Their files say so.
- 2026-12-25: the files share their rules with the files of the ground, in `ExpectedCaseFiles.cs`. Eighteen planted faults each make the test fail: a file
  missing, one too many, bad JSON, another name, no row, one answer two times, no kind, an unknown kind, no unit, no tolerance, a negative tolerance, no
  method, no line about the check, no note, a planted error inside the tolerance, one that names no answer, one with another unit, and a value that is no number. One fault in a file of
  the ground makes its test fail.
- 2026-12-25: the review found two medium and eight low findings. All are corrected. Case 36 has three more grids, where each brick is cut in two, and a second agent
  calculated their three numbers again: 71 numbers of 71 agree.
- 2026-12-25: closed at v0.703.

## Method
Mechanical: a script compared the two sets of numbers. A test reads each file, and each planted error must miss its answer.
Judgement:  the inputs that the sheet does not give (supports, lengths, places to read) are choices of the files, and each file says so.
Weakest:    no outside program judged the numbers yet. The turned bar of case 29 has one calculation only, the one of the sheet.
Self-review: the diff was read again, and another agent read it with fresh eyes. Its two medium findings were an error bar that nobody could build from the
file (case 36), and tolerances tighter than the sheet (case 35).
