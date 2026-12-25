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
  modify:
    - tasks/TASK-0812-answers-of-the-strength-of-a-whole-part.md
    - Design.Tests/Mechanics/Cases/Solid/**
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

- [ ] Each case of the row has its file.
- [ ] A second agent calculated the numbers with its own program, and it did not see the first ones.
- [ ] Each file says if its number is a formula, a published value or a calculation that no independent judge proved yet.
- [ ] Each place where the sheet is not clear is in the notes of its case.

## Progress

- 2026-12-25: opened.

## Method
Self-review: not done yet.
