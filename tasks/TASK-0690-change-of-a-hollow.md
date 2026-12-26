---
id: 0690
title: The change and the card of a hollow
status: Done
phase: B4.4
opened: 2026-12-26
depends-on: [0689]
governed-by: [0314, 0607, 0608, 0609]
writes:
  create:
    - Client.App.Tests/HollowToolTests.cs
    - Client.App/CopyTrial.cs
    - Client.App/HollowArm.cs
    - Client.App/HollowPlan.cs
    - Client.App/HollowWall.cs
    - Client.App/Window/HollowTool.cs
    - Client.App/WindowDispatch.Hollow.cs
    - Design.Core/Commands/SetHollowCommand.cs
    - Design.Core/Commands/SetHollowCommandHandler.cs
    - docs/adr/0314-the-change-of-a-hollow.md
    - tasks/TASK-0690-change-of-a-hollow.md
  modify:
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App/BodyActions.cs
    - Client.App/FaceArm.cs
    - Client.App/FaceOverlay.cs
    - Client.App/HistorySteps.cs
    - Client.App/LidPlan.Read.cs
    - Client.App/RepeatArm.cs
    - Client.App/RepeatPlan.cs
    - Client.App/SessionScreen.cs
    - Client.App/StepTexts.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/AppWindow.cs
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/HistoryList.cs
    - Client.App/Window/RepeatTool.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Vulkan/SdlInput.cs
    - Design.Core/Commands/PrimitiveSize.cs
    - Design.Core/Features/FeatureList.cs
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Core/ShapeSteps/HollowShape.cs
    - Design.Core/ShapeSteps/HollowStep.cs
    - Design.Core/ShapeSteps/ShapeStep.cs
    - Design.Core/ShapeSteps/ShapeStepList.cs
    - Design.Tests/Hollow/HollowBodyTests.cs
    - Design.Tests/Hollow/HollowContourTests.cs
    - Design.Tests/Persistence/DocumentFileTests.cs
    - docs/CURRENT-STATE.md
    - docs/adr/0607-a-hollow-box-and-a-hollow-cylinder.md
    - docs/adr/0609-change-and-remove-a-step.md
    - docs/adr/README.md
    - docs/design/lane/done.json
    - docs/design/registry.md
    - docs/diagnostics.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - testdata/**
---

# TASK-0690: The change and the card of a hollow

## Motivation

A rounded block became a box by the agent only, and no command changed the wall or the open sides after the step (row B4.4).

## Scope (in)

- `SetHollow`, and one card « Vider » for the create and for the change, with the three inside sizes.
- The place of « Couvercle » in the bar and on the ring when the hollow part has no lid. The warning about a thin corner, with its offer.

## Scope (out)

- The hollow of a part with holes, and the wall of one side only.

## Acceptance criteria

- A rounded block becomes a box by touch, by mouse and by the agent.
- 100, 60 and 30 with a wall of 2 give 104 x 64 x 32 outside, with no sum to do by hand.
- An impossible wall gives its reason and leaves the project as it was. No later step reads another face without a word.

## Outcome

Status: Done · the commit that closes this task · v0.805

## Method

- The cases of `Design.Tests/Hollow/Cases/hollow.json` came before the code. A chain of changes is compared with a new hollow of the same values.
- A reviewer read ADR-0314 and the code of `SetHollow` only.

Self-review: the author read the diff.

## Progress

- 2026-12-26: the engine, then the two looks of the reviewer. 2026-12-26: the card, the pictures and the documents.
