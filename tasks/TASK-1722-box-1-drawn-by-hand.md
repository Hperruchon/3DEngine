---
id: 1722
title: Box 1 is drawn by hand, and each lack has its name
status: Done
phase: B8.1
opened: 2026-12-27
depends-on: []
governed-by: [0289, 0614, 0824]
writes:
  create:
    - tasks/TASK-1722-box-1-drawn-by-hand.md
    - Client.App.Tests/BoxOneByHandTests.cs
    - Design.Tests/Scenarios/box-1.3de
  modify:
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
  forbid:
    - Design.Contracts/**
---

# TASK-1722 — Box 1 is drawn by hand, and each lack has its name

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Draw box 1 from an empty project with the actions of the window only. Keep the project, and name each lack.

## Acceptance criteria

- [x] One test draws the box at the size of the PC and of the phone. Both give the kept project `Design.Tests/Scenarios/box-1.3de`.
- [x] The lid says « Rempli à fond » (`filling: full`). The box also has its filling.
- [x] The volumes, travel, order, wall thicknesses and catch agree with the sheet. No line says « Refusé ».
- [x] Each check gives the word of the sheet: 5 « Bon », 0 « Refusé ». The minimum gap is « Pas vérifié », as the sheet expects, because the lid and the box touch.

P0.547 (TASK-1726) repaired the lacks 1, 3, 4, 5 and 6. The lack 2 stays. The table gives the state before this repair.

| Lack | Where | Smallest repair |
|---|---|---|
| 1. « Couvercle » refuses a box made of a rectangle, an extrusion and a hollow: « Touche d’abord une boîte. » | `LidPlan.Read.cs:20` | The text says to start with « Nouvelle boîte » |
| 2. The hollow of a drawn body does not offer the three inside sizes | `HollowArm.cs` | Offer them for an extruded rectangle |
| 3. No action gives the filling of the box. The catch says « Bon » and reads only the filling of the lid | `WindowDispatch.Catch.cs:120`, `CatchAnswer.cs:217` | A filling line in « Fabriquer » |
| 4. No field takes the plate sizes of a printer. With « sans mesure » the catch gives « Ça dépend »; with « ta mesure » and no measure it hides « Rempli à fond » and does not say what to do | `MakingPage.cs`, `CatchAnswer.cs` | Fields for the plate; a text that asks for the measure |
| 5. No action gives the minimum wall (1.2 mm) or the minimum gap (`AddRequirement`) | « Vérifier », « Fabriquer » | One field for each limit |
| 6. With a tool card open, a tap on a space of the bar does nothing. Seen in the test harness only; cause not found | `SpaceBar.cs`, `FunctionTool.cs` | The tap closes the card |

## Progress

- 2026-12-27 · The test and the project are complete. P0.547 then repaired the window, and the test uses its fields and its buttons.

## Outcome

Status: Done · the commit that closes this task · v0.892

## Method

The test is in `Client.App.Tests`, because `Design.Tests` does not reference the window. It taps the real buttons for new box, hollow, lid and catch. It saves with the command field. It compares the files without the drawn identities and the versions.

Self-review: the process comes after the catch, because the catch says « Ça dépend » for a printer that nobody measured. The test takes about 10 s for each size, so it is in the slow list.
