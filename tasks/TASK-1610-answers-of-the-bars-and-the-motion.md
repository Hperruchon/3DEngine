---
id: 1610
title: The expected answers of the bars, the catch and the own motion
status: Active
phase: S1.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0289, 0291]
writes:
  create:
    - tasks/TASK-1610-answers-of-the-bars-and-the-motion.md
    - Design.Tests/Mechanics/Cases/**
  modify:
    - tasks/TASK-1610-answers-of-the-bars-and-the-motion.md
    - Design.Tests/Mechanics/Cases/**
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
    - docs/design/objects.md
    - docs/design/sheets/resistance.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

# TASK-1610 — The expected answers of the bars, the catch and the own motion

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S1.0 of `docs/design/order.md`. Another agent writes the code of our own calculation later, in the rows S1.2 to S4.4, B5.4 and
B5.10. He must meet these answers, and he cannot change them.

## Goal

Each number and each word that these rows must meet is in `Design.Tests/Mechanics/Cases/`, with its formula or its rule. The owner decided
on 2026-12-25 that a case that a known formula or MuJoCo can check needs one calculation only.

## Scope (in)

- Cases 1 to 50 and 15b of `docs/design/sheets/pieces-reliees.md` (`MOT-`).
- Cases 1 to 22 of `docs/design/sheets/resistance.md` (`STR-`), and the tables of the side arms in `docs/design/objects.md`, section 3
  (`STR-ARM-SIZES`, `STR-ARM-ERRORS`, `STR-ARM-LIMITS`).
- Cases A1, A9 and A13 of `docs/design/sheets/autres-fabrications-et-air.md` (`AIR-`).
- Cases DAT-101 to DAT-105 and DAT-111 of `docs/design/sheets/faits-a-confirmer.md`.
- The rule A5 and cases 15 and 20 of `docs/design/sheets/resistance.md`, and section 3.8 of `docs/design/objects.md`: the factor of the stretch
  for a round of radius h, and the low side of the clip.
- For each case: the inputs, the answer, its tolerance, how a person calculates it again, and at least one planted error.

## Scope (out)

- The code and the tests that read these files. The rows above write them.
- Cases 23 to 41 of `resistance` (row S8.0), the part of level 5 of case 22 (row S8.12), and the good files of the boxes (row B5.0).

## Acceptance criteria

- [ ] Each case of the row has its file, and each file names the rows that use it.
- [ ] No code of the app was read.
- [ ] A second agent calculated the side arms of box 1 with its own program.
- [ ] Each planted error is outside the tolerance, or gives another word, in its own file.
- [ ] Each place where the sheet is not clear is written in its case, with the reading that was taken.

## Progress

- 2026-12-25: opened.
