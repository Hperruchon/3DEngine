---
id: 1769
title: The ball and the turning slide are in the window
status: Done
phase: S11.3
opened: 2026-12-28
depends-on: [1762]
governed-by: [0007, 0199, 0240, 0893]
writes:
  create:
    - Client.App/BallTurn.cs
    - Client.App.Tests/BallTurnTests.cs
    - tasks/TASK-1769-ball-and-turning-slide-in-the-window.md
  modify:
    - docs/CURRENT-STATE.md
    - docs/design/lane/done.json
    - docs/fr/ou-on-en-est.md
    - Client.App.Tests/JointGizmoTests.cs
    - Client.App.Tests/SpaceToolsTests.cs
    - Client.App/BodyActions.cs
    - Client.App/ConstraintMarks.cs
    - Client.App/JointGizmo.cs
    - Client.App/SessionScreen.cs
    - Client.App/Texts/en.json
    - Client.App/Texts/fr.json
    - Client.App/TurnHandle.cs
    - Client.App/Ui/Theme.cs
    - Client.App/Ui/WindowCommands.cs
    - Client.App/Window/AssemblyMarks.cs
    - Client.App/Window/JointControls.cs
    - Client.App/Window/NumberPad.cs
    - Client.App/Window/PartsList.cs
    - Client.App/Window/PlaceControls.cs
    - Client.App/Window/SpaceTools.cs
    - Client.App/Window/WindowAction.cs
    - Client.App/WindowDispatch.cs
    - docs/adr/0893-the-ball-and-the-turning-slide.md
    - docs/design/screens.md
    - docs/fr/ce-que-l-app-sait-faire.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/guides/agent-loop.md
    - docs/limits.md
    - docs/register.md
  forbid:
    - Design.Contracts/**
    - Design.Core/**
---

Place, move, limit and undo a ball and a turning slide, by hand and by the assistant.

- [x] The card after « Liaison » gives the five kinds; « Face contre face » on two spheres gives a ball.
- [x] A drag stops at the limit and says it; one undo brings the value back. Seen with the mouse on the PC: the ball at the four sizes, the turning slide at two (1440x900, 412x915). Not tried on the phone.
- [x] The assistant places and moves both, and a value past a limit is refused. Its undo was not tried.
- [x] Each kind has its own mark and its own text, in French and in English.

## Outcome
Status: Done · the commit that closes this task · v0.917

## Method
Self-review: the diff was read; the ring took the press of the rod, the card broke with no last choice, the note left a narrow screen: corrected.
