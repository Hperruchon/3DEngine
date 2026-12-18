---
id: 0582
title: A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude
status: Done
phase: R29
opened: 2026-12-18
depends-on: [0558]
governed-by: [0007, 0009, 0019, 0023, 0025, 0026, 0027, 0029, 0030, 0032, 0034, 0038, 0041, 0072, 0073, 0075, 0076, 0077, 0078, 0080, 0081, 0082, 0083, 0085, 0086, 0089, 0092, 0100, 0101, 0102, 0104, 0105, 0106, 0110, 0111, 0114, 0116, 0120, 0124, 0125, 0127, 0129, 0130, 0137, 0138, 0140, 0163, 0166, 0167, 0168, 0170, 0171, 0174, 0176, 0177, 0184, 0187, 0188, 0199, 0202, 0212, 0217, 0218, 0219, 0220, 0221, 0222, 0223, 0224, 0228, 0229, 0232, 0233, 0234, 0235, 0238, 0240, 0241, 0243, 0245, 0246, 0257, 0266]
writes:
  create:
    - tasks/TASK-0582-drag-a-face-to-change-its-value.md
    - docs/adr/0266-drag-a-face-to-change-its-value.md
    - 3DEngine.App/FaceDrag.cs
    - 3DEngine.ImageTests/FaceDragTests.cs
  modify:
    - tasks/TASK-0582-drag-a-face-to-change-its-value.md
    - tasks/TASK-0581-an-instance-becomes-independent.md
    - docs/adr/0266-drag-a-face-to-change-its-value.md
    - docs/adr/README.md
    - docs/roadmap.md
    - docs/CURRENT-STATE.md
    - eng/test-floor.txt
    - 3DEngine.Core/Input/Intents.cs
    - 3DEngine.App/BodyActions.cs
    - 3DEngine.App/NativeThreeDEngine.cs
    - 3DEngine.App/Ui/PanelAction.cs
    - 3DEngine.App/Ui/DesktopUi.Overlay.cs
  forbid:
    - Engine.Kernel/**
    - Engine.Contracts/**
    - Engine.Core/**
---

# TASK-0582 — A drag of the arrow of a selected face changes the size of its box or cylinder, or the distance of its extrude

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

Row R29 comes after P12 (TASK-0558), which gives `SetBoxSize` and `SetCylinderSize`. ADR-0157 item 15 asks for the drag of a
face as a change of the value that owns the face. The roadmap list "Next" is empty, and the loop of the owner of 2026-12-18
lets the session take the next row that needs nothing from the owner, with the recommended option of each choice.

## Goal

The person changes a size by a drag of the face that the size made, and sees the new value during the drag.

## Scope (in)

1. The target of a face: a face of a box, a flat face of a cylinder, the end face of an extrude (ADR-0266 item 1).
2. The arrow of the face, the drag of its outline and the value during the drag (item 2).
3. The commands at the end of the drag, with the opposite face kept where the body is the primitive or a chain of moves of it
   (item 3).

## Scope (out)

- The radius of a cylinder by a drag of its side, which is curved.
- A drag of a face of a sketch profile that is not the end face, for example a side face of an extrude.
- A snap of the dragged value to a grid or to another face.

## Acceptance criteria

- [x] Each face that a value owns has a target, and the side of a cylinder and the start of an extrude have none
      (`FaceDragTests.Each_Face_That_A_Value_Owns_Has_A_Target`).
- [x] A drag of a box face moves that face and keeps the opposite face, Undo gives the size back, a size of zero or less and a
      cancel send nothing (`A_Drag_Of_A_Box_Face_Moves_That_Face_And_Keeps_The_Opposite_Face`).
- [x] A box that a Translate moved keeps its opposite face; the result of a cut changes about its centre and does not move
      (`A_Moved_Box_Keeps_The_Opposite_Face_And_A_Cut_Does_Not_Move`).
- [x] An extrude grows from its sketch, a held body does not move, and the shift follows the normal in the Document
      (`An_Extrude_Grows_From_Its_Sketch_And_A_Held_Body_Does_Not_Move`).
- [x] The arrow follows the normal on the screen and takes a press on it only
      (`The_Arrow_Points_Along_The_Normal_And_Takes_A_Press_On_It`).
- [x] A clean build, `dotnet test`, the write-set check and `eng/repo-gates` pass, and continuous integration passes.

## Outcome

Status: Done · v0.566

## Method

Mechanical: the drag in the form of GizmoActions, and the commands of P12 and of `PlaceBody`.
Judgement:  the opposite face stays only where a move of the body moves nothing else (ADR-0266 item 3).
Weakest:    the window did not run with a person; the tests drive the drag without the GPU.
Self-review: I read the whole diff before the commit.

## Progress

- 2026-12-18: opened after P20b. The arrow, the drag, five tests, fourteen injections, ADR-0266 and ledger entry v0.566. Records the green run of
  TASK-0581. Closed at v0.566.
- 2026-12-18: run 50389453799 of the branch (`9c09129c`) passed on each job. Entry v0.567 records it.
