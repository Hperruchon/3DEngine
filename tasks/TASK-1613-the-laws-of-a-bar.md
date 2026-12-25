---
id: 1613
title: A bar has its laws, with a low side, a high side and a word
status: Done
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
- 2026-12-25: a shoulder has no number, after the second look of the review. The third look added the 41 sections and the 4 %.
- 2026-12-25: the task is done.

## Outcome
Status: Done · commits 05cb5991, 2b5fb136, 0252b976, 28951bb4 and the commit that closes this task · v0.657

## Method
Mechanical: the lists, the roadmap, the ledger, the square root of `LowHigh`.
Judgement:  the large bend above the load 0.4 is in the test only, because the sheet gives no number there and ADR-0292 refuses code that no program
uses. The low side of the bend comes from the largest slope, so it holds for a taper too. Each piece between two sections counts with its smaller and
its larger section. No law needs the square root: the request for this task asks for it, the judge of the large bend uses it, and S1.3 needs it for the sudden stop.
Weakest:    the slope of 1 for 6. The exact plane solution of a wedge proves the thickness. For the width the 4 % is an estimate, and S8.13 can
judge it. The factor 1.3 between the radius 0.5 h and h has values at its two ends only.
Self-review: a fresh agent reviewed the diff and calculated STR-13 and STR-18 again with its own program: its numbers agree. It looked three times, and it
found 1 critical, 5 high, 6 medium and 5 low findings. The largest ones could give a false "good": a result lost the weak state of an input, a large
corner radius kept the factor 1.3, a shoulder was outside the high side, also with three sections only, and a pull below 0 passed. All are corrected,
except two: a wide flange goes to S4.1 (sheet A7), because only a rectangle can make a section today, and the square root has no program yet. No agent
looked at the last correction: 41 sections for a bar that changes, 4 % in place of 2 %, and the section that only a rectangle makes.
