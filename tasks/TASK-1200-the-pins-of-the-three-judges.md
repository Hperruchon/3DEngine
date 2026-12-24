---
id: 1200
title: The three programs that check our numbers have a pin, a checked download and a check of what is on the PC
status: Done
phase: P0.282
opened: 2026-12-24
depends-on: [0640, 0644]
governed-by: [0173, 0275, 0289, 0290, 0291, 0600]
writes:
  create:
    - tasks/TASK-1200-the-pins-of-the-three-judges.md
    - docs/adr/0600-the-pins-of-the-three-judges.md
    - eng/judges/judges.json
    - eng/judges/get.js
    - eng/judges/check.js
    - eng/judges/cases/get-and-check.js
    - Engine.Tests/Pipeline/JudgeToolTests.cs
  modify:
    - tasks/TASK-1200-the-pins-of-the-three-judges.md
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0207-the-geometry-of-a-motion-in-the-engine-and-its-physics-outside.md
    - docs/adr/0600-the-pins-of-the-three-judges.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/sheets/faits-a-confirmer.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - docs/templates.md
    - eng/judges/cases/get-and-check.js
    - eng/judges/check.js
    - eng/judges/get.js
    - eng/judges/judges.json
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - Engine.Tests/Pipeline/JudgeToolTests.cs
  forbid:
    - Engine.Core/**
    - Engine.Contracts/**
    - Engine.Kernel/**
---

# TASK-1200 — The three programs that check our numbers have a pin, a checked download and a check of what is on the PC

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

We write our own calculation of motion, strength and electric boards. Three free programs check our numbers, only in our tests
(ADR-0207 item 8, ADR-0288 item 4). The owner permitted their download on 2026-12-24 (`docs/design/order.md`, section 3). The rows
S2.7, S8.13 and S9.15 need them. The sheet is `docs/design/sheets/faits-a-confirmer.md`, section 1.

## Goal

A program downloads each judge from the address of its maker, and refuses a file that is not the pinned one.

## Scope (in)

- The pins of MuJoCo 4.2.0, CalculiX 2.24 and KiCad 10.0.9.
- `get.js`, which downloads, checks and unpacks one judge, and `check.js`, which says what is on the PC.
- The cases JUD-1 to JUD-5 with small test files.
- MuJoCo and CalculiX on the PC, in `C:\Outils-de-test\`. The checked file of KiCad.

## Scope (out)

- The installation of KiCad: S9.15 does it.
- Each comparison of a number with a judge: S2.7, S8.13 and S9.15.
- A file of a judge in the repository.

## Acceptance criteria

- [x] JUD-1 to JUD-5 pass, and each planted fault makes one of them fail.
- [x] MuJoCo and CalculiX print their pinned version.
- [x] The file of KiCad has its pinned size, its pinned checksum and the signature of its maker.

## Outcome

See the ledger entry v0.632.

## Method

Mechanical: the pins, copied from the sheet and compared with the servers of the makers.
Judgement: the solver of CalculiX, and the SHA-256 of each unpacked program, which the sheet did not ask for.
Weakest: the first file of CalculiX, because its author gives no checksum. JUD-9 in S8.13 shows a program that calculates wrongly.

Self-review: another agent reviewed the first commit and planted 42 faults, of which 17 made no case fail. It gave 4 medium and 9 low
findings, and each one is corrected. Then 50 planted faults of 50 made a case fail. The same agent read the corrections. It accepted
ADR-0600 and the changed item 8 of ADR-0207 on the three conditions of ADR-0289 item 7.

## Progress

- 2026-12-24: opened on the branch `p0282-judges`.
- 2026-12-24: the pins, `get.js`, `check.js` and the 14 cases. MuJoCo and CalculiX are on the PC and print their pinned version. The file of
  KiCad has its checksum and the signature of its maker.
- 2026-12-24: a review by another agent gave 13 findings, and each one is corrected. 47 planted faults of 47 make a case fail.
- 2026-12-25: the second look of the same agent gave two more cases. 50 planted faults of 50 make a case fail.
- 2026-12-25: main taken at v0.631. The conflict was in `eng/test-floor.txt`: the counts of the two changes are added.
- 2026-12-25: done at v0.632.
