---
id: 1611
title: The expected answers of parts, wires and box, calculated two times
status: Active
phase: S5.0
opened: 2026-12-25
depends-on: [0644]
governed-by: [0275, 0289, 0291]
writes:
  create:
    - tasks/TASK-1611-answers-of-parts-wires-and-box.md
    - Engine.Tests/Electric/Cases/**
  modify:
    - tasks/TASK-1611-answers-of-parts-wires-and-box.md
    - Engine.Tests/Electric/Cases/**
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/roadmap.md
    - docs/register.md
    - docs/fr/ou-on-en-est.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/design/lane/done.json
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-1611 — The expected answers of parts, wires and box, calculated two times

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row S5.0 of `docs/design/order.md`, and package 3 (EL-02) of `docs/design/sheets/electronique.md`. Another agent writes the code of the
electric calculation later, in rows S5.2 to S5.16. He must meet these answers, and he cannot change them.

## Goal

Two agents that did not see the numbers of each other give the same answer for each case.

## Scope (in)

- Cases 1 to 35 and 45 to 49 of `docs/design/sheets/electronique.md`.
- Cases DAT-114, DAT-115 and DAT-119 of `docs/design/sheets/faits-a-confirmer.md`.
- For each answer: the inputs, the number or the word, the tolerance, and how a person calculates it again by hand.
- For each planted error: the wrong answer that it gives.

## Scope (out)

- Cases 36 to 44 and 50. Row S6.0 writes them.
- The code and its tests. Rows S5.2 to S5.16 write them.

## Acceptance criteria

- [ ] Each case of the row has its file.
- [ ] A second agent calculated each number from the sheet, and the two sets agree inside the tolerance.
- [ ] Each place where the sheet is not clear is written in its case, with the reading that was taken.

## Progress

- 2026-12-25: opened on the branch `s5-0-answers`.
- 2026-12-25: the first calculation of the 43 cases.
