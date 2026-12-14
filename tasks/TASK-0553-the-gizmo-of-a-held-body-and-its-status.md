---
id: 0553
title: The gizmo of a held body and its status
status: Done
phase: R38b1
opened: 2026-12-14
depends-on: [0552, 0550]
governed-by: [0004, 0007, 0009, 0012, 0016, 0018, 0019, 0021, 0023, 0025, 0026, 0027, 0028, 0029, 0030, 0031, 0032, 0033, 0034, 0037, 0038, 0041, 0060, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0084, 0085, 0086, 0087, 0088, 0089, 0091, 0092, 0093, 0095, 0096, 0097, 0098, 0099, 0100, 0101, 0102, 0104, 0105, 0106, 0107, 0108, 0110, 0111, 0113, 0114, 0116, 0117, 0119, 0120, 0122, 0123, 0124, 0125, 0127, 0128, 0129, 0130, 0131, 0132, 0137, 0138, 0139, 0140, 0141, 0150, 0152, 0163, 0166, 0167, 0168, 0170, 0171, 0172, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0230, 0231, 0232, 0233, 0234, 0235, 0237, 0238, 0239, 0240]
writes:
  create:
    - tasks/TASK-0553-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/0240-the-gizmo-of-a-held-body-and-its-status.md
    - 3DEngine.App/ConstraintCard.cs
    - 3DEngine.App/JointGizmo.cs
    - 3DEngine.App/ShapeChanges.cs
    - 3DEngine.App/Ui/DesktopUi.Card.cs
    - 3DEngine.ImageTests/JointGizmoTests.cs
  modify:
    - tasks/TASK-0553-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/0240-the-gizmo-of-a-held-body-and-its-status.md
    - docs/adr/0038-translate-gizmo.md
    - docs/adr/0199-a-joint-in-the-window.md
    - docs/adr/0229-the-status-line-counts-the-overlaps.md
    - docs/adr/0232-the-constraints-in-the-view.md
    - docs/adr/0237-several-parent-joints-of-a-body.md
    - docs/adr/README.md
    - docs/guides/agent-loop.md
    - 3DEngine.Core/Gizmo/TranslateGizmo.cs
    - 3DEngine.Core/Input/Intents.cs
    - 3DEngine.App/ConstraintCard.cs
    - 3DEngine.App/JointGizmo.cs
    - 3DEngine.App/ShapeChanges.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/TurnHandle.cs
    - 3DEngine.App/Ui/DesktopUi.cs
    - 3DEngine.App/Ui/DesktopUi.Card.cs
    - 3DEngine.App/Ui/DesktopUi.Command.cs
    - 3DEngine.App/Ui/DesktopUi.Joint.cs
    - 3DEngine.App/Ui/DesktopUi.Ring.cs
    - Engine.Core/Commands/PlanarForms.cs
    - Engine.Core/Queries/GetFreeMotionsQuery.cs
    - Engine.Core/Queries/GetFreeMotionsQueryHandler.cs
    - Engine.Tests/Commands/SeveralParentsTests.cs
    - 3DEngine.ImageTests/JointGizmoTests.cs
    - 3DEngine.ImageTests/JointTurnTests.cs
    - 3DEngine.ImageTests/ConstraintViewTests.cs
    - eng/test-floor.txt
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
---

# TASK-0553 — The gizmo of a held body and its status

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R38b of the roadmap asks for a drag of a body along its free motions with `SetJointValue`, and the status of P11d2 on request
(ADR-0213 item 4). On 2026-12-14 the owner said "Start R38b", chose the drag of the body itself and the gizmo with locked axes,
"Show unit, send mm", "Card from the ring", "Selected body only" and "Two tasks" (ADR-0240, "Context"). This task is R38b1.

## Goal

A person moves a slider and a planar joint in the window and sees which motions are locked, and a card gives the state of a held
body and how far a face that fails is.

## Scope (in)

1. The joint gizmo of a held body: the arrows in the frame of the free moves of its joint, the locked arrows grey and with no
   press (ADR-0240 items 1 and 2).
2. The ring of the turn of a planar joint, and the handle `Turn` of the intent layer (item 3).
3. The drag of a move: a whole tenth of the unit of the Document, the limits of a slider, the preview of the subtree, the value
   beside the gizmo, and one `SetJointValue` at the end (item 4).
4. The card "Status" from the ring and the command line, and `Miss` in `GetFreeMotions` (item 5).
5. The open findings of the files that this task changes: V242 (`TurnHandle.cs`, `NativeThreeDEngine.cs`) and V246
   (`NativeThreeDEngine.cs`) (item 6).

## Scope (out)

- The drag of the body itself (R38b2).
- A token that a new command cancels, for the rest of V242: it needs a change of `DocumentSession`.
- V247 (`TurnBody` in `WindowDispatch.cs`, which this task does not change).

## Acceptance criteria

- [x] A slider frees one arrow along its normal; a planar joint frees two arrows and their square; a fixed joint and a pivot free
      none. A locked arrow takes no press and is grey.
- [x] A drag gives a whole tenth of the unit, stops at the limit of a slider, and its end sends one `SetJointValue`; a cancel and
      a press on a locked arrow send nothing.
- [x] A planar joint whose turn is free has a ring about the point of its value.
- [x] "Status" is on the ring and in the command line of a held body only; its card gives the state and each parent constraint,
      and a planar constraint that fails gives its distance and its angle. On a phone the card does not cover the ring.
- [x] A hide, a rename, a sheet, a requirement and a group do not start the reads of the travel, of the marks and of the
      overlaps again (V242).
- [x] The choices of the host are functions that a test drives (V246).
- [x] An injection for each rule makes a named test fail.
- [x] A clean build, `dotnet build 3DEngine.Android`, `dotnet test`, the write-set check and `eng/repo-gates` pass, and
      continuous integration passes (run 49303140885).

## Decisions

The owner took the answers of ADR-0240, "Context", on 2026-12-14. The session chose: the frame of the gizmo from the free moves of
the joint that holds the body; a step of a tenth of the unit; the colour and the place of the card; "Status" with no icon; the
handle `Turn`; the rule of the events that count for V242. The owner can change these choices.

## Method

Mechanical: the history lines and the index rows of ADR-0038, 0199, 0229, 0232 and 0237; the guide; the split of the row; the
            counts of the tests.
Judgement:  the frame of the gizmo for one, two and no free move; the rule of a locked handle; the events that change a shape, a
            place or a joint; the place of the card on a portrait display.
Weakest:    no person dragged the gizmo in the window or on the phone; the tests drive the functions and the panel only. The host
            keeps one call for each new function with no test of its own.
Self-review: the diff of the host, the shape counter and the card. The reads of the travel, the marks and the overlaps do not
            use the visibility, so a hide can skip them; the old counters were never reset either, so a new document reads
            as before. Three injections did not build at first and were rewritten; 22 of 22 were caught.

## Progress

- 2026-12-14: opened. The owner said "Start R38b" and answered six questions.
- 2026-12-14: run 49303140885 of `3e35c56d` passed each of its 7 jobs in attempt 1. Done at v0.537.
