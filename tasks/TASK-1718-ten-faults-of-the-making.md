---
id: 1718
title: Ten faults of the making by a fresh agent, and the margins of box 1
status: Active
phase: B7.11
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0613, 0614, 0615, 0824]
writes:
  create:
    - tasks/TASK-1718-ten-faults-of-the-making.md
    - Design.Tests/Scenarios/MakingFaultsTests.cs
  modify:
    - docs/**
    - tasks/TASK-1718-ten-faults-of-the-making.md
    - Design.Tests/Scenarios/MakingFaultsTests.cs
  forbid:
    - Design.Contracts/**
    - Design.Core/**
    - Client.App/**
---

# TASK-1718 — Ten faults of the making by a fresh agent, and the margins of box 1

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal
Prove that the check of the making says no false "good", and give milestone 8 the three smallest margins of box 1.

## Scope (out)
No correction of the engine. No printed part.

## Acceptance criteria
- [x] Ten faults or more with the right word, place and number. No "good" on a fault.
- [x] The good parts are "good".
- [x] The sheet gives the three smallest margins of box 1.

## Method
- The agent calculated each answer from sections 7.4 to 7.7 of the sheet, and committed it before the first run. It did not read the code of the check.

- First run, on the frozen commit f1cc07ed2: 10 of 13 faults, 2 of 3 good parts, no false "good".
- The four other cases were gaps with no material: the app said "not-verified", as the sheet asks. The inputs now have a material. The case "no material" was added after the run. No expected answer of the 19 changed. The reader writes 0 and not -0.
- Last run: 14 of 14 faults, 3 of 3 good parts. An overhang, a bridge and a small foot are information (section 7.7): the word stays "good".
- Not covered, but in the list of M7-11: layer 0.20 on box 1, new name, old file, pocket 6.74, mirrored part counted two times.

Self-review: the diff has one test file, one place in the sheet and this file. The temporary probe of the margins is deleted.

## Outcome
Status: Active
