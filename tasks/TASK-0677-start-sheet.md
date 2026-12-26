---
id: 0677
title: The start sheet with Rectangle and Cercle in one gesture
status: Done
phase: B2.10
opened: 2026-12-26
depends-on: [0676]
governed-by: [0102, 0224, 0308, 0800, 0802]
writes:
  create:
    - Client.App.Tests/FileMessagesTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/StartSheetTests.cs
    - Client.App/ShapeDrag.cs
    - Client.App/StartExamples.cs
    - Client.App/Window/FileMessages.cs
    - Client.App/Window/StartSheet.cs
    - Client.App/WindowDispatch.Sheet.cs
    - tasks/TASK-0677-start-sheet.md
  modify:
    - Client.App.Tests/CommandFieldTests.cs
    - Client.App.Tests/CommandLineTests.cs
    - Client.App.Tests/HomeImageTests.cs
    - Client.App.Tests/KeptWorkTests.cs
    - Client.App.Tests/MessageLanguageTests.cs
    - Client.App.Tests/PhoneTargetTests.cs
    - Client.App.Tests/ProjectPathTests.cs
    - Client.App.Tests/ProposalArcTests.cs
    - Client.App.Tests/QuestionLanguageTests.cs
    - Client.App.Tests/ResponsiveLayoutTests.cs
    - Client.App.Tests/SaveNoticeTests.cs
    - Client.App.Tests/SheetPageTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartAndHomeViewTests.cs
    - Client.App.Tests/StlOpenTests.cs
    - Client.App.Tests/TypedValueTests.cs
    - Client.App.Tests/WindowDispatchTests.cs
    - Client.App/ISessionHost.cs
    - Client.App/PhoneFiles.cs
    - Client.App/SessionScreen.cs
    - Client.App/SketchActions.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowUi.Command.cs
    - Client.App/Ui/WindowUi.Home.cs
    - Client.App/Ui/WindowUi.Preview.cs
    - Client.App/Ui/WindowUi.Proposal.cs
    - Client.App/Ui/WindowUi.Ring.cs
    - Client.App/Ui/WindowUi.Section.cs
    - Client.App/Ui/WindowUi.Sheet.cs
    - Client.App/Ui/WindowUi.SheetPage.cs
    - Client.App/Ui/WindowUi.Sketch.cs
    - Client.App/Ui/WindowUi.Views.cs
    - Client.App/Ui/WindowUi.cs
    - Client.App/Window/KeptWork.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Core/Input/IntentMachine.cs
    - Client.Core/Input/Intents.cs
    - Client.Core/Sketching/SketchTool.cs
    - Client.Desktop/DesktopDocument.cs
    - Client.Vulkan/SdlInput.cs
    - Design.Tests/Assembly/LidCase.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - Design.Tests/Governance/window-old-files.txt
    - Design.Tests/Governance/window-text-known-places.txt
    - Design.Tests/Scenarios/ScenarioFixtures.cs
    - README.md
    - docs/CURRENT-STATE.md
    - docs/adr/0083-the-mesh-body-and-the-stl-import.md
    - docs/adr/0102-a-project-in-any-folder.md
    - docs/adr/0127-the-fixed-controls-and-the-status-as-in-the-render.md
    - docs/adr/0168-the-sheet-page.md
    - docs/adr/0172-the-layout-of-small-windows-and-of-each-state.md
    - docs/adr/0222-start-and-the-home-view.md
    - docs/adr/0224-open-project-opens-a-project.md
    - docs/adr/0800-the-texts-of-the-window-are-in-language-files.md
    - docs/android-test-sheet.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  forbid:
    - testdata/**
---

# TASK-0677 — The start sheet with Rectangle and Cercle in one gesture

## Motivation

Row B2.10 of `docs/design/order.md`. The app opened on a page of file actions, and a rectangle needed a sketch, a plane and two taps.

## Scope (in)

- The app opens on a sheet with Rectangle in hand. One drag of a finger or of the mouse draws a rectangle or a circle with its sizes.
- Two examples that open and move with no assistant, the recent projects, and « Ouvrir un fichier » under them.
- The old start page leaves, with what only it used. The arrow at the upper left leads to a page of the projects.
- Task 1 with a second box that is cut out, and the file of task 5, as tests of the window on PC and phone and as a scenario.

## Scope (out)

- The example « Boîte à couvercle », which waits for row B5.3. The look of a sketch and of its sizes is row B2.12.

## Acceptance criteria

- [x] One gesture on the empty sheet draws, and one undo takes the shape away.
- [x] Each example opens, has no overlap, and its parts move by hand.
- [x] « Ouvrir un fichier » is under the objects.
- [x] Task 1 and the file of task 5 run in the window at the two sizes.

## Outcome

Status: Done · the commit that closes this task · v0.743

## Method

Weakest: nobody drew with a finger on a real phone. The tests give the touches to the same machine of input.

Self-review: a second finger, Escape and a turn of the phone end the drag with no shape. An undo during the drag, a very small rectangle and a tap draw nothing.
The list of live sketches covered the parts on a phone, so it now starts closed there. `Theme.Wrapped` draws the message of a file outside the
piece, because the refusals of the files still hold texts of the known old places.

No calculation, no gap and no form of a saved project changes, so there is no reviewer (ADR-0614).

## Progress

- 2026-12-26: opened on the branch `b2-10-start`, from main at v0.737. The sheet, the gesture, the examples, their tests and the documents.
- 2026-12-26: rebased on v0.742. The row is closed at v0.743.
