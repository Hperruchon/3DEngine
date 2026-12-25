---
id: 1602
title: The expected answers of the sensors, of a wire through a joint and of the power of a motion
status: Done
phase: S6.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-1602-answers-of-the-moving-wires-and-the-power-of-a-motion.md
    - Design.Tests/Electric/Cases/**
  modify:
    - tasks/TASK-1602-answers-of-the-moving-wires-and-the-power-of-a-motion.md
    - Design.Tests/Electric/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/design/lane/done.json
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1602 — The expected answers of the sensors, of a wire through a joint and of the power of a motion

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S6.0 of `docs/design/order.md`: cases 36 to 44 and 50 of `docs/design/sheets/electronique.md`. The rows S6.2, S6.3 and S6.5 write
the code later. They must meet these answers, and they cannot change them.

## Goal

Each case has one file, with its inputs, its answers, their tolerance, how a person calculates each one, and the wrong answers of the
planted errors.

## Scope

In: the ten files `ELE-36.json` to `ELE-44.json` and `ELE-50.json`, in the form of the files of S5.0.

Out: cases 1 to 35 and 45 to 49 (row S5.0), and the code.

## Acceptance criteria

- [x] Each case of the row has its file.
- [x] Cases 42 and 43 also have the line of the 6 V row.
- [x] A second agent calculated the numbers with a separate program, and the two sets agree inside the tolerance.
- [x] Each place where the sheet is not clear is in the notes of its case.

## Outcome

See the ledger entry v0.644.

## Method

Mechanical: the numbers, which a program writes into the files.
Judgement: the line of the 6 V row below 6 V, and the words with the spread of 4.2.
Weakest: the limit 2 of case 40 comes from a search, which is no proof.

Self-review: another agent calculated the numbers again with its own program and read each word. It found 1 high, 1 medium and 3 low
findings in the files. Each one is corrected.

## Progress

- 2026-12-25: done at v0.644.
- 2026-12-25: the review by another agent is applied: the spread of 4.2 decides the words of case 42, and the inputs are complete.
- 2026-12-25: opened, with the ten files. Two programs agree on each number.
