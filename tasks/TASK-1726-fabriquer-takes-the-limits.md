---
id: 1726
title: « Fabriquer » takes the filling, the plate and two limits
status: Done
phase: P0.547
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824, 0299, 0814, 0870]
writes:
  create:
    - tasks/TASK-1726-fabriquer-takes-the-limits.md
    - docs/adr/0870-the-page-fabriquer-takes-the-limits-of-a-person.md
  modify:
    - Client.App.Tests/BarHand.cs
    - Client.App.Tests/BoxOneByHandTests.cs
    - Client.App.Tests/CatchToolTests.cs
    - Client.App.Tests/MakingPageTests.cs
    - Client.App.Tests/WallChecksTests.cs
    - Client.App/CatchCard.cs
    - Client.App/MakingChecks.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/WallChecks.cs
    - Client.App/Window/FunctionTool.cs
    - Client.App/Window/MakingPage.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.Catch.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Queries/CatchAnswer.cs
    - Design.Core/Queries/CatchReading.cs
    - Design.Tests/Lids/CatchInputsTests.cs
    - Design.Tests/Lids/CheckCatchTests.cs
    - Design.Tests/Scenarios/box-1.3de
    - docs/design/objects.md
    - docs/adr/0814-the-question-of-the-catch-and-its-check.md
    - docs/adr/README.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - eng/test-floor.txt
  forbid:
    - Design.Contracts/**
---

# TASK-1726 — « Fabriquer » takes the filling, the plate and two limits

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Repair the lacks 1, 3, 4, 5 and 6 of TASK-1722, so that a person gives each word of the sheet of box 1.

## Acceptance criteria

- [x] `BoxOneByHandTests` draws box 1 at the two sizes, gives each word of the sheet, and presses the buttons for the new box, the hollow, the lid, the catch and the save.
- [x] The catch is not « Bon » when the filling of the box is unknown, too low or without a value (`CheckCatchTests`).
- [x] A number that is not possible changes nothing, and an empty field stays empty (`MakingPageTests`). Its grey text says « ta mesure » or « Pas vérifié ».
- [x] The smallest gap has its line in « Vérifier »: good, refused, and not verified for parts that touch (`WallChecksTests`).
- [x] A tap on a space closes the card of a tool. The fault was in the window: each frame took the focus back.

## Progress

- 2026-12-27 · The code, the texts and the tests are complete.

## Outcome

Status: Done · the commit that closes this task · v0.891

## Method

The pictures of « Fabriquer » at 1440x900 and 360x640 are readable, with the fields empty and filled.

Self-review: box 1 gets its printer after the check of the catch. The sheet names no printer, and an unmeasured printer gives « Ça dépend ». The lack 2 stays open. Another agent read the first commit and found no false « Bon » in the catch. It found one in the smallest gap: a body that is not printed did not count. This, the lost limits of other sources, and two texts are corrected. Each corrected word has its test case, but not the help text of a refused number. A second look at the correction found that an estimated gap limit could say « Bon ». It now says « Pas vérifié », with its case. No agent read this last correction. The gate of the texts of the window refused keys that the code built; each key is now a constant.
