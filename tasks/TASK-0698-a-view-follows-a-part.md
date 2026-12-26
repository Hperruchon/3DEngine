---
id: 0698
title: A saved view follows a part that moves
status: Done
phase: B7.14
opened: 2026-12-26
depends-on: [0695]
governed-by: [0004, 0009, 0016, 0289, 0292, 0317, 0824, 0852]
writes:
  create:
    - Client.App/WindowDispatch.Follow.cs
    - docs/adr/0852-a-saved-view-can-follow-a-part.md
    - tasks/TASK-0698-a-view-follows-a-part.md
  modify:
    - Design.Core/HistoryKinds/SavedViewKind.cs
    - Client.App.Tests/CameraAndLightTests.cs
    - Client.App/**
    - Design.Contracts/View/SavedViewRecord.cs
    - Design.Core/Commands/SavedViewResults.cs
    - Design.Tests/View/SavedViewCommandTests.cs
    - docs/**
    - eng/test-floor.txt
    - tasks/TASK-1695-see-and-correct-a-motion.md
  forbid:
    - CLAUDE.md
    - Design.Core/Mechanics/**
---

## Context
A part that moves far left the picture of a saved view.

## Goal
« Suivre » in « Caméra et lumière » keeps a part at its place on the screen while its motion plays. The view keeps it in the project.

## Scope (out)
A camera that turns with the part, and a part that a hand pulls.

## Acceptance criteria
- [x] The carriage of the linear axis keeps its place on the screen within 2 pixels while it plays, on PC and phone.
- [x] A part that left: the view says it one time and stays in place.
- [x] A view that is kept in the middle of the way is the same as one that is kept at rest, and comes back from the file.

## Progress
- 2026-12-26: the field of the record, the line « Suivre » and the follow of the camera (ADR-0852).
- 2026-12-26: the review accepted ADR-0852 with two low findings, both corrected: a part that comes back after it left on its way, and a view that is replaced without its part.
- 2026-12-26: a view that is kept while the motion plays stopped the motion, because the motion is read again. The motion now goes on.
- 2026-12-26: closed at v0.843.

## Outcome
Status: Done · the commit that closes this task · v0.843

## Method
Pictures at 1440 x 900, 384 x 823 and 360 x 640.
Self-review: a view that is opened in the middle of a motion had no test; the test now stops at 0.2 s.
