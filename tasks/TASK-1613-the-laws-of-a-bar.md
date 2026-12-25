---
id: 1613
title: A bar has its laws, with a low side, a high side and a word
status: Active
phase: S1.2
opened: 2026-12-25
depends-on: [0655, 1610, 1612]
governed-by: [0275, 0289, 0290, 0291, 0292, 0295, 0801]
writes:
  create:
    - tasks/TASK-1613-the-laws-of-a-bar.md
    - Design.Mechanics/Bars/Bar.cs
    - Design.Tests/Mechanics/BarTests.cs
  modify:
    - Design.Values/LowHigh.cs
    - Design.Tests/Values/LowHighTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/design/lane/done.json
    - docs/design/sheets/resistance.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
    - Design.Tests/Mechanics/Cases/**
---

# TASK-1613 — A bar has its laws, with a low side, a high side and a word

## Context

The row S1.2 of `docs/design/order.md`. The rows S1.3, S4.1 and S8.1 wait for it.

## Goal

`Design.Mechanics` gives the bend, the shear, the stress and the pull of a straight bar, and the cases STR-13 and STR-17 to STR-20 pass.

## Scope (in)

- The laws of `docs/design/sheets/resistance.md`, A5 to A7, that the five cases use, with their range.
- The word of an effect that must stay below a limit.
- The square root of `LowHigh`, with its rounding to the safe side.

## Scope (out)

- The force x 0.9 and the factor 1 / (1 - nu^2) of a clip, the margin of 1.2 and the sine: row S1.3.
- The sections of a solid, and the note "large marge" for a length of 3 to 5 times the thickness: row S4.1.

## Acceptance criteria

- [x] Each answer of the five case files holds with its tolerance, and each planted error of the files fails.
- [x] The true bend is between the two sides for 20 loads from 0.02 to 0.4.
- [x] An unknown input and a bar outside the range never give "good".
- [x] One fixed hash holds the bits of the results.

## Progress

- 2026-12-25: the laws, the square root and their tests exist.
- 2026-12-25: the findings of the review are corrected. The sheet A5 and A6 gives the range of the corner factor and the shear area.
- 2026-12-25: a shoulder has no number, after the second look of the review.
