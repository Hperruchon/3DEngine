---
id: 0695
title: The tool « Caméra et lumière », with saved views
status: Done
phase: B7.13
opened: 2026-12-26
depends-on: [1675]
governed-by: [0004, 0009, 0016, 0023, 0028, 0289, 0292, 0317, 0824, 0838]
writes:
  create:
    - Client.App.Tests/CameraAndLightTests.cs
    - Client.App/Window/CameraAndLight.cs
    - Client.App/WindowDispatch.CameraLight.cs
    - Design.Contracts/View/SavedViewRecord.cs
    - Design.Core/Commands/*SavedView*.cs
    - Design.Core/HistoryKinds/SavedViewKind.cs
    - Design.Core/Queries/GetSavedViews*.cs
    - Design.Tests/View/SavedViewCommandTests.cs
    - docs/adr/0317-a-saved-view-goes-into-the-project.md
    - tasks/TASK-0695-the-tool-camera-and-light.md
    - testdata/projects/saved-views.*
  modify:
    - Client.App.Tests/HistoryListTests.cs
    - Client.App.Tests/StartScreen.cs
    - Client.App/**
    - Client.Core/**
    - Design.Api.Http/Endpoints/**
    - Design.Core/**
    - Design.Tests/**
    - Design.Tests/Hosting/DocumentWriteGateTests.cs
    - docs/**
    - eng/quick-check/readers.txt
    - eng/test-floor.txt
    - testdata/projects/README.md
  forbid:
    - CLAUDE.md
    - Design.Mechanics/**
---

## Context
The person had one lens and one light, and a good view was lost at the next turn of the part.

## Goal
The person keeps views with a name, a lens and a light. They come back the same from the project.

## Scope (out)
« Suivre cette pièce » (B7.14) and the picture of the page Fabriquer (B7.8).

## Acceptance criteria
- [x] A saved view gives the same picture after save and open, on PC and phone.
- [x] No check and no calculation reads a view.
- [x] By hand and by the assistant.

## Progress
- 2026-12-26: the record, the three commands, the query, the lens, the light and the card (ADR-0317).
- 2026-12-26: the kept project `saved-views`, and the empty lens or height in the event.
- 2026-12-26: the review accepted ADR-0317 with two low findings, both corrected: a direction too short, and the limits in the ADR.

## Outcome
Status: Done · the commit that closes this task · v0.829

## Method
Pictures at 1280 x 800, 384 x 823 and 360 x 640: the far plane cut the floor in a view with no perspective, corrected.
Self-review: the complete window tests found a missing no-break space and a history sentence with no name; both corrected.
