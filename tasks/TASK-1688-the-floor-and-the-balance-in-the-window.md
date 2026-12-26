---
id: 1688
title: The floor and the balance in the window
status: Done
phase: S7.13
opened: 2026-12-26
depends-on: [1682]
governed-by: [0289, 0614, 0810, 0818, 0824]
writes:
  create:
    - tasks/TASK-1688-the-floor-and-the-balance-in-the-window.md
    - docs/adr/0846-the-marks-of-the-floor-come-from-a-query.md
    - Client.App/FloorWords.cs
    - Client.App/SessionFloor.cs
    - Client.App/WindowDispatch.Floor.cs
    - Client.App/Window/FloorTool.cs
    - Client.App/Window/FloorMarks.cs
    - Client.App.Tests/FloorMarksTests.cs
    - Client.App.Tests/FloorToolTests.cs
    - Design.Core/Queries/GetStanceMarksQuery.cs
    - Design.Core/Queries/GetStanceMarksQueryHandler.cs
    - Design.Tests/Queries/StanceMarksTests.cs
  modify:
    - tasks/TASK-1688-the-floor-and-the-balance-in-the-window.md
    - Client.App/**
    - Client.App.Tests/**
    - Design.Core/Hosting/HandlerCatalog.cs
    - Design.Tests/**
    - docs/**
    - eng/test-floor.txt
---

# TASK-1688 — The floor and the balance in the window

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Goal

Row S7.13 of `docs/design/order.md`. The window gives the project its floor, shows where the machine touches it, and shows
the answer of `CheckStance`. It calculates nothing.

## Acceptance criteria

- [x] The four sizes of `registry.md`, section 13. The card never hides the part.
- [x] « Équilibre » (the tool and the line of Vérifier) shows the word, the margin in mm and the reason in plain words.
- [x] K46: the tap « Mon sol accroche assez » writes a value of a sheet. A harder floor gives "ça dépend" again.
- [x] The marks of the feet: "tient", "glisse", "en l'air", the outline and the point below the mass centre.

## Progress

- 2026-12-26: the needs of the plan. S7.13 starts without S3.9. The marks during the play go to S7.15, which waits for S7.21.
- 2026-12-26: the query of the marks, the card « Équilibre », the marks in the scene, the line of the checks, and pictures on the four sizes.

## Outcome

Status: Done · the commit that closes this task · v0.826

## Method

- Mechanical: `StanceMarksTests`, `FloorToolTests` with the four sizes. The card is beside the part on a phone that lies on its side.
- Weakest: the tap on a real phone. The word "good" for a part needs a weighed mass, which the window cannot write.

Self-review: a tap of the grip could lower a friction that the person knew, and the button showed for a machine that falls. Both corrected.
