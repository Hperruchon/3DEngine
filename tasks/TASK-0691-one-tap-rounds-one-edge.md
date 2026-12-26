---
id: 0691
title: One tap rounds one edge
status: Done
phase: B3.4
opened: 2026-12-26
depends-on: [0690]
governed-by: [0609, 0301, 0304]
writes:
  create:
    - Client.App.Tests/RoundToolTests.cs
    - Client.App/PartEdges.cs
    - Client.App/RoundArm.cs
    - Client.App/Window/RoundTool.cs
    - Client.App/WindowDispatch.Round.cs
    - tasks/TASK-0691-one-tap-rounds-one-edge.md
  modify:
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App.Tests/ToolRingTests.cs
    - Client.App/BodyActions.cs
    - Client.App/FaceArm.cs
    - Client.App/FitChecks.cs
    - Client.App/HistorySteps.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/HistoryList.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.Hollow.cs
    - Client.App/WindowDispatch.cs
    - Client.Core/Input/InputSamples.cs
    - Client.Vulkan/SdlInput.cs
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/limits.md
    - eng/test-floor.txt
  delete: []
  forbid:
    - testdata/**
---

# TASK-0691: One tap rounds one edge

## Motivation

The window rounded no edge of a part. Only the agent used the commands of the rounds and the chamfers (row B3.4, C27).

## Scope (in)

- The tool « Arrondir » in the bar and on the ring, with one card for a round and a bevel.
- One tap adds an edge or takes it out. « Tout le tour », « Les 4 coins », « Tout passer à », « Enlever ».

## Scope (out)

- The handle that a person pulls to change the size: the pad gives the size.
- A round of an edge that is not straight, or whose sides are not square: the engine refuses it with its reason.

## Acceptance criteria

- One tap rounds one edge only. A tap on another edge extends the step, and a tap on a chosen edge takes it out.
- « Tout le tour » takes the outline of the selected side. With no side in the hand, the button does not show.
- Each refusal gives its reason, and the part stays as it was.

## Outcome

Status: Done · the commit that closes this task · v0.806

## Method

- The cases RND-31, 57, 58, 59 and 60 of `Design.Tests/Rounds/Cases/edits.json` run through the window, by mouse and by finger.
- RND-59 uses the edges +x/+y and -x/+y, because the camera of the test does not see -x/-y. The volumes are the same.

Self-review: the author read the diff.

## Progress

- 2026-12-26: the tool, its card, the tests, the pictures and the documents.
