---
id: 1614
title: A lid catch and a clip have their laws, and we have our own sine
status: Active
phase: S1.3
opened: 2026-12-25
depends-on: [1610, 1613]
governed-by: [0275, 0289, 0290, 0291, 0292, 0295, 0801]
writes:
  create:
    - tasks/TASK-1614-the-law-of-a-catch.md
    - Design.Values/SineCosine.cs
    - Design.Mechanics/Bars/Catch.cs
    - Design.Tests/Values/SineCosineTests.cs
    - Design.Tests/Mechanics/CatchTests.cs
  modify:
    - Design.Mechanics/Bars/Bar.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/objects.md
    - docs/design/sheets/resistance.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/register.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1614 — A lid catch and a clip have their laws, and we have our own sine

## Context

The row S1.3 of `docs/design/order.md`. The rows S2.1, B5.5, B5.6, B11.16 and B19.4 wait for it.

## Goal

`Design.Mechanics` says if a catch holds its lid, if a hand opens it and if its arms stay whole, and the cases of the row pass.

## Scope (in)

- Our own sine and cosine, in their own commit, so they can merge without the catch.
- The laws of `docs/design/objects.md` 3.3 and `docs/design/sheets/resistance.md` A4 and A5: the side arms, the clip, the tilt, the sure mass and the
  sudden stop, with their range.
- The cases STR-01 to STR-12, STR-14 to STR-16 and the three files STR-ARM.

## Scope (out)

- The sentences of the card, and the value that decides: row B5.6. The test finds this value for STR-03 with the numbers of the law.
- The query, the saved question and the shape of the catch: rows B5.5, B5.6 and B5.10.

## Acceptance criteria

- [x] The error of the sine and of the cosine is below 1e-12, and one fixed hash holds their bits.
- [x] Each answer of the case files holds with its tolerance, and each planted error of the files fails.
- [x] An unknown input and a shape outside the range never give "good".
- [x] One fixed hash holds the bits of the catch.

## Progress

- 2026-12-25: the sine and the cosine exist.
- 2026-12-25: the laws of the catch exist, and the 18 case files pass.
- 2026-12-25: the exact bar with its pull judges the two sides, and the sheet gives the range of the clip law.
- 2026-12-25: the findings of the review are corrected: the play and the form of a clip, the closing, the made radius, a face near its lock.
- 2026-12-25: the second look found that the play made the stretch of a clip smaller. This is corrected, and R-0701 names what B5.5 to B5.10 must do.
