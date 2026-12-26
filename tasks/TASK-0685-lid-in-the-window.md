---
id: 0685
title: The lid in the window
status: Done
phase: B5.3
opened: 2026-12-26
depends-on: [0684]
governed-by: [0009, 0016, 0292, 0602, 0616, 0620, 0800]
writes:
  create:
    - Client.App.Tests/LidCardTests.cs
    - Client.App.Tests/LidPlanTests.cs
    - Client.App/LidArm.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/LidPlan.cs
    - Client.App/WindowDispatch.Lid.cs
    - tasks/TASK-0685-lid-in-the-window.md
  modify:
    - Client.App.Tests/BodyOriginTests.cs
    - Client.App.Tests/CollisionTests.cs
    - Client.App.Tests/OuterSizesTests.cs
    - Client.App.Tests/SpaceBarTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App/BendingCard.cs
    - Client.App/BodyActions.cs
    - Client.App/ConstraintCard.cs
    - Client.App/FaceArm.cs
    - Client.App/FitCard.cs
    - Client.App/FitChecks.cs
    - Client.App/HistorySteps.cs
    - Client.App/OrderRun.cs
    - Client.App/PreviewTexts.cs
    - Client.App/ProposedValues.cs
    - Client.App/SessionBodies.cs
    - Client.App/SessionScreen.cs
    - Client.App/StartExamples.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/FunctionTool.cs
    - Client.App/Window/OuterSizes.cs
    - Client.App/Window/RemoveCard.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/StartSheet.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.Sheet.cs
    - Client.App/WindowDispatch.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/LogOrder.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Tests/Governance/UnusedGateTests.cs
    - Design.Tests/Governance/unused-known-cases.txt
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - docs/register.md
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
  delete:

  forbid:
    - testdata/**
---

# TASK-0685: The lid in the window

## Motivation

The engine makes a lid that slides and a lid that turns, and a person cannot ask for one in the window (row B5.3).

## Scope (in)

- « Couvercle » in Assembler, and in Dessiner when the part in hand is hollow.
- The card of the lid: its kind, its sizes, its catch. A second tap opens the same lid with its values.
- The lid opens and closes on the screen.
- « Boîte à couvercle » on the start page.
- A part with no name shows « Pièce 1 », and always the same number.

## Scope (out)

- The kind « Emboîté », which the row B5.13 makes.

## Acceptance criteria

- The sentences of the row B5.3 in `docs/design/order.md`, one test for each, on a computer and on a phone.

## Outcome

Status: Done · the commit that closes this task · 2026-12-26

## Method

- The engine calculates each shape and each word. The window only sends the numbers of the card.
- The quick check refused a name in the window that is also the name of a step (ADR-0602). The name changed.

Self-review: the author read the diff and the pictures of each state at three window sizes. The new test of the walls found a wrong
sentence: the four walls become thicker, not two.
