---
id: 0689
title: The card of the repeat
status: Done
phase: B6.4
opened: 2026-12-26
depends-on: [0688]
governed-by: [0245, 0308, 0606]
writes:
  create:
    - Client.App.Tests/RepeatToolTests.cs
    - Client.App/RepeatArm.cs
    - Client.App/RepeatPlan.cs
    - Client.App/Window/RepeatTool.cs
    - Client.App/WindowDispatch.Repeat.cs
    - tasks/TASK-0689-card-of-the-repeat.md
  modify:
    - Client.App.Tests/FitScreen.cs
    - Client.App.Tests/JoinHoleTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/BodyActions.cs
    - Client.App/FaceArm.cs
    - Client.App/HistorySteps.cs
    - Client.App/ISessionHost.cs
    - Client.App/LocalSessionHost.cs
    - Client.App/PartArms.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/HistoryList.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/Window/WindowFrame.cs
    - Client.App/WindowDispatch.cs
    - Client.Desktop/HostedSession.cs
    - Design.Core/Proposing/Proposals.Preview.cs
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

# TASK-0689: The card of the repeat

## Motivation

« Répéter » made ribs with no preview, and only the agent could change a row (row B6.4).

## Scope (in)

- One card for the create and for the change of a row of ribs, with a trial on a copy of the project.

## Scope (out)

- The drag of the space and of the height, and the repeat of another shape.

## Acceptance criteria

- The part shows the ribs of the card before the create. The create gives the same ribs.
- A tap on a made row opens its card with its numbers, and the change is one step of undo.
- A refusal gives its reason and leaves the project as it was.

## Outcome

Status: Done · the commit that closes this task · v0.800

## Method

- The trial runs the real command on a fork, so the card has no second calculation.
- A refusal with no sentence of its own shows the text of its code, never the English message of the engine.

Self-review: the author read the diff.
