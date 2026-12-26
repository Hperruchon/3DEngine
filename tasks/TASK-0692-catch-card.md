---
id: 0692
title: The card of the catch and the slider that tilts the box
status: Done
phase: B5.7
opened: 2026-12-26
depends-on: [0691]
governed-by: [0814]
writes:
  create:
    - Client.App.Tests/CatchToolTests.cs
    - Client.App/CatchCard.cs
    - Client.App/CatchChecks.cs
    - Client.App/Window/CatchTool.cs
    - Client.App/WindowDispatch.Catch.cs
    - tasks/TASK-0692-catch-card.md
  modify:
    - Client.App.Tests/LidTextsTests.cs
    - Client.App.Tests/MakingDialogsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/LidArm.cs
    - Client.App/LidPlan.cs
    - Client.App/MakingDialogs.cs
    - Client.App/SceneRenderer.cs
    - Client.App/SessionBodies.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Ui/Theme.cs
    - Client.App/Window/BendingTool.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - testdata/**
---

# TASK-0692: The card of the catch and the slider that tilts the box

## Motivation

The engine says if a catch holds its lid (row S4.6), and the window did not show it (row B5.7, sheet `resistance.md`, A9).

## Scope (in)

- « Le cran tient-il ? » in the card of a closed lid that slides, and the answer card with each state of A9.
- The slider « Pencher la boîte », with the lid that stays, trembles or slides out in the drawing.
- « Choisir » for a missing material, « Ajouter un cran », and the two choices of the filling.
- The line « Préparation des fichiers… » goes away when a person cancels the dialog of the files.

## Scope (out)

- The enlarged view of an arm. The state « Périmé »: the app calculates again at once and shows « Calcul… ».

## Acceptance criteria

- Each state has its sentence, its button and its picture, also at 360 x 640.
- The slider changes the drawing only. Without a number the slider does not show.
- A calculation that stops, or that is not complete, is never good.

## Outcome

Status: Done · the commit that closes this task · v0.812

## Method

- The numbers of the tests are those of the cases of S4.6. The agent looked at the pictures of both sizes.
- No planted fault: the word comes from the engine.

Self-review: the author read the diff.

## Progress

- 2026-12-26: the line of the files, the card, the slider, the tests, the pictures and the documents.
