---
id: 0687
title: The page « Fabriquer »
status: Done
phase: B7.7
opened: 2026-12-26
depends-on: [0686]
governed-by: [0309, 0606, 0613, 0800, 0802]
writes:
  create:
    - Client.App.Tests/MakingPageTests.cs
    - Client.App/MakingChecks.cs
    - Client.App/Window/MakingPage.cs
    - Design.Core/Queries/FlatSides.cs
    - Design.Tests/Fits/LockTurnTests.cs
    - docs/adr/0311-a-lock-on-turning-is-judged-side-by-side-and-an-open-joint-has-no-word.md
    - tasks/TASK-0686-lock-on-turning.md
    - tasks/TASK-0687-making-page.md
  modify:
    - Client.App.Tests/FitCardTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/DeviceSettings.cs
    - Client.App/FitCard.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Window/AnswerCard.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Export/MakingFiles.cs
    - Design.Core/Export/MakingSheetExport.cs
    - Design.Core/Queries/CheckFitsQuery.cs
    - Design.Core/Queries/CheckFitsQueryHandler.cs
    - Design.Core/Queries/CheckMakingQueryHandler.cs
    - Design.Tests/Fits/RoundFitsTests.cs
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

# TASK-0687: The page « Fabriquer »

## Motivation

The answers of `CheckMaking` and the files of B7.6 had no place in the window (row B7.7, sheet 7.11).

## Scope (in)

- The parts with their word, making and material, the card with the reasons, and the files.

## Scope (out)

- The face on the plate, the filling, and a swipe on the phone.

## Acceptance criteria

- With the mouse and by touch: each state of a part has its word, a choice is one step of Undo, and the files follow the design.

## Outcome

Status: Done · the commit that closes this task · v0.791

## Method

- The page calculates nothing: it shows what the queries say. Pictures in both sizes were looked at.
- The pictures showed that the scroll bar covered a long answer. The card now leaves room for it.

Self-review: the author read the diff.
