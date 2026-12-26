---
id: 0686
title: The lock on turning, and the open lid
status: Done
phase: B7.5
opened: 2026-12-26
depends-on: [0685]
governed-by: [0299, 0303, 0311, 0613, 0824]
writes:
  create:
    - Design.Core/Queries/FlatSides.cs
    - Design.Tests/Fits/LockTurnTests.cs
    - docs/adr/0311-a-lock-on-turning-is-judged-side-by-side-and-an-open-joint-has-no-word.md
    - tasks/TASK-0686-lock-on-turning.md
  modify:
    - Client.App.Tests/FitCardTests.cs
    - Client.App/FitCard.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Design.Core/Export/MakingSheetExport.cs
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Tests/Fits/RoundFitsTests.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/test-floor.txt
  delete:

  forbid:
    - testdata/**
---

# TASK-0686: The lock on turning, and the open lid

## Motivation

« Bloquer la rotation » had no word (row B7.5), and an open lid made the title say « Refusé » (R-0502).

## Scope (in)

- The word of `lock-turn` in `CheckFits` and `CheckMaking`, for flat sides. A gap of an open joint is not verified.

## Scope (out)

- A field for the two numbers in the window, and the free turn in degrees.

## Acceptance criteria

- The case M7-22 has its answers. An open lid has no refusal, and a fault of the closed lid stays refused.

## Outcome

Status: Done · the commit that closes this task · v0.785

## Method

- A second judge turns the shaft in small steps and compares its answer. One planted fault made a test fail.
- A second fault showed that a new rule in `MadeGap.cs` repeated `FitRange.VerdictOf`. The rule was removed.
- The review of another agent found two false "good", one hidden overlap and one wrong text. Each one is corrected.
- Its second look found no new false "good". One older one stays, through a third body: R-0503.

Self-review: the author read the diff.
